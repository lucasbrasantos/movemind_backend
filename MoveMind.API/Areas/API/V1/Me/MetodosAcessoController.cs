using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Me;

[ApiController, Authorize, Route("api/v1/me/metodos-acesso")]
public class MetodosAcessoController(IAuthService auth) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Obter(CancellationToken cancellationToken)
    {
        var id = this.GetAspNetUserId();
        var result = id is null ? null : await auth.MetodosAsync(id, cancellationToken);
        return this.CreateResponse(result is null ? ServiceResult<MetodosAcessoDTO>.Unauthorized("Sessão inválida.") : ServiceResult<MetodosAcessoDTO>.Ok(result));
    }
}
