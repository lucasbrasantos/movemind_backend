using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;
using System.Net.Mail;
using System.Security.Cryptography;

namespace MoveMind.DAO.Service;

public partial class AuthService
{
    public async Task<ServiceResult<object>> RegistrarAsync(RegisterRequestDTO request, CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;
        if (!EmailValido(request.Email) || string.IsNullOrWhiteSpace(request.NomeCompleto) || request.NomeCompleto.Length > 200 ||
            string.IsNullOrEmpty(request.Senha) || request.Senha.Length > 128)
            return Erro("invalid_registration", "Informe nome completo, e-mail válido e uma senha de até 128 caracteres.");
        ApplicationUser user;
        try
        {
            await using var tx = await TransacaoAsync(ct);
            if (await _users.FindByEmailAsync(request.Email.Trim()) is not null)
                return Erro("email_exists", "Este e-mail já possui uma conta. Entre ou recupere sua senha.", 409);
            user = new ApplicationUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), LockoutEnabled = true };
            var created = await _users.CreateAsync(user, request.Senha);
            if (!created.Succeeded) return Erro("invalid_registration", string.Join(" ", created.Errors.Select(x => x.Description)));
            var perfil = await CriarPerfilAsync(user, request.NomeCompleto, ct);
            if (perfil.Erro is not null) return Erro("registration_failed", perfil.Erro, 500);
            await CommitAsync(tx, ct);
        }
        catch (DbUpdateException)
        {
            return Erro("registration_conflict", "Não foi possível concluir o cadastro. Tente entrar ou recuperar sua senha.", 409);
        }
        var pendente = await EnviarDesafioAsync(user.Id, Confirmacao, ct);
        if (pendente.Success) pendente.StatusCode = 201;
        return pendente;
    }

    public async Task<ServiceResult<object>> LoginAsync(LoginRequestDTO request, CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;
        if (!EmailValido(request.Email) || string.IsNullOrEmpty(request.Senha) || request.Senha.Length > 128)
            return Erro("invalid_credentials", "E-mail ou senha incorretos.", 401);
        var user = await _users.FindByEmailAsync(request.Email.Trim());
        if (user is null) return Erro("invalid_credentials", "E-mail ou senha incorretos.", 401);
        await using (var tx = await TransacaoAsync(ct))
        {
            user = await TravarUsuarioAsync(user.Id, ct);
            if (await _users.IsLockedOutAsync(user)) return Erro("account_locked", "Muitas tentativas. Aguarde e tente novamente.", 429);
            if (!await _users.CheckPasswordAsync(user, request.Senha))
            {
                await _users.AccessFailedAsync(user);
                await CommitAsync(tx, ct);
                return Erro("invalid_credentials", "E-mail ou senha incorretos.", 401);
            }
            var perfil = await PerfilAsync(user.Id, ct);
            if (perfil?.Ativo != true) return Erro("account_inactive", "Esta conta está indisponível.", 403);
            await _users.ResetAccessFailedCountAsync(user);
            if (user.EmailConfirmed)
            {
                var sessao = await SessaoAsync(user, perfil, ct);
                await CommitAsync(tx, ct);
                return ServiceResult<object>.Ok(sessao);
            }
            await CommitAsync(tx, ct);
        }
        var desafio = await EnviarDesafioAsync(user.Id, Confirmacao, ct);
        if (!desafio.Success && desafio.Code != "resend_wait" && desafio.Code != "email_send_limit") return desafio;
        if (desafio.Data is DesafioAuthDTO)
            return Erro("email_confirmation_required", "Confirme seu e-mail para entrar.", 403, desafio.Data);
        return desafio;
    }

    public async Task<ServiceResult<object>> RecuperarSenhaAsync(string email, CancellationToken cancellationToken = default)
    {
        var result = ServiceResult<object>.Ok(DesafioFicticio(email), "Se houver uma conta disponível, enviaremos um código para este e-mail.");
        if (!EmailValido(email)) return result;
        var user = await _users.FindByEmailAsync(email.Trim());
        if (user is null || (await PerfilAsync(user.Id, cancellationToken))?.Ativo != true) return result;
        var sent = await EnviarDesafioAsync(user.Id, Recuperacao, cancellationToken);
        if (sent.Data is DesafioAuthDTO) result.Data = sent.Data;
        return result;
    }

    public async Task<ServiceResult<object>> ReenviarAsync(Guid desafioId, CancellationToken cancellationToken = default)
    {
        var desafio = await _context.DesafiosAutenticacao.AsNoTracking().FirstOrDefaultAsync(x => x.Id == desafioId, cancellationToken);
        if (desafio is null) return ServiceResult<object>.Ok(DesafioFicticio(""), "Se houver uma conta disponível, enviaremos um código.");
        return await EnviarDesafioAsync(desafio.AspNetUserId, desafio.Finalidade, cancellationToken);
    }

    private async Task<ServiceResult<object>> EnviarDesafioAsync(string userId, string finalidade, CancellationToken ct)
    {
        ApplicationUser user;
        DesafioAutenticacao desafio;
        string codigo;
        await using (var tx = await TransacaoAsync(ct))
        {
            user = await TravarUsuarioAsync(userId, ct);
            if ((await PerfilAsync(userId, ct))?.Ativo != true) return Erro("account_inactive", "Esta conta está indisponível.", 403);
            if (finalidade == Confirmacao && user.EmailConfirmed) return Erro("email_already_confirmed", "E-mail já confirmado. Entre na sua conta.", 409);
            var ultimos = await _context.DesafiosAutenticacao.Where(x => x.AspNetUserId == userId && x.CriadoEm >= Agora.AddHours(-1))
                .OrderByDescending(x => x.CriadoEm).ToListAsync(ct);
            var ultimo = ultimos.FirstOrDefault();
            var ultimoDaFinalidade = ultimos.FirstOrDefault(x => x.Finalidade == finalidade);
            if (ultimo is not null && ultimo.CriadoEm.AddSeconds(60) > Agora)
                return Erro("resend_wait", "Aguarde antes de solicitar outro código.", 429,
                    ultimoDaFinalidade is null ? null : Map(ultimoDaFinalidade, user.Email!));
            if (ultimos.Count >= 5)
                return Erro("email_send_limit", "Limite de envios atingido. Tente novamente mais tarde.", 429,
                    ultimoDaFinalidade is null ? null : Map(ultimoDaFinalidade, user.Email!) with { ReenviarEm = DateTime.SpecifyKind(ultimos.Min(x => x.CriadoEm).AddHours(1), DateTimeKind.Utc) });
            var ativos = await _context.DesafiosAutenticacao.Where(x => x.AspNetUserId == userId && x.Finalidade == finalidade && x.ConsumidoEm == null).ToListAsync(ct);
            foreach (var ativo in ativos) ativo.ConsumidoEm = Agora;
            codigo = RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6");
            desafio = new DesafioAutenticacao { Id = Guid.NewGuid(), AspNetUserId = userId, Finalidade = finalidade,
                CriadoEm = Agora, ExpiraEm = Agora.AddMinutes(5) };
            desafio.CodigoHash = _hasher.HashPassword(desafio, codigo);
            _context.DesafiosAutenticacao.Add(desafio);
            await _context.SaveChangesAsync(ct);
            await CommitAsync(tx, ct);
        }
        var payload = Map(desafio, user.Email!);
        try
        {
            await _email.EnviarCodigoAsync(user.Email!, (await PerfilAsync(userId, ct))!.NomeCompleto, codigo, finalidade == Recuperacao, ct);
            return ServiceResult<object>.Ok(payload, "Código solicitado. Confira seu e-mail e a pasta de spam.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            _logger.LogWarning("Envio de código de autenticação indisponível ({Tipo}).", ex.GetType().Name);
            return Erro("email_delivery_failed", "Não foi possível confirmar o envio. Aguarde e solicite outro código.", 503, payload);
        }
    }

    public Task<ServiceResult<object>> ConfirmarEmailAsync(CodigoAuthRequestDTO request, CancellationToken cancellationToken = default) =>
        ConsumirAsync(request, Confirmacao, null, cancellationToken);

    public Task<ServiceResult<object>> RedefinirSenhaAsync(RedefinirSenhaRequestDTO request, CancellationToken cancellationToken = default) =>
        ConsumirAsync(request, Recuperacao, request.Senha, cancellationToken);

    private async Task<ServiceResult<object>> ConsumirAsync(CodigoAuthRequestDTO request, string finalidade, string? senha, CancellationToken ct)
    {
        var owner = await _context.DesafiosAutenticacao.AsNoTracking().Where(x => x.Id == request.DesafioId).Select(x => x.AspNetUserId).FirstOrDefaultAsync(ct);
        if (owner is null) return Erro("invalid_code", "Código inválido ou expirado.");
        await using var tx = await TransacaoAsync(ct);
        var user = await TravarUsuarioAsync(owner, ct);
        var desafio = await _context.DesafiosAutenticacao.SingleAsync(x => x.Id == request.DesafioId, ct);
        var perfil = await PerfilAsync(owner, ct);
        if (perfil?.Ativo != true) return Erro("account_inactive", "Esta conta está indisponível.", 403);
        if (desafio.Finalidade != finalidade || desafio.ConsumidoEm is not null || desafio.ExpiraEm <= Agora || desafio.Tentativas >= 5)
            return Erro("invalid_code", "Código inválido ou expirado. Solicite outro código.");
        desafio.Tentativas++;
        var formato = request.Codigo?.Length == 6 && request.Codigo.All(char.IsAsciiDigit);
        if (!formato || _hasher.VerifyHashedPassword(desafio, desafio.CodigoHash, request.Codigo!) == PasswordVerificationResult.Failed)
        {
            await _context.SaveChangesAsync(ct);
            await CommitAsync(tx, ct);
            return Erro("invalid_code", "Código inválido ou expirado.");
        }
        if (finalidade == Recuperacao)
        {
            if (string.IsNullOrEmpty(senha) || senha.Length > 128) return Erro("invalid_password", "Informe uma senha de até 128 caracteres.");
            var changed = await _users.HasPasswordAsync(user)
                ? await _users.ResetPasswordAsync(user, await _users.GeneratePasswordResetTokenAsync(user), senha)
                : await _users.AddPasswordAsync(user, senha);
            if (!changed.Succeeded) return Erro("invalid_password", string.Join(" ", changed.Errors.Select(x => x.Description)));
            user.VersaoSessao++;
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
        }
        user.EmailConfirmed = true;
        var invalidar = await _context.DesafiosAutenticacao.Where(x => x.AspNetUserId == owner && x.ConsumidoEm == null).ToListAsync(ct);
        foreach (var item in invalidar) item.ConsumidoEm = Agora;
        var updated = await _users.UpdateAsync(user);
        if (!updated.Succeeded) return Erro("authentication_conflict", "O acesso mudou. Solicite outro código.", 409);
        await _context.SaveChangesAsync(ct);
        object payload = finalidade == Confirmacao ? await SessaoAsync(user, perfil, ct) : new { SenhaRedefinida = true };
        await CommitAsync(tx, ct);
        return ServiceResult<object>.Ok(payload, finalidade == Recuperacao ? "Senha definida. Entre novamente." : "E-mail confirmado.");
    }

    private DesafioAuthDTO DesafioFicticio(string email) => new(Guid.NewGuid(), Mascarar(email), Agora.AddMinutes(5), Agora.AddSeconds(60));
    private static DesafioAuthDTO Map(DesafioAutenticacao d, string email) => new(d.Id, Mascarar(email),
        DateTime.SpecifyKind(d.ExpiraEm, DateTimeKind.Utc), DateTime.SpecifyKind(d.CriadoEm.AddSeconds(60), DateTimeKind.Utc));
    private static string Mascarar(string? email)
    {
        if (string.IsNullOrEmpty(email) || email.Length > 256) return "seu e-mail";
        var at = email.IndexOf('@');
        return at > 0 ? $"{email[0]}***{email[at..]}" : "seu e-mail";
    }
    private static bool EmailValido(string? email) => !string.IsNullOrWhiteSpace(email) && email.Length <= 256 &&
        MailAddress.TryCreate(email.Trim(), out var parsed) && parsed.Address == email.Trim();
}
