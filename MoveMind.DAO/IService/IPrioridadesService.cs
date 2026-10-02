using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IPrioridadesService
    {
        Task<ServiceResult<PrioridadesResponseDTO>> ObterAsync(int usuarioId, CancellationToken cancellationToken = default);
        Task<ServiceResult<PrioridadesResponseDTO>> SalvarAsync(int usuarioId, PrioridadesRequestDTO request, CancellationToken cancellationToken = default);
    }
}
