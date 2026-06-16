using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.DAO.IService;
using System.Security.Claims;

namespace MoveMind.API.Areas.API.V1
{
    [ApiController]
    [Area("API")]
    [Authorize]
    [Route("api/v1/me")]
    public class MeController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;

        public MeController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken cancellationToken)
        {
            var aspNetUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(aspNetUserId))
            {
                return Unauthorized();
            }

            var usuario = await _usuarioService.ObterPorAspNetUserIdAsync(aspNetUserId, cancellationToken);

            return usuario is null ? NotFound() : Ok(usuario);
        }
    }
}
