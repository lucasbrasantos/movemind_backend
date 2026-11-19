using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Entities.Nutricao;
using MoveMind.DAO.Models.Others;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class AlimentoV2BuscaTests
{
    [Fact]
    public async Task RankingSeparaOvoInteiroPartesPreparoESinonimosSemPrivilegiarIngredientesDeReceita()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var fonte = await f.Context.Fontes.SingleAsync(); var lote = await f.Context.ImportacoesLote.SingleAsync();
        var linhas = new[] {
            ("Ovo", "Ovo, galinha, clara, cozida/10 min, sem sal"),
            ("Ovo", "Ovo, galinha, gema, cozida/10 min, sem sal"),
            ("Ovo", "Ovo, galinha, inteiro, cozido/10 min, sem sal"),
            ("Ovo", "Ovo, galinha, inteiro, cru"),
            ("Tomate", "Tomate, in natura"),
            ("Salada", "Salada, tomate cereja, arroz, ovos"),
            ("Salsa", "Salsa, folhas, in natura"),
            ("Mandioca", "Mandioca, cozida"),
            ("Mandioca", "Mandioca, crua") };
        foreach (var (nome, descricao) in linhas)
        {
            f.Context.AlimentosFonte.Add(new AlimentoFonte { Fonte = fonte, ImportacaoLote = lote,
                CodigoExterno = Guid.NewGuid().ToString("N"), HashOrigem = Guid.NewGuid().ToString("N"), PayloadBruto = "{}", Ativo = true,
                Alimento = new Alimento { Nome = nome, Descricao = descricao, Ativo = true } });
        }
        await f.Context.SaveChangesAsync(); await f.Indexar();
        var requests = new[] { new AlimentoImagem2 { Nome = "Ovo cozido", Preparo = "Cozido" },
            new AlimentoImagem2 { Nome = "Clara de ovo", Preparo = "Cozida" },
            new AlimentoImagem2 { Nome = "Tomate cereja", Preparo = "Cru" },
            new AlimentoImagem2 { Nome = "Salsinha", Preparo = "Crua" },
            new AlimentoImagem2 { Nome = "Macaxeira", Preparo = "Cozida" } };
        var result = await f.Catalogo.SugerirEmLoteAsync2(requests, 15);
        Assert.Contains("inteiro, cozido", Assert.Single(result[requests[0].ItemId]).Descricao);
        Assert.Contains("clara, cozida", Assert.Single(result[requests[1].ItemId]).Descricao);
        Assert.Equal("Tomate", Assert.Single(result[requests[2].ItemId]).Nome);
        Assert.Equal("Salsa", Assert.Single(result[requests[3].ItemId]).Nome);
        Assert.Contains("cozida", Assert.Single(result[requests[4].ItemId]).Descricao);
    }
}
