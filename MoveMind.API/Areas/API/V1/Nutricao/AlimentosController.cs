using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Nutricao
{
    [ApiController]
    [Area("API")]
    [Authorize]
    [Route("api/v1/alimentos")]
    public class AlimentosController : ControllerBase
    {
        private readonly IAlimentoService _service;

        public AlimentosController(IAlimentoService service) => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(ResponseObject<ResultadoPaginado<AlimentoResumoDTO>>), 200)]
        public async Task<IActionResult> Listar([FromQuery] ListagemPaginadaRequest request, CancellationToken cancellationToken)
            => this.CreateResponse(await _service.ListarAsync(request, cancellationToken));

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ResponseObject<AlimentoResponseDTO>), 200)]
        public async Task<IActionResult> Obter(int id, CancellationToken cancellationToken)
            => this.CreateResponse(await _service.ObterAsync(id, cancellationToken));
    }
}
