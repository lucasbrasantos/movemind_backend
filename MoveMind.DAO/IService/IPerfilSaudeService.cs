using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IPerfilSaudeService
    {
        Task<ServiceResult<PerfilSaudeStatusResponseDTO>> ObterAsync(int usuarioId, CancellationToken cancellationToken = default);

        Task<ServiceResult<PerfilSaudeResponseDTO>> SalvarAsync(int usuarioId, PerfilSaudeRequestDTO request, CancellationToken cancellationToken = default);
    }
}
