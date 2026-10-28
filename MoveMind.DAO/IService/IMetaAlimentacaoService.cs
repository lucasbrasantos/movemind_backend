using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService;

public interface IMetaAlimentacaoService
{
    Task<ServiceResult<MetasAlimentacaoResponseDTO>> ObterAsync(int usuarioId, DateOnly? data = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<MetasAlimentacaoResponseDTO>> SalvarAsync(int usuarioId, MetaAlimentacaoRequestDTO request, CancellationToken cancellationToken = default);
}
