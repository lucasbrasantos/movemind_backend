using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service;

public sealed class MedicamentoService(ApplicationDbContext context, TimeProvider clock)
{
    private sealed record Rotina(HorarioMedicamentoDTO[] Horarios, int[] DiasSemana);
    private static readonly int[] TodosOsDias = [1, 2, 3, 4, 5, 6, 7];
    private IQueryable<Medicamento> Ativos(int usuarioId) =>
        context.Medicamentos.Where(m => m.UsuarioId == usuarioId && m.Ativo);

    public async Task<ServiceResult<AgendaMedicamentosDTO>> ListarAsync(int usuarioId, CancellationToken ct, bool incluirArquivados = false)
    {
        var pausados = await context.Usuarios.Where(u => u.Id == usuarioId)
            .Select(u => u.LembretesPausados).SingleAsync(ct);
        var linhas = await (from m in context.Medicamentos.AsNoTracking().Where(m =>
                m.UsuarioId == usuarioId && (incluirArquivados || m.Ativo))
            join l in context.Lembretes on m.Id equals l.MedicamentoId into agenda
            from l in agenda.DefaultIfEmpty()
            orderby m.Nome, m.Id
            select new { Medicamento = m, Lembrete = l })
            .ToArrayAsync(ct);
        var agora = clock.GetUtcNow().UtcDateTime;
        return ServiceResult<AgendaMedicamentosDTO>.Ok(new(pausados,
            linhas.Select(l => ParaDto(l.Medicamento, l.Lembrete, pausados, agora)).ToArray()));
    }

    private static MedicamentoDTO ParaDto(Medicamento m, Lembrete? lembrete, bool pausados, DateTime agora)
    {
        var horario = m.HorarioPadrao is TimeSpan hora ? LembreteAgenda.Formatar(TimeOnly.FromTimeSpan(hora)) : null;
        var rotina = m.RotinaJson is null
            ? new Rotina(horario is null ? [] : [new(horario, null)], TodosOsDias)
            : JsonSerializer.Deserialize<Rotina>(m.RotinaJson)!;
        var ativo = m.Ativo && lembrete?.Ativo == true;
        DateTime? proximoHorario = null;
        if (m.Ativo && m.HorarioPadrao is TimeSpan primeiraHora)
        {
            proximoHorario = LembreteAgenda.Proximo(new Lembrete
            {
                Horario = primeiraHora,
                HorariosAdicionais = string.Join(',', rotina.Horarios.Skip(1).Select(h => h.Hora)),
                DiasSemana = string.Join(',', rotina.DiasSemana)
            }, agora);
        }
        return new(m.Id, m.Nome, m.Dose, horario,
            !pausados && ativo && lembrete?.ProximoEnvioEmUtc is DateTime proximo
                ? HorarioBrasilia.Normalizar(DateTime.SpecifyKind(proximo, DateTimeKind.Utc)) : null,
            m.Observacoes, m.CriadoEmUtc is DateTime criado ? DateTime.SpecifyKind(criado, DateTimeKind.Utc) : null,
            m.Ativo, ativo, rotina.Horarios, rotina.DiasSemana,
            proximoHorario is DateTime seguinte ? HorarioBrasilia.Normalizar(seguinte) : null);
    }

    public async Task<ServiceResult> SalvarAsync(int usuarioId, int? id, SalvarMedicamentoDTO input, CancellationToken ct)
    {
        var nome = input.Nome?.Trim();
        var dose = input.Dose?.Trim();
        if (string.IsNullOrEmpty(nome) || nome.Length > 255 || string.IsNullOrEmpty(dose) || dose.Length > 128)
            return ServiceResult.ValidationError("Preencha o nome e a dose.");
        var descricao = input.Descricao?.Trim();
        if (descricao?.Length > 512) return ServiceResult.ValidationError("A descrição deve ter até 512 caracteres.");
        var horarios = input.Horarios ?? (input.Horario is string legado ? [new(legado, null)] : []);
        var dias = (input.DiasSemana ?? TodosOsDias).Distinct().Order().ToArray();
        var ativar = input.LembretesAtivos ?? input.Horario != null;
        if (dias.Length == 0 || dias.Any(dia => dia is < 1 or > 7))
            return ServiceResult.ValidationError("Escolha os dias da semana.");
        if (ativar && horarios.Length == 0)
            return ServiceResult.ValidationError("Adicione um horário para ativar os lembretes.");
        var ordenados = new SortedDictionary<TimeOnly, string?>();
        foreach (var slot in horarios)
        {
            if (slot is null || !LembreteAgenda.LerHorario(slot.Hora, out var hora) ||
                slot.Dose?.Length > 128 || !ordenados.TryAdd(hora, slot.Dose?.Trim()))
                return ServiceResult.ValidationError("Confira os horários e as doses. Use horários diferentes.");
        }
        var item = id.HasValue ? await Ativos(usuarioId).SingleOrDefaultAsync(m => m.Id == id, ct)
            : new Medicamento { UsuarioId = usuarioId, CriadoEmUtc = clock.GetUtcNow().UtcDateTime };
        if (item is null) return ServiceResult.NotFound("Medicamento não encontrado.");
        if (!id.HasValue) context.Medicamentos.Add(item);
        item.Nome = nome;
        item.Dose = dose;
        item.Observacoes = string.IsNullOrEmpty(descricao) ? null : descricao;
        item.Frequencia = string.Join(',', dias);
        item.HorarioPadrao = ordenados.Count == 0 ? null : ordenados.Keys.First().ToTimeSpan();
        item.RotinaJson = JsonSerializer.Serialize(new Rotina(
            ordenados.Select(h => new HorarioMedicamentoDTO(LembreteAgenda.Formatar(h.Key),
                string.IsNullOrEmpty(h.Value) ? null : h.Value)).ToArray(), dias));

        var lembrete = id.HasValue ? await BuscarLembreteAsync(usuarioId, id.Value, ct) : null;
        if (ativar)
        {
            if (lembrete is null)
            {
                lembrete = new Lembrete { UsuarioId = usuarioId, Medicamento = item };
                context.Lembretes.Add(lembrete);
            }
            lembrete.ModuloDestino = ModuloDestino.Medicamento;
            lembrete.Titulo = "Lembrete de medicamento";
            lembrete.Mensagem = "Abra o MoveMind para consultar seus medicamentos.";
            lembrete.Recorrencia = RecorrenciaLembrete.Recorrente;
            lembrete.DiasSemana = string.Join(',', dias);
            lembrete.Horario = ordenados.Keys.First().ToTimeSpan();
            lembrete.HorariosAdicionais = string.Join(',', ordenados.Keys.Skip(1).Select(LembreteAgenda.Formatar));
            lembrete.Ativo = true;
            lembrete.ProximoEnvioEmUtc = LembreteAgenda.Proximo(lembrete, clock.GetUtcNow().UtcDateTime);
            lembrete.VersaoAgenda = Guid.NewGuid();
        }
        else if (lembrete is not null) Desativar(lembrete);
        return await ConfirmarAsync(ct);
    }

    public async Task<ServiceResult> ArquivarAsync(int usuarioId, int id, CancellationToken ct)
    {
        var item = await Ativos(usuarioId).SingleOrDefaultAsync(m => m.Id == id, ct);
        if (item is null) return ServiceResult.NoContent();
        item.Ativo = false;
        var lembrete = await BuscarLembreteAsync(usuarioId, id, ct);
        if (lembrete is not null) Desativar(lembrete);
        return await ConfirmarAsync(ct);
    }

    private Task<Lembrete?> BuscarLembreteAsync(int usuarioId, int id, CancellationToken ct) =>
        context.Lembretes.SingleOrDefaultAsync(l => l.UsuarioId == usuarioId && l.MedicamentoId == id, ct);

    private static void Desativar(Lembrete lembrete)
    {
        lembrete.Ativo = false;
        lembrete.ProximoEnvioEmUtc = null;
        lembrete.VersaoAgenda = Guid.NewGuid();
    }

    private async Task<ServiceResult> ConfirmarAsync(CancellationToken ct)
    {
        try { await context.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return ServiceResult.Conflict("A agenda mudou. Atualize e tente novamente."); }
        return ServiceResult.NoContent();
    }
}
