using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;

namespace MoveMind.API.Areas.API.V1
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
        public async Task<IActionResult> Register(RegisterRequestDTO request, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _authService.RegistrarAsync(request, cancellationToken));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginRequestDTO request, CancellationToken cancellationToken)
        {
            try
            {
                return Ok(await _authService.LoginAsync(request, cancellationToken));
            }
            catch (InvalidOperationException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
        }

        [HttpGet("session")]
        [Authorize]
        public IActionResult Session()
        {
            return Ok(new SessionResponseDTO
            {
                Autenticado = User.Identity?.IsAuthenticated == true,
                AspNetUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                UsuarioId = int.TryParse(User.FindFirst("usuarioId")?.Value, out var usuarioId) ? usuarioId : null,
                Email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value,
                Roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(e => e.Value).ToArray()
            });
        }
    }
}
