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
        private const decimal MetaPadraoMl = 2000m;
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

            var data = request.Data ?? DateOnly.FromDateTime(HorarioBrasilia.Agora());
            var inicio = data.ToDateTime(TimeOnly.MinValue);
            var fim = inicio.AddDays(1);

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

            var consumos = await _context.RegistrosAgua
                .AsNoTracking()
                .Where(e => e.UsuarioId == usuarioId && e.DataHoraRegistro >= inicio && e.DataHoraRegistro < fim)
                .Select(e => e.VolumeMl)
                .ToArrayAsync(cancellationToken);

            var meta = await _context.MetasHabito
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId && e.TipoHabito == TipoHabito.Agua && e.Ativa, cancellationToken);

            var metaMl = meta is null ? MetaPadraoMl : meta.ValorAlvo * 1000m;
            var total = consumos.Sum();
            var percentual = metaMl <= 0 ? 0 : Math.Round(total / metaMl * 100m, 2);

            return ServiceResult<RegistroAguaResumoDiarioResponseDTO>.Ok(new RegistroAguaResumoDiarioResponseDTO
            {
                Data = dataConsulta,
                TotalConsumidoMl = total,
                MetaMl = metaMl,
                MetaLitros = metaMl / 1000m,
                RestanteMl = Math.Max(metaMl - total, 0),
                Percentual = percentual,
                QuantidadeRegistros = consumos.Length,
                MetaConfigurada = meta is not null,
                MetaPadraoAplicada = meta is null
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
