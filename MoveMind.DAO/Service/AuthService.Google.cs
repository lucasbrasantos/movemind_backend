using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service;

public partial class AuthService
{
    public async Task<ServiceResult<object>> GoogleAsync(GoogleAuthRequestDTO request, CancellationToken cancellationToken = default)
    {
        var ct = cancellationToken;
        IdentidadeGoogle? identidade;
        try { identidade = await _google.VerificarAsync(request.FirebaseIdToken, ct); }
        catch (ProvedorAutenticacaoIndisponivelException) { return Erro("google_unavailable", "Google indisponível. Tente novamente ou entre com sua senha.", 503); }
        if (identidade is null) return Erro("invalid_google_credential", "Não foi possível validar sua conta Google. Tente entrar novamente.");
        try
        {
            await using var tx = await TransacaoAsync(ct);
            var user = await _users.FindByLoginAsync(GoogleProvider, identidade.Subject);
            if (user is not null)
            {
                user = await TravarUsuarioAsync(user.Id, ct);
                var perfilExistente = await PerfilAsync(user.Id, ct);
                if (perfilExistente?.Ativo != true) return Erro("account_inactive", "Esta conta está indisponível.", 403);
                var sessao = await SessaoAsync(user, perfilExistente, ct, identidade.AutenticadoEm);
                await CommitAsync(tx, ct);
                return ServiceResult<object>.Ok(sessao);
            }
            var existente = await _users.FindByEmailAsync(identidade.Email);
            if (existente is not null && (await PerfilAsync(existente.Id, ct))?.Ativo != true)
                return Erro("account_inactive", "Esta conta está indisponível.", 403);
            if (existente is not null)
                return Erro("google_link_required", "Este e-mail já possui uma conta. Entre nela para conectar o Google.", 409, new { Email = identidade.Email });
            var nome = string.IsNullOrWhiteSpace(identidade.Nome) ? request.NomeCompleto : identidade.Nome;
            if (string.IsNullOrWhiteSpace(nome) || nome.Length > 200)
                return Erro("google_name_required", "Informe seu nome completo para criar a conta.", 409);
            user = new ApplicationUser { UserName = identidade.Email, Email = identidade.Email, EmailConfirmed = true, LockoutEnabled = true };
            var created = await _users.CreateAsync(user);
            if (!created.Succeeded) return Erro("google_registration_failed", "Não foi possível criar sua conta com o Google.", 409);
            var perfil = await CriarPerfilAsync(user, nome, ct);
            if (perfil.Perfil is null) return Erro("google_registration_failed", perfil.Erro!, 500);
            var linked = await _users.AddLoginAsync(user, new UserLoginInfo(GoogleProvider, identidade.Subject, "Google"));
            if (!linked.Succeeded) return Erro("google_identity_conflict", "Esta identidade Google já está associada a uma conta.", 409);
            var resposta = await SessaoAsync(user, perfil.Perfil, ct, identidade.AutenticadoEm);
            await CommitAsync(tx, ct);
            return ServiceResult<object>.Ok(resposta);
        }
        catch (DbUpdateException)
        {
            return Erro("google_identity_conflict", "O acesso mudou durante a operação. Tente entrar novamente.", 409);
        }
    }

    public async Task<ServiceResult<object>> VincularGoogleAsync(string userId, long? autenticadoEm,
        GoogleAuthRequestDTO request, CancellationToken cancellationToken = default, int versaoSessao = 0)
    {
        var agora = _time.GetUtcNow().ToUnixTimeSeconds();
        if (autenticadoEm is null || agora - autenticadoEm > 300 || autenticadoEm > agora + 30)
            return Erro("recent_auth_required", "Entre novamente na sua conta para conectar o Google.", 403);
        IdentidadeGoogle? identidade;
        try { identidade = await _google.VerificarAsync(request.FirebaseIdToken, cancellationToken); }
        catch (ProvedorAutenticacaoIndisponivelException) { return Erro("google_unavailable", "Google indisponível. Tente novamente.", 503); }
        if (identidade is null) return Erro("invalid_google_credential", "A credencial Google expirou ou é inválida. Tente novamente.");
        try
        {
            await using var tx = await TransacaoAsync(cancellationToken);
            var user = await TravarUsuarioAsync(userId, cancellationToken);
            if (user.VersaoSessao != versaoSessao) return Erro("session_revoked", "Sessão revogada. Entre novamente.", 401);
            var perfil = await PerfilAsync(userId, cancellationToken);
            if (perfil?.Ativo != true) return Erro("account_inactive", "Esta conta está indisponível.", 403);
            if (_users.NormalizeEmail(identidade.Email) != user.NormalizedEmail)
                return Erro("google_email_mismatch", "Escolha a conta Google com o mesmo e-mail da sua conta MoveMind.", 409);
            var owner = await _users.FindByLoginAsync(GoogleProvider, identidade.Subject);
            if (owner is not null && owner.Id != user.Id)
                return Erro("google_identity_conflict", "Esta identidade Google pertence a outra conta.", 409);
            if (owner is null)
            {
                var linked = await _users.AddLoginAsync(user, new UserLoginInfo(GoogleProvider, identidade.Subject, "Google"));
                if (!linked.Succeeded) return Erro("google_identity_conflict", "Não foi possível conectar esta identidade Google.", 409);
            }
            user.EmailConfirmed = true;
            if (!(await _users.UpdateAsync(user)).Succeeded) return Erro("authentication_conflict", "Entre novamente e tente conectar o Google.", 409);
            var sessao = await SessaoAsync(user, perfil, cancellationToken, autenticadoEm);
            await CommitAsync(tx, cancellationToken);
            return ServiceResult<object>.Ok(sessao);
        }
        catch (DbUpdateException) { return Erro("google_identity_conflict", "Esta identidade Google já está associada a uma conta.", 409); }
    }
}
