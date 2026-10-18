using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MoveMind.DAO.Data;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using MoveMind.Util.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using MoveMind.DAO.Entities.Nutricao;
using System.Data.Common;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class NutricaoV21Tests
{
    [Theory]
    [InlineData("Clara")]
    [InlineData("Gema")]
    public async Task ParteDoOvoInformadaNaFormaParticipaDaCompatibilidade(string parte)
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var fonte = await f.Context.Fontes.SingleAsync(); var lote = await f.Context.ImportacoesLote.SingleAsync();
        foreach (var forma in new[] { "inteiro", "clara", "gema" })
            f.Context.AlimentosFonte.Add(new AlimentoFonte { Fonte = fonte, ImportacaoLote = lote,
                CodigoExterno = forma, HashOrigem = forma, PayloadBruto = "{}",
                Alimento = new Alimento { Nome = "Ovo", Descricao = $"Ovo, {forma}, cozido" } });
        await f.Context.SaveChangesAsync(); await f.Indexar();
        var item = new AlimentoImagem2 { Nome = "Ovo", Forma = parte, Preparo = "Cozido" };
        Assert.Contains(parte.ToLowerInvariant(), Assert.Single((await f.Catalogo.SugerirEmLoteAsync2([item], 15))[item.ItemId]).Descricao);
    }

    [Theory]
    [InlineData("Sal", "sal")]
    [InlineData("Açúcar", "acucar")]
    [InlineData("Óleo de soja", "oleo")]
    public void QualificadorNaoApagaIdentidadeDoProprioAlimento(string nome, string principal)
    {
        Assert.Contains(principal, BuscaAlimento.Identidade(nome));
        Assert.Equal(new[] { "arroz" }, BuscaAlimento.Identidade("Arroz cozido, sem sal, com oleo e sem acucar"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AlimentoBaseOpcionalVazioUsaNomeIdentificado(string? alimentoBase)
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var item = new AlimentoImagem2 { Nome = "Abacate", AlimentoBase = alimentoBase };
        Assert.Equal(1, Assert.Single((await f.Catalogo.SugerirEmLoteAsync2([item], 15))[item.ItemId]).Id);
    }

    [Theory]
    [InlineData(true, true, true, "TBCA")]
    [InlineData(false, true, true, "EstimarIA")]
    [InlineData(false, false, false, "RevisaoNecessaria")]
    [InlineData(false, true, false, "RevisaoNecessaria")]
    public void EvidenciasDeterminamAsTresSaidasSemDependerDaConfianca(bool adequado, bool identidade, bool composicao, string expected)
    {
        var alimento = new AlimentoImagem2 { Nome = "Arroz", Preparo = "Cozido" };
        var evidencia = new DecisaoCorrelacaoImagem2 { CandidatoAdequado = adequado, IdentidadeSuficiente = identidade,
            ComposicaoSuficienteParaEstimar = composicao, Confianca = .99m, CodigoMotivo = "SEM_EQUIVALENTE_ADEQUADO" };
        Assert.Equal(expected, AnaliseRefeicaoService.Decidir21(alimento, evidencia, new() { Id = 1, Nome = "Arroz", Descricao = "Arroz, cozido" }));
    }

    [Theory]
    [InlineData("Torta", "Torta com pao, tomate e queijo")]
    [InlineData("Pao", "Pao torrado simples")]
    [InlineData("Torrada", "Torrada simples")]
    public void TorradaComCoberturaNaoAceitaIngredienteIsoladoNemTorta(string nome, string descricao)
    {
        var item = new AlimentoImagem2 { Nome = "Torrada com tomate e queijo", AlimentoBase = "Pao", Forma = "Torrada", Preparo = "Tostado",
            IngredientesVisiveis = ["Tomate", "Queijo"] };
        var candidato = new AlimentoSugestaoDTO { Nome = nome, Descricao = descricao };
        Assert.False(AlimentoService.Compativel21(item, candidato));
        Assert.Equal("EstimarIA", AnaliseRefeicaoService.Decidir21(item, new() { CandidatoAdequado = true,
            IdentidadeSuficiente = true, ComposicaoSuficienteParaEstimar = true }, candidato));
    }

    [Fact]
    public async Task IndiceDesatualizadoNaoViraAusenciaNemVarreduraDeFallback()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var alimento = await f.Context.Alimentos.SingleAsync(); alimento.VersaoIndiceBusca = 0; await f.Context.SaveChangesAsync();
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => f.Catalogo.SugerirAsync2("Abacate", null));
        Assert.Equal("INDICE_CATALOGO_INDISPONIVEL", ex.Codigo); Assert.True(ex.Recuperavel);
        Assert.Equal(503, (await f.Catalogo.ListarAsync(new() { Busca = "abacate" })).StatusCode);
        await f.Indexar();
        Assert.Single(await f.Catalogo.SugerirAsync2("abacate", null));
        Assert.Empty(await f.Catalogo.SugerirAsync2("inexistentezz", null));
    }

    [Fact]
    public async Task LoteDeduplicaIdsERejeitaInativosSemPerderTracosOuPrecisao()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var lote = await f.Catalogo.ObterEmLoteAsync([1, 1, 987654]);
        Assert.Single(lote); Assert.Equal(6.21m, lote[1].Nutrientes.Single(n => n.Codigo == "TBCA_GORDURAS_G").QuantidadePor100g);
        Assert.True(lote[1].Nutrientes.Single(n => n.Codigo == "TBCA_SODIO_MG").PossuiTrace);
        Assert.Null(lote[1].Nutrientes.Single(n => n.Codigo == "TBCA_SODIO_MG").QuantidadePor100g);
        var alimento = await f.Context.Alimentos.SingleAsync(); alimento.Ativo = false; await f.Context.SaveChangesAsync();
        Assert.Empty(await f.Catalogo.ObterEmLoteAsync([1]));
    }

    [Fact]
    public async Task IndexacaoRepeteSemDuplicarEAtualizaTermosModificados()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var antes = await f.Context.AlimentosTermosBusca.CountAsync();
        await f.Indexar(); Assert.Equal(antes, await f.Context.AlimentosTermosBusca.CountAsync());
        var alimento = await f.Context.Alimentos.SingleAsync(); alimento.Nome = "Macaxeira"; alimento.Descricao = "Mandioca, cozida";
        await f.Context.SaveChangesAsync(); await f.Indexar();
        Assert.Empty(await f.Catalogo.SugerirAsync2("abacate", null));
        Assert.Single(await f.Catalogo.SugerirAsync2("aipim", "cozido"));
        Assert.DoesNotContain(await f.Context.AlimentosTermosBusca.ToArrayAsync(), t => t.Termo == "abacate");
    }

    [Fact]
    public async Task LeituraPreservaTotaisHistoricosENaoDependeDoCatalogoAtual()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var r = await f.Refeicoes.CriarAsync(1, new() { IdRequisicao = Guid.NewGuid(), Descricao = "Prato", Itens = [new() { AlimentoId = 1, Gramas = 150 }] });
        Assert.True(r.Success);
        var alimento = await f.Context.Alimentos.SingleAsync(); alimento.Ativo = false;
        var gordura = await f.Context.AlimentosNutrientes.SingleAsync(n => n.Nutriente.Codigo == "TBCA_GORDURAS_G"); gordura.QuantidadePor100g = 99;
        await f.Context.SaveChangesAsync(); f.Context.ChangeTracker.Clear();
        var read = (await f.Refeicoes.ObterAsync(1, r.Data!.Id)).Data!;
        Assert.Equal(9.315m, read.Itens[0].Nutrientes.Single(n => n.Codigo == "TBCA_GORDURAS_G").Quantidade);
        var edit = await f.Refeicoes.AtualizarAsync(1, read.Id, new() { Versao = read.Versao, Descricao = "Prato",
            Itens = [new() { Id = read.Itens[0].Id, AlimentoId = 1, Gramas = 200 }] });
        Assert.True(edit.Success); Assert.Equal(12.42m, edit.Data!.Itens[0].Nutrientes.Single(n => n.Codigo == "TBCA_GORDURAS_G").Quantidade);
    }
}

[Collection("AlimentacaoSqlServer")]
public class NutricaoV21SqlTests
{
    [SqlServerFact]
    public async Task OvoInteiroNaoSomeQuandoClaraTemIdAnteriorAoLimiteSql()
    {
        var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION")!;
        await using var ctx = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
        Assert.Equal("movemind_temp1", ctx.Database.GetDbConnection().Database);
        await using var tx = await ctx.Database.BeginTransactionAsync();
        var fonte = await ctx.Fontes.SingleAsync(f => f.Codigo == "TBCA" && f.Ativo);
        var lote = await ctx.ImportacoesLote.FirstAsync(l => l.FonteId == fonte.Id);
        var termo = "qa" + Guid.NewGuid().ToString("N");
        var foods = new[] { "clara", "gema", "inteiro" }.Select(parte => new Alimento
            { Nome = termo + " Ovo", Descricao = $"Ovo, {parte}, cozido" }).ToArray();
        for (var i = 0; i < foods.Length; i++)
            ctx.AlimentosFonte.Add(new AlimentoFonte { Fonte = fonte, ImportacaoLote = lote, Alimento = foods[i],
                CodigoExterno = termo + i, HashOrigem = termo + i, PayloadBruto = "{}" });
        await ctx.SaveChangesAsync(); await AlimentoIndiceBuscaService.AtualizarLoteAsync(ctx, foods);
        var item = Guid.NewGuid();
        var entries = new[] { (termo, true), ("ovo", false), ("cozido", false) };
        var rows = await ctx.Database.SqlQueryRaw<AlimentoService.CandidatoBuscaRow>(AlimentoService.SqlCandidatos21,
            new Microsoft.Data.SqlClient.SqlParameter("@entradas", System.Data.SqlDbType.NVarChar, -1)
                { Value = System.Text.Json.JsonSerializer.Serialize(entries.Select(e => new { itemId = item, termo = e.Item1, principal = e.Item2 })) },
            new Microsoft.Data.SqlClient.SqlParameter("@versao", BuscaAlimento.Versao),
            new Microsoft.Data.SqlClient.SqlParameter("@limite", 1)).ToArrayAsync();
        Assert.Equal(foods[2].Id, Assert.Single(rows).Id);
        await tx.RollbackAsync();
    }

    private sealed class FalharConsulta(bool nutrientes) : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data,
            InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        {
            if (command.CommandText.Contains(nutrientes ? "FROM [AlimentoNutriente]" : "CREATE TABLE #termos"))
                command.CommandText = "THROW 51023, 'Falha SQL controlada da fixture', 1;";
            return ValueTask.FromResult(result);
        }
    }

    [SqlServerFact]
    public async Task FalhaSqlNosCandidatosOuNutrientesNaoViraAusenciaDeAlimento()
    {
        foreach (var nutrientes in new[] { false, true })
        {
            var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION")!;
            await using var ctx = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection)
                .AddInterceptors(new FalharConsulta(nutrientes)).Options);
            Assert.Equal("movemind_temp1", ctx.Database.GetDbConnection().Database);
            var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new AlimentoService(ctx).SugerirAsync2("Arroz", "Cozido"));
            Assert.Equal("CATALOGO_CONSULTA_FALHOU", ex.Codigo); Assert.True(ex.Recuperavel);
        }
    }

    [SqlServerFact]
    public async Task BuscaSqlFiltraFormaPreparoQualificadorEInativosAntesDoLimitePorItem()
    {
        var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION")!;
        await using var ctx = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
        Assert.Equal("movemind_temp1", ctx.Database.GetDbConnection().Database);
        await using var tx = await ctx.Database.BeginTransactionAsync();
        var fonte = await ctx.Fontes.SingleAsync(f => f.Codigo == "TBCA" && f.Ativo);
        var lote = await ctx.ImportacoesLote.FirstAsync(l => l.FonteId == fonte.Id);
        var termo = "qa" + Guid.NewGuid().ToString("N");
        var foods = new[] {
            new Alimento { Nome = termo + " Arroz", Descricao = "Arroz cozido sem sal" },
            new Alimento { Nome = termo + " Arroz", Descricao = "Arroz cozido com sal" },
            new Alimento { Nome = termo + " Arroz", Descricao = "Arroz cru" },
            new Alimento { Nome = termo + " Farinha de arroz", Descricao = "Farinha de arroz cozida sem sal" },
            new Alimento { Nome = termo + " Arroz", Descricao = "Arroz cozido sem sal", Ativo = false },
            new Alimento { Nome = termo + " Arroz", Descricao = "Arroz cozido sem sal" }
        };
        for (var i = 0; i < foods.Length; i++)
            ctx.AlimentosFonte.Add(new AlimentoFonte { Fonte = fonte, ImportacaoLote = lote, Alimento = foods[i],
                CodigoExterno = termo + i, HashOrigem = termo + i, PayloadBruto = "{}", Ativo = i != 5 });
        await ctx.SaveChangesAsync();
        await AlimentoIndiceBuscaService.AtualizarLoteAsync(ctx, foods);
        var cozido = Guid.NewGuid(); var cru = Guid.NewGuid();
        var entries = new[] { (cozido, termo, true), (cozido, "arroz", false), (cozido, "cozido", false),
            (cozido, "sem sal", false), (cru, termo, true), (cru, "cru", false) };
        var rows = await ctx.Database.SqlQueryRaw<AlimentoService.CandidatoBuscaRow>(AlimentoService.SqlCandidatos21,
            new Microsoft.Data.SqlClient.SqlParameter("@entradas", System.Data.SqlDbType.NVarChar, -1)
                { Value = System.Text.Json.JsonSerializer.Serialize(entries.Select(e => new { itemId = e.Item1, termo = e.Item2, principal = e.Item3 })) },
            new Microsoft.Data.SqlClient.SqlParameter("@versao", BuscaAlimento.Versao),
            new Microsoft.Data.SqlClient.SqlParameter("@limite", 1)).ToArrayAsync();
        Assert.Equal(foods[0].Id, Assert.Single(rows, r => r.ItemId == cozido).Id);
        Assert.Equal(foods[2].Id, Assert.Single(rows, r => r.ItemId == cru).Id);
        await tx.RollbackAsync();
    }

    private sealed class InterromperUltimo(string prefix) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default)
        {
            var novos = data.Context!.ChangeTracker.Entries<Alimento>().Where(e => e.Entity.Nome.StartsWith(prefix) && e.Entity.VersaoIndiceBusca == BuscaAlimento.Versao).ToArray();
            if (novos.Length == 1) throw new IOException("Interrupcao controlada do segundo lote do indice.");
            return ValueTask.FromResult(result);
        }
    }

    [SqlServerFact]
    public async Task IndiceRetomaCheckpointIndependenteDoSeederSemDuplicarTermos()
    {
        var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION")!;
        await using var ctx = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
        Assert.Equal("movemind_temp1", ctx.Database.GetDbConnection().Database);
        var prefix = "QA_INDICE_" + Guid.NewGuid().ToString("N");
        var foods = Enumerable.Range(0, 251).Select(i => new Alimento { Nome = prefix + "_" + i, Descricao = "Mandioca, cozida, sem sal" }).ToArray();
        ctx.Alimentos.AddRange(foods); await ctx.SaveChangesAsync();
        try
        {
            await using var interrupted = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).AddInterceptors(new InterromperUltimo(prefix)).Options);
            await Assert.ThrowsAsync<IOException>(() => new AlimentoIndiceBuscaService(interrupted, NullLogger<AlimentoIndiceBuscaService>.Instance).InicializarAsync());
            Assert.Equal(250, await ctx.Alimentos.AsNoTracking().CountAsync(a => a.Nome.StartsWith(prefix) && a.VersaoIndiceBusca == BuscaAlimento.Versao));
            await new AlimentoIndiceBuscaService(ctx, NullLogger<AlimentoIndiceBuscaService>.Instance).InicializarAsync();
            Assert.Equal(251, await ctx.Alimentos.CountAsync(a => a.Nome.StartsWith(prefix) && a.VersaoIndiceBusca == BuscaAlimento.Versao));
            var terms = await ctx.AlimentosTermosBusca.CountAsync(t => t.Alimento.Nome.StartsWith(prefix));
            await new AlimentoIndiceBuscaService(ctx, NullLogger<AlimentoIndiceBuscaService>.Instance).InicializarAsync();
            Assert.Equal(terms, await ctx.AlimentosTermosBusca.CountAsync(t => t.Alimento.Nome.StartsWith(prefix)));
        }
        finally { ctx.ChangeTracker.Clear(); await ctx.Alimentos.Where(a => a.Nome.StartsWith(prefix)).ExecuteDeleteAsync(); }
    }

    private sealed class Contador : DbCommandInterceptor
    {
        public readonly List<string> Queries = [];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        { Queries.Add(command.CommandText); return ValueTask.FromResult(result); }
    }

    [SqlServerFact]
    public async Task PreviaDeTrintaItensUsaTresSelectsEBuscaEmLotePermaneceLimitada()
    {
        var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION")!; var count = new Contador();
        await using var ctx = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).AddInterceptors(count).Options);
        Assert.Equal("movemind_temp1", ctx.Database.GetDbConnection().Database);
        var usuario = await ctx.Usuarios.Where(u => u.Ativo).Select(u => u.Id).FirstAsync();
        var ids = await ctx.Alimentos.Where(a => a.Ativo).OrderBy(a => a.Id).Select(a => a.Id).Take(30).ToArrayAsync();
        var foods = new AlimentoService(ctx); var service = new RegistroRefeicaoService(ctx, foods, new AlimentacaoTests.Storage());
        foreach (var n in new[] { 1, 6, 30 })
        {
            count.Queries.Clear();
            var response = await service.PreviaAsync(usuario, new() { Descricao = "Previa sem gravacao",
                Itens = ids.Take(n).Select(i => new RefeicaoItemRequestDTO { AlimentoId = i, Gramas = 100 }).ToArray() });
            Assert.True(response.Success); Assert.Equal(n, response.Data!.Itens.Length); Assert.Equal(3, count.Queries.Count);
        }
        count.Queries.Clear(); var requests = new[] { new AlimentoImagem2 { Nome = "Arroz", Preparo = "Cozido" }, new AlimentoImagem2 { Nome = "Feijao", Preparo = "Cozido" } };
        var candidates = await foods.SugerirEmLoteAsync2(requests, 15);
        Assert.Equal(2, count.Queries.Count); Assert.All(candidates.Values, c => Assert.InRange(c.Length, 1, 15));
        Assert.Contains("ROW_NUMBER() OVER(PARTITION BY", count.Queries[0]);
        var history = await service.ListarAsync(usuario, new()); Assert.True(history.Success);
        Assert.DoesNotContain("[BaseNutricionalJson]", count.Queries.Last()); Assert.DoesNotContain("[ProvenienciaJson]", count.Queries.Last());
    }
}
