using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service;

public sealed class LembreteService(ApplicationDbContext context, TimeProvider clock)
{
    private IQueryable<Lembrete> DaConta(int usuarioId) =>
        context.Lembretes.Where(l => l.UsuarioId == usuarioId && l.ExcluidoEmUtc == null && l.MedicamentoId == null);

    private DateTime AgoraUtc() => clock.GetUtcNow().UtcDateTime;

    public async Task<ServiceResult<AgendaLembretesDTO>> ListarAsync(int usuarioId, CancellationToken ct)
    {
        var usuario = await context.Usuarios.AsNoTracking().SingleOrDefaultAsync(u => u.Id == usuarioId && u.Ativo, ct);
        if (usuario is null) return ServiceResult<AgendaLembretesDTO>.NotFound("Conta indisponível.");
        var itens = await DaConta(usuarioId).AsNoTracking().OrderByDescending(l => l.Ativo)
            .ThenBy(l => l.ProximoEnvioEmUtc == null).ThenBy(l => l.ProximoEnvioEmUtc).ThenBy(l => l.Id).ToArrayAsync(ct);
        var hoje = DateOnly.FromDateTime(HorarioBrasilia.Normalizar(AgoraUtc()));
        return ServiceResult<AgendaLembretesDTO>.Ok(new(usuario.LembretesPausados, hoje,
            itens.Select(l => ParaDto(l, usuario.LembretesPausados)).ToArray()));
    }

    public async Task<ServiceResult> SalvarAsync(int usuarioId, int? id, SalvarLembreteDTO request, CancellationToken ct)
    {
        var chave = id == null ? request.ChaveCadastro : null;
        if (chave == Guid.Empty) return ServiceResult.ValidationError("Identificação do cadastro inválida.");
        if (chave.HasValue && await context.Lembretes.AnyAsync(l => l.UsuarioId == usuarioId && l.ChaveCadastro == chave, ct))
            return ServiceResult.NoContent();

        var tipo = request.Tipo switch
        {
            "agua" => ModuloDestino.Agua,
            "sono" => ModuloDestino.Sono,
            "alimentacao" => ModuloDestino.Alimentacao,
            "personalizado" => ModuloDestino.Geral,
            _ => (ModuloDestino?)null
        };
        var titulo = request.Titulo?.Trim();
        var mensagem = request.Mensagem?.Trim();
        if (tipo is null || string.IsNullOrWhiteSpace(titulo) || titulo.Length > 255 || mensagem?.Length > 512)
            return ServiceResult.ValidationError("Confira o tipo, o nome e a mensagem do lembrete.");
        if (request.Horarios is not { Length: > 0 and <= 1440 } || request.DiasSemana is null)
            return ServiceResult.ValidationError("Informe os horários do lembrete.");
        var horarios = new SortedSet<TimeOnly>();
        foreach (var texto in request.Horarios)
        {
            if (!LembreteAgenda.LerHorario(texto, out var horario) || !horarios.Add(horario))
                return ServiceResult.ValidationError("Use horários válidos e diferentes.");
        }
        var dias = request.DiasSemana.Distinct().Order().ToArray();
        if (dias.Any(dia => dia is < 1 or > 7) || (request.DataUnica == null) == (dias.Length == 0))
            return ServiceResult.ValidationError("Escolha os dias da semana ou uma data para o lembrete.");

        var lembrete = id is int itemId
            ? await DaConta(usuarioId).SingleOrDefaultAsync(l => l.Id == itemId, ct)
            : new Lembrete { UsuarioId = usuarioId, ChaveCadastro = chave };
        if (lembrete is null) return ServiceResult.NotFound("Lembrete não encontrado.");

        lembrete.ModuloDestino = tipo.Value;
        lembrete.Titulo = titulo;
        lembrete.Mensagem = string.IsNullOrWhiteSpace(mensagem) ? null : mensagem;
        lembrete.Recorrencia = request.DataUnica.HasValue ? RecorrenciaLembrete.Unica : RecorrenciaLembrete.Recorrente;
        lembrete.DataUnica = request.DataUnica;
        lembrete.DiasSemana = string.Join(',', dias);
        lembrete.Horario = horarios.Min.ToTimeSpan();
        lembrete.HorariosAdicionais = string.Join(',', horarios.Skip(1).Select(LembreteAgenda.Formatar));
        var proximo = LembreteAgenda.Proximo(lembrete, AgoraUtc());
        if (proximo is null)
            return ServiceResult.ValidationError("Escolha uma data e pelo menos um horário futuro.");
        lembrete.ProximoEnvioEmUtc = lembrete.Ativo ? proximo : null;
        lembrete.VersaoAgenda = Guid.NewGuid();
        if (id is null) context.Lembretes.Add(lembrete);
        try
        {
            return await ConfirmarAsync(ct);
        }
        catch (DbUpdateException ex) when (chave.HasValue && ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            if (await context.Lembretes.AsNoTracking().AnyAsync(l => l.UsuarioId == usuarioId && l.ChaveCadastro == chave, ct))
                return ServiceResult.NoContent();
            throw;
        }
    }

    public async Task<ServiceResult> AlterarEstadoAsync(int usuarioId, int id, bool ativo, CancellationToken ct)
    {
        var lembrete = await DaConta(usuarioId).SingleOrDefaultAsync(l => l.Id == id, ct);
        if (lembrete is null) return ServiceResult.NotFound("Lembrete não encontrado.");
        if (lembrete.Ativo == ativo) return ServiceResult.NoContent();
        var proximo = ativo ? LembreteAgenda.Proximo(lembrete, AgoraUtc()) : null;
        if (ativo && proximo is null)
            return ServiceResult.ValidationError("Edite o lembrete e escolha um horário futuro.");
        lembrete.Ativo = ativo;
        lembrete.ProximoEnvioEmUtc = proximo;
        lembrete.VersaoAgenda = Guid.NewGuid();
        return await ConfirmarAsync(ct);
    }

    public async Task<ServiceResult> PausarAgendaAsync(int usuarioId, bool pausados, CancellationToken ct)
    {
        var usuario = await context.Usuarios.SingleOrDefaultAsync(u => u.Id == usuarioId && u.Ativo, ct);
        if (usuario is null) return ServiceResult.NotFound("Conta indisponível.");
        if (usuario.LembretesPausados == pausados) return ServiceResult.NoContent();
        usuario.LembretesPausados = pausados;
        if (!pausados)
        {
            var agora = AgoraUtc();
            var ativos = await context.Lembretes.Where(l => l.UsuarioId == usuarioId &&
                l.ExcluidoEmUtc == null && l.Ativo).ToArrayAsync(ct);
            foreach (var lembrete in ativos)
            {
                lembrete.ProximoEnvioEmUtc = LembreteAgenda.Proximo(lembrete, agora);
                lembrete.Ativo = lembrete.ProximoEnvioEmUtc.HasValue;
                lembrete.VersaoAgenda = Guid.NewGuid();
            }
        }
        return await ConfirmarAsync(ct);
    }

    public async Task<ServiceResult> ExcluirAsync(int usuarioId, int id, CancellationToken ct)
    {
        var lembrete = await DaConta(usuarioId).SingleOrDefaultAsync(l => l.Id == id, ct);
        if (lembrete is null) return ServiceResult.NotFound("Lembrete não encontrado.");
        lembrete.ExcluidoEmUtc = AgoraUtc();
        lembrete.Ativo = false;
        lembrete.ProximoEnvioEmUtc = null;
        lembrete.VersaoAgenda = Guid.NewGuid();
        return await ConfirmarAsync(ct);
    }

    private async Task<ServiceResult> ConfirmarAsync(CancellationToken ct)
    {
        try
        {
            await context.SaveChangesAsync(ct);
            return ServiceResult.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Conflict("O lembrete mudou. Atualize a agenda e tente novamente.");
        }
    }

    private static LembreteDTO ParaDto(Lembrete l, bool pausados)
    {
        var tipo = l.ModuloDestino switch
        {
            ModuloDestino.Agua => "agua",
            ModuloDestino.Sono => "sono",
            ModuloDestino.Alimentacao => "alimentacao",
            _ => "personalizado"
        };
        return new(l.Id, tipo, l.Titulo, l.Mensagem, LembreteAgenda.Horarios(l).Select(LembreteAgenda.Formatar).ToArray(),
            LembreteAgenda.Dias(l), l.DataUnica, l.Ativo,
            !pausados && l.ProximoEnvioEmUtc is DateTime proximo
                ? HorarioBrasilia.Normalizar(DateTime.SpecifyKind(proximo, DateTimeKind.Utc)) : null);
    }
}
