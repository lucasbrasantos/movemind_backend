using Microsoft.Extensions.Options;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace MoveMind.DAO.Service
{
    public class SupabaseImagemRefeicaoStorage : IImagemRefeicaoStorage
    {
        private readonly HttpClient _http;
        private readonly SupabaseOptions _options;
        private readonly AnaliseRefeicaoOptions _analiseOptions;

        public SupabaseImagemRefeicaoStorage(HttpClient http, IOptions<SupabaseOptions> options, IOptions<AnaliseRefeicaoOptions> analiseOptions)
        {
            _http = http;
            _options = options.Value;
            _analiseOptions = analiseOptions.Value;
        }

        public bool Configurado => Uri.TryCreate(_options.Url, UriKind.Absolute, out var url) && url.Scheme == "https"
            && !string.IsNullOrWhiteSpace(_options.SecretKey) && !string.IsNullOrWhiteSpace(_options.Bucket);

        private HttpRequestMessage Request(HttpMethod method, string rota)
        {
            if (!Configurado) throw new IntegracaoAlimentacaoException("STORAGE_NAO_CONFIGURADO");
            var request = new HttpRequestMessage(method, $"{_options.Url.TrimEnd('/')}/storage/v1/{rota}");
            request.Headers.Add("apikey", _options.SecretKey);
            // Somente a chave legada service_role e JWT; sb_secret_ deve ficar no header apikey.
            if (!_options.SecretKey.StartsWith("sb_secret_", StringComparison.Ordinal))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.SecretKey);
            return request;
        }

        private string Caminho(string objeto)
        {
            if (objeto.Split('/').Any(p => p.Length == 0 || p is "." or "..")) throw new ArgumentException("Referencia de objeto invalida.");
            return $"{Uri.EscapeDataString(_options.Bucket)}/{string.Join('/', objeto.Split('/').Select(Uri.EscapeDataString))}";
        }

        private async Task<HttpResponseMessage> ExecutarAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(_options.TimeoutSegundos, 1, 300)));
            try
            {
                return await _http.SendAsync(request, HttpCompletionOption.ResponseContentRead, timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new IntegracaoAlimentacaoException("STORAGE_TIMEOUT");
            }
            catch (HttpRequestException) { throw new IntegracaoAlimentacaoException("STORAGE_INDISPONIVEL"); }
        }

        private static void Validar(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
                throw new IntegracaoAlimentacaoException(response.StatusCode == HttpStatusCode.TooManyRequests ? "STORAGE_LIMITE" : "STORAGE_FALHOU");
        }

        private async Task GarantirBucketPrivadoAsync(CancellationToken cancellationToken)
        {
            using var request = Request(HttpMethod.Get, $"bucket/{Uri.EscapeDataString(_options.Bucket)}");
            using var response = await ExecutarAsync(request, cancellationToken);
            Validar(response);
            try
            {
                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                if (!document.RootElement.TryGetProperty("public", out var publico) || publico.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    throw new IntegracaoAlimentacaoException("STORAGE_BUCKET_INVALIDO");
                if (publico.GetBoolean()) throw new IntegracaoAlimentacaoException("STORAGE_BUCKET_PUBLICO", false);
            }
            catch (JsonException) { throw new IntegracaoAlimentacaoException("STORAGE_RESPOSTA_INVALIDA"); }
        }

        public async Task EnviarAsync(string objeto, byte[] imagem, string contentType, CancellationToken cancellationToken = default)
        {
            await GarantirBucketPrivadoAsync(cancellationToken);
            using var request = Request(HttpMethod.Post, $"object/{Caminho(objeto)}");
            request.Content = new ByteArrayContent(imagem);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            request.Headers.Add("x-upsert", "false");
            using var response = await ExecutarAsync(request, cancellationToken);
            Validar(response);
        }

        public async Task<byte[]> LerAsync(string objeto, CancellationToken cancellationToken = default)
        {
            await GarantirBucketPrivadoAsync(cancellationToken);
            using var request = Request(HttpMethod.Get, $"object/authenticated/{Caminho(objeto)}");
            using var response = await ExecutarAsync(request, cancellationToken);
            Validar(response);
            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (bytes.Length > _analiseOptions.ImagemMaxBytes) throw new IntegracaoAlimentacaoException("IMAGEM_ARMAZENADA_INVALIDA", false);
            return bytes;
        }

        public async Task<FotoRefeicaoResponseDTO> AssinarAsync(string objeto, CancellationToken cancellationToken = default)
        {
            await GarantirBucketPrivadoAsync(cancellationToken);
            using var request = Request(HttpMethod.Post, $"object/sign/{Caminho(objeto)}");
            var duracao = Math.Clamp(_options.UrlValidadeSegundos, 1, 300);
            request.Content = JsonContent.Create(new { expiresIn = duracao });
            using var response = await ExecutarAsync(request, cancellationToken);
            Validar(response);
            try
            {
                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                var assinada = document.RootElement.GetProperty("signedURL").GetString();
                if (string.IsNullOrWhiteSpace(assinada) || !assinada.StartsWith("/object/sign/", StringComparison.Ordinal))
                    throw new IntegracaoAlimentacaoException("STORAGE_RESPOSTA_INVALIDA");
                return new FotoRefeicaoResponseDTO
                {
                    Url = $"{_options.Url.TrimEnd('/')}/storage/v1{assinada}", ExpiraEmUtc = DateTime.UtcNow.AddSeconds(duracao)
                };
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            { throw new IntegracaoAlimentacaoException("STORAGE_RESPOSTA_INVALIDA"); }
        }

        public async Task ExcluirAsync(string objeto, CancellationToken cancellationToken = default)
        {
            using var request = Request(HttpMethod.Delete, $"object/{Caminho(objeto)}");
            using var response = await ExecutarAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return;
            Validar(response);
        }
    }
}
