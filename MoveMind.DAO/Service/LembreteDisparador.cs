using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;

namespace MoveMind.DAO.Service;

public sealed class LembreteDisparador(ApplicationDbContext context, PushService push, TimeProvider clock)
{
    public async Task ProcessarAsync(CancellationToken ct)
    {
        var agora = clock.GetUtcNow().UtcDateTime;
        var agenda = context.Lembretes.Where(l => l.Ativo && l.ExcluidoEmUtc == null &&
            l.Usuario.Ativo && !l.Usuario.LembretesPausados);
        var pendentes = await agenda.AsNoTracking().Where(l => l.ProximoEnvioEmUtc <= agora)
            .OrderBy(l => l.ProximoEnvioEmUtc).ThenBy(l => l.Id).Take(40).ToArrayAsync(ct);

        foreach (var lembrete in pendentes)
        {
            agora = clock.GetUtcNow().UtcDateTime;
            var proximo = LembreteAgenda.Proximo(lembrete, agora);
            var continuaAtivo = proximo.HasValue;
            var versao = Guid.NewGuid();
            // Uma instância só envia se conseguir avançar a agenda que leu.
            var reservado = await agenda.Where(l => l.Id == lembrete.Id && l.VersaoAgenda == lembrete.VersaoAgenda)
                .ExecuteUpdateAsync(updates => updates
                    .SetProperty(l => l.ProximoEnvioEmUtc, proximo)
                    .SetProperty(l => l.Ativo, continuaAtivo)
                    .SetProperty(l => l.VersaoAgenda, versao), ct);
            if (reservado == 1 && lembrete.ProximoEnvioEmUtc >= agora.AddMinutes(-5))
                await push.EnviarLembreteAsync(lembrete, ct);
        }
    }
}
