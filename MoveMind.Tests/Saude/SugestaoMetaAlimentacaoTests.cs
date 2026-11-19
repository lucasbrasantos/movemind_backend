using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using Xunit;

namespace MoveMind.Tests.Saude;

public class SugestaoMetaAlimentacaoTests
{
    private static async Task<ApplicationDbContext> Context()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Usuarios.AddRange(new Usuario { Id = 1, AspNetUserId = "um", NomeCompleto = "Um" },
            new Usuario { Id = 2, AspNetUserId = "dois", NomeCompleto = "Dois" });
        db.PerfisSaude.Add(new PerfilSaude { UsuarioId = 1, PesoKg = 81, AlturaCm = 180 });
        await db.SaveChangesAsync();
        return db;
    }

    private static SugestaoMetaAlimentacaoRequestDTO Input(int age = 25, string sex = "masculino", string activity = "pouco_ativa") => new()
    { IdadeAnos = age, PesoKg = sex == "masculino" ? 70 : 60, AlturaCm = sex == "masculino" ? 175 : 165, ParametroSexo = sex, NivelAtividade = activity };

    [Theory]
    [InlineData(18, "masculino", 2350)] [InlineData(29, "masculino", 2350)]
    [InlineData(30, "masculino", 2250)] [InlineData(59, "masculino", 2250)] [InlineData(60, "masculino", 2100)]
    [InlineData(18, "feminino", 1900)] [InlineData(29, "feminino", 1900)]
    [InlineData(30, "feminino", 1850)] [InlineData(59, "feminino", 1850)] [InlineData(60, "feminino", 1700)]
    public async Task HenryPesoAlturaUsaUnidadesEFaixasAdultas(int age, string sex, decimal kcal)
    {
        await using var db = await Context();
        var result = await new SugestaoMetaAlimentacaoService(db).SugerirAsync(1, Input(age, sex));
        Assert.True(result.Success);
        Assert.Equal(kcal, result.Data!.CaloriasKcal);
        Assert.Equal("henry_2005_peso_altura_v1", result.Data.Metodo);
        Assert.Equal("manutencao", result.Data.Finalidade);
    }

    [Theory]
    [InlineData("pouco_ativa", 2350)] [InlineData("moderadamente_ativa", 2650)]
    [InlineData("ativa", 3000)] [InlineData("muito_ativa", 3350)]
    public async Task AtividadeRepresentaRotinaEArredondaA50Kcal(string activity, decimal kcal)
    {
        await using var db = await Context();
        var result = await new SugestaoMetaAlimentacaoService(db).SugerirAsync(1, Input(activity: activity));
        Assert.Equal(kcal, result.Data!.CaloriasKcal);
    }

    [Fact]
    public async Task PreviaDerivaAlvosInteirosSemPersistirOuAlterarPerfil()
    {
        await using var db = await Context();
        var result = await new SugestaoMetaAlimentacaoService(db).SugerirAsync(1, Input());
        Assert.Equal(118m, result.Data!.ProteinasG);
        Assert.Equal(294m, result.Data.CarboidratosDisponiveisG);
        Assert.Equal(78m, result.Data.GordurasG);
        Assert.Empty(db.MetasAlimentacao); Assert.Empty(db.ConfiguracoesMetaAlimentacao);
        Assert.Empty(db.MetasHabito);
        Assert.Equal(81m, (await db.PerfisSaude.SingleAsync()).PesoKg);
        Assert.False(db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData(17, "masculino", "ativa")] [InlineData(121, "masculino", "ativa")]
    [InlineData(25, "", "ativa")] [InlineData(25, "outro", "ativa")]
    [InlineData(25, "feminino", "desconhecida")]
    public async Task RejeitaEstimativaInaplicavelOuEntradaIncompleta(int age, string sex, string activity)
    {
        await using var db = await Context();
        var result = await new SugestaoMetaAlimentacaoService(db).SugerirAsync(1, Input(age, sex, activity));
        Assert.False(result.Success); Assert.NotNull(result.Code); Assert.Null(result.Data);
        Assert.Empty(db.ConfiguracoesMetaAlimentacao);
    }

    [Theory]
    [InlineData(0, 175)] [InlineData(70, 0)] [InlineData(701, 175)] [InlineData(70, 301)]
    public async Task MedidasInvalidasNaoProduzemSugestao(decimal weight, decimal height)
    {
        await using var db = await Context(); var input = Input(); input.PesoKg = weight; input.AlturaCm = height;
        Assert.False((await new SugestaoMetaAlimentacaoService(db).SugerirAsync(1, input)).Success);
    }

    [Fact]
    public async Task ExigeUsuarioAtivo()
    {
        await using var db = await Context(); var service = new SugestaoMetaAlimentacaoService(db);
        Assert.False((await service.SugerirAsync(99, Input())).Success);
        (await db.Usuarios.FindAsync(1))!.Ativo = false; await db.SaveChangesAsync();
        Assert.False((await service.SugerirAsync(1, Input())).Success);
    }

    [Fact]
    public async Task AlimentacaoEmPrioridadesPreservaOutrosTiposEIsolamento()
    {
        await using var db = await Context(); var service = new PrioridadesService(db);
        var saved = await service.SalvarAsync(1, new() { Tipos = ["agua", "sono", "alimentacao", "alimentacao"] });
        Assert.True(saved.Success);
        Assert.Equal(new[] { "agua", "sono", "alimentacao" }, saved.Data!.Tipos);
        Assert.Equal(saved.Data.Tipos, (await service.ObterAsync(1)).Data!.Tipos);
        Assert.Empty((await service.ObterAsync(2)).Data!.Tipos);
        Assert.False((await service.SalvarAsync(1, new() { Tipos = ["medicamento"] })).Success);
        Assert.Equal(3, await db.PrioridadesHabito.CountAsync());
    }
}
