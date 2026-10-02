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
    [Route("api/v1/me")]
    public class MeController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;
        private readonly IPerfilSaudeService _perfilSaudeService;
        private readonly IMetaHabitoService _metaHabitoService;
        private readonly IPrioridadesService _prioridadesService;

        public MeController(
            IUsuarioService usuarioService,
            IPerfilSaudeService perfilSaudeService,
            IMetaHabitoService metaHabitoService,
            IPrioridadesService prioridadesService)
        {
            _usuarioService = usuarioService;
            _perfilSaudeService = perfilSaudeService;
            _metaHabitoService = metaHabitoService;
            _prioridadesService = prioridadesService;
        }

        [HttpGet]
        public async Task<IActionResult> Me(CancellationToken cancellationToken)
        {
            var aspNetUserId = this.GetAspNetUserId();

            if (string.IsNullOrWhiteSpace(aspNetUserId))
            {
                return this.CreateResponse(ServiceResult<UsuarioResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _usuarioService.ObterPorAspNetUserIdAsync(aspNetUserId, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpGet("prioridades")]
        public async Task<IActionResult> ObterPrioridades(CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
                return this.CreateResponse(ServiceResult<PrioridadesResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _prioridadesService.ObterAsync(usuarioId.Value, cancellationToken));
        }

        [HttpPut("prioridades")]
        public async Task<IActionResult> SalvarPrioridades([FromBody] PrioridadesRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
                return this.CreateResponse(ServiceResult<PrioridadesResponseDTO>.Unauthorized("Sessao invalida."));
            return this.CreateResponse(await _prioridadesService.SalvarAsync(usuarioId.Value, request, cancellationToken));
        }

        [HttpGet("perfil-saude")]
        public async Task<IActionResult> ObterPerfilSaude(CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<PerfilSaudeStatusResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _perfilSaudeService.ObterAsync(usuarioId.Value, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpPut("perfil-saude")]
        public async Task<IActionResult> SalvarPerfilSaude([FromBody] PerfilSaudeRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<PerfilSaudeResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _perfilSaudeService.SalvarAsync(usuarioId.Value, request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpGet("metas")]
        public async Task<IActionResult> ObterMetas(CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<MetasHabitoResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _metaHabitoService.ObterMetasAsync(usuarioId.Value, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpPut("metas")]
        public async Task<IActionResult> SalvarMetas([FromBody] MetasHabitoRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<MetasHabitoResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _metaHabitoService.SalvarMetasAsync(usuarioId.Value, request, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpGet("metas/{tipoHabito}")]
        public async Task<IActionResult> ObterMeta([FromRoute] string tipoHabito, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<MetaHabitoResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _metaHabitoService.ObterMetaAsync(usuarioId.Value, tipoHabito, cancellationToken);
            return this.CreateResponse(response);
        }

        [HttpPut("metas/{tipoHabito}")]
        public async Task<IActionResult> SalvarMeta([FromRoute] string tipoHabito, [FromBody] MetaHabitoRequestDTO request, CancellationToken cancellationToken)
        {
            var usuarioId = this.GetUsuarioId();
            if (!usuarioId.HasValue)
            {
                return this.CreateResponse(ServiceResult<MetaHabitoResponseDTO>.Unauthorized("Sessao invalida."));
            }

            var response = await _metaHabitoService.SalvarMetaAsync(usuarioId.Value, tipoHabito, request, cancellationToken);
            return this.CreateResponse(response);
        }
    }
}
