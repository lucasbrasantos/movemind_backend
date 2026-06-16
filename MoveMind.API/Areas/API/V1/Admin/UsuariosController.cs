using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;

namespace MoveMind.API.Areas.API.V1.Admin
{
    [ApiController]
    [Area("API")]
    [Authorize(Roles = "Admin")]
    [Route("api/v1/admin/usuarios")]
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;

        public UsuariosController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        [HttpGet]
        public async Task<IActionResult> Listar(CancellationToken cancellationToken)
        {
            var response = await _usuarioService.ListarAsync(cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObterPorId([FromRoute] int id, CancellationToken cancellationToken)
        {
            var response = await _usuarioService.ObterPorIdAsync(id, cancellationToken);
            return this.CreateResponse(response);
        }
    }
}
