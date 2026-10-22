using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveMind.API.Services;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using System.Security.Claims;
using System.Text.Json;
using Xunit;

namespace MoveMind.Tests.Auth;

public class AuthTests
{
    [Fact]
    public async Task CadastroFicaPendenteSemTokenEConfirmaUmaUnicaVez()
    {
        await using var f = await AuthFixture.CriarAsync();
        var desafio = await f.CadastrarAsync();
        Assert.False((await f.Users.FindByEmailAsync(f.Email))!.EmailConfirmed);
        Assert.NotEqual(f.Mail.Codigo, (await f.Db.DesafiosAutenticacao.SingleAsync()).CodigoHash);
        var response = await f.Auth.ConfirmarEmailAsync(new() { DesafioId = desafio.DesafioId, Codigo = f.Mail.Codigo });
        var sessao = Assert.IsType<AuthResponseDTO>(response.Data);
        Assert.Contains("Usuario", sessao.Roles);
        Assert.True((await f.Users.FindByEmailAsync(f.Email))!.EmailConfirmed);
        Assert.Equal("invalid_code", (await f.Auth.ConfirmarEmailAsync(new() { DesafioId = desafio.DesafioId, Codigo = f.Mail.Codigo })).Code);
    }

    [Fact]
    public async Task CadastroDuplicadoNaoTrocaSenhaNemPerfil()
    {
        await using var f = await AuthFixture.CriarAsync();
        await f.CadastrarAsync();
        var duplicate = await f.Auth.RegistrarAsync(new() { Email = f.Email.ToUpperInvariant(), NomeCompleto = "Outro nome", Senha = "OutraSenha#123" });
        Assert.Equal("email_exists", duplicate.Code);
        Assert.True(await f.Users.CheckPasswordAsync((await f.Users.FindByEmailAsync(f.Email))!, AuthFixture.Senha));
        Assert.Equal("Pessoa Teste", (await f.Db.Usuarios.SingleAsync()).NomeCompleto);
    }

    [Fact]
    public async Task SenhaIncorretaNaoSolicitaConfirmacaoEBloqueiaNoIdentity()
    {
        await using var f = await AuthFixture.CriarAsync();
        await f.CadastrarAsync();
        for (var i = 0; i < 5; i++)
            Assert.Equal("invalid_credentials", (await f.Auth.LoginAsync(new() { Email = f.Email, Senha = "errada" })).Code);
        Assert.Equal("account_locked", (await f.Auth.LoginAsync(new() { Email = f.Email, Senha = AuthFixture.Senha })).Code);
        Assert.Equal(1, f.Mail.Envios);
    }

    [Fact]
    public async Task ContaAntigaSemConfirmacaoSolicitaDesafioApenasComSenhaCorreta()
    {
        await using var f = await AuthFixture.CriarAsync();
        await f.CadastrarAsync();
        var result = await f.Auth.LoginAsync(new() { Email = f.Email, Senha = AuthFixture.Senha });
        Assert.Equal("email_confirmation_required", result.Code);
        Assert.IsType<DesafioAuthDTO>(result.Data);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CodigoExpiradoOuComCincoErrosNaoPodeSerConsumido(bool expirar)
    {
        await using var f = await AuthFixture.CriarAsync();
        var desafio = await f.CadastrarAsync();
        var certo = f.Mail.Codigo;
        if (expirar) f.Clock.Advance(TimeSpan.FromMinutes(5));
        else for (var i = 0; i < 5; i++) await f.Auth.ConfirmarEmailAsync(new() { DesafioId = desafio.DesafioId, Codigo = "errado" });
        Assert.Equal("invalid_code", (await f.Auth.ConfirmarEmailAsync(new() { DesafioId = desafio.DesafioId, Codigo = certo })).Code);
    }

    [Fact]
    public async Task ReenvioRespeitaIntervaloInvalidaAnteriorELimitaCincoPorHora()
    {
        await using var f = await AuthFixture.CriarAsync();
        var first = await f.CadastrarAsync();
        Assert.Equal("resend_wait", (await f.Auth.ReenviarAsync(first.DesafioId)).Code);
        var current = first;
        for (var i = 1; i < 5; i++)
        {
            f.Clock.Advance(TimeSpan.FromSeconds(61));
            current = Assert.IsType<DesafioAuthDTO>((await f.Auth.ReenviarAsync(current.DesafioId)).Data);
        }
        Assert.NotEqual(first.DesafioId, current.DesafioId);
        Assert.NotNull((await f.Db.DesafiosAutenticacao.FindAsync(first.DesafioId))!.ConsumidoEm);
        f.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.Equal("email_send_limit", (await f.Auth.ReenviarAsync(current.DesafioId)).Code);
        Assert.Equal(5, f.Mail.Envios);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FalhaSmtpPreservaContaPendenteEDesafioParaReenvioExplicito(bool timeout)
    {
        await using var f = await AuthFixture.CriarAsync();
        f.Mail.Falhar = true;
        f.Mail.Timeout = timeout;
        var result = await f.Auth.RegistrarAsync(new() { Email = f.Email, Senha = AuthFixture.Senha, NomeCompleto = "Pessoa Teste" });
        Assert.Equal("email_delivery_failed", result.Code);
        var desafio = Assert.IsType<DesafioAuthDTO>(result.Data);
        Assert.Single(await f.Db.Usuarios.ToListAsync());
        Assert.False((await f.Users.FindByEmailAsync(f.Email))!.EmailConfirmed);
        f.Clock.Advance(TimeSpan.FromSeconds(61));
        f.Mail.Falhar = false;
        Assert.True((await f.Auth.ReenviarAsync(desafio.DesafioId)).Success);
    }

    [Fact]
    public async Task RecuperacaoGenericaEFinalidadeNaoPodeSerTrocada()
    {
        await using var f = await AuthFixture.CriarAsync();
        var confirm = await f.CadastrarAsync();
        var code = f.Mail.Codigo;
        Assert.Equal("invalid_code", (await f.Auth.RedefinirSenhaAsync(new() { DesafioId = confirm.DesafioId, Codigo = code, Senha = "OutraSenha#123" })).Code);
        f.Clock.Advance(TimeSpan.FromSeconds(61));
        var known = await f.Auth.RecuperarSenhaAsync(f.Email);
        var unknown = await f.Auth.RecuperarSenhaAsync("desconhecido@example.test");
        Assert.Equal(known.Success, unknown.Success);
        Assert.Equal(known.Message, unknown.Message);
        Assert.IsType<DesafioAuthDTO>(unknown.Data);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecuperacaoDefineSenhaConfirmaEmailERevogaTokensInclusiveLegados(bool somenteGoogle)
    {
        await using var f = await AuthFixture.CriarAsync();
        if (somenteGoogle) Assert.True((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Success);
        else await f.CadastrarAsync();
        var user = (await f.Users.FindByEmailAsync(f.Email))!;
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id)], "test"));
        var validator = new SessionTokenValidator(f.Db);
        Assert.True(await validator.ValidarAsync(principal));
        f.Clock.Advance(TimeSpan.FromSeconds(61));
        var desafio = Assert.IsType<DesafioAuthDTO>((await f.Auth.RecuperarSenhaAsync(f.Email)).Data);
        var code = f.Mail.Codigo;
        var result = await f.Auth.RedefinirSenhaAsync(new() { DesafioId = desafio.DesafioId, Codigo = code, Senha = "OutraSenha#123" });
        Assert.True(result.Success);
        Assert.False(await validator.ValidarAsync(principal));
        Assert.Equal(1, user.VersaoSessao);
        Assert.True(user.EmailConfirmed);
        Assert.True(await f.Users.CheckPasswordAsync(user, "OutraSenha#123"));
        Assert.Equal("invalid_code", (await f.Auth.RedefinirSenhaAsync(new() { DesafioId = desafio.DesafioId, Codigo = code, Senha = "OutraSenha#123" })).Code);
    }

    [Fact]
    public async Task GoogleColideSemVincularEExigeProvaRecenteDoMesmoEmail()
    {
        await using var f = await AuthFixture.CriarAsync();
        await f.CadastrarAsync();
        var user = (await f.Users.FindByEmailAsync(f.Email))!;
        Assert.Equal("google_link_required", (await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Code);
        Assert.Empty(await f.Users.GetLoginsAsync(user));
        Assert.Equal("recent_auth_required", (await f.Auth.VincularGoogleAsync(user.Id, null, new() { FirebaseIdToken = "valido" })).Code);
        Assert.Equal("recent_auth_required", (await f.Auth.VincularGoogleAsync(user.Id, f.Clock.GetUtcNow().ToUnixTimeSeconds() - 301, new() { FirebaseIdToken = "valido" })).Code);
        var recent = f.Clock.GetUtcNow().ToUnixTimeSeconds();
        f.Google.Identidade = f.Google.Identidade! with { Email = "outro@example.test" };
        Assert.Equal("google_email_mismatch", (await f.Auth.VincularGoogleAsync(user.Id, recent, new() { FirebaseIdToken = "valido" })).Code);
        f.Google.Identidade = f.Google.Identidade with { Email = f.Email };
        Assert.True((await f.Auth.VincularGoogleAsync(user.Id, recent, new() { FirebaseIdToken = "valido" })).Success);
        var first = Assert.IsType<AuthResponseDTO>((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Data);
        Assert.Equal(user.Id, first.Usuario.AspNetUserId);
        Assert.Equal(new MetodosAcessoDTO(true, true), await f.Auth.MetodosAsync(user.Id));
    }

    [Fact]
    public async Task GoogleCriaSemSenhaNaoSobrescrevePerfilEProcuraVinculoAntesDoEmail()
    {
        await using var f = await AuthFixture.CriarAsync();
        var first = Assert.IsType<AuthResponseDTO>((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Data);
        var user = (await f.Users.FindByIdAsync(first.Usuario.AspNetUserId))!;
        Assert.False(await f.Users.HasPasswordAsync(user));
        Assert.True(user.EmailConfirmed);
        f.Google.Identidade = f.Google.Identidade! with { Email = "alterado@example.test", Nome = "Não sobrescrever" };
        var next = Assert.IsType<AuthResponseDTO>((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Data);
        Assert.Equal(first.Usuario.Id, next.Usuario.Id);
        Assert.Equal(first.Usuario.NomeCompleto, next.Usuario.NomeCompleto);
        Assert.Single(await f.Db.Usuarios.ToListAsync());
    }

    [Fact]
    public async Task GoogleSemNomeSolicitaApenasComplementoETokenInvalidoNaoUsa401()
    {
        await using var f = await AuthFixture.CriarAsync();
        f.Google.Identidade = f.Google.Identidade! with { Nome = "" };
        Assert.Equal("google_name_required", (await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Code);
        Assert.Empty(await f.Db.Users.ToListAsync());
        Assert.True((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido", NomeCompleto = "Nome Informado" })).Success);
        f.Google.Identidade = null;
        var invalid = await f.Auth.GoogleAsync(new() { FirebaseIdToken = "invalido" });
        Assert.Equal(400, invalid.StatusCode);
        Assert.Equal("invalid_google_credential", invalid.Code);
    }

    [Fact]
    public async Task ContaInativaRecusaSenhaGoogleESessao()
    {
        await using var f = await AuthFixture.CriarAsync();
        var auth = Assert.IsType<AuthResponseDTO>((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Data);
        await f.Users.AddPasswordAsync((await f.Users.FindByIdAsync(auth.Usuario.AspNetUserId))!, AuthFixture.Senha);
        var perfil = await f.Db.Usuarios.SingleAsync(); perfil.Ativo = false; await f.Db.SaveChangesAsync();
        Assert.Equal("account_inactive", (await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Code);
        f.Google.Identidade = f.Google.Identidade! with { Subject = "novo-subject-mesmo-email" };
        Assert.Equal("account_inactive", (await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Code);
        Assert.Equal("account_inactive", (await f.Auth.LoginAsync(new() { Email = f.Email, Senha = AuthFixture.Senha })).Code);
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, auth.Usuario.AspNetUserId)], "test"));
        Assert.False(await new SessionTokenValidator(f.Db).ValidarAsync(principal));
    }

    [Fact]
    public async Task IdentidadeDeOutroUsuarioNaoPodeSerVinculadaNemComMesmoEmailVerificado()
    {
        await using var f = await AuthFixture.CriarAsync();
        var original = Assert.IsType<AuthResponseDTO>((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Data);
        var outroEmail = "outra@example.test";
        await f.Auth.RegistrarAsync(new() { Email = outroEmail, NomeCompleto = "Outra Pessoa", Senha = AuthFixture.Senha });
        var outro = (await f.Users.FindByEmailAsync(outroEmail))!;
        // O subject já pertence à primeira conta, mesmo se o provedor mudar seu e-mail.
        f.Google.Identidade = f.Google.Identidade! with { Email = outroEmail };
        var result = await f.Auth.VincularGoogleAsync(outro.Id, f.Clock.GetUtcNow().ToUnixTimeSeconds(), new() { FirebaseIdToken = "valido" });
        Assert.Equal("google_identity_conflict", result.Code);
        Assert.Empty(await f.Users.GetLoginsAsync(outro));
        var login = Assert.IsType<AuthResponseDTO>((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Data);
        Assert.Equal(original.Usuario.Id, login.Usuario.Id);
    }

    [Fact]
    public async Task VinculoRevalidaVersaoAposTravarUsuarioETokenIncluiVersaoEAutenticacaoRecente()
    {
        await using var f = await AuthFixture.CriarAsync();
        var sessao = Assert.IsType<AuthResponseDTO>((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Data);
        var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(sessao.Token);
        Assert.Equal("0", token.Claims.Single(x => x.Type == "session_version").Value);
        Assert.Equal(f.Clock.GetUtcNow().ToUnixTimeSeconds().ToString(), token.Claims.Single(x => x.Type == "auth_time").Value);
        var user = (await f.Users.FindByIdAsync(sessao.Usuario.AspNetUserId))!;
        user.VersaoSessao = 1; await f.Users.UpdateAsync(user);
        Assert.Equal("session_revoked", (await f.Auth.VincularGoogleAsync(user.Id, f.Clock.GetUtcNow().ToUnixTimeSeconds(), new() { FirebaseIdToken = "valido" }, versaoSessao: 0)).Code);
    }

    [Fact]
    public async Task GooglePreservaHorarioDaAutenticacaoRealSemRenovarProvaRecenteAoTrocarToken()
    {
        await using var f = await AuthFixture.CriarAsync();
        var horario = f.Google.Identidade!.AutenticadoEm;
        f.Clock.Advance(TimeSpan.FromMinutes(6));
        var sessao = Assert.IsType<AuthResponseDTO>((await f.Auth.GoogleAsync(new() { FirebaseIdToken = "valido" })).Data);
        var jwt = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(sessao.Token);
        var authTime = long.Parse(jwt.Claims.Single(x => x.Type == "auth_time").Value);
        Assert.Equal(horario, authTime);
        Assert.Equal("recent_auth_required", (await f.Auth.VincularGoogleAsync(sessao.Usuario.AspNetUserId, authTime, new() { FirebaseIdToken = "valido" })).Code);
    }

    [Theory]
    [InlineData("password", true, false)]
    [InlineData("google.com", false, false)]
    [InlineData("google.com", true, true)]
    public void FirebaseExigeGoogleEmailVerificadoESubjectEstavel(string provider, bool verified, bool expected)
    {
        var json = JsonSerializer.SerializeToElement(new { email = "pessoa@example.test", email_verified = verified, auth_time = 1792627200L,
            firebase = new { sign_in_provider = provider, identities = new Dictionary<string, string[]> { ["google.com"] = ["google-subject"] } } });
        var identity = FirebaseGoogleVerifier.LerIdentidadeVerificada(json);
        Assert.Equal(expected, identity is not null);
        if (expected) Assert.Equal("google-subject", identity!.Subject);
    }
}

internal sealed class AuthFixture : IAsyncDisposable
{
    public const string Senha = "SenhaTeste#123";
    public string Email { get; } = $"auth-{Guid.NewGuid():N}@example.test";
    public ServiceProvider Provider { get; private set; } = null!;
    private bool _sql;
    private AsyncServiceScope _scope;
    public ApplicationDbContext Db => _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    public UserManager<ApplicationUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    public AuthService Auth => _scope.ServiceProvider.GetRequiredService<AuthService>();
    public FakeAuthEmail Mail { get; } = new();
    public FakeGoogle Google { get; } = new();
    public AuthClock Clock { get; } = new();

    public static async Task<AuthFixture> CriarAsync(string? sql = null)
    {
        var f = new AuthFixture();
        f._sql = sql is not null;
        var services = new ServiceCollection();
        services.AddLogging(); services.AddDataProtection();
        services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        services.AddDbContext<ApplicationDbContext>(o => { if (sql is null) o.UseInMemoryDatabase(f.Email); else o.UseSqlServer(sql); });
        services.AddIdentityCore<ApplicationUser>(o => { o.Password.RequiredLength = 8; o.User.RequireUniqueEmail = true; o.Lockout.MaxFailedAccessAttempts = 5; })
            .AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
        services.Configure<JwtOptions>(o => { o.Key = "test-only-key-012345678901234567890123456789"; o.Issuer = "test"; o.Audience = "test"; o.ExpiresMinutes = 30; });
        services.AddSingleton<IEmailAutenticacao>(f.Mail); services.AddSingleton<IVerificadorIdentidadeGoogle>(f.Google);
        services.AddSingleton<TimeProvider>(f.Clock); services.AddScoped<AuthService>();
        f.Provider = services.BuildServiceProvider(); f._scope = f.Provider.CreateAsyncScope();
        var roles = f._scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync("Usuario")) await roles.CreateAsync(new IdentityRole("Usuario"));
        f.Google.Identidade = new("google-subject", f.Email, "Pessoa Google", f.Clock.GetUtcNow().ToUnixTimeSeconds());
        return f;
    }
    public async Task<DesafioAuthDTO> CadastrarAsync() => Assert.IsType<DesafioAuthDTO>((await Auth.RegistrarAsync(new() { Email = Email, NomeCompleto = "Pessoa Teste", Senha = Senha })).Data);
    public async ValueTask DisposeAsync()
    {
        if (_sql)
        {
            Db.ChangeTracker.Clear();
            var user = await Users.FindByEmailAsync(Email);
            if (user is not null)
            {
                Db.Usuarios.RemoveRange(await Db.Usuarios.Where(x => x.AspNetUserId == user.Id).ToListAsync());
                await Db.SaveChangesAsync();
                await Users.DeleteAsync(user);
            }
        }
        await _scope.DisposeAsync(); await Provider.DisposeAsync();
    }
}
internal class FakeAuthEmail : IEmailAutenticacao
{
    public string Codigo { get; private set; } = "";
    public int Envios { get; private set; }
    public bool Falhar { get; set; }
    public bool Timeout { get; set; }
    public Task EnviarCodigoAsync(string email, string nome, string codigo, bool recuperacao, CancellationToken cancellationToken = default)
    {
        Codigo = codigo; Envios++;
        return Falhar ? Task.FromException(Timeout ? new OperationCanceledException("Timeout SMTP") : new IOException("SMTP indisponível")) : Task.CompletedTask;
    }
}
internal class FakeGoogle : IVerificadorIdentidadeGoogle
{
    public IdentidadeGoogle? Identidade { get; set; }
    public Task<IdentidadeGoogle?> VerificarAsync(string token, CancellationToken cancellationToken = default) => Task.FromResult(Identidade);
}
internal class AuthClock : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow() => _now;
    public void Advance(TimeSpan time) => _now += time;
}
