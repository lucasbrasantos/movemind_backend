using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Conta
{
    [ApiController]
    [Area("API")]
    [Authorize]
    [Route("api/v1/conta")]
    public class ContaController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;

        public ContaController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me(CancellationToken cancellationToken)
        {
            var aspNetUserId = this.GetAspNetUserId();

            if (string.IsNullOrWhiteSpace(aspNetUserId))
            {
                return this.CreateResponse(ServiceResult<UsuarioResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _usuarioService.ObterPorAspNetUserIdAsync(aspNetUserId, cancellationToken);
            return this.CreateResponse(response);
        }
    }
}
