using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Http;
using Microsoft.IdentityModel.Tokens;
using MoveMind.API.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Xunit;

namespace MoveMind.Tests.Auth;

public class FirebaseGoogleVerifierTests
{
    [Theory]
    [InlineData("valid", true)]
    [InlineData("signature", false)]
    [InlineData("expired", false)]
    [InlineData("revoked", false)]
    [InlineData("project", false)]
    [InlineData("provider", false)]
    [InlineData("email", false)]
    public async Task AdminSdkValidaTokenRealComHttpSimuladoSemAcessarGoogle(string scenario, bool expected)
    {
        using var rsa = RSA.Create(2048);
        var now = DateTimeOffset.UtcNow;
        var kid = Guid.NewGuid().ToString("N");
        var cert = new CertificateRequest("CN=MoveMind SDK tests", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        using var certificate = cert;
        var network = new SdkNetwork(kid, certificate.ExportCertificatePem(), scenario == "revoked" ? now.AddHours(1).ToUnixTimeSeconds() : 0);
        var app = FirebaseApp.Create(new AppOptions {
            ProjectId = "movemind-520a8", Credential = GoogleCredential.FromAccessToken("synthetic-test-credential"),
            HttpClientFactory = network,
        }, "sdk-test-" + kid);
        try
        {
            using var otherRsa = RSA.Create(2048);
            var payload = new JwtPayload {
                ["iss"] = "https://securetoken.google.com/" + (scenario == "project" ? "other-project" : "movemind-520a8"),
                ["aud"] = scenario == "project" ? "other-project" : "movemind-520a8",
                ["sub"] = "firebase-uid-different-from-google-subject",
                ["iat"] = now.AddMinutes(-10).ToUnixTimeSeconds(),
                ["auth_time"] = now.AddMinutes(-10).ToUnixTimeSeconds(),
                ["exp"] = scenario == "expired" ? now.AddMinutes(-5).ToUnixTimeSeconds() : now.AddHours(1).ToUnixTimeSeconds(),
                ["email"] = "sdk@example.test", ["email_verified"] = scenario != "email", ["name"] = "Pessoa SDK",
                ["firebase"] = new Dictionary<string, object> {
                    ["sign_in_provider"] = scenario == "provider" ? "password" : "google.com",
                    ["identities"] = new Dictionary<string, string[]> { ["google.com"] = ["stable-google-subject"] }
                }
            };
            var key = new RsaSecurityKey(scenario == "signature" ? otherRsa : rsa) { KeyId = kid };
            var token = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(new JwtHeader(new SigningCredentials(key, SecurityAlgorithms.RsaSha256)), payload));
            using var verifier = new FirebaseGoogleVerifier(FirebaseAuth.GetAuth(app));
            var identity = await verifier.VerificarAsync(token);
            Assert.Equal(expected, identity is not null);
            if (expected)
            {
                Assert.Equal("stable-google-subject", identity!.Subject);
                Assert.Equal("sdk@example.test", identity.Email);
                Assert.Equal(now.AddMinutes(-10).ToUnixTimeSeconds(), identity.AutenticadoEm);
                Assert.True(network.CertificateRequests > 0);
                Assert.True(network.UserRequests > 0);
            }
        }
        finally { app.Delete(); }
    }

    private sealed class SdkNetwork(string kid, string certificate, long validSince) : Google.Apis.Http.HttpClientFactory
    {
        private readonly string _kid = kid;
        private readonly string _certificate = certificate;
        private readonly long _validSince = validSince;
        public int CertificateRequests;
        public int UserRequests;
        protected override HttpMessageHandler CreateHandler(CreateHttpClientArgs args) => new Handler(this);
        private sealed class Handler(SdkNetwork network) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                object body;
                if (request.RequestUri!.AbsolutePath.Contains("/metadata/x509/"))
                {
                    Interlocked.Increment(ref network.CertificateRequests);
                    body = new Dictionary<string, string> { [network._kid] = network._certificate };
                }
                else if (request.RequestUri.AbsolutePath.Contains("accounts:lookup"))
                {
                    Interlocked.Increment(ref network.UserRequests);
                    body = new { users = new[] { new { localId = "firebase-uid-different-from-google-subject", email = "sdk@example.test", emailVerified = true,
                        validSince = network._validSince.ToString(), disabled = false } } };
                }
                else throw new InvalidOperationException("Chamada SDK não prevista no teste: " + request.RequestUri.AbsolutePath);
                var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
                response.Headers.CacheControl = new() { MaxAge = TimeSpan.FromHours(1) };
                return Task.FromResult(response);
            }
        }
    }
}
