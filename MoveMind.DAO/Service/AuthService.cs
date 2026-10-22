using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MoveMind.DAO.Service;

public partial class AuthService : IAuthService
{
    public const string GoogleProvider = "Google";
    public const string Confirmacao = "confirmacao_email";
    public const string Recuperacao = "recuperacao_senha";
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _users;
    private readonly JwtOptions _jwt;
    private readonly IEmailAutenticacao _email;
    private readonly IVerificadorIdentidadeGoogle _google;
    private readonly TimeProvider _time;
    private readonly ILogger<AuthService> _logger;
    private readonly PasswordHasher<DesafioAutenticacao> _hasher = new();
    private DateTime Agora => _time.GetUtcNow().UtcDateTime;

    public AuthService(ApplicationDbContext context, UserManager<ApplicationUser> users,
        IOptions<JwtOptions> jwt, IEmailAutenticacao email, IVerificadorIdentidadeGoogle google,
        TimeProvider time, ILogger<AuthService> logger)
    {
        _context = context; _users = users; _jwt = jwt.Value; _email = email;
        _google = google; _time = time; _logger = logger;
    }

    private static ServiceResult<object> Erro(string code, string message, int status = 400, object? payload = null) =>
        new() { Success = false, Message = message, Code = code, StatusCode = status, Data = payload };

    private async Task<IDbContextTransaction?> TransacaoAsync(CancellationToken ct) =>
        _context.Database.IsRelational() ? await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;

    private static async Task CommitAsync(IDbContextTransaction? transaction, CancellationToken ct)
    {
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    // A mesma trava protege envio, tentativas, consumo e redefinição entre instâncias da API.
    private async Task<ApplicationUser> TravarUsuarioAsync(string id, CancellationToken ct)
    {
        var user = await (_context.Database.IsSqlServer()
            ? _context.Users.FromSqlInterpolated($"SELECT * FROM [AspNetUsers] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}").SingleAsync(ct)
            : _context.Users.SingleAsync(x => x.Id == id, ct));
        await _context.Entry(user).ReloadAsync(ct);
        return user;
    }

    private Task<Usuario?> PerfilAsync(string id, CancellationToken ct) =>
        _context.Usuarios.FirstOrDefaultAsync(x => x.AspNetUserId == id, ct);

    private async Task<AuthResponseDTO> SessaoAsync(ApplicationUser user, Usuario perfil, CancellationToken ct, long? autenticadoEm = null)
    {
        perfil.UltimoAcessoEm = Agora;
        await _context.SaveChangesAsync(ct);
        var roles = (await _users.GetRolesAsync(user)).ToArray();
        var expiresAt = Agora.AddMinutes(_jwt.ExpiresMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id), new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? ""), new("usuarioId", perfil.Id.ToString()),
            new("session_version", user.VersaoSessao.ToString()),
            new("auth_time", (autenticadoEm ?? _time.GetUtcNow().ToUnixTimeSeconds()).ToString(), ClaimValueTypes.Integer64),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(x => new Claim(ClaimTypes.Role, x)));
        var token = new JwtSecurityToken(_jwt.Issuer, _jwt.Audience, claims, Agora, expiresAt,
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)), SecurityAlgorithms.HmacSha256));
        perfil.AspNetUser = user;
        return new AuthResponseDTO { Token = new JwtSecurityTokenHandler().WriteToken(token), ExpiresAt = expiresAt,
            Usuario = UsuarioService.Map(perfil), Roles = roles };
    }

    private async Task<(Usuario? Perfil, string? Erro)> CriarPerfilAsync(ApplicationUser user, string nome, CancellationToken ct)
    {
        var perfil = new Usuario { AspNetUserId = user.Id, NomeCompleto = nome.Trim(), Ativo = true, DataCadastro = Agora };
        _context.Usuarios.Add(perfil);
        var papel = await _users.AddToRoleAsync(user, "Usuario");
        if (!papel.Succeeded) return (null, "Não foi possível atribuir o acesso ao usuário.");
        await _context.SaveChangesAsync(ct);
        return (perfil, null);
    }

    public async Task<MetodosAcessoDTO?> MetodosAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null || (await PerfilAsync(userId, cancellationToken))?.Ativo != true) return null;
        return new(await _users.HasPasswordAsync(user), (await _users.GetLoginsAsync(user)).Any(x => x.LoginProvider == GoogleProvider));
    }
}
