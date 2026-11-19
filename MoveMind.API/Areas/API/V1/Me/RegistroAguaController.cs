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
    [Route("api/v1/me/registros/agua")]
    public class RegistroAguaController : ControllerBase
    {
        private readonly IRegistroAguaService _registroAguaService;

        public RegistroAguaController(IRegistroAguaService registroAguaService)
        {
            _registroAguaService = registroAguaService;
        }

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] RegistroAguaListagemRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<ResultadoPaginado<RegistroAguaResponseDTO>>.Unauthorized("Sessao invalida."));
            }

            var response = await _registroAguaService.ListarAsync(usuarioId.Value, request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] RegistroAguaRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<RegistroAguaResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _registroAguaService.CriarAsync(usuarioId.Value, request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Atualizar([FromRoute] int id, [FromBody] RegistroAguaRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
                return this.CreateResponse(ServiceResult<RegistroAguaResponseDTO>.Unauthorized("Sessao invalida."));

            var response = await _registroAguaService.AtualizarAsync(usuarioId.Value, id, request, cancellationToken);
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

            var response = await _registroAguaService.ExcluirAsync(usuarioId.Value, id, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpGet("resumo-diario")]
        public async Task<IActionResult> ObterResumoDiario([FromQuery] DateOnly? data, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<RegistroAguaResumoDiarioResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _registroAguaService.ObterResumoDiarioAsync(usuarioId.Value, data, cancellationToken);
            return this.CreateResponse(response);
        }
    }
}
