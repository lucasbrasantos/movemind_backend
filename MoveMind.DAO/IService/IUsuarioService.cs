using MoveMind.DAO.Models.API;

namespace MoveMind.DAO.IService
{
    public interface IUsuarioService
    {
        Task<UsuarioResponseDTO?> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);

        Task<UsuarioResponseDTO?> ObterPorAspNetUserIdAsync(string aspNetUserId, CancellationToken cancellationToken = default);

        Task<UsuarioResponseDTO[]> ListarAsync(CancellationToken cancellationToken = default);
    }
}
