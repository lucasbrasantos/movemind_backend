using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Saude;

public class PushServiceTests
{
    private const string FidA = "cAAAAAAAAAAAAAAAAAAAAA";
    private const string FidB = "cBBBBBBBBBBBBBBBBBBBBB";
    private const string FidC = "cCCCCCCCCCCCCCCCCCCCCC";

    [Fact]
    public async Task CadastroIdempotenteAcompanhaContaDoAparelhoERemocaoExigeDono()
    {
        await using var db = await CriarContexto();
        var service = new PushService(db, new EnvioFake(), TimeProvider.System);
        var id = Guid.NewGuid();

        Assert.Equal(ServiceResultType.NoContent, (await service.RegistrarAsync(1, new(id, FidA), default)).Type);
        Assert.Equal(ServiceResultType.NoContent, (await service.RegistrarAsync(1, new(id, FidA), default)).Type);
        Assert.Equal(ServiceResultType.Conflict, (await service.RegistrarAsync(2, new(Guid.NewGuid(), FidA), default)).Type);
        Assert.Equal(ServiceResultType.NoContent, (await service.RegistrarAsync(2, new(id, FidB), default)).Type);
        await service.RemoverAsync(1, id, default);

        var aparelho = Assert.Single(db.InstalacoesPush);
        Assert.Equal(2, aparelho.UsuarioId);
        Assert.Equal(FidB, aparelho.Fid);
        Assert.True(aparelho.Ativa);

        await service.RemoverAsync(2, id, default);
        await service.RemoverAsync(2, id, default);
        Assert.False(aparelho.Ativa);
        Assert.Equal(ServiceResultType.NotFound, (await service.EnviarAsync(2, TipoAvisoPush.Teste, default)).Type);
    }

    [Fact]
    public async Task TesteSelecionaApenasAInstalacaoMaisRecenteDaConta()
    {
        await using var db = await CriarContexto();
        var envio = new EnvioFake();
        var service = new PushService(db, envio, TimeProvider.System);
        var antiga = Guid.NewGuid();
        await service.RegistrarAsync(1, new(antiga, FidA), default);
        await service.RegistrarAsync(1, new(Guid.NewGuid(), FidB), default);
        await service.RegistrarAsync(2, new(Guid.NewGuid(), FidC), default);
        (await db.InstalacoesPush.FindAsync(antiga))!.AtualizadaEmUtc = DateTime.UnixEpoch;
        await db.SaveChangesAsync();

        var resultado = await service.EnviarAsync(1, TipoAvisoPush.Teste, default);

        Assert.Equal(ServiceResultType.Success, resultado.Type);
        var chamada = Assert.Single(envio.Chamadas);
        Assert.Equal((FidB, 1, "push_test"), (chamada.Fid, chamada.UsuarioId, chamada.Aviso.Tipo));
        Assert.Equal(Assert.Single(db.Notificacoes).Id, chamada.Aviso.Id);
    }

    [Fact]
    public async Task EnvioNormalIgnoraOutrasContasEDesativaSomenteFidInvalidado()
    {
        await using var db = await CriarContexto();
        var envio = new EnvioFake { FidInvalido = FidA };
        var service = new PushService(db, envio, TimeProvider.System);
        var idInvalido = Guid.NewGuid();
        await service.RegistrarAsync(1, new(idInvalido, FidA), default);
        await service.RegistrarAsync(1, new(Guid.NewGuid(), FidB), default);
        await service.RegistrarAsync(2, new(Guid.NewGuid(), FidC), default);

        Assert.Equal(ServiceResultType.Success, (await service.EnviarAsync(1, TipoAvisoPush.LembreteAgua, default)).Type);

        Assert.Equal(2, envio.Chamadas.Count);
        Assert.All(envio.Chamadas, chamada => Assert.Equal(1, chamada.UsuarioId));
        var idAviso = Assert.Single(db.Notificacoes).Id;
        Assert.All(envio.Chamadas, chamada => Assert.Equal(idAviso, chamada.Aviso.Id));
        Assert.False((await db.InstalacoesPush.FindAsync(idInvalido))!.Ativa);
        Assert.True(await db.InstalacoesPush.Where(i => i.Fid == FidB).Select(i => i.Ativa).SingleAsync());
    }

    [Fact]
    public async Task CaixaAplicaLeituraELimpezaSomenteNaContaEAteOItemVisto()
    {
        await using var db = await CriarContexto();
        var service = new PushService(db, new EnvioFake(), TimeProvider.System);
        await service.RegistrarAsync(1, new(Guid.NewGuid(), FidA), default);
        await service.RegistrarAsync(2, new(Guid.NewGuid(), FidB), default);
        await service.EnviarAsync(1, TipoAvisoPush.Teste, default);
        var primeiro = (await service.ListarAsync(1, null, default)).Data!.Itens.Single();
        await service.EnviarAsync(2, TipoAvisoPush.Teste, default);
        await service.EnviarAsync(1, TipoAvisoPush.LembreteSono, default);

        Assert.Equal(ServiceResultType.NotFound, (await service.MarcarLidaAsync(2, primeiro.Id, default)).Type);
        Assert.Equal(2, (await service.ListarAsync(1, null, default)).Data!.NaoLidas);
        await service.AtualizarCaixaAsync(1, primeiro.Id, arquivarLidas: false, default);
        await service.AtualizarCaixaAsync(1, primeiro.Id, arquivarLidas: true, default);

        var caixa = (await service.ListarAsync(1, null, default)).Data!;
        Assert.Equal("sleep_reminder", Assert.Single(caixa.Itens).Tipo);
        Assert.Equal(1, caixa.NaoLidas);
        Assert.Equal(1, (await service.ListarAsync(2, null, default)).Data!.NaoLidas);
    }

    [Fact]
    public async Task FalhaNoFcmNaoApareceNaCaixa()
    {
        await using var db = await CriarContexto();
        var service = new PushService(db, new EnvioFake { FidInvalido = FidA }, TimeProvider.System);
        await service.RegistrarAsync(1, new(Guid.NewGuid(), FidA), default);
        await service.EnviarAsync(1, TipoAvisoPush.Teste, default);

        var caixa = (await service.ListarAsync(1, null, default)).Data!;
        Assert.Empty(caixa.Itens);
        Assert.Equal(0, caixa.NaoLidas);
    }

    private static async Task<ApplicationDbContext> CriarContexto()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Usuarios.AddRange(new Usuario { Id = 1, AspNetUserId = "um", NomeCompleto = "Um" },
            new Usuario { Id = 2, AspNetUserId = "dois", NomeCompleto = "Dois" });
        await db.SaveChangesAsync();
        return db;
    }

    private sealed class EnvioFake : IEnvioPush
    {
        public List<(string Fid, int UsuarioId, NotificacaoPushDTO Aviso)> Chamadas { get; } = [];
        public string? FidInvalido { get; init; }

        public Task<StatusEnvioPush> EnviarAsync(string fid, int usuarioId, NotificacaoPushDTO aviso, CancellationToken ct)
        {
            Chamadas.Add((fid, usuarioId, aviso));
            return Task.FromResult(fid == FidInvalido ? StatusEnvioPush.InstalacaoInvalida : StatusEnvioPush.Aceito);
        }
    }
}
