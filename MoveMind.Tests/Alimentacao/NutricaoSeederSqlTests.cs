using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Nutricao;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using System.IO.Compression;
using System.Text.Json.Nodes;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

[Collection("AlimentacaoSqlServer")]
public class NutricaoSeederSqlTests
{
    private static string Connection => Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION") ?? "Server=(localdb)\\mssqllocaldb;Database=movemind_temp1;Trusted_Connection=True;TrustServerCertificate=True";
    private sealed class Interrupcao : SaveChangesInterceptor
    {
        public bool Falhou;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data, InterceptionResult<int> result, CancellationToken token = default)
        {
            if (!Falhou && data.Context!.ChangeTracker.Entries<ImportacaoLote>().Any(e => e.Entity.TotalRegistros == 2 && e.Entity.Status == StatusImportacaoLote.Processando))
            { Falhou = true; throw new IOException("Interrupcao simulada apos primeiro checkpoint."); }
            return ValueTask.FromResult(result);
        }
    }

    [SqlServerFact]
    public async Task SeederReconheceCargaPythonERetomaLoteInterrompidoSemDuplicar()
    {
        var cb = new SqlConnectionStringBuilder(Connection); Assert.Equal("movemind_temp1", cb.InitialCatalog);
        var falha = new Interrupcao(); var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection).AddInterceptors(falha).Options;
        await using var context = new ApplicationDbContext(options);
        var importer = new NutricaoImportacaoService(context, NullLogger<NutricaoImportacaoService>.Instance);
        var dataset = Path.Combine(AppContext.BaseDirectory, "Data/TBCA/alimentos_tbca.jsonl.gz");
        var total = await context.Alimentos.CountAsync(); var lotes = await context.ImportacoesLote.CountAsync();
        await importer.ImportarAsync(new() { Caminho = dataset }, 100);
        Assert.Equal(total, await context.Alimentos.CountAsync()); Assert.Equal(lotes, await context.ImportacoesLote.CountAsync());
        using var stream = new GZipStream(File.OpenRead(dataset), CompressionMode.Decompress); using var reader = new StreamReader(stream);
        var first = JsonNode.Parse((await reader.ReadLineAsync())!)!;
        var originalCode = first["codigo"]!.GetValue<string>(); var prefix = "QA_" + Guid.NewGuid().ToString("N")[..12];
        var path = Path.Combine(Path.GetTempPath(), prefix + ".jsonl");
        var nfAntes = await context.NutrientesFonte.Where(n => n.Fonte.Codigo == "TBCA").AsNoTracking().ToDictionaryAsync(n => n.Id, n => n.ImportacaoLoteId);
        var foodHashAntes = await context.AlimentosFonte.Where(a => a.CodigoExterno == originalCode).Select(a => a.HashOrigem).SingleAsync();
        first["codigo"] = prefix + "_1"; var line1 = first.ToJsonString(); first["codigo"] = prefix + "_2";
        await File.WriteAllTextAsync(path, line1 + "\n" + first.ToJsonString() + "\n");
        try
        {
            await Assert.ThrowsAsync<IOException>(() => importer.ImportarAsync(new() { Caminho = path }, 1));
            context.ChangeTracker.Clear(); var lote = await context.ImportacoesLote.SingleAsync(l => l.ArquivoNome == Path.GetFileName(path));
            Assert.Equal(1, lote.TotalRegistros); Assert.Equal(StatusImportacaoLote.ConcluidoComErro, lote.Status);
            Assert.Equal(1, await context.AlimentosFonte.CountAsync(a => a.CodigoExterno.StartsWith(prefix)));
            await importer.ImportarAsync(new() { Caminho = path }, 1);
            context.ChangeTracker.Clear(); lote = await context.ImportacoesLote.SingleAsync(l => l.Id == lote.Id);
            Assert.Equal(2, lote.TotalRegistros); Assert.Equal(2, lote.RegistrosCriados); Assert.Equal(0, lote.RegistrosComErro);
            var food = await context.AlimentosFonte.SingleAsync(a => a.CodigoExterno == prefix + "_1");
            var nutrientes = await context.AlimentosNutrientes.Where(n => n.AlimentoId == food.AlimentoId).ToArrayAsync();
            Assert.Equal(41, nutrientes.Length); Assert.Equal(4, nutrientes.Count(n => n.PossuiTrace));
            Assert.Equal(6.21m, (await context.AlimentosNutrientes.Include(n => n.Nutriente).SingleAsync(n => n.AlimentoId == food.AlimentoId && n.Nutriente.Codigo == "TBCA_GORDURAS_G")).QuantidadePor100g);
            await importer.ImportarAsync(new() { Caminho = path }, 1);
            Assert.Equal(2, await context.AlimentosFonte.CountAsync(a => a.CodigoExterno.StartsWith(prefix)));
            Assert.Equal(foodHashAntes, await context.AlimentosFonte.Where(a => a.CodigoExterno == originalCode).Select(a => a.HashOrigem).SingleAsync());
        }
        finally
        {
            context.ChangeTracker.Clear();
            // Limpeza somente dos registros identificados pelo UUID criado neste teste.
            var foods = await context.AlimentosFonte.Where(a => a.CodigoExterno.StartsWith(prefix)).ToArrayAsync(); var ids = foods.Select(a => a.AlimentoId).ToArray(); var sourceIds = foods.Select(a => a.Id).ToArray();
            await context.AlimentosNutrientesFonte.Where(n => sourceIds.Contains(n.AlimentoFonteId)).ExecuteDeleteAsync();
            await context.AlimentosNutrientes.Where(n => ids.Contains(n.AlimentoId)).ExecuteDeleteAsync();
            await context.CachesNutricionais.Where(c => c.AlimentoId != null && ids.Contains(c.AlimentoId.Value)).ExecuteDeleteAsync();
            await context.AlimentosFonte.Where(a => sourceIds.Contains(a.Id)).ExecuteDeleteAsync();
            await context.Alimentos.Where(a => ids.Contains(a.Id)).ExecuteDeleteAsync();
            foreach (var (id, loteId) in nfAntes) await context.NutrientesFonte.Where(n => n.Id == id).ExecuteUpdateAsync(s => s.SetProperty(n => n.ImportacaoLoteId, loteId));
            await context.ImportacoesLote.Where(l => l.ArquivoNome == Path.GetFileName(path)).ExecuteDeleteAsync();
            File.Delete(path);
        }
    }
}
