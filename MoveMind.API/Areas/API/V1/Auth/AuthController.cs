using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;
using System.Security.Claims;

namespace MoveMind.API.Areas.API.V1.Auth
{
    [ApiController]
    [Area("API")]
    [Route("api/v1/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Registrar([FromBody] RegisterRequestDTO request, CancellationToken cancellationToken)
        {
            var response = await _authService.RegistrarAsync(request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequestDTO request, CancellationToken cancellationToken)
        {
            var response = await _authService.LoginAsync(request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpGet("session")]
        [Authorize]
        public IActionResult Sessao()
        {
            var response = new SessionResponseDTO
            {
                Autenticado = User.Identity?.IsAuthenticated == true,
                AspNetUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                UsuarioId = this.GetUsuarioId(),
                Email = User.FindFirst(ClaimTypes.Email)?.Value,
                Roles = User.FindAll(ClaimTypes.Role).Select(e => e.Value).ToArray()
            };

            return this.CreateResponse(ServiceResult<SessionResponseDTO>.Ok(response));
        }
    }
}
