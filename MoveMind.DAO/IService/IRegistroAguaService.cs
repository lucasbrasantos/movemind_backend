using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IRegistroAguaService
    {
        Task<ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>> ListarAsync(int usuarioId, RegistroAguaListagemRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroAguaResponseDTO>> CriarAsync(int usuarioId, RegistroAguaRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroAguaResponseDTO>> AtualizarAsync(int usuarioId, int id, RegistroAguaRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult> ExcluirAsync(int usuarioId, int id, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroAguaResumoDiarioResponseDTO>> ObterResumoDiarioAsync(int usuarioId, DateOnly? data, CancellationToken cancellationToken = default);
    }
}
