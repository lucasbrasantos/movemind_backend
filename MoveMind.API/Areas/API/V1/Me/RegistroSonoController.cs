using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Me
{
    [ApiController]
    [Area("API")]
    [Authorize]
    [Route("api/v1/me/registros/sono")]
    public class RegistroSonoController : ControllerBase
    {
        private readonly IRegistroSonoService _registroSonoService;

        public RegistroSonoController(IRegistroSonoService registroSonoService)
        {
            _registroSonoService = registroSonoService;
        }

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] RegistroSonoListagemRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<ResultadoPaginado<RegistroSonoResponseDTO>>.Unauthorized("Sessao invalida."));
            }

            var response = await _registroSonoService.ListarAsync(usuarioId.Value, request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] RegistroSonoRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<RegistroSonoResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _registroSonoService.CriarAsync(usuarioId.Value, request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Atualizar([FromRoute] int id, [FromBody] RegistroSonoRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<RegistroSonoResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _registroSonoService.AtualizarAsync(usuarioId.Value, id, request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Excluir([FromRoute] int id, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult.Unauthorized("Sessao invalida."));
            }

            var response = await _registroSonoService.ExcluirAsync(usuarioId.Value, id, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpGet("resumo")]
        public async Task<IActionResult> ObterResumo(
            [FromQuery] DateOnly? inicio,
            [FromQuery] DateOnly? fim,
            [FromQuery] bool? porFimSono,
            CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<RegistroSonoResumoResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _registroSonoService.ObterResumoAsync(usuarioId.Value, inicio, fim, porFimSono.GetValueOrDefault(), cancellationToken);
            return this.CreateResponse(response);
        }
    }
}
