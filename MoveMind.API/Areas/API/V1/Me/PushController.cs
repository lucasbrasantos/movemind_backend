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
[Route("api/v1/me/push")]
public sealed class PushController(PushService push, IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("notificacoes")]
    public async Task<IActionResult> Listar([FromQuery] int? antesDe, CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await push.ListarAsync(usuarioId, antesDe, ct)
            : ServiceResult<CaixaPushDTO>.Unauthorized("Sessão inválida."));

    [HttpPost("notificacoes/{id:int}/lida")]
    public async Task<IActionResult> MarcarLida(int id, CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await push.MarcarLidaAsync(usuarioId, id, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));

    [HttpPost("notificacoes/ler-todas")]
    public async Task<IActionResult> LerTodas([FromBody] AtualizarCaixaPushDTO request, CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await push.AtualizarCaixaAsync(usuarioId, request.AteId, arquivarLidas: false, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));

    [HttpPost("notificacoes/limpar-lidas")]
    public async Task<IActionResult> LimparLidas([FromBody] AtualizarCaixaPushDTO request, CancellationToken ct) =>
        this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await push.AtualizarCaixaAsync(usuarioId, request.AteId, arquivarLidas: true, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));

    [HttpPost("registrar")]
    public async Task<IActionResult> Registrar([FromBody] RegistrarInstalacaoPushDTO request, CancellationToken ct)
    {
        return this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await push.RegistrarAsync(usuarioId, request, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));
    }

    [HttpPost("remover")]
    public async Task<IActionResult> Remover([FromBody] RemoverInstalacaoPushDTO request, CancellationToken ct)
    {
        return this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await push.RemoverAsync(usuarioId, request.InstalacaoId, ct)
            : ServiceResult.Unauthorized("Sessão inválida."));
    }

    [HttpPost("teste")]
    public async Task<IActionResult> Teste(CancellationToken ct)
    {
        if (!environment.IsDevelopment())
            return this.CreateResponse(ServiceResult.NotFound("Recurso indisponível."));

        return this.CreateResponse(this.GetUsuarioId() is int usuarioId
            ? await push.EnviarAsync(usuarioId, TipoAvisoPush.Teste, ct)
            : ServiceResult<ResultadoEnvioPushDTO>.Unauthorized("Sessão inválida."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("/api/v1/admin/push/send")]
    public async Task<IActionResult> Enviar([FromBody] EnviarPushDTO request, CancellationToken ct)
    {
        var tipo = request.Tipo?.Trim().ToLowerInvariant() switch
        {
            "water_reminder" => TipoAvisoPush.LembreteAgua,
            "sleep_reminder" => TipoAvisoPush.LembreteSono,
            _ => (TipoAvisoPush?)null
        };
        if (request.UsuarioId <= 0 || !tipo.HasValue)
            return this.CreateResponse(ServiceResult.ValidationError("Informe um usuário e um tipo de lembrete válido."));
        return this.CreateResponse(await push.EnviarAsync(request.UsuarioId, tipo.Value, ct));
    }
}
