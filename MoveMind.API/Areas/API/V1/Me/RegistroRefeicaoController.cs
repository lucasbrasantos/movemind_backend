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
    [Route("api/v1/me/registros/refeicoes")]
    public class RegistroRefeicaoController : ControllerBase
    {
        private readonly IRegistroRefeicaoService _service;

        public RegistroRefeicaoController(IRegistroRefeicaoService service) => _service = service;

        [HttpPost("previa")]
        [ProducesResponseType(typeof(ResponseObject<RefeicaoPreviaResponseDTO>), 200)]
        public async Task<IActionResult> Previa([FromBody] RefeicaoPreviaRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<RefeicaoPreviaResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.PreviaAsync(usuarioId.Value, request, cancellationToken));
        }

        /// <summary>Calcula a edição com a base histórica, sem gravar. Exige a versão atual e itens pertencentes à refeição.</summary>
        [HttpPost("{id:int}/previa")]
        [ProducesResponseType(typeof(ResponseObject<RefeicaoPreviaResponseDTO>), 200)]
        [ProducesResponseType(typeof(ResponseObject<RefeicaoPreviaResponseDTO>), 409)]
        public async Task<IActionResult> PreviaEdicao(int id, [FromBody] RegistroRefeicaoEdicaoRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<RefeicaoPreviaResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.PreviaEdicaoAsync(usuarioId.Value, id, request, cancellationToken));
        }

        [HttpPost]
        [ProducesResponseType(typeof(ResponseObject<RegistroRefeicaoResponseDTO>), 201)]
        public async Task<IActionResult> Criar([FromBody] RegistroRefeicaoRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<RegistroRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.CriarAsync(usuarioId.Value, request, cancellationToken));
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(ResponseObject<RegistroRefeicaoResponseDTO>), 200)]
        public async Task<IActionResult> Atualizar(int id, [FromBody] RegistroRefeicaoEdicaoRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<RegistroRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.AtualizarAsync(usuarioId.Value, id, request, cancellationToken));
        }

        [HttpGet]
        [ProducesResponseType(typeof(ResponseObject<ResultadoPaginado<RegistroRefeicaoResponseDTO>>), 200)]
        public async Task<IActionResult> Listar([FromQuery] RegistroRefeicaoListagemRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<ResultadoPaginado<RegistroRefeicaoResponseDTO>>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.ListarAsync(usuarioId.Value, request, cancellationToken));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ResponseObject<RegistroRefeicaoResponseDTO>), 200)]
        public async Task<IActionResult> Obter(int id, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<RegistroRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.ObterAsync(usuarioId.Value, id, cancellationToken));
        }

        [HttpGet("requisicoes/{idRequisicao:guid}")]
        [ProducesResponseType(typeof(ResponseObject<RegistroRefeicaoResponseDTO>), 200)]
        public async Task<IActionResult> ObterPorRequisicao(Guid idRequisicao, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<RegistroRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.ObterPorRequisicaoAsync(usuarioId.Value, idRequisicao, cancellationToken));
        }

        [HttpGet("resumo-diario")]
        [ProducesResponseType(typeof(ResponseObject<RefeicaoResumoDiarioResponseDTO>), 200)]
        public async Task<IActionResult> ResumoDiario([FromQuery] DateOnly? data, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<RefeicaoResumoDiarioResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.ResumoDiarioAsync(usuarioId.Value, data, cancellationToken));
        }

        [HttpGet("{id:int}/foto")]
        [ProducesResponseType(typeof(ResponseObject<FotoRefeicaoResponseDTO>), 200)]
        public async Task<IActionResult> Foto(int id, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<FotoRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.FotoAsync(usuarioId.Value, id, cancellationToken));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Excluir(int id, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.ExcluirAsync(usuarioId.Value, id, cancellationToken));
        }
    }
}
