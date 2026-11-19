using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;

namespace MoveMind.API.Areas.API.V1.Auth
{
    [ApiController]
    [Area("API")]
    [Route("api/v1/auth")]
    [EnableRateLimiting("auth")]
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

        [HttpPost("email/confirm")]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmarEmail(CodigoAuthRequestDTO request, CancellationToken cancellationToken) =>
            this.CreateResponse(await _authService.ConfirmarEmailAsync(request, cancellationToken));

        [HttpPost("email/resend")]
        [AllowAnonymous]
        public async Task<IActionResult> Reenviar(ReenvioAuthRequestDTO request, CancellationToken cancellationToken) =>
            this.CreateResponse(await _authService.ReenviarAsync(request.DesafioId, cancellationToken));

        [HttpPost("password/forgot")]
        [AllowAnonymous]
        public async Task<IActionResult> RecuperarSenha(RecuperarSenhaRequestDTO request, CancellationToken cancellationToken) =>
            this.CreateResponse(await _authService.RecuperarSenhaAsync(request.Email, cancellationToken));

        [HttpPost("password/reset")]
        [AllowAnonymous]
        public async Task<IActionResult> RedefinirSenha(RedefinirSenhaRequestDTO request, CancellationToken cancellationToken) =>
            this.CreateResponse(await _authService.RedefinirSenhaAsync(request, cancellationToken));

        [HttpPost("google")]
        [AllowAnonymous]
        public async Task<IActionResult> Google(GoogleAuthRequestDTO request, CancellationToken cancellationToken) =>
            this.CreateResponse(await _authService.GoogleAsync(request, cancellationToken));

        [HttpPost("google/link")]
        [Authorize]
        public async Task<IActionResult> VincularGoogle(GoogleAuthRequestDTO request, CancellationToken cancellationToken)
        {
            var id = this.GetAspNetUserId();
            if (id is null) return this.CreateResponse(ServiceResult<object>.Unauthorized("Sessão inválida."));
            var recente = long.TryParse(User.FindFirstValue("auth_time"), out var instante) ? instante : (long?)null;
            var versao = int.TryParse(User.FindFirstValue("session_version"), out var version) ? version : 0;
            return this.CreateResponse(await _authService.VincularGoogleAsync(id, recente, request, cancellationToken, versao));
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
