using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service;

public sealed class PushService(ApplicationDbContext context, IEnvioPush envio, TimeProvider clock)
{
    private static readonly Regex FidValido = new(@"\A[A-Za-z0-9_-]{16,128}\z", RegexOptions.CultureInvariant);

    public async Task<ServiceResult> RegistrarAsync(int usuarioId, RegistrarInstalacaoPushDTO request, CancellationToken ct)
    {
        if (request.InstalacaoId == Guid.Empty || request.Fid is null || !FidValido.IsMatch(request.Fid))
            return ServiceResult.ValidationError("Identificação do aparelho inválida.");

        if (await context.InstalacoesPush.AnyAsync(i => i.Fid == request.Fid && i.Id != request.InstalacaoId, ct))
            return ServiceResult.Conflict("Esse registro do Firebase já pertence a outra instalação.");

        var instalacao = await context.InstalacoesPush.FindAsync([request.InstalacaoId], ct);
        if (instalacao is null)
        {
            instalacao = new InstalacaoPush { Id = request.InstalacaoId };
            context.InstalacoesPush.Add(instalacao);
        }

        // O identificador local aleatório é mantido no armazenamento seguro.
        // O dono é sempre o JWT atual, inclusive quando a mesma instalação troca de conta.
        instalacao.UsuarioId = usuarioId;
        instalacao.Fid = request.Fid;
        instalacao.Ativa = true;
        instalacao.AtualizadaEmUtc = clock.GetUtcNow().UtcDateTime;
        return await SalvarAsync(instalacao, ct);
    }

    public async Task<ServiceResult> RemoverAsync(int usuarioId, Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty) return ServiceResult.ValidationError("Identificação do aparelho inválida.");
        var instalacao = await context.InstalacoesPush
            .SingleOrDefaultAsync(i => i.Id == id && i.UsuarioId == usuarioId && i.Ativa, ct);
        if (instalacao is null) return ServiceResult.NoContent();
        instalacao.Ativa = false;
        instalacao.AtualizadaEmUtc = clock.GetUtcNow().UtcDateTime;
        return await SalvarAsync(instalacao, ct);
    }

    public async Task<ServiceResult<ResultadoEnvioPushDTO>> EnviarAsync(int usuarioId, TipoAvisoPush tipo, CancellationToken ct)
    {
        var (tipoPush, titulo, mensagem) = tipo switch
        {
            TipoAvisoPush.LembreteAgua => ("water_reminder", "Hora de cuidar da hidratação", "Abra o MoveMind para registrar água."),
            TipoAvisoPush.LembreteSono => ("sleep_reminder", "Um lembrete para o seu sono", "Abra o MoveMind para registrar seu descanso."),
            TipoAvisoPush.Teste => ("push_test", "MoveMind", "Este é um teste de notificação."),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };
        return await EnviarAsync(usuarioId, tipoPush, titulo, mensagem, null, tipo == TipoAvisoPush.Teste, ct);
    }

    public Task<ServiceResult<ResultadoEnvioPushDTO>> EnviarLembreteAsync(Lembrete lembrete, CancellationToken ct)
    {
        var tipo = lembrete.ModuloDestino switch
        {
            ModuloDestino.Agua => "water_reminder",
            ModuloDestino.Sono => "sleep_reminder",
            ModuloDestino.Alimentacao => "food_reminder",
            ModuloDestino.Medicamento => "medication_reminder",
            _ => "custom_reminder"
        };
        return EnviarAsync(lembrete.UsuarioId, tipo, lembrete.Titulo,
            lembrete.Mensagem ?? "Você tem um lembrete programado.", lembrete.Id, false, ct);
    }

    private async Task<ServiceResult<ResultadoEnvioPushDTO>> EnviarAsync(
        int usuarioId, string tipoPush, string titulo, string mensagem, int? lembreteId, bool teste, CancellationToken ct)
    {
        var consulta = context.InstalacoesPush
            .Where(i => i.UsuarioId == usuarioId && i.Ativa && i.Usuario.Ativo)
            .OrderByDescending(i => i.AtualizadaEmUtc).ThenBy(i => i.Id);
        var instalacoes = teste ? await consulta.Take(1).ToArrayAsync(ct) : await consulta.ToArrayAsync(ct);
        if (instalacoes.Length == 0)
            return ServiceResult<ResultadoEnvioPushDTO>.NotFound(
                "Ative as notificações no Android antes de enviar.", code: "push_no_installation");

        var notificacao = new Notificacao
        {
            UsuarioId = usuarioId,
            LembreteId = lembreteId,
            Canal = CanalNotificacao.Push,
            Status = StatusNotificacao.Agendada,
            TipoPush = tipoPush,
            Titulo = titulo,
            Mensagem = mensagem,
            DataHoraEnvio = clock.GetUtcNow().UtcDateTime
        };
        context.Notificacoes.Add(notificacao);
        await context.SaveChangesAsync(ct);
        var aviso = ParaDto(notificacao);

        var aceitos = 0;
        foreach (var instalacao in instalacoes)
        {
            var resultado = await envio.EnviarAsync(instalacao.Fid, usuarioId, aviso, ct);
            if (resultado == StatusEnvioPush.Aceito)
            {
                aceitos++;
                if (aceitos == 1)
                {
                    notificacao.Status = StatusNotificacao.Enviada;
                    // O FCM já aceitou o aviso. Preserve o histórico mesmo se o cliente encerrar a requisição.
                    await context.SaveChangesAsync(CancellationToken.None);
                }
            }
            if (resultado == StatusEnvioPush.InstalacaoInvalida)
            {
                instalacao.Ativa = false;
                instalacao.AtualizadaEmUtc = clock.GetUtcNow().UtcDateTime;
                await SalvarAsync(instalacao, ct);
            }
        }
        if (aceitos == 0)
        {
            notificacao.Status = StatusNotificacao.Falhou;
            await context.SaveChangesAsync(ct);
            return ServiceResult<ResultadoEnvioPushDTO>.Error(
                "O Firebase não aceitou o aviso. Confira o registro do aparelho e tente novamente.", statusCode: 503);
        }

        return ServiceResult<ResultadoEnvioPushDTO>.Ok(
            new(aceitos, instalacoes.Length - aceitos), "Aviso aceito pelo Firebase.");
    }

    public async Task<ServiceResult<CaixaPushDTO>> ListarAsync(int usuarioId, int? antesDe, CancellationToken ct)
    {
        const int tamanho = 30;
        if (antesDe is <= 0)
            return ServiceResult<CaixaPushDTO>.ValidationError("Página de notificações inválida.");
        var caixa = Recebidas(usuarioId).AsNoTracking();
        var naoLidas = await caixa.CountAsync(n => n.LidaEm == null && n.Status != StatusNotificacao.Lida, ct);
        var pagina = antesDe is int cursor ? caixa.Where(n => n.Id < cursor) : caixa;
        var itens = await pagina.OrderByDescending(n => n.Id).Take(tamanho + 1).ToArrayAsync(ct);
        return ServiceResult<CaixaPushDTO>.Ok(new(
            itens.Take(tamanho).Select(ParaDto).ToArray(), naoLidas,
            itens.Length > tamanho ? itens[tamanho - 1].Id : null));
    }

    public async Task<ServiceResult> MarcarLidaAsync(int usuarioId, int id, CancellationToken ct)
    {
        // Um toque no banner pode chegar instantes antes da confirmação do envio pelo FCM.
        var item = await context.Notificacoes.SingleOrDefaultAsync(n =>
            n.Id == id && n.UsuarioId == usuarioId && n.Canal == CanalNotificacao.Push &&
            n.ArquivadaEm == null && n.Status != StatusNotificacao.Falhou, ct);
        if (item is null) return ServiceResult.NotFound("Notificação não encontrada.");
        item.LidaEm ??= clock.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    public async Task<ServiceResult> AtualizarCaixaAsync(int usuarioId, int ateId, bool arquivarLidas, CancellationToken ct)
    {
        if (ateId <= 0) return ServiceResult.ValidationError("Informe até qual notificação aplicar a ação.");
        var caixa = Recebidas(usuarioId).Where(n => n.Id <= ateId);
        var itens = await (arquivarLidas
            ? caixa.Where(n => n.LidaEm != null || n.Status == StatusNotificacao.Lida)
            : caixa.Where(n => n.LidaEm == null && n.Status != StatusNotificacao.Lida)).ToArrayAsync(ct);
        var agora = clock.GetUtcNow().UtcDateTime;
        foreach (var item in itens)
        {
            if (arquivarLidas) item.ArquivadaEm = agora;
            else item.LidaEm = agora;
        }
        await context.SaveChangesAsync(ct);
        return ServiceResult.NoContent();
    }

    private IQueryable<Notificacao> Recebidas(int usuarioId) => context.Notificacoes.Where(n =>
        n.UsuarioId == usuarioId && n.Canal == CanalNotificacao.Push && n.ArquivadaEm == null &&
        (n.Status == StatusNotificacao.Enviada || n.Status == StatusNotificacao.Lida));

    private static NotificacaoPushDTO ParaDto(Notificacao n) => new(
        n.Id, n.TipoPush, n.Titulo, n.Mensagem, DateTime.SpecifyKind(n.DataHoraEnvio, DateTimeKind.Utc),
        (n.LidaEm ?? (n.Status == StatusNotificacao.Lida ? n.DataHoraEnvio : (DateTime?)null)) is DateTime lida
            ? DateTime.SpecifyKind(lida, DateTimeKind.Utc) : null);

    private async Task<ServiceResult> SalvarAsync(InstalacaoPush instalacao, CancellationToken ct)
    {
        try
        {
            await context.SaveChangesAsync(ct);
            return ServiceResult.NoContent();
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException ||
            ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            context.Entry(instalacao).State = EntityState.Detached;
            return ServiceResult.Conflict("O registro do aparelho mudou. Atualize e tente novamente.");
        }
    }
}
