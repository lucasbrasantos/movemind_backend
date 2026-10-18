using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Nutricao;
using MoveMind.Util.Helpers;

namespace MoveMind.DAO.Service;

public class AlimentoIndiceBuscaService(ApplicationDbContext context, ILogger<AlimentoIndiceBuscaService> logger)
{
    public static AlimentoTermoBusca[] CriarTermos(Alimento alimento)
    {
        var nome = BuscaAlimento.Termos(alimento.Nome).Concat(BuscaAlimento.Identidade(alimento.Nome)).Distinct().ToArray();
        var descricao = BuscaAlimento.Termos(alimento.Descricao);
        var filtros = BuscaAlimento.Filtros($"{alimento.Nome} {alimento.Descricao}");
        return nome.Select(t => (Tipo: (byte)1, Termo: t))
            .Concat(descricao.Select(t => (Tipo: (byte)2, Termo: t)))
            .Concat(descricao.Concat(nome).Where(BuscaAlimento.Preparos.Contains).Concat(filtros).Select(t => (Tipo: (byte)3, Termo: t)))
            .Distinct().Select(t => new AlimentoTermoBusca { AlimentoId = alimento.Id, Tipo = t.Tipo, Termo = t.Termo }).ToArray();
    }

    // O chamador mantem a transacao: alimento, termos e checkpoint sao confirmados juntos.
    public static async Task AtualizarLoteAsync(ApplicationDbContext context, Alimento[] alimentos, CancellationToken token = default)
    {
        var ids = alimentos.Select(a => a.Id).Distinct().ToArray();
        if (ids.Length == 0) return;
        var antigos = await context.AlimentosTermosBusca.Where(t => ids.Contains(t.AlimentoId)).ToArrayAsync(token);
        var novos = alimentos.SelectMany(CriarTermos).ToDictionary(t => (t.AlimentoId, t.Tipo, t.Termo));
        foreach (var antigo in antigos)
            if (!novos.Remove((antigo.AlimentoId, antigo.Tipo, antigo.Termo))) context.AlimentosTermosBusca.Remove(antigo);
        context.AlimentosTermosBusca.AddRange(novos.Values);
        foreach (var alimento in alimentos) alimento.VersaoIndiceBusca = BuscaAlimento.Versao;
        await context.SaveChangesAsync(token);
    }

    // Independente do toggle do dataset: tambem atualiza bancos populados pelo Python.
    // Cada commit e um checkpoint; uma interrupcao repete no maximo o lote em andamento.
    public async Task InicializarAsync(CancellationToken token = default)
    {
        await context.Database.OpenConnectionAsync(token);
        var connection = (SqlConnection)context.Database.GetDbConnection(); var bloqueado = false;
        try
        {
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "DECLARE @r int; EXEC @r=sp_getapplock @Resource=N'MoveMind.NutricaoSeeder', @LockMode='Exclusive', @LockOwner='Session', @LockTimeout=60000; SELECT @r;";
                cmd.CommandTimeout = 70;
                if (Convert.ToInt32(await cmd.ExecuteScalarAsync(token)) < 0) throw new InvalidOperationException("Indice nutricional ocupado por outra instancia.");
                bloqueado = true;
            }
            while (true)
            {
                context.ChangeTracker.Clear();
                await using var tx = await context.Database.BeginTransactionAsync(token);
                var lote = await context.Alimentos.Where(a => a.VersaoIndiceBusca < BuscaAlimento.Versao)
                    .OrderBy(a => a.Id).Take(250).ToArrayAsync(token);
                if (lote.Length == 0) { await tx.CommitAsync(token); break; }
                await AtualizarLoteAsync(context, lote, token);
                await tx.CommitAsync(token);
                logger.LogInformation("Indice nutricional v{Versao}: lote concluido ate alimento {AlimentoId}", BuscaAlimento.Versao, lote[^1].Id);
            }
        }
        finally
        {
            if (bloqueado && connection.State == System.Data.ConnectionState.Open)
            {
                using var cmd = connection.CreateCommand();
                cmd.CommandText = "EXEC sp_releaseapplock @Resource=N'MoveMind.NutricaoSeeder', @LockOwner='Session';";
                await cmd.ExecuteNonQueryAsync(CancellationToken.None);
            }
            await context.Database.CloseConnectionAsync();
        }
    }
}
