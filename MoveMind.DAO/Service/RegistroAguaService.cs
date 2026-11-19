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
    public class RegistroAguaService : IRegistroAguaService
    {
        internal const decimal MetaPadraoMl = 2000m;
        private static readonly TimeSpan ToleranciaFuturo = TimeSpan.FromMinutes(5);

        private readonly ApplicationDbContext _context;

        public RegistroAguaService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>> ListarAsync(
            int usuarioId,
            RegistroAguaListagemRequestDTO request,
            CancellationToken cancellationToken = default)
        {
            request ??= new RegistroAguaListagemRequestDTO();
            var validacao = request.Validar();
            if (validacao is not null)
            {
                return ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>.ValidationError(validacao);
            }

            if (request.OrigemRegistro.HasValue && !Enum.IsDefined(request.OrigemRegistro.Value))
            {
                return ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>.ValidationError("Origem do registro invalida.");
            }

            var ordenarPor = string.IsNullOrWhiteSpace(request.OrdenarPor)
                ? "datahoraregistro"
                : request.OrdenarPor.Trim().ToLowerInvariant();

            if (ordenarPor is not ("datahoraregistro" or "volumeml"))
            {
                return ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>.ValidationError("Ordenacao invalida. Use dataHoraRegistro ou volumeMl.");
            }

            if (request.Data.HasValue && (request.Inicio.HasValue || request.Fim.HasValue))
                return ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>.ValidationError("Use Data ou Inicio/Fim, sem combinar os filtros.");
            if (request.Inicio.HasValue != request.Fim.HasValue)
                return ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>.ValidationError("Informe Inicio e Fim para consultar um intervalo.");
            if (request.Inicio > request.Fim)
                return ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>.ValidationError("Data inicial deve ser menor ou igual a data final.");

            var data = request.Data ?? DateOnly.FromDateTime(HorarioBrasilia.Agora());
            var inicio = (request.Inicio ?? data).ToDateTime(TimeOnly.MinValue);
            var dataFim = request.Fim ?? data;
            // Evita overflow de AddDays para a maior data aceita por DateOnly.
            var fim = dataFim == DateOnly.MaxValue ? DateTime.MaxValue : dataFim.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var query = _context.RegistrosAgua
                .AsNoTracking()
                .Where(e => e.UsuarioId == usuarioId && e.DataHoraRegistro >= inicio && e.DataHoraRegistro < fim);

            if (request.OrigemRegistro.HasValue)
            {
                query = query.Where(e => e.OrigemRegistro == request.OrigemRegistro.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.Busca))
            {
                var busca = request.Busca.Trim();
                query = query.Where(e => e.Observacoes != null && e.Observacoes.Contains(busca));
            }

            var ascendente = string.Equals(request.Direcao, "asc", StringComparison.OrdinalIgnoreCase);
            query = (ordenarPor, ascendente) switch
            {
                ("volumeml", true) => query.OrderBy(e => e.VolumeMl).ThenBy(e => e.Id),
                ("volumeml", false) => query.OrderByDescending(e => e.VolumeMl).ThenByDescending(e => e.Id),
                ("datahoraregistro", true) => query.OrderBy(e => e.DataHoraRegistro).ThenBy(e => e.Id),
                _ => query.OrderByDescending(e => e.DataHoraRegistro).ThenByDescending(e => e.Id)
            };

            var resultado = await query.PaginarAsync(
                request,
                e => new RegistroAguaResponseDTO
                {
                    Id = e.Id,
                    DataHoraRegistro = e.DataHoraRegistro,
                    VolumeMl = e.VolumeMl,
                    OrigemRegistro = e.OrigemRegistro,
                    Observacoes = e.Observacoes
                },
                cancellationToken);

            foreach (var item in resultado.Itens)
            {
                item.OrigemRegistroNome = item.OrigemRegistro.ToString();
            }

            return ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>.Ok(resultado);
        }

        public async Task<ServiceResult<RegistroAguaResponseDTO>> CriarAsync(
            int usuarioId,
            RegistroAguaRequestDTO request,
            CancellationToken cancellationToken = default)
        {
            var validacao = ValidarRequest(request);
            if (validacao is not null)
            {
                return ServiceResult<RegistroAguaResponseDTO>.ValidationError(validacao);
            }

            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            {
                return ServiceResult<RegistroAguaResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            var dataHora = request.DataHoraRegistro.HasValue
                ? HorarioBrasilia.Normalizar(request.DataHoraRegistro.Value)
                : HorarioBrasilia.Agora();

            if (dataHora > HorarioBrasilia.Agora().Add(ToleranciaFuturo))
            {
                return ServiceResult<RegistroAguaResponseDTO>.ValidationError("Data e hora do registro nao podem estar no futuro.");
            }

            var registro = new RegistroAgua
            {
                UsuarioId = usuarioId,
                DataHoraRegistro = dataHora,
                VolumeMl = request.VolumeMl,
                OrigemRegistro = request.OrigemRegistro ?? OrigemRegistro.Manual,
                Observacoes = NormalizarTexto(request.Observacoes)
            };

            _context.RegistrosAgua.Add(registro);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<RegistroAguaResponseDTO>.Created(Map(registro), "Consumo de agua registrado com sucesso.");
        }

        public async Task<ServiceResult<RegistroAguaResponseDTO>> AtualizarAsync(
            int usuarioId,
            int id,
            RegistroAguaRequestDTO request,
            CancellationToken cancellationToken = default)
        {
            var validacao = ValidarRequest(request);
            if (validacao is not null)
                return ServiceResult<RegistroAguaResponseDTO>.ValidationError(validacao);

            var registro = await _context.RegistrosAgua
                .FirstOrDefaultAsync(e => e.Id == id && e.UsuarioId == usuarioId, cancellationToken);
            if (registro is null)
                return ServiceResult<RegistroAguaResponseDTO>.NotFound("Registro de agua nao encontrado.");

            var dataHora = request.DataHoraRegistro.HasValue
                ? HorarioBrasilia.Normalizar(request.DataHoraRegistro.Value)
                : registro.DataHoraRegistro;
            if (dataHora > HorarioBrasilia.Agora().Add(ToleranciaFuturo))
                return ServiceResult<RegistroAguaResponseDTO>.ValidationError("Data e hora do registro nao podem estar no futuro.");

            registro.DataHoraRegistro = dataHora;
            registro.VolumeMl = request.VolumeMl;
            registro.OrigemRegistro = request.OrigemRegistro ?? registro.OrigemRegistro;
            registro.Observacoes = NormalizarTexto(request.Observacoes);
            await _context.SaveChangesAsync(cancellationToken);
            return ServiceResult<RegistroAguaResponseDTO>.Ok(Map(registro), "Registro de agua atualizado com sucesso.");
        }

        public async Task<ServiceResult> ExcluirAsync(int usuarioId, int id, CancellationToken cancellationToken = default)
        {
            var registro = await _context.RegistrosAgua
                .FirstOrDefaultAsync(e => e.Id == id && e.UsuarioId == usuarioId, cancellationToken);

            if (registro is null)
            {
                return ServiceResult.NotFound("Registro de agua nao encontrado.");
            }

            _context.RegistrosAgua.Remove(registro);
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult.NoContent();
        }

        public async Task<ServiceResult<RegistroAguaResumoDiarioResponseDTO>> ObterResumoDiarioAsync(
            int usuarioId,
            DateOnly? data,
            CancellationToken cancellationToken = default)
        {
            var dataConsulta = data ?? DateOnly.FromDateTime(HorarioBrasilia.Agora());
            var inicio = dataConsulta.ToDateTime(TimeOnly.MinValue);
            var fim = inicio.AddDays(1);

            var metas = await _context.MetasHabito.AsNoTracking()
                .Where(e => e.UsuarioId == usuarioId && e.TipoHabito == TipoHabito.Agua)
                .ToArrayAsync(cancellationToken);
            var metaNaData = MetaPeriodo.Vigente(metas, dataConsulta);
            var inicioPeriodo = metaNaData?.Periodicidade == PeriodicidadeMeta.Semanal
                ? MetaPeriodo.Semana(dataConsulta).Inicio : dataConsulta;
            var inicioPeriodoHora = inicioPeriodo.ToDateTime(TimeOnly.MinValue);
            var registrosPeriodo = await _context.RegistrosAgua
                .AsNoTracking()
                .Where(e => e.UsuarioId == usuarioId && e.DataHoraRegistro >= inicioPeriodoHora && e.DataHoraRegistro < fim)
                .Select(e => new { e.DataHoraRegistro, e.VolumeMl })
                .ToArrayAsync(cancellationToken);
            var total = registrosPeriodo.Where(e => e.DataHoraRegistro >= inicio).Sum(e => e.VolumeMl);
            var periodoMeta = MetaPeriodo.Resumir(metas, inicioPeriodo,
                metaNaData?.Periodicidade == PeriodicidadeMeta.Semanal ? MetaPeriodo.Semana(dataConsulta).Fim : dataConsulta,
                MetaPadraoMl, registrosPeriodo.Sum(e => e.VolumeMl));
            var metaMl = periodoMeta.Alvo;

            return ServiceResult<RegistroAguaResumoDiarioResponseDTO>.Ok(new RegistroAguaResumoDiarioResponseDTO
            {
                Data = dataConsulta,
                TotalConsumidoMl = total,
                MetaMl = metaMl,
                MetaLitros = metaMl / 1000m,
                RestanteMl = Math.Max(metaMl - periodoMeta.Realizado, 0),
                Percentual = periodoMeta.Percentual,
                QuantidadeRegistros = registrosPeriodo.Count(e => e.DataHoraRegistro >= inicio),
                MetaConfigurada = periodoMeta.MetaConfigurada,
                MetaPadraoAplicada = periodoMeta.MetaPadraoAplicada,
                PeriodoMeta = periodoMeta
            });
        }

        private async Task<bool> UsuarioExisteAsync(int usuarioId, CancellationToken cancellationToken)
        {
            return await _context.Usuarios.AsNoTracking().AnyAsync(e => e.Id == usuarioId && e.Ativo, cancellationToken);
        }

        private static string? ValidarRequest(RegistroAguaRequestDTO request)
        {
            if (request is null) return "Dados do registro sao obrigatorios.";
            if (request.VolumeMl <= 0) return "Volume deve ser maior que zero.";
            if (request.Observacoes?.Length > 512) return "Observacoes devem ter no maximo 512 caracteres.";
            if (request.OrigemRegistro.HasValue && !Enum.IsDefined(request.OrigemRegistro.Value)) return "Origem do registro invalida.";
            return null;
        }

        private static string? NormalizarTexto(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static RegistroAguaResponseDTO Map(RegistroAgua registro)
        {
            return new RegistroAguaResponseDTO
            {
                Id = registro.Id,
                DataHoraRegistro = registro.DataHoraRegistro,
                VolumeMl = registro.VolumeMl,
                OrigemRegistro = registro.OrigemRegistro,
                OrigemRegistroNome = registro.OrigemRegistro.ToString(),
                Observacoes = registro.Observacoes
            };
        }
    }
}
