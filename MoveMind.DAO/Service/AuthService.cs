using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;

namespace MoveMind.DAO.Service
{
    public class AuthService : IAuthService
    {
        private const string UsuarioRole = "Usuario";

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IOptions<JwtOptions> _jwtOptions;

        public AuthService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IOptions<JwtOptions> jwtOptions)
        {
            _context = context;
            _userManager = userManager;
            _jwtOptions = jwtOptions;
        }

        public async Task<ServiceResult<AuthResponseDTO>> RegistrarAsync(RegisterRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Email)) return ServiceResult<AuthResponseDTO>.ValidationError("Email e obrigatorio.");
            if (string.IsNullOrWhiteSpace(request.Senha)) return ServiceResult<AuthResponseDTO>.ValidationError("Senha e obrigatoria.");
            if (string.IsNullOrWhiteSpace(request.NomeCompleto)) return ServiceResult<AuthResponseDTO>.ValidationError("Nome completo e obrigatorio.");

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var applicationUser = new ApplicationUser
            {
                UserName = request.Email.Trim(),
                Email = request.Email.Trim(),
                EmailConfirmed = false
            };

            var identityResult = await _userManager.CreateAsync(applicationUser, request.Senha);

            if (!identityResult.Succeeded)
            {
                return ServiceResult<AuthResponseDTO>.ValidationError(string.Join(" ", identityResult.Errors.Select(e => e.Description)));
            }

            var usuario = new Usuario
            {
                AspNetUserId = applicationUser.Id,
                NomeCompleto = request.NomeCompleto.Trim(),
                NomeSocial = string.IsNullOrWhiteSpace(request.NomeSocial) ? null : request.NomeSocial.Trim(),
                DataNascimento = request.DataNascimento,
                FotoUrl = string.IsNullOrWhiteSpace(request.FotoUrl) ? null : request.FotoUrl.Trim(),
                Ativo = true,
                DataCadastro = DateTime.UtcNow
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync(cancellationToken);

            var roleResult = await _userManager.AddToRoleAsync(applicationUser, UsuarioRole);

            if (!roleResult.Succeeded)
            {
                return ServiceResult<AuthResponseDTO>.ValidationError(string.Join(" ", roleResult.Errors.Select(e => e.Description)));
            }

            await transaction.CommitAsync(cancellationToken);

            applicationUser.Usuario = usuario;

            return ServiceResult<AuthResponseDTO>.Created(await GerarRespostaAsync(applicationUser, usuario, cancellationToken), "Usuario registrado com sucesso.");
        }

        public async Task<ServiceResult<AuthResponseDTO>> LoginAsync(LoginRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Email)) return ServiceResult<AuthResponseDTO>.ValidationError("Email e obrigatorio.");
            if (string.IsNullOrWhiteSpace(request.Senha)) return ServiceResult<AuthResponseDTO>.ValidationError("Senha e obrigatoria.");

            var applicationUser = await _userManager.FindByEmailAsync(request.Email.Trim());

            if (applicationUser is null)
            {
                return ServiceResult<AuthResponseDTO>.Unauthorized("Credenciais invalidas.");
            }

            var senhaValida = await _userManager.CheckPasswordAsync(applicationUser, request.Senha);

            if (!senhaValida)
            {
                return ServiceResult<AuthResponseDTO>.Unauthorized("Credenciais invalidas.");
            }

            var usuario = await _context.Usuarios
                .Include(e => e.AspNetUser)
                .FirstOrDefaultAsync(e => e.AspNetUserId == applicationUser.Id, cancellationToken);

            if (usuario is null)
            {
                return ServiceResult<AuthResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            }

            usuario.UltimoAcessoEm = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return ServiceResult<AuthResponseDTO>.Ok(await GerarRespostaAsync(applicationUser, usuario, cancellationToken));
        }

        private async Task<AuthResponseDTO> GerarRespostaAsync(ApplicationUser applicationUser, Usuario usuario, CancellationToken cancellationToken)
        {
            var roles = (await _userManager.GetRolesAsync(applicationUser)).ToArray();
            var expiresAt = DateTime.UtcNow.AddMinutes(_jwtOptions.Value.ExpiresMinutes);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, applicationUser.Id),
                new(ClaimTypes.NameIdentifier, applicationUser.Id),
                new(ClaimTypes.Email, applicationUser.Email ?? string.Empty),
                new("usuarioId", usuario.Id.ToString())
            };

            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Value.Key));
            var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: _jwtOptions.Value.Issuer,
                audience: _jwtOptions.Value.Audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiresAt,
                signingCredentials: credentials);

            usuario.AspNetUser = applicationUser;

            return new AuthResponseDTO
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAt = expiresAt,
                Usuario = UsuarioService.Map(usuario),
                Roles = roles
            };
        }
    }
}
