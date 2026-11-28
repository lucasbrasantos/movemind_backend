using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoveMind.API.Extensions;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Responses;

namespace MoveMind.API.Areas.API.V1.Me;

[ApiController]
[Area("API")]
[Authorize]
[Route("api/v1/me/medicamentos")]
public sealed class MedicamentosController(MedicamentoService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] bool incluirArquivados, CancellationToken ct) => this.CreateResponse(
        this.GetUsuarioId() is int id ? await service.ListarAsync(id, ct, incluirArquivados) : ServiceResult<AgendaMedicamentosDTO>.Unauthorized("Sessão inválida."));

    [HttpPost]
    public Task<IActionResult> Criar([FromBody] SalvarMedicamentoDTO input, CancellationToken ct) => Salvar(null, input, ct);

    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, [FromBody] SalvarMedicamentoDTO input, CancellationToken ct) => Salvar(id, input, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Arquivar(int id, CancellationToken ct) => this.CreateResponse(
        this.GetUsuarioId() is int usuario ? await service.ArquivarAsync(usuario, id, ct) : ServiceResult.Unauthorized("Sessão inválida."));

    private async Task<IActionResult> Salvar(int? id, SalvarMedicamentoDTO input, CancellationToken ct) => this.CreateResponse(
        this.GetUsuarioId() is int usuario ? await service.SalvarAsync(usuario, id, input, ct) : ServiceResult.Unauthorized("Sessão inválida."));
}
