using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IUsuarioService
    {
        Task<ServiceResult<UsuarioResponseDTO>> ObterPorIdAsync(int id, CancellationToken cancellationToken = default);

        Task<ServiceResult<UsuarioResponseDTO>> ObterPorAspNetUserIdAsync(string aspNetUserId, CancellationToken cancellationToken = default);

        Task<ServiceResult<UsuarioResponseDTO[]>> ListarAsync(CancellationToken cancellationToken = default);
    }
}
