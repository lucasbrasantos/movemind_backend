using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service
{
    public class UsuarioService : IUsuarioService
    {
        private readonly ApplicationDbContext _context;

        public UsuarioService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ServiceResult<UsuarioResponseDTO>> ObterPorIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var usuario = await _context.Usuarios
                .Include(e => e.AspNetUser)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

            return usuario is null
                ? ServiceResult<UsuarioResponseDTO>.Fail("Usuario nao encontrado.", 404)
                : ServiceResult<UsuarioResponseDTO>.Ok(Map(usuario));
        }

        public async Task<ServiceResult<UsuarioResponseDTO>> ObterPorAspNetUserIdAsync(string aspNetUserId, CancellationToken cancellationToken = default)
        {
            var usuario = await _context.Usuarios
                .Include(e => e.AspNetUser)
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.AspNetUserId == aspNetUserId, cancellationToken);

            return usuario is null
                ? ServiceResult<UsuarioResponseDTO>.Fail("Perfil de usuario nao encontrado.", 404)
                : ServiceResult<UsuarioResponseDTO>.Ok(Map(usuario));
        }

        public async Task<ServiceResult<UsuarioResponseDTO[]>> ListarAsync(CancellationToken cancellationToken = default)
        {
            var usuarios = await _context.Usuarios
                .Include(e => e.AspNetUser)
                .AsNoTracking()
                .OrderBy(e => e.NomeCompleto)
                .Select(e => Map(e))
                .ToArrayAsync(cancellationToken);

            return ServiceResult<UsuarioResponseDTO[]>.Ok(usuarios);
        }

        public static UsuarioResponseDTO Map(Usuario usuario)
        {
            return new UsuarioResponseDTO
            {
                Id = usuario.Id,
                AspNetUserId = usuario.AspNetUserId,
                NomeCompleto = usuario.NomeCompleto,
                NomeSocial = usuario.NomeSocial,
                Email = usuario.AspNetUser.Email,
                DataNascimento = usuario.DataNascimento,
                FotoUrl = usuario.FotoUrl,
                Ativo = usuario.Ativo,
                DataCadastro = usuario.DataCadastro,
                UltimoAcessoEm = usuario.UltimoAcessoEm
            };
        }
    }
}
