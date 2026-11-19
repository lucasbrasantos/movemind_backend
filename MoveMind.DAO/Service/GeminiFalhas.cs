using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MoveMind.DAO.Service
{
    internal static class GeminiFalhas
    {
        private static readonly HashSet<string> CodigosSeguros = new(StringComparer.OrdinalIgnoreCase)
        {
            "invalid_request", "invalid_argument", "failed_precondition", "unauthenticated", "permission_denied", "not_found",
            "model_not_found", "resource_exhausted", "rate_limit_exceeded", "quota_exceeded", "too_many_requests", "cancelled",
            "api_error", "internal", "unimplemented", "service_unavailable", "unavailable", "deadline_exceeded", "content_blocked",
            "payment_required", "authentication", "parameter_unknown", "out_of_range", "already_exists", "aborted"
        };

        public static IntegracaoAlimentacaoException Criar(string codigo, string? modelo = null, bool recuperavel = true,
            int? http = null, string? codigoProvedor = null, DateTime? tentarNovamenteEmUtc = null)
        {
            var detalhes = FalhasAnaliseRefeicao.Criar(codigo, recuperavel);
            detalhes.Modelo = modelo;
            detalhes.StatusHttpProvedor = http;
            detalhes.CodigoProvedor = codigoProvedor;
            detalhes.TentarNovamenteEmUtc = tentarNovamenteEmUtc;
            return new IntegracaoAlimentacaoException(codigo, recuperavel, detalhes);
        }

        public static IntegracaoAlimentacaoException Http(HttpResponseMessage response, string body, string modelo, GeminiOptions options)
        {
            string? codigoProvedor = null;
            var diaria = false;
            var cotaZero = false;
            var credenciais = false;
            var precondicao = false;
            var bloqueado = false;
            double? espera = null;
            try
            {
                using var document = JsonDocument.Parse(body);
                if (document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
                {
                    var code = Texto(error, "code");
                    var status = Texto(error, "status");
                    codigoProvedor = CodigoSeguro(code) ?? CodigoSeguro(status);
                    diaria = codigoProvedor == "quota_exceeded";
                    precondicao = codigoProvedor == "failed_precondition";
                    bloqueado = codigoProvedor == "content_blocked";
                    // Este texto e usado apenas para classificar. Nunca e salvo, exposto ou registrado em log.
                    var message = Texto(error, "message") ?? string.Empty;
                    diaria |= Regex.IsMatch(message, @"per.?day|daily|por dia", RegexOptions.IgnoreCase);
                    cotaZero = Regex.IsMatch(message, @"\blimit\s*:\s*0\b", RegexOptions.IgnoreCase);
                    if (error.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var detail in details.EnumerateArray().Where(d => d.ValueKind == JsonValueKind.Object))
                        {
                            var type = Texto(detail, "@type");
                            if (type?.EndsWith("google.rpc.RetryInfo", StringComparison.Ordinal) == true)
                            {
                                var delay = Texto(detail, "retryDelay");
                                if (delay?.EndsWith('s') == true && double.TryParse(delay[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
                                    && double.IsFinite(seconds) && seconds >= 0 && seconds <= 7 * 86400)
                                    espera = Math.Max(espera ?? 0, seconds);
                            }
                            if (type?.EndsWith("google.rpc.QuotaFailure", StringComparison.Ordinal) == true
                                && detail.TryGetProperty("violations", out var violations) && violations.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var violation in violations.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.Object))
                                {
                                    var metric = (Texto(violation, "quotaMetric") ?? string.Empty) + " " + (Texto(violation, "quotaId") ?? string.Empty);
                                    diaria |= Regex.IsMatch(metric, @"per.?day|daily", RegexOptions.IgnoreCase);
                                    cotaZero |= violation.TryGetProperty("quotaValue", out var value) && (value.ToString() == "0");
                                }
                            }
                            if (type?.EndsWith("google.rpc.ErrorInfo", StringComparison.Ordinal) == true)
                            {
                                var reason = Texto(detail, "reason");
                                credenciais |= reason is "API_KEY_INVALID" or "API_KEY_EXPIRED" or "API_KEY_SERVICE_BLOCKED";
                                precondicao |= reason is "BILLING_DISABLED" or "SERVICE_DISABLED" or "CONSUMER_INVALID";
                            }
                        }
                    }
                }
            }
            catch (JsonException) { /* Erro sem JSON ainda recebe tratamento pelo status HTTP. */ }
            if (response.Headers.RetryAfter?.Delta is TimeSpan delta)
                espera = Math.Max(espera ?? 0, Math.Max(0, delta.TotalSeconds));
            if (response.Headers.RetryAfter?.Date is DateTimeOffset date)
                espera = Math.Max(espera ?? 0, Math.Max(0, (date - DateTimeOffset.UtcNow).TotalSeconds));

            var (codigo, recuperavel) = response.StatusCode switch
            {
                HttpStatusCode.BadRequest when credenciais => ("GEMINI_CREDENCIAIS", false),
                HttpStatusCode.BadRequest when precondicao => ("GEMINI_PRECONDICAO", false),
                HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity or HttpStatusCode.RequestedRangeNotSatisfiable => ("GEMINI_REQUISICAO_INVALIDA", false),
                HttpStatusCode.PaymentRequired => ("GEMINI_SALDO_ESGOTADO", false),
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => ("GEMINI_CREDENCIAIS", false),
                HttpStatusCode.NotFound or HttpStatusCode.Gone => ("GEMINI_MODELO_NAO_ENCONTRADO", false),
                HttpStatusCode.RequestEntityTooLarge => ("GEMINI_IMAGEM_GRANDE", false),
                HttpStatusCode.UnsupportedMediaType => ("GEMINI_FORMATO_IMAGEM", false),
                HttpStatusCode.TooManyRequests when cotaZero => ("GEMINI_COTA_INDISPONIVEL", false),
                HttpStatusCode.TooManyRequests when diaria => ("GEMINI_COTA_DIARIA", true),
                HttpStatusCode.TooManyRequests => ("GEMINI_LIMITE", true),
                HttpStatusCode.ServiceUnavailable or HttpStatusCode.BadGateway => ("GEMINI_INDISPONIVEL", true),
                HttpStatusCode.InternalServerError => ("GEMINI_ERRO_INTERNO", true),
                HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout => ("GEMINI_TIMEOUT", true),
                HttpStatusCode.NotImplemented => ("GEMINI_MODELO_INCOMPATIVEL", false),
                HttpStatusCode.Conflict => ("GEMINI_CONFLITO", true),
                (HttpStatusCode)499 => ("GEMINI_CANCELADO", true),
                _ when bloqueado => ("GEMINI_CONTEUDO_BLOQUEADO", false),
                _ => ("GEMINI_FALHOU", true)
            };
            if (espera is null && codigo == "GEMINI_LIMITE") espera = Math.Clamp(options.EsperaLimiteSegundos, 1, 3600);
            if (espera is null && codigo is "GEMINI_INDISPONIVEL" or "GEMINI_ERRO_INTERNO")
                espera = Math.Clamp(options.EsperaIndisponibilidadeSegundos, 1, 3600);
            // Uma cota diaria nao recebe um prazo ficticio de minutos; o provedor pode informar o prazo real.
            DateTime? proxima = recuperavel && espera.HasValue ? DateTime.UtcNow.AddSeconds(Math.Clamp(Math.Ceiling(espera.Value), 0, 7 * 86400)) : null;
            return Criar(codigo, modelo, recuperavel, (int)response.StatusCode, codigoProvedor, proxima);
        }

        private static string? CodigoSeguro(string? codigo) => codigo is not null && CodigosSeguros.Contains(codigo) ? codigo.ToLowerInvariant() : null;
        private static string? Texto(JsonElement element, string name) => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }
}
