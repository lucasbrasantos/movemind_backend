using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IAuthService
    {
        Task<ServiceResult<AuthResponseDTO>> RegistrarAsync(RegisterRequestDTO request, CancellationToken cancellationToken = default);

        Task<ServiceResult<AuthResponseDTO>> LoginAsync(LoginRequestDTO request, CancellationToken cancellationToken = default);
    }
}
