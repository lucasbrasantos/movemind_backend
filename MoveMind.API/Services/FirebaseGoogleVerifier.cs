using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace MoveMind.API.Services;

public sealed class FirebaseGoogleVerifier : IVerificadorIdentidadeGoogle, IDisposable
{
    private readonly Lazy<FirebaseApp>? _app;
    private readonly Func<FirebaseAuth> _resolveAuth;
    public FirebaseGoogleVerifier(IOptions<FirebaseAdminOptions> options, IHostEnvironment environment)
    {
        _app = new(() =>
        {
            var config = options.Value;
            var json = CarregarCredencial(config, environment.ContentRootPath);
            return FirebaseApp.Create(new AppOptions { ProjectId = config.ProjectId,
                Credential = CredentialFactory.FromJson<ServiceAccountCredential>(json).ToGoogleCredential() }, "movemind-auth");
        });
        _resolveAuth = () => FirebaseAuth.GetAuth(_app.Value);
    }

    internal FirebaseGoogleVerifier(FirebaseAuth auth) => _resolveAuth = () => auth;

    internal static string CarregarCredencial(FirebaseAdminOptions config, string contentRoot)
    {
        if (string.IsNullOrWhiteSpace(config.ProjectId))
            throw new ProvedorAutenticacaoIndisponivelException("Configure FirebaseAdmin:ProjectId no appsettings da API.");
        string json;
        if (!string.IsNullOrWhiteSpace(config.ServiceAccountJsonBase64))
        {
            try { json = Encoding.UTF8.GetString(Convert.FromBase64String(config.ServiceAccountJsonBase64)); }
            catch (FormatException)
            { throw new ProvedorAutenticacaoIndisponivelException("FirebaseAdmin:ServiceAccountJsonBase64 não contém Base64 válido."); }
        }
        else if (!string.IsNullOrWhiteSpace(config.ServiceAccountJsonPath))
        {
            try { json = File.ReadAllText(Path.GetFullPath(config.ServiceAccountJsonPath, contentRoot)); }
            catch (FileNotFoundException)
            { throw new ProvedorAutenticacaoIndisponivelException("Arquivo Firebase Admin não encontrado. Coloque o JSON da conta de serviço no caminho FirebaseAdmin:ServiceAccountJsonPath."); }
            catch (DirectoryNotFoundException)
            { throw new ProvedorAutenticacaoIndisponivelException("Pasta Firebase Admin não encontrada. Confira FirebaseAdmin:ServiceAccountJsonPath."); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { throw new ProvedorAutenticacaoIndisponivelException("A API não conseguiu ler a chave Firebase Admin. Confira as permissões de FirebaseAdmin:ServiceAccountJsonPath."); }
        }
        else
        {
            throw new ProvedorAutenticacaoIndisponivelException("Configure FirebaseAdmin:ServiceAccountJsonPath ou FirebaseAdmin:ServiceAccountJsonBase64 no appsettings da API.");
        }
        json = json.TrimStart('\uFEFF');
        try
        {
            using var parsed = JsonDocument.Parse(json);
            if (parsed.RootElement.ValueKind != JsonValueKind.Object ||
                !parsed.RootElement.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String || type.GetString() != "service_account")
                throw new ProvedorAutenticacaoIndisponivelException("A credencial Firebase Admin deve ser o JSON da conta de serviço (type: service_account). Baixe a chave na aba Contas de serviço do Firebase.");
            if (!parsed.RootElement.TryGetProperty("project_id", out var project) || project.ValueKind != JsonValueKind.String || project.GetString() != config.ProjectId)
                throw new ProvedorAutenticacaoIndisponivelException("O projeto da chave Firebase Admin não corresponde a FirebaseAdmin:ProjectId.");
        }
        catch (JsonException)
        { throw new ProvedorAutenticacaoIndisponivelException("A credencial Firebase Admin não contém JSON válido."); }
        return json;
    }

    public async Task<IdentidadeGoogle?> VerificarAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 16000) return null;
        FirebaseAuth auth;
        try { auth = _resolveAuth(); }
        catch (ProvedorAutenticacaoIndisponivelException) { throw; }
        catch { throw new ProvedorAutenticacaoIndisponivelException("Falha ao inicializar o Firebase Admin. Confira a chave da conta de serviço na seção FirebaseAdmin da API."); }
        try
        {
            // O SDK valida assinatura, emissor/projeto, audiência, expiração e revogação.
            var verified = await auth.VerifyIdTokenAsync(token, true, cancellationToken);
            // Não emitir uma nova sessão usando a tolerância de relógio do SDK.
            if (verified.ExpirationTimeSeconds <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) return null;
            // Claims aninhadas do Admin SDK podem ser JToken (Newtonsoft).
            // Ler o payload do MESMO token já verificado evita reinterpretá-las
            // com um serializador incompatível, sem confiar em JWT não validado.
            using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(token.Split('.')[1]));
            return LerIdentidadeVerificada(payload.RootElement);
        }
        catch (FirebaseAuthException ex) when (ex.AuthErrorCode is AuthErrorCode.CertificateFetchFailed or AuthErrorCode.UnexpectedResponse)
        { throw new ProvedorAutenticacaoIndisponivelException(); }
        catch (FirebaseAuthException) { return null; }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { throw new ProvedorAutenticacaoIndisponivelException(); }
        catch (HttpRequestException) { throw new ProvedorAutenticacaoIndisponivelException(); }
        catch (ArgumentException) { return null; }
    }

    // Recebe somente claims já verificadas pelo Admin SDK; também exercitado por testes.
    public static IdentidadeGoogle? LerIdentidadeVerificada(JsonElement claims)
    {
        if (claims.ValueKind != JsonValueKind.Object ||
            !claims.TryGetProperty("email_verified", out var verified) || verified.ValueKind != JsonValueKind.True ||
            !claims.TryGetProperty("email", out var email) || email.ValueKind != JsonValueKind.String ||
            !claims.TryGetProperty("auth_time", out var authTime) || authTime.ValueKind != JsonValueKind.Number || !authTime.TryGetInt64(out var autenticadoEm) || autenticadoEm <= 0 ||
            !claims.TryGetProperty("firebase", out var firebase) || firebase.ValueKind != JsonValueKind.Object ||
            !firebase.TryGetProperty("sign_in_provider", out var provider) || provider.ValueKind != JsonValueKind.String || provider.GetString() != "google.com" ||
            !firebase.TryGetProperty("identities", out var identities) || identities.ValueKind != JsonValueKind.Object || !identities.TryGetProperty("google.com", out var subjects) ||
            subjects.ValueKind != JsonValueKind.Array || subjects.GetArrayLength() != 1 || subjects[0].ValueKind != JsonValueKind.String) return null;
        var subject = subjects[0].GetString();
        var address = email.GetString();
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 128 || string.IsNullOrWhiteSpace(address) || address.Length > 256) return null;
        var name = claims.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : "";
        return new(subject, address.Trim(), name ?? "", autenticadoEm);
    }

    public void Dispose() { if (_app?.IsValueCreated == true) _app.Value.Delete(); }
}
