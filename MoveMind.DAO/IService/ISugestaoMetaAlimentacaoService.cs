using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService;

public interface ISugestaoMetaAlimentacaoService
{
    Task<ServiceResult<SugestaoMetaAlimentacaoResponseDTO>> SugerirAsync(int usuarioId,
        SugestaoMetaAlimentacaoRequestDTO request, CancellationToken cancellationToken = default);
}
