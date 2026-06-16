using MoveMind.DAO.Models.API;

namespace MoveMind.DAO.IService
{
    public interface IAuthService
    {
        Task<AuthResponseDTO> RegistrarAsync(RegisterRequestDTO request, CancellationToken cancellationToken = default);

        Task<AuthResponseDTO> LoginAsync(LoginRequestDTO request, CancellationToken cancellationToken = default);
    }
}
