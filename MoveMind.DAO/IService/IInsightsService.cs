using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.IService;

public interface IInsightsService
{
    Task<ServiceResult<InsightsResumoDTO>> ObterResumoAsync(int usuarioId, string? periodo, CancellationToken cancellationToken);
    Task<ServiceResult<InsightsRecomendacoesDTO>> ObterRecomendacoesAsync(int usuarioId, CancellationToken cancellationToken);
    Task<ServiceResult<InsightsAguaDTO>> ObterAguaAsync(int usuarioId, string? periodo, CancellationToken cancellationToken);
    Task<ServiceResult<InsightsSonoDTO>> ObterSonoAsync(int usuarioId, string? periodo, CancellationToken cancellationToken);
    Task<ServiceResult<InsightsAlimentacaoDTO>> ObterAlimentacaoAsync(
        int usuarioId, string? periodo, string? nutriente, CancellationToken cancellationToken);
}
