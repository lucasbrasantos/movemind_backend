using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IAuthService
    {
        Task<ServiceResult<object>> RegistrarAsync(RegisterRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<object>> LoginAsync(LoginRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<object>> ConfirmarEmailAsync(CodigoAuthRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<object>> ReenviarAsync(Guid desafioId, CancellationToken cancellationToken = default);
        Task<ServiceResult<object>> RecuperarSenhaAsync(string email, CancellationToken cancellationToken = default);
        Task<ServiceResult<object>> RedefinirSenhaAsync(RedefinirSenhaRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<object>> GoogleAsync(GoogleAuthRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<object>> VincularGoogleAsync(string userId, long? autenticadoEm, GoogleAuthRequestDTO request, CancellationToken cancellationToken = default, int versaoSessao = 0);
        Task<MetodosAcessoDTO?> MetodosAsync(string userId, CancellationToken cancellationToken = default);
    }
}
