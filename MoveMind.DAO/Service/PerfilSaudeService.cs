using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service
{
    public class PerfilSaudeService : IPerfilSaudeService
    {
        private readonly ApplicationDbContext _context;

        public PerfilSaudeService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<PerfilSaudeStatusResponseDTO>> ObterAsync(int usuarioId, CancellationToken cancellationToken = default)
        {
            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            {
                return ServiceResult<PerfilSaudeStatusResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            var perfil = await _context.PerfisSaude
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId, cancellationToken);

            var response = new PerfilSaudeStatusResponseDTO
            {
                Existe = perfil is not null,
                PerfilCompleto = perfil is not null && EstaCompleto(perfil),
                Perfil = perfil is null ? null : Map(perfil)
            };

            return ServiceResult<PerfilSaudeStatusResponseDTO>.Ok(response);
        }

        public async Task<ServiceResult<PerfilSaudeResponseDTO>> SalvarAsync(int usuarioId, PerfilSaudeRequestDTO request, CancellationToken cancellationToken = default)
        {
            var validacao = Validar(request);
            if (validacao is not null)
            {
                return ServiceResult<PerfilSaudeResponseDTO>.ValidationError(validacao);
            }

            if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            {
                return ServiceResult<PerfilSaudeResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            var perfil = await _context.PerfisSaude
                .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId, cancellationToken);

            if (perfil is null)
            {
                perfil = new PerfilSaude
                {
                    UsuarioId = usuarioId
                };

                _context.PerfisSaude.Add(perfil);
            }

            perfil.PesoKg = request.PesoKg;
            perfil.AlturaCm = request.AlturaCm;
            perfil.ObjetivoPrincipal = NormalizarTexto(request.ObjetivoPrincipal);
            perfil.Preferencias = NormalizarTexto(request.Preferencias);
            if (request.PreferenciasUso is not null)
            {
                perfil.PreferenciasUso = JsonSerializer.Serialize(
                    request.PreferenciasUso.Distinct(StringComparer.Ordinal).OrderBy(x => x).ToArray());
            }
            perfil.Observacoes = NormalizarTexto(request.Observacoes);
            perfil.AtualizadoEm = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<PerfilSaudeResponseDTO>.Ok(Map(perfil));
        }

        private async Task<bool> UsuarioExisteAsync(int usuarioId, CancellationToken cancellationToken)
        {
            return await _context.Usuarios
                .AsNoTracking()
                .AnyAsync(e => e.Id == usuarioId && e.Ativo, cancellationToken);
        }

        private static string? Validar(PerfilSaudeRequestDTO request)
        {
            if (request is null) return "Dados do perfil de saude sao obrigatorios.";
            if (request.PesoKg is <= 0) return "Peso deve ser maior que zero.";
            if (request.AlturaCm is <= 0) return "Altura deve ser maior que zero.";
            if (request.PesoKg > 700) return "Peso informado esta fora da faixa aceita.";
            if (request.AlturaCm > 300) return "Altura informada esta fora da faixa aceita.";
            if (request.ObjetivoPrincipal?.Length > 255) return "Objetivo principal deve ter no maximo 255 caracteres.";
            if (request.Preferencias?.Length > 512) return "Preferencias devem ter no maximo 512 caracteres.";
            if (request.PreferenciasUso is not null && request.PreferenciasUso.Any(x =>
                x is not ("lembretes_discretos" or "registros_rapidos" or "ritmo_livre" or "foco_matinal")))
                return "Preferencia de uso invalida.";
            if (request.Observacoes?.Length > 512) return "Observacoes devem ter no maximo 512 caracteres.";

            return null;
        }

        private static bool EstaCompleto(PerfilSaude perfil)
        {
            return perfil.PesoKg.HasValue
                && perfil.AlturaCm.HasValue
                && !string.IsNullOrWhiteSpace(perfil.ObjetivoPrincipal);
        }

        private static string? NormalizarTexto(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static PerfilSaudeResponseDTO Map(PerfilSaude perfil)
        {
            return new PerfilSaudeResponseDTO
            {
                Id = perfil.Id,
                PesoKg = perfil.PesoKg,
                AlturaCm = perfil.AlturaCm,
                ObjetivoPrincipal = perfil.ObjetivoPrincipal,
                Preferencias = perfil.Preferencias,
                PreferenciasUso = JsonSerializer.Deserialize<List<string>>(perfil.PreferenciasUso ?? "[]") ?? [],
                Observacoes = perfil.Observacoes,
                AtualizadoEm = perfil.AtualizadoEm
            };
        }
    }
}
