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
[Route("api/v1/me/lembretes")]
public sealed class LembretesController(LembreteService lembretes) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await lembretes.ListarAsync(usuarioId, ct)
            : ServiceResult<AgendaLembretesDTO>.Unauthorized("Sessão inválida."));

    [HttpPost]
    public Task<IActionResult> Criar([FromBody] SalvarLembreteDTO request, CancellationToken ct) =>
        Salvar(null, request, ct);

    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, [FromBody] SalvarLembreteDTO request, CancellationToken ct) =>
        Salvar(id, request, ct);

    [HttpPut("{id:int}/estado")]
    public async Task<IActionResult> AlterarEstado(int id, [FromBody] EstadoLembreteDTO request, CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await lembretes.AlterarEstadoAsync(usuarioId, id, request.Ativo, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));

    [HttpPut("pausa")]
    public async Task<IActionResult> Pausar([FromBody] EstadoAgendaLembretesDTO request, CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await lembretes.PausarAgendaAsync(usuarioId, request.Pausados, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id, CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await lembretes.ExcluirAsync(usuarioId, id, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));

    private async Task<IActionResult> Salvar(int? id, SalvarLembreteDTO request, CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await lembretes.SalvarAsync(usuarioId, id, request, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));
}
