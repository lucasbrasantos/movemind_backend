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

            var meta = await _context.MetasHabito
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId && e.TipoHabito == tipoHabito && e.Ativa, cancellationToken);

            if (meta is null)
            {
                meta = new MetaHabito
                {
                    UsuarioId = usuarioId,
                    TipoHabito = tipoHabito,
                    Periodicidade = PeriodicidadeMeta.Diaria,
                    DataInicioVigencia = DateTime.UtcNow,
                    Ativa = true
                };

                _context.MetasHabito.Add(meta);
            }

            meta.ValorAlvo = request.ValorAlvo!.Value;
            meta.Unidade = ResolverUnidade(tipoHabito);
            meta.Periodicidade = PeriodicidadeMeta.Diaria;
            meta.DataFimVigencia = null;
            meta.Observacoes = NormalizarTexto(request.Observacoes);

            if (salvarAlteracoes)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            return ServiceResult<MetaHabitoResponseDTO>.Ok(Map(meta));
        }

        private async Task<MetasHabitoResponseDTO> ObterMetasResponseAsync(int usuarioId, CancellationToken cancellationToken)
        {
            var metas = await _context.MetasHabito
                .AsNoTracking()
                .Where(e => e.UsuarioId == usuarioId && e.Ativa && (e.TipoHabito == TipoHabito.Agua || e.TipoHabito == TipoHabito.Sono))
                .ToArrayAsync(cancellationToken);

            var agua = metas.FirstOrDefault(e => e.TipoHabito == TipoHabito.Agua);
            var sono = metas.FirstOrDefault(e => e.TipoHabito == TipoHabito.Sono);

            return new MetasHabitoResponseDTO
            {
                ExisteAgua = agua is not null,
                ExisteSono = sono is not null,
                Agua = agua is null ? null : Map(agua),
                Sono = sono is null ? null : Map(sono)
            };
        }

        private async Task<MetaHabito?> ObterMetaAtivaAsync(int usuarioId, TipoHabito tipoHabito, CancellationToken cancellationToken)
        {
            return await _context.MetasHabito
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId && e.TipoHabito == tipoHabito && e.Ativa, cancellationToken);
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
            if (request.ValorAlvo > 1000) return "Valor alvo informado esta fora da faixa aceita.";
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
                Observacoes = meta.Observacoes
            };
        }
    }
}
