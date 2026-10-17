using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService
{
    public interface IAnaliseRefeicaoService
    {
        Task<ServiceResult<AnaliseRefeicaoResponseDTO>> CriarAsync(int usuarioId, Guid idRequisicao, byte[] imagem, string contentType, CancellationToken cancellationToken = default);
        Task<ServiceResult<AnaliseRefeicaoResponseDTO>> ObterAsync(int usuarioId, int id, CancellationToken cancellationToken = default);
        Task<ServiceResult<AnaliseRefeicaoResponseDTO>> ObterPorRequisicaoAsync(int usuarioId, Guid idRequisicao, CancellationToken cancellationToken = default);
        Task<ServiceResult<AnaliseRefeicaoResponseDTO>> ReprocessarAsync(int usuarioId, int id, ReprocessarAnaliseRequestDTO request, CancellationToken cancellationToken = default);
        Task<ServiceResult> CancelarAsync(int usuarioId, int id, CancellationToken cancellationToken = default);
        Task<ServiceResult<FotoRefeicaoResponseDTO>> FotoAsync(int usuarioId, int id, CancellationToken cancellationToken = default);
        Task<bool> ProcessarProximaAsync(CancellationToken cancellationToken = default);
        Task<bool> ProcessarProximaAsync2(CancellationToken cancellationToken = default);
        Task ManutencaoAsync(CancellationToken cancellationToken = default);
        Task<ServiceResult<AlimentoSugestaoDTO[]>> AlternativasAsync(int usuarioId, int id, Guid itemId, CancellationToken cancellationToken = default);
    }
}
