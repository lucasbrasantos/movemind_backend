using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class PreviaEdicaoTests
{
    [Fact]
    public async Task PreviaPreservaBaseHistoricaSemRastrearOuGravarECoincideComPut()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var criada = (await f.Refeicoes.CriarAsync(1, new()
        {
            IdRequisicao = Guid.NewGuid(), Descricao = "Refeicao original",
            Itens = [new() { AlimentoId = 1, Gramas = 150 }]
        })).Data!;
        var gordura = await f.Context.AlimentosNutrientes.SingleAsync(n => n.Nutriente.Codigo == "TBCA_GORDURAS_G");
        gordura.QuantidadePor100g = 50; await f.Context.SaveChangesAsync(); f.Context.ChangeTracker.Clear();
        var request = new RegistroRefeicaoEdicaoRequestDTO
        {
            Versao = criada.Versao, Descricao = "Previa alterada",
            Itens = [new() { Id = criada.Itens[0].Id, AlimentoId = 1, Gramas = 200 }]
        };
        var previa = await f.Refeicoes.PreviaEdicaoAsync(1, criada.Id, request);
        Assert.True(previa.Success);
        Assert.Equal(12.42m, previa.Data!.Totais.Single(n => n.Codigo == "GORDURAS_G").Quantidade);
        Assert.Equal(criada.DataHoraRegistro, previa.Data.DataHoraRegistro);
        Assert.Empty(f.Context.ChangeTracker.Entries());
        var aindaOriginal = (await f.Refeicoes.ObterAsync(1, criada.Id)).Data!;
        Assert.Equal(criada.Versao, aindaOriginal.Versao);
        Assert.Equal(150, aindaOriginal.Itens[0].Gramas);
        Assert.Equal("Refeicao original", aindaOriginal.Descricao);
        var put = await f.Refeicoes.AtualizarAsync(1, criada.Id, request);
        Assert.True(put.Success);
        Assert.Equal(previa.Data.Totais.Select(n => n.Quantidade), put.Data!.Totais.Select(n => n.Quantidade));
    }

    [Fact]
    public async Task PreviaValidaProprietarioVersaoEPertencimento()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        async Task<RegistroRefeicaoResponseDTO> Criar() => (await f.Refeicoes.CriarAsync(1, new()
        {
            IdRequisicao = Guid.NewGuid(), Descricao = "Manual",
            Itens = [new() { Descricao = "Pao", Gramas = 50 }]
        })).Data!;
        var a = await Criar(); var b = await Criar();
        var request = new RegistroRefeicaoEdicaoRequestDTO { Versao = a.Versao, Descricao = "Edicao",
            Itens = [new() { Id = a.Itens[0].Id, Descricao = "Pao", Gramas = 75 }] };
        Assert.Equal(ServiceResultType.NotFound, (await f.Refeicoes.PreviaEdicaoAsync(2, a.Id, request)).Type);
        request.Versao = Guid.NewGuid();
        Assert.Equal(ServiceResultType.Conflict, (await f.Refeicoes.PreviaEdicaoAsync(1, a.Id, request)).Type);
        request.Versao = a.Versao; request.Itens[0].Id = b.Itens[0].Id;
        Assert.Equal(ServiceResultType.ValidationError, (await f.Refeicoes.PreviaEdicaoAsync(1, a.Id, request)).Type);
    }

    [Fact]
    public async Task ManualDistinguePreservarDeLimparNutrientes()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var criada = (await f.Refeicoes.CriarAsync(1, new()
        {
            IdRequisicao = Guid.NewGuid(), Descricao = "Manual",
            Itens = [new() { Descricao = "Pao", Gramas = 50,
                NutrientesManuaisPor100g = [new() { Codigo = "ENERGIA_KCAL", QuantidadePor100g = 100 }] }]
        })).Data!;
        var request = new RegistroRefeicaoEdicaoRequestDTO { Versao = criada.Versao, Descricao = "Manual",
            Itens = [new() { Id = criada.Itens[0].Id, Descricao = "Pao", Gramas = 75 }] };
        var preservada = await f.Refeicoes.PreviaEdicaoAsync(1, criada.Id, request);
        Assert.Equal(75, preservada.Data!.Totais.Single(n => n.Codigo == "ENERGIA_KCAL").Quantidade);
        request.Itens[0].NutrientesManuaisPor100g = [];
        var limpa = await f.Refeicoes.PreviaEdicaoAsync(1, criada.Id, request);
        Assert.Null(limpa.Data!.Totais.Single(n => n.Codigo == "ENERGIA_KCAL").Quantidade);
        Assert.Equal(criada.Versao, (await f.Refeicoes.ObterAsync(1, criada.Id)).Data!.Versao);
    }
}
