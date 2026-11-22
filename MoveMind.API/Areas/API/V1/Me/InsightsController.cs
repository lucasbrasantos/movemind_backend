using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Me;

[ApiController]
[Area("API")]
[Authorize]
[Route("api/v1/me/insights")]
public class InsightsController(IInsightsService insightsService) : ControllerBase
{
    [HttpGet("resumo")]
    public Task<IActionResult> ObterResumo([FromQuery] string? periodo, CancellationToken cancellationToken) =>
        ConsultarAsync(id => insightsService.ObterResumoAsync(id, periodo, cancellationToken));

    [HttpGet("recomendacoes")]
    public Task<IActionResult> ObterRecomendacoes(CancellationToken cancellationToken) =>
        ConsultarAsync(id => insightsService.ObterRecomendacoesAsync(id, cancellationToken));

    [HttpGet("agua")]
    public Task<IActionResult> ObterAgua([FromQuery] string? periodo, CancellationToken cancellationToken) =>
        ConsultarAsync(id => insightsService.ObterAguaAsync(id, periodo, cancellationToken));

    [HttpGet("sono")]
    public Task<IActionResult> ObterSono([FromQuery] string? periodo, CancellationToken cancellationToken) =>
        ConsultarAsync(id => insightsService.ObterSonoAsync(id, periodo, cancellationToken));

    [HttpGet("alimentacao")]
    public Task<IActionResult> ObterAlimentacao(
        [FromQuery] string? periodo, [FromQuery] string? nutriente, CancellationToken cancellationToken) =>
        ConsultarAsync(id => insightsService.ObterAlimentacaoAsync(id, periodo, nutriente, cancellationToken));

    private async Task<IActionResult> ConsultarAsync<T>(Func<int, Task<ServiceResult<T>>> consultar)
    {
        var usuarioId = this.GetUsuarioId();
        if (!usuarioId.HasValue)
            return this.CreateResponse(ServiceResult<T>.Unauthorized("Sessao invalida."));

        return this.CreateResponse(await consultar(usuarioId.Value));
    }
}
