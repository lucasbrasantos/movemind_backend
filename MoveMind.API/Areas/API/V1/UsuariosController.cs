using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.DAO.IService;

namespace MoveMind.API.Areas.API.V1
{
    [ApiController]
    [Area("API")]
    [Authorize(Roles = "Admin")]
    [Route("api/v1/usuarios")]
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;

        public UsuariosController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken cancellationToken)
        {
            return Ok(await _usuarioService.ListarAsync(cancellationToken));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
        {
            var usuario = await _usuarioService.ObterPorIdAsync(id, cancellationToken);

            return usuario is null ? NotFound() : Ok(usuario);
        }
    }
}
