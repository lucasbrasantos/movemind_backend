using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MoveMind.API.Extensions;
using MoveMind.API.Models.API;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Me
{
    [ApiController]
    [Area("API")]
    [Authorize]
    [Route("api/v1/me/registros/refeicoes/analises")]
    public class AnalisesRefeicaoController : ControllerBase
    {
        private readonly IAnaliseRefeicaoService _service;
        private readonly AnaliseRefeicaoOptions _options;

        public AnalisesRefeicaoController(IAnaliseRefeicaoService service, IOptions<AnaliseRefeicaoOptions> options)
        {
            _service = service; _options = options.Value;
        }

        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [ProducesResponseType(typeof(ResponseObject<AnaliseRefeicaoResponseDTO>), StatusCodes.Status202Accepted)]
        public async Task<IActionResult> Criar([FromForm] AnaliseRefeicaoUploadRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<AnaliseRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            if (request.Imagem is null || request.Imagem.Length <= 0 || request.Imagem.Length > _options.ImagemMaxBytes)
                return this.CreateResponse(ServiceResult<AnaliseRefeicaoResponseDTO>.ValidationError("Envie uma imagem de ate 5 MiB."));
            using var stream = request.Imagem.OpenReadStream();
            using var buffer = new MemoryStream();
            var bytes = new byte[81920]; int lidos;
            while ((lidos = await stream.ReadAsync(bytes, cancellationToken)) > 0)
            {
                if (buffer.Length + lidos > _options.ImagemMaxBytes)
                    return this.CreateResponse(ServiceResult<AnaliseRefeicaoResponseDTO>.ValidationError("Imagem excede o limite permitido."));
                await buffer.WriteAsync(bytes.AsMemory(0, lidos), cancellationToken);
            }
            return this.CreateResponse(await _service.CriarAsync(usuarioId.Value, request.IdRequisicao, buffer.ToArray(), request.Imagem.ContentType, cancellationToken));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ResponseObject<AnaliseRefeicaoResponseDTO>), 200)]
        public async Task<IActionResult> Obter(int id, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<AnaliseRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.ObterAsync(usuarioId.Value, id, cancellationToken));
        }

        [HttpGet("{id:int}/alimentos/{itemId:guid}/alternativas")]
        [ProducesResponseType(typeof(ResponseObject<AlimentoSugestaoDTO[]>), 200)]
        public async Task<IActionResult> Alternativas(int id, Guid itemId, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<AlimentoSugestaoDTO[]>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.AlternativasAsync(usuarioId.Value, id, itemId, cancellationToken));
        }

        [HttpGet("requisicoes/{idRequisicao:guid}")]
        [ProducesResponseType(typeof(ResponseObject<AnaliseRefeicaoResponseDTO>), 200)]
        public async Task<IActionResult> ObterPorRequisicao(Guid idRequisicao, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<AnaliseRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.ObterPorRequisicaoAsync(usuarioId.Value, idRequisicao, cancellationToken));
        }

        [HttpPost("{id:int}/reprocessar")]
        [ProducesResponseType(typeof(ResponseObject<AnaliseRefeicaoResponseDTO>), StatusCodes.Status202Accepted)]
        [ProducesResponseType(typeof(ResponseObject<AnaliseRefeicaoResponseDTO>), StatusCodes.Status429TooManyRequests)]
        public async Task<IActionResult> Reprocessar(int id, [FromBody] ReprocessarAnaliseRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<AnaliseRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            var resultado = await _service.ReprocessarAsync(usuarioId.Value, id, request, cancellationToken);
            if (resultado.StatusCode == 429 && resultado.Data?.Falha?.TentarNovamenteEmUtc is DateTime prazo)
                Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling((prazo - DateTime.UtcNow).TotalSeconds))
                    .ToString(System.Globalization.CultureInfo.InvariantCulture);
            return this.CreateResponse(resultado);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Cancelar(int id, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.CancelarAsync(usuarioId.Value, id, cancellationToken));
        }

        [HttpGet("{id:int}/foto")]
        [ProducesResponseType(typeof(ResponseObject<FotoRefeicaoResponseDTO>), 200)]
        public async Task<IActionResult> Foto(int id, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue) return this.CreateResponse(ServiceResult<FotoRefeicaoResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _service.FotoAsync(usuarioId.Value, id, cancellationToken));
        }
    }
}
