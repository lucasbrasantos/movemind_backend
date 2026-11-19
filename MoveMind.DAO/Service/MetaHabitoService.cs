using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service
{
    public class MetaHabitoService : IMetaHabitoService
    {
        private const string UnidadeAgua = "litros";
        private const string UnidadeSono = "horas";

        private readonly ApplicationDbContext _context;

        public MetaHabitoService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<MetasHabitoResponseDTO>> ObterMetasAsync(int usuarioId, CancellationToken cancellationToken = default)
        {
            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            {
                return ServiceResult<MetasHabitoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            return ServiceResult<MetasHabitoResponseDTO>.Ok(await ObterMetasResponseAsync(usuarioId, cancellationToken));
        }

        public async Task<ServiceResult<MetasHabitoResponseDTO>> SalvarMetasAsync(int usuarioId, MetasHabitoRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (request is null)
            {
                return ServiceResult<MetasHabitoResponseDTO>.ValidationError("Dados das metas sao obrigatorios.");
            }

            if (request.Agua is null && request.Sono is null)
            {
                return ServiceResult<MetasHabitoResponseDTO>.ValidationError("Informe ao menos uma meta para atualizar.");
            }

            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            {
                return ServiceResult<MetasHabitoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            if (request.Agua is not null)
            {
                var resultadoAgua = await SalvarMetaPorTipoCoreAsync(usuarioId, TipoHabito.Agua, request.Agua, false, cancellationToken);
                if (!resultadoAgua.Success) return ServiceResult<MetasHabitoResponseDTO>.ValidationError(resultadoAgua.Message);
            }

            if (request.Sono is not null)
            {
                var resultadoSono = await SalvarMetaPorTipoCoreAsync(usuarioId, TipoHabito.Sono, request.Sono, false, cancellationToken);
                if (!resultadoSono.Success) return ServiceResult<MetasHabitoResponseDTO>.ValidationError(resultadoSono.Message);
            }

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<MetasHabitoResponseDTO>.Ok(await ObterMetasResponseAsync(usuarioId, cancellationToken));
        }

        public async Task<ServiceResult<MetaHabitoResponseDTO>> ObterMetaAsync(int usuarioId, string tipoHabito, CancellationToken cancellationToken = default)
        {
            var tipo = ResolverTipoHabito(tipoHabito);
            if (tipo is null)
            {
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Tipo de habito invalido. Use agua ou sono.");
            }

            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            {
                return ServiceResult<MetaHabitoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            var meta = await ObterMetaAtivaAsync(usuarioId, tipo.Value, cancellationToken);

            return meta is null
                ? ServiceResult<MetaHabitoResponseDTO>.NotFound("Meta nao encontrada.")
                : ServiceResult<MetaHabitoResponseDTO>.Ok(Map(meta));
        }

        public async Task<ServiceResult<MetaHabitoResponseDTO>> SalvarMetaAsync(int usuarioId, string tipoHabito, MetaHabitoRequestDTO request, CancellationToken cancellationToken = default)
        {
            var tipo = ResolverTipoHabito(tipoHabito);
            if (tipo is null)
            {
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Tipo de habito invalido. Use agua ou sono.");
            }

            return await SalvarMetaPorTipoAsync(usuarioId, tipo.Value, request, cancellationToken);
        }

        public async Task<ServiceResult<MetaHabitoResponseDTO>> SalvarMetaPorTipoAsync(int usuarioId, TipoHabito tipoHabito, MetaHabitoRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (!TipoSuportado(tipoHabito))
            {
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Tipo de habito invalido. Use agua ou sono.");
            }

            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            {
                return ServiceResult<MetaHabitoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            var resultado = await SalvarMetaPorTipoCoreAsync(usuarioId, tipoHabito, request, true, cancellationToken);
            if (!resultado.Success || resultado.Data is null)
            {
                return resultado;
            }

            return ServiceResult<MetaHabitoResponseDTO>.Ok(resultado.Data);
        }

        private async Task<ServiceResult<MetaHabitoResponseDTO>> SalvarMetaPorTipoCoreAsync(
            int usuarioId,
            TipoHabito tipoHabito,
            MetaHabitoRequestDTO request,
            bool salvarAlteracoes,
            CancellationToken cancellationToken)
        {
            var validacao = Validar(request);
            if (validacao is not null)
            {
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError(validacao);
            }

            var metas = await _context.MetasHabito
                .Where(e => e.UsuarioId == usuarioId && e.TipoHabito == tipoHabito)
                .OrderBy(e => e.DataInicioVigencia).ToListAsync(cancellationToken);
            var legado = request.Unidade is null && request.Periodicidade is null &&
                request.DataInicio is null && request.DataFim is null;
            var atual = MetaPeriodo.Vigente(metas, MetaPeriodo.Hoje);
            if (legado && atual is not null &&
                (atual.Periodicidade != PeriodicidadeMeta.Diaria || atual.Unidade != ResolverUnidade(tipoHabito)))
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Informe a configuracao completa para alterar esta meta.");

            var inicio = request.DataInicio ?? MetaPeriodo.Hoje;
            var fim = request.DataFim;
            if (!legado && (request.Unidade is null || request.Periodicidade is null || request.DataInicio is null))
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Unidade, periodicidade e inicio sao obrigatorios na configuracao completa.");
            if (inicio < MetaPeriodo.Hoje || (fim.HasValue && fim.Value < inicio))
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Vigencia invalida. Use hoje ou uma data futura.");

            var unidade = request.Unidade?.Trim().ToLowerInvariant() ?? ResolverUnidade(tipoHabito);
            if ((tipoHabito == TipoHabito.Agua && unidade is not ("litros" or "mililitros")) ||
                (tipoHabito == TipoHabito.Sono && unidade is not ("horas" or "minutos")))
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Unidade invalida para o habito.");
            var periodicidade = request.Periodicidade ?? PeriodicidadeMeta.Diaria;
            if (periodicidade is not (PeriodicidadeMeta.Diaria or PeriodicidadeMeta.Semanal))
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Use periodicidade diaria ou semanal.");
            var valorBase = request.ValorAlvo!.Value * (unidade is "litros" or "horas" ? 1m : 0.001m);
            if (unidade == "minutos") valorBase = request.ValorAlvo.Value / 60m;
            var limite = tipoHabito == TipoHabito.Agua
                ? (periodicidade == PeriodicidadeMeta.Diaria ? 20m : 140m)
                : (periodicidade == PeriodicidadeMeta.Diaria ? 24m : 168m);
            if (valorBase > limite)
                return ServiceResult<MetaHabitoResponseDTO>.ValidationError("Valor alvo informado esta fora da faixa aceita.");

            // Uma unica configuracao futura por habito: substitui-la e seguro antes da vigencia.
            var agendadas = metas.Where(m => MetaPeriodo.Data(m.DataInicioVigencia) > MetaPeriodo.Hoje).ToArray();
            var reutilizar = inicio > MetaPeriodo.Hoje ? agendadas.FirstOrDefault() : null;
            var inicioAgendadoAnterior = agendadas.Length > 0 ? MetaPeriodo.Data(agendadas[0].DataInicioVigencia) : (DateOnly?)null;
            foreach (var agendada in agendadas.Where(m => m != reutilizar))
                _context.MetasHabito.Remove(agendada);
            if (atual is not null)
            {
                var inicioAtual = MetaPeriodo.Data(atual.DataInicioVigencia);
                if (inicioAtual < inicio)
                {
                    var novoFim = inicio.AddDays(-1);
                    if (!atual.DataFimVigencia.HasValue || MetaPeriodo.Data(atual.DataFimVigencia.Value) > novoFim ||
                        (inicioAgendadoAnterior.HasValue && atual.DataFimVigencia.HasValue &&
                         MetaPeriodo.Data(atual.DataFimVigencia.Value) == inicioAgendadoAnterior.Value.AddDays(-1)))
                        atual.DataFimVigencia = MetaPeriodo.ParaUtc(novoFim);
                    if (inicio == MetaPeriodo.Hoje) atual.Ativa = false;
                }
            }

            var meta = reutilizar ?? (atual is not null && MetaPeriodo.Data(atual.DataInicioVigencia) == inicio
                ? atual : new MetaHabito { UsuarioId = usuarioId, TipoHabito = tipoHabito });
            meta.ValorAlvo = request.ValorAlvo.Value;
            meta.Unidade = unidade;
            meta.Periodicidade = periodicidade;
            meta.DataInicioVigencia = MetaPeriodo.ParaUtc(inicio);
            meta.DataFimVigencia = fim.HasValue ? MetaPeriodo.ParaUtc(fim.Value) : null;
            meta.Ativa = true;
            meta.Observacoes = NormalizarTexto(request.Observacoes);
            if (meta.Id == 0) _context.MetasHabito.Add(meta);

            if (salvarAlteracoes)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<MetaHabitoResponseDTO>.Ok(Map(meta));
        }

        private async Task<MetasHabitoResponseDTO> ObterMetasResponseAsync(int usuarioId, CancellationToken cancellationToken)
        {
            var metas = await _context.MetasHabito.AsNoTracking()
                .Where(e => e.UsuarioId == usuarioId && (e.TipoHabito == TipoHabito.Agua || e.TipoHabito == TipoHabito.Sono))
                .ToArrayAsync(cancellationToken);
            var agua = MetaPeriodo.Vigente(metas.Where(e => e.TipoHabito == TipoHabito.Agua), MetaPeriodo.Hoje);
            var sono = MetaPeriodo.Vigente(metas.Where(e => e.TipoHabito == TipoHabito.Sono), MetaPeriodo.Hoje);

            return new MetasHabitoResponseDTO
            {
                Alimentacao = await MetaAlimentacaoService.ConsultarAsync(_context, usuarioId, MetaPeriodo.Hoje, cancellationToken),
                ExisteAgua = agua is not null,
                ExisteSono = sono is not null,
                Agua = agua is null ? null : Map(agua),
                Sono = sono is null ? null : Map(sono),
                Agendadas = metas.Where(e => MetaPeriodo.Data(e.DataInicioVigencia) > MetaPeriodo.Hoje)
                    .OrderBy(e => e.DataInicioVigencia).Select(Map).ToList()
            };
        }

        private async Task<MetaHabito?> ObterMetaAtivaAsync(int usuarioId, TipoHabito tipoHabito, CancellationToken cancellationToken)
        {
            var metas = await _context.MetasHabito.AsNoTracking()
                .Where(e => e.UsuarioId == usuarioId && e.TipoHabito == tipoHabito)
                .ToArrayAsync(cancellationToken);
            return MetaPeriodo.Vigente(metas, MetaPeriodo.Hoje);
        }

        private async Task<bool> UsuarioExisteAsync(int usuarioId, CancellationToken cancellationToken)
        {
            return await _context.Usuarios
                .AsNoTracking()
                .AnyAsync(e => e.Id == usuarioId && e.Ativo, cancellationToken);
        }

        private static string? Validar(MetaHabitoRequestDTO request)
        {
            if (request is null) return "Dados da meta sao obrigatorios.";
            if (!request.ValorAlvo.HasValue) return "Valor alvo e obrigatorio.";
            if (request.ValorAlvo <= 0) return "Valor alvo deve ser maior que zero.";
            if (decimal.Round(request.ValorAlvo.Value, 2) != request.ValorAlvo.Value)
                return "Valor alvo aceita no maximo duas casas decimais.";
            if (request.Observacoes?.Length > 512) return "Observacoes devem ter no maximo 512 caracteres.";

            return null;
        }

        private static TipoHabito? ResolverTipoHabito(string tipoHabito)
        {
            return tipoHabito.Trim().ToLowerInvariant() switch
            {
                "agua" => TipoHabito.Agua,
                "sono" => TipoHabito.Sono,
                _ => null
            };
        }

        private static bool TipoSuportado(TipoHabito tipoHabito)
        {
            return tipoHabito is TipoHabito.Agua or TipoHabito.Sono;
        }

        private static string ResolverUnidade(TipoHabito tipoHabito)
        {
            return tipoHabito == TipoHabito.Agua ? UnidadeAgua : UnidadeSono;
        }

        private static string? NormalizarTexto(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static MetaHabitoResponseDTO Map(MetaHabito meta)
        {
            return new MetaHabitoResponseDTO
            {
                Id = meta.Id,
                TipoHabito = meta.TipoHabito,
                TipoHabitoNome = meta.TipoHabito.ToString(),
                ValorAlvo = meta.ValorAlvo,
                Unidade = meta.Unidade,
                Periodicidade = meta.Periodicidade,
                PeriodicidadeNome = meta.Periodicidade.ToString(),
                Ativa = meta.Ativa,
                DataInicioVigencia = meta.DataInicioVigencia,
                DataFimVigencia = meta.DataFimVigencia,
                Inicio = MetaPeriodo.Data(meta.DataInicioVigencia),
                Fim = meta.DataFimVigencia.HasValue ? MetaPeriodo.Data(meta.DataFimVigencia.Value) : null,
                Observacoes = meta.Observacoes
            };
        }
    }
}
