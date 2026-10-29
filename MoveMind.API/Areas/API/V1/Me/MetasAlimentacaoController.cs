using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Me;

[ApiController]
[Area("API")]
[Authorize]
[Route("api/v1/me/metas/alimentacao")]
public class MetasAlimentacaoController(IMetaAlimentacaoService service) : ControllerBase
{
    [HttpPost("sugestao")]
    public async Task<IActionResult> Sugerir([FromBody] SugestaoMetaAlimentacaoRequestDTO request,
        [FromServices] ISugestaoMetaAlimentacaoService sugestoes, CancellationToken cancellationToken)
    {
        var id = this.GetUsuarioId();
        return this.CreateResponse(id.HasValue ? await sugestoes.SugerirAsync(id.Value, request, cancellationToken)
            : ServiceResult<SugestaoMetaAlimentacaoResponseDTO>.Unauthorized("Sessão inválida."));
    }

    [HttpGet]
    public async Task<IActionResult> Obter([FromQuery] DateOnly? data, CancellationToken cancellationToken)
    {
        var id = this.GetUsuarioId();
        return this.CreateResponse(id.HasValue ? await service.ObterAsync(id.Value, data, cancellationToken)
            : ServiceResult<MetasAlimentacaoResponseDTO>.Unauthorized("Sessao invalida."));
    }

    [HttpPut]
    public async Task<IActionResult> Salvar([FromBody] MetaAlimentacaoRequestDTO request, CancellationToken cancellationToken)
    {
        var id = this.GetUsuarioId();
        return this.CreateResponse(id.HasValue ? await service.SalvarAsync(id.Value, request, cancellationToken)
            : ServiceResult<MetasAlimentacaoResponseDTO>.Unauthorized("Sessao invalida."));
    }
}
