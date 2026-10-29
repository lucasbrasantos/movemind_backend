using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service
{
    public class PrioridadesService : IPrioridadesService
    {
        private readonly ApplicationDbContext _context;

        public PrioridadesService(ApplicationDbContext context) => _context = context;

        public async Task<ServiceResult<PrioridadesResponseDTO>> ObterAsync(int usuarioId, CancellationToken cancellationToken = default)
        {
            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
                return ServiceResult<PrioridadesResponseDTO>.NotFound("Usuario nao encontrado.");

            var tipos = await _context.PrioridadesHabito.AsNoTracking()
                .Where(x => x.UsuarioId == usuarioId).Select(x => x.TipoHabito).ToArrayAsync(cancellationToken);
            return ServiceResult<PrioridadesResponseDTO>.Ok(Map(tipos));
        }

        public async Task<ServiceResult<PrioridadesResponseDTO>> SalvarAsync(int usuarioId, PrioridadesRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (request?.Tipos is null)
                return ServiceResult<PrioridadesResponseDTO>.ValidationError("Informe a lista de prioridades.");

            var tipos = new List<TipoHabito>();
            foreach (var valor in request.Tipos)
            {
                var tipo = valor?.Trim().ToLowerInvariant() switch
                {
                    "agua" => TipoHabito.Agua,
                    "sono" => TipoHabito.Sono,
                    "alimentacao" => TipoHabito.Alimentacao,
                    _ => (TipoHabito?)null
                };
                if (tipo is null)
                    return ServiceResult<PrioridadesResponseDTO>.ValidationError("Prioridade invalida. Use agua, sono ou alimentacao.");
                if (!tipos.Contains(tipo.Value)) tipos.Add(tipo.Value);
            }

            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
                return ServiceResult<PrioridadesResponseDTO>.NotFound("Usuario nao encontrado.");

            var anteriores = await _context.PrioridadesHabito.Where(x => x.UsuarioId == usuarioId).ToArrayAsync(cancellationToken);
            _context.PrioridadesHabito.RemoveRange(anteriores.Where(x => !tipos.Contains(x.TipoHabito)));
            _context.PrioridadesHabito.AddRange(tipos.Where(tipo => anteriores.All(x => x.TipoHabito != tipo))
                .Select(tipo => new PrioridadeHabito { UsuarioId = usuarioId, TipoHabito = tipo }));
            await _context.SaveChangesAsync(cancellationToken);
            return ServiceResult<PrioridadesResponseDTO>.Ok(Map(tipos));
        }

        private Task<bool> UsuarioExisteAsync(int usuarioId, CancellationToken cancellationToken) =>
            _context.Usuarios.AsNoTracking().AnyAsync(x => x.Id == usuarioId && x.Ativo, cancellationToken);

        private static PrioridadesResponseDTO Map(IEnumerable<TipoHabito> tipos) => new()
        {
            Tipos = tipos.OrderBy(x => x).Select(x => x switch
            {
                TipoHabito.Agua => "agua",
                TipoHabito.Sono => "sono",
                TipoHabito.Alimentacao => "alimentacao",
                _ => throw new InvalidOperationException("Prioridade persistida desconhecida.")
            }).ToList()
        };
    }
}
