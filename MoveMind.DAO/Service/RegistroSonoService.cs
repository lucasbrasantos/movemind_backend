using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service
{
    public class RegistroSonoService : IRegistroSonoService
    {
        internal const decimal MetaPadraoHoras = 8m;
        private static readonly TimeSpan ToleranciaFuturo = TimeSpan.FromMinutes(5);

        private readonly ApplicationDbContext _context;

        public RegistroSonoService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<ResultadoPaginado<RegistroSonoResponseDTO>>> ListarAsync(
            int usuarioId,
            RegistroSonoListagemRequestDTO request,
            CancellationToken cancellationToken = default)
        {
            request ??= new RegistroSonoListagemRequestDTO();
            var validacao = ValidarListagem(request);
            if (validacao is not null)
            {
                return ServiceResult<ResultadoPaginado<RegistroSonoResponseDTO>>.ValidationError(validacao);
            }

            var (inicio, fim) = ResolverPeriodo(request.Inicio, request.Fim);
            var query = ConsultarPeriodo(usuarioId, inicio, fim, request.PorFimSono);

            if (request.QualidadeSono.HasValue)
            {
                query = query.Where(e => e.QualidadeSono == request.QualidadeSono.Value);
            }

            if (request.OrigemRegistro.HasValue)
            {
                query = query.Where(e => e.OrigemRegistro == request.OrigemRegistro.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Busca))
            {
                var busca = request.Busca.Trim();
                query = query.Where(e => e.Observacoes != null && e.Observacoes.Contains(busca));
            }

            var ordenarPor = string.IsNullOrWhiteSpace(request.OrdenarPor)
                ? "iniciosono"
                : request.OrdenarPor.Trim().ToLowerInvariant();
            var ascendente = string.Equals(request.Direcao, "asc", StringComparison.OrdinalIgnoreCase);

            query = (ordenarPor, ascendente) switch
            {
                ("fimsono", true) => query.OrderBy(e => e.FimSono).ThenBy(e => e.Id),
                ("fimsono", false) => query.OrderByDescending(e => e.FimSono).ThenByDescending(e => e.Id),
                ("duracaominutos", true) => query.OrderBy(e => e.DuracaoMinutos).ThenBy(e => e.Id),
                ("duracaominutos", false) => query.OrderByDescending(e => e.DuracaoMinutos).ThenByDescending(e => e.Id),
                ("qualidadesono", true) => query.OrderBy(e => e.QualidadeSono).ThenBy(e => e.Id),
                ("qualidadesono", false) => query.OrderByDescending(e => e.QualidadeSono).ThenByDescending(e => e.Id),
                ("iniciosono", true) => query.OrderBy(e => e.InicioSono).ThenBy(e => e.Id),
                _ => query.OrderByDescending(e => e.InicioSono).ThenByDescending(e => e.Id)
            };

            var resultado = await query.PaginarAsync(
                request,
                e => new RegistroSonoResponseDTO
                {
                    Id = e.Id,
                    InicioSono = e.InicioSono,
                    FimSono = e.FimSono,
                    DuracaoMinutos = e.DuracaoMinutos,
                    OrigemRegistro = e.OrigemRegistro,
                    QualidadeSono = e.QualidadeSono,
                    Observacoes = e.Observacoes
                },
                cancellationToken);

            foreach (var item in resultado.Itens)
            {
                item.DuracaoHoras = Math.Round(item.DuracaoMinutos / 60m, 2);
                item.OrigemRegistroNome = item.OrigemRegistro.ToString();
            }

            return ServiceResult<ResultadoPaginado<RegistroSonoResponseDTO>>.Ok(resultado);
        }

        public async Task<ServiceResult<RegistroSonoResponseDTO>> CriarAsync(
            int usuarioId,
            RegistroSonoRequestDTO request,
            CancellationToken cancellationToken = default)
        {
            var periodo = NormalizarPeriodo(request);
            var validacao = ValidarRequest(request, periodo.Inicio, periodo.Fim);
            if (validacao is not null)
            {
                return ServiceResult<RegistroSonoResponseDTO>.ValidationError(validacao);
            }

            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            {
                return ServiceResult<RegistroSonoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            if (await ExisteSobreposicaoAsync(usuarioId, periodo.Inicio, periodo.Fim, null, cancellationToken))
            {
                return ServiceResult<RegistroSonoResponseDTO>.Conflict("O periodo informado se sobrepoe a outro registro de sono.");
            }

            var registro = new RegistroSono
            {
                UsuarioId = usuarioId,
                InicioSono = periodo.Inicio,
                FimSono = periodo.Fim,
                DuracaoMinutos = CalcularDuracaoMinutos(periodo.Inicio, periodo.Fim),
                OrigemRegistro = request.OrigemRegistro ?? OrigemRegistro.Manual,
                QualidadeSono = request.QualidadeSono,
                Observacoes = NormalizarTexto(request.Observacoes)
            };

            _context.RegistrosSono.Add(registro);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<RegistroSonoResponseDTO>.Created(Map(registro), "Sono registrado com sucesso.");
        }

        public async Task<ServiceResult<RegistroSonoResponseDTO>> AtualizarAsync(
            int usuarioId,
            int id,
            RegistroSonoRequestDTO request,
            CancellationToken cancellationToken = default)
        {
            var periodo = NormalizarPeriodo(request);
            var validacao = ValidarRequest(request, periodo.Inicio, periodo.Fim);
            if (validacao is not null)
            {
                return ServiceResult<RegistroSonoResponseDTO>.ValidationError(validacao);
            }

            var registro = await _context.RegistrosSono
                .FirstOrDefaultAsync(e => e.Id == id && e.UsuarioId == usuarioId, cancellationToken);

            if (registro is null)
            {
                return ServiceResult<RegistroSonoResponseDTO>.NotFound("Registro de sono nao encontrado.");
            }

            if (await ExisteSobreposicaoAsync(usuarioId, periodo.Inicio, periodo.Fim, id, cancellationToken))
            {
                return ServiceResult<RegistroSonoResponseDTO>.Conflict("O periodo informado se sobrepoe a outro registro de sono.");
            }

            registro.InicioSono = periodo.Inicio;
            registro.FimSono = periodo.Fim;
            registro.DuracaoMinutos = CalcularDuracaoMinutos(periodo.Inicio, periodo.Fim);
            registro.OrigemRegistro = request.OrigemRegistro ?? OrigemRegistro.Manual;
            registro.QualidadeSono = request.QualidadeSono;
            registro.Observacoes = NormalizarTexto(request.Observacoes);

            await _context.SaveChangesAsync(cancellationToken);
            return ServiceResult<RegistroSonoResponseDTO>.Ok(Map(registro), "Registro de sono atualizado com sucesso.");
        }

        public async Task<ServiceResult> ExcluirAsync(int usuarioId, int id, CancellationToken cancellationToken = default)
        {
            var registro = await _context.RegistrosSono
                .FirstOrDefaultAsync(e => e.Id == id && e.UsuarioId == usuarioId, cancellationToken);

            if (registro is null)
            {
                return ServiceResult.NotFound("Registro de sono nao encontrado.");
            }

            _context.RegistrosSono.Remove(registro);
            await _context.SaveChangesAsync(cancellationToken);
            return ServiceResult.NoContent();
        }

        public async Task<ServiceResult<RegistroSonoResumoResponseDTO>> ObterResumoAsync(
            int usuarioId,
            DateOnly? inicio,
            DateOnly? fim,
            bool porFimSono = false,
            CancellationToken cancellationToken = default)
        {
            if (inicio.HasValue && fim.HasValue && inicio.Value > fim.Value)
            {
                return ServiceResult<RegistroSonoResumoResponseDTO>.ValidationError("Data inicial deve ser menor ou igual a data final.");
            }

            var periodo = ResolverPeriodo(inicio, fim);

            var metas = await _context.MetasHabito.AsNoTracking()
                .Where(e => e.UsuarioId == usuarioId && e.TipoHabito == TipoHabito.Sono)
                .ToArrayAsync(cancellationToken);
            var semanasComMetaSemanal = new HashSet<DateOnly>();
            for (var dia = periodo.Inicio; dia <= periodo.Fim; dia = dia.AddDays(1))
                if (MetaPeriodo.Vigente(metas, dia)?.Periodicidade == PeriodicidadeMeta.Semanal)
                    semanasComMetaSemanal.Add(MetaPeriodo.Semana(dia).Inicio);
            var inicioBusca = semanasComMetaSemanal.Count == 0 ? periodo.Inicio :
                (semanasComMetaSemanal.Min() < periodo.Inicio ? semanasComMetaSemanal.Min() : periodo.Inicio);
            var fimBusca = semanasComMetaSemanal.Count == 0 ? periodo.Fim :
                (semanasComMetaSemanal.Max().AddDays(6) > periodo.Fim ? semanasComMetaSemanal.Max().AddDays(6) : periodo.Fim);
            var registrosBusca = await ConsultarPeriodo(usuarioId, inicioBusca, fimBusca, porFimSono)
                .Select(e => new { DataReferencia = porFimSono ? e.FimSono : e.InicioSono, e.DuracaoMinutos, e.QualidadeSono })
                .ToArrayAsync(cancellationToken);
            var registrosPorDia = registrosBusca.ToLookup(e => DateOnly.FromDateTime(e.DataReferencia));
            var diasNoPeriodo = registrosPorDia.Where(g => g.Key >= periodo.Inicio && g.Key <= periodo.Fim).ToArray();
            var registros = diasNoPeriodo.SelectMany(g => g).ToArray();
            var periodosMeta = new List<MetaPeriodoResumoDTO>();
            for (var dia = periodo.Inicio; dia <= periodo.Fim;)
            {
                var semana = MetaPeriodo.Semana(dia);
                var semanal = semanasComMetaSemanal.Contains(semana.Inicio);
                var inicioMeta = semanal ? semana.Inicio : dia;
                var fimMeta = semanal ? semana.Fim : dia;
                var realizado = registrosPorDia.Where(g => g.Key >= inicioMeta && g.Key <= fimMeta)
                    .SelectMany(g => g).Sum(e => e.DuracaoMinutos);
                periodosMeta.Add(MetaPeriodo.Resumir(metas, inicioMeta, fimMeta, MetaPadraoHoras * 60m, realizado));
                dia = fimMeta.AddDays(1);
            }
            var totalMinutos = registros.Sum(e => e.DuracaoMinutos);
            var mediaMinutos = diasNoPeriodo.Length == 0 ? 0m : Math.Round(totalMinutos / (decimal)diasNoPeriodo.Length, 2);
            var metaDiariaMinutos = semanasComMetaSemanal.Count == 0
                ? Math.Round(periodosMeta.Average(p => p.Alvo), 2) : (decimal?)null;
            var qualidades = registros.Where(e => e.QualidadeSono.HasValue).Select(e => e.QualidadeSono!.Value).ToArray();

            return ServiceResult<RegistroSonoResumoResponseDTO>.Ok(new RegistroSonoResumoResponseDTO
            {
                Inicio = periodo.Inicio,
                Fim = periodo.Fim,
                TotalMinutos = totalMinutos,
                TotalHoras = Math.Round(totalMinutos / 60m, 2),
                MediaMinutos = mediaMinutos,
                MediaHoras = Math.Round(mediaMinutos / 60m, 2),
                MetaDiariaMinutos = metaDiariaMinutos,
                MetaDiariaHoras = metaDiariaMinutos / 60m,
                DeficitMedioMinutos = metaDiariaMinutos.HasValue ? Math.Max(metaDiariaMinutos.Value - mediaMinutos, 0) : null,
                SuperavitMedioMinutos = metaDiariaMinutos.HasValue ? Math.Max(mediaMinutos - metaDiariaMinutos.Value, 0) : null,
                PercentualMedio = metaDiariaMinutos.HasValue && metaDiariaMinutos.Value > 0
                    ? Math.Round(mediaMinutos / metaDiariaMinutos.Value * 100m, 2) : null,
                PeriodosMeta = periodosMeta,
                QuantidadeRegistros = registros.Length,
                MediaQualidade = qualidades.Length == 0 ? null : Math.Round((decimal)qualidades.Average(), 2),
                MetaConfigurada = periodosMeta.Any(p => p.MetaConfigurada),
                MetaPadraoAplicada = periodosMeta.Any(p => p.MetaPadraoAplicada)
            });
        }

        private IQueryable<RegistroSono> ConsultarPeriodo(int usuarioId, DateOnly inicio, DateOnly fim, bool porFimSono)
        {
            var inicioInclusivo = inicio.ToDateTime(TimeOnly.MinValue);
            var fimExclusivo = fim.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var query = _context.RegistrosSono.AsNoTracking().Where(e => e.UsuarioId == usuarioId);
            return porFimSono
                ? query.Where(e => e.FimSono >= inicioInclusivo && e.FimSono < fimExclusivo)
                : query.Where(e => e.InicioSono >= inicioInclusivo && e.InicioSono < fimExclusivo);
        }

        private async Task<bool> ExisteSobreposicaoAsync(
            int usuarioId,
            DateTime inicio,
            DateTime fim,
            int? ignorarId,
            CancellationToken cancellationToken)
        {
            return await _context.RegistrosSono
                .AsNoTracking()
                .AnyAsync(e => e.UsuarioId == usuarioId &&
                    (!ignorarId.HasValue || e.Id != ignorarId.Value) &&
                    inicio < e.FimSono && fim > e.InicioSono,
                    cancellationToken);
        }

        private async Task<bool> UsuarioExisteAsync(int usuarioId, CancellationToken cancellationToken)
        {
            return await _context.Usuarios.AsNoTracking().AnyAsync(e => e.Id == usuarioId && e.Ativo, cancellationToken);
        }

        private static string? ValidarListagem(RegistroSonoListagemRequestDTO request)
        {
            var validacao = request.Validar();
            if (validacao is not null) return validacao;
            if (request.Inicio.HasValue && request.Fim.HasValue && request.Inicio.Value > request.Fim.Value) return "Data inicial deve ser menor ou igual a data final.";
            if (request.QualidadeSono.HasValue && request.QualidadeSono is < 1 or > 5) return "Qualidade do sono deve estar entre 1 e 5.";
            if (request.OrigemRegistro.HasValue && !Enum.IsDefined(request.OrigemRegistro.Value)) return "Origem do registro invalida.";

            var ordenarPor = string.IsNullOrWhiteSpace(request.OrdenarPor) ? "iniciosono" : request.OrdenarPor.Trim().ToLowerInvariant();
            if (ordenarPor is not ("iniciosono" or "fimsono" or "duracaominutos" or "qualidadesono"))
            {
                return "Ordenacao invalida. Use inicioSono, fimSono, duracaoMinutos ou qualidadeSono.";
            }

            return null;
        }

        private static string? ValidarRequest(RegistroSonoRequestDTO request, DateTime inicio, DateTime fim)
        {
            if (request is null) return "Dados do registro sao obrigatorios.";
            if (fim <= inicio) return "Fim do sono deve ser posterior ao inicio.";
            if (request.QualidadeSono.HasValue && request.QualidadeSono is < 1 or > 5) return "Qualidade do sono deve estar entre 1 e 5.";
            if (request.Observacoes?.Length > 512) return "Observacoes devem ter no maximo 512 caracteres.";
            if (request.OrigemRegistro.HasValue && !Enum.IsDefined(request.OrigemRegistro.Value)) return "Origem do registro invalida.";

            var limiteFuturo = HorarioBrasilia.Agora().Add(ToleranciaFuturo);
            if (inicio > limiteFuturo || fim > limiteFuturo) return "Inicio e fim do sono nao podem estar no futuro.";
            return null;
        }

        private static (DateOnly Inicio, DateOnly Fim) ResolverPeriodo(DateOnly? inicio, DateOnly? fim)
        {
            var hoje = DateOnly.FromDateTime(HorarioBrasilia.Agora());
            var fimResolvido = fim ?? hoje;
            var inicioResolvido = inicio ?? fimResolvido.AddDays(-6);
            return (inicioResolvido, fimResolvido);
        }

        private static (DateTime Inicio, DateTime Fim) NormalizarPeriodo(RegistroSonoRequestDTO request)
        {
            if (request is null) return (default, default);
            return (HorarioBrasilia.Normalizar(request.InicioSono), HorarioBrasilia.Normalizar(request.FimSono));
        }

        private static int CalcularDuracaoMinutos(DateTime inicio, DateTime fim) => (int)Math.Ceiling((fim - inicio).TotalMinutes);
        private static string? NormalizarTexto(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static RegistroSonoResponseDTO Map(RegistroSono registro)
        {
            return new RegistroSonoResponseDTO
            {
                Id = registro.Id,
                InicioSono = registro.InicioSono,
                FimSono = registro.FimSono,
                DuracaoMinutos = registro.DuracaoMinutos,
                DuracaoHoras = Math.Round(registro.DuracaoMinutos / 60m, 2),
                OrigemRegistro = registro.OrigemRegistro,
                OrigemRegistroNome = registro.OrigemRegistro.ToString(),
                QualidadeSono = registro.QualidadeSono,
                Observacoes = registro.Observacoes
            };
        }
    }
}
