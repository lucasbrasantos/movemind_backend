using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IRegistroRefeicaoService
    {
        Task<ServiceResult<RefeicaoPreviaResponseDTO>> PreviaAsync(int usuarioId, RefeicaoPreviaRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RefeicaoPreviaResponseDTO>> PreviaEdicaoAsync(int usuarioId, int id, RegistroRefeicaoEdicaoRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroRefeicaoResponseDTO>> CriarAsync(int usuarioId, RegistroRefeicaoRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroRefeicaoResponseDTO>> AtualizarAsync(int usuarioId, int id, RegistroRefeicaoEdicaoRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroRefeicaoResponseDTO>> ObterAsync(int usuarioId, int id, CancellationToken cancellationToken = default);
        Task<ServiceResult<RegistroRefeicaoResponseDTO>> ObterPorRequisicaoAsync(int usuarioId, Guid idRequisicao, CancellationToken cancellationToken = default);
        Task<ServiceResult<ResultadoPaginado<RegistroRefeicaoResponseDTO>>> ListarAsync(int usuarioId, RegistroRefeicaoListagemRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult<RefeicaoResumoDiarioResponseDTO>> ResumoDiarioAsync(int usuarioId, DateOnly? data, CancellationToken cancellationToken = default);
        Task<ServiceResult<FotoRefeicaoResponseDTO>> FotoAsync(int usuarioId, int id, CancellationToken cancellationToken = default);
        Task<ServiceResult> ExcluirAsync(int usuarioId, int id, CancellationToken cancellationToken = default);
    }
}
