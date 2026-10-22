using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MoveMind.API.Services;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace MoveMind.Tests.Auth;

public sealed class FirebaseConfigurationTests : IDisposable
{
    private const string Credential = """{"type":"service_account","project_id":"movemind-520a8","private_key":"synthetic-key-never-log"}""";
    private readonly string _root = Path.Combine(Path.GetTempPath(), "movemind-firebase-tests-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> _files = [];

    private string WriteCredential(string content)
    {
        var path = Path.Combine(_root, "keys", "firebase-admin.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content, Encoding.UTF8);
        _files.Add(path);
        return path;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ArquivoUsaContentRootOuCaminhoAbsoluto(bool absolute)
    {
        var path = WriteCredential(Credential);
        var config = new FirebaseAdminOptions { ServiceAccountJsonPath = absolute ? path : "keys/firebase-admin.json" };
        Assert.Equal(Credential, FirebaseGoogleVerifier.CarregarCredencial(config, _root));
    }

    [Fact]
    public void Base64ContinuaCompativelETemPrioridadeSemLerArquivoAusente()
    {
        var config = new FirebaseAdminOptions {
            ServiceAccountJsonPath = "keys/arquivo-ausente.json",
            ServiceAccountJsonBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(Credential))
        };
        Assert.Equal(Credential, FirebaseGoogleVerifier.CarregarCredencial(config, _root));
    }

    [Theory]
    [InlineData("project_missing", "ProjectId")]
    [InlineData("credential_missing", "ServiceAccountJsonPath")]
    [InlineData("base64_invalid", "Base64 válido")]
    [InlineData("json_invalid", "JSON válido")]
    [InlineData("client_json", "conta de serviço")]
    [InlineData("project_mismatch", "não corresponde")]
    public void ConfiguracaoInvalidaExplicaCausaSemExporCredencial(string scenario, string expected)
    {
        var json = scenario switch {
            "json_invalid" => "{synthetic-key-never-log",
            "client_json" => """{"project_info":{"project_id":"movemind-520a8"}}""",
            "project_mismatch" => Credential.Replace("movemind-520a8", "other-project"),
            _ => Credential
        };
        var config = new FirebaseAdminOptions {
            ProjectId = scenario == "project_missing" ? "" : "movemind-520a8",
            ServiceAccountJsonBase64 = scenario == "credential_missing" ? "" :
                scenario == "base64_invalid" ? "invalid-base64!" : Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
        };
        var error = Assert.Throws<ProvedorAutenticacaoIndisponivelException>(() => FirebaseGoogleVerifier.CarregarCredencial(config, _root));
        Assert.Contains(expected, error.Message);
        Assert.DoesNotContain("synthetic-key-never-log", error.ToString());
        if (scenario != "credential_missing") Assert.DoesNotContain(config.ServiceAccountJsonBase64, error.ToString());
    }

    [Fact]
    public async Task ArquivoAusenteMantemDiagnosticoNaExcecaoDoVerificador()
    {
        Directory.CreateDirectory(_root);
        var config = new FirebaseAdminOptions { ServiceAccountJsonPath = "firebase-admin.json" };
        using var verifier = new FirebaseGoogleVerifier(Options.Create(config), new TestEnvironment(_root));
        var error = await Assert.ThrowsAsync<ProvedorAutenticacaoIndisponivelException>(() => verifier.VerificarAsync("invalid-token"));
        Assert.Contains("não encontrado", error.Message);
        Assert.Contains("ServiceAccountJsonPath", error.Message);
    }

    [Fact]
    public async Task InicializaSdkComArquivoRelativoSemPrecisarDeBase64()
    {
        using var key = RSA.Create(2048);
        WriteCredential(JsonSerializer.Serialize(new {
            type = "service_account", project_id = "movemind-520a8", private_key_id = "synthetic-key-id",
            private_key = key.ExportPkcs8PrivateKeyPem(), client_email = "synthetic@movemind-520a8.iam.gserviceaccount.com",
            client_id = "1234567890", token_uri = "https://oauth2.googleapis.com/token"
        }));
        var config = new FirebaseAdminOptions { ServiceAccountJsonPath = "keys/firebase-admin.json" };
        using var verifier = new FirebaseGoogleVerifier(Options.Create(config), new TestEnvironment(_root));
        // O SDK inicializa com a chave local; o formato inválido é recusado antes de qualquer HTTP.
        Assert.Null(await verifier.VerificarAsync("invalid-token"));
    }

    public void Dispose()
    {
        foreach (var file in _files) File.Delete(file);
        var keys = Path.Combine(_root, "keys");
        if (Directory.Exists(keys)) Directory.Delete(keys);
        if (Directory.Exists(_root)) Directory.Delete(_root);
    }

    private sealed class TestEnvironment(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "MoveMind.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
