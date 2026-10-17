using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MoveMind.DAO.Service
{
    // Adaptador do formato TBCA; novas fontes devem ter seu proprio perfil, sem heuristica de unidades.
    public static class TbcaJsonlPerfil
    {
        public sealed record Componente(string Codigo, string Nome, string Unidade, string Grupo,
            string Original, string UnidadeOriginal, string ValorOriginal, decimal? Valor, bool Trace,
            string Payload, string Hash, string PayloadRelacao, string HashRelacao);
        public sealed record Alimento(string Codigo, string Nome, string Descricao, string Categoria, string Url,
            string Grupo, string Tipo, string Cientifico, string TextoLista, string Payload, string Hash,
            Componente[] Componentes, string Cache);
        private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        private static readonly Dictionary<string, (string Nome, string Unidade, string Codigo)> Equivalencias = new()
        {
            ["energia|kcal"] = ("Energia", "kcal", "ENERGIA_KCAL"),
            ["energia|kj"] = ("Energia", "kJ", "ENERGIA_KJ"),
            ["carboidrato total|g"] = ("Carboidratos", "g", "CARBOIDRATOS_G"),
            ["carboidrato disponivel|g"] = ("Carboidrato disponivel", "g", "CARBOIDRATO_DISPONIVEL_G"),
            ["proteina|g"] = ("Proteinas", "g", "PROTEINAS_G"),
            ["proteina vegetal|g"] = ("Proteina vegetal", "g", "PROTEINA_VEGETAL_G"),
            ["proteina animal|g"] = ("Proteina animal", "g", "PROTEINA_ANIMAL_G"),
            ["lipidios|g"] = ("Gorduras", "g", "GORDURAS_G"),
            ["fibra alimentar|g"] = ("Fibras", "g", "FIBRAS_G"),
            ["acucar total|g"] = ("Acucares totais", "g", "ACUCARES_G"),
            ["acucares totais|g"] = ("Acucares totais", "g", "ACUCARES_G"),
            ["acucar de adicao|g"] = ("Acucar de adicao", "g", "ACUCAR_ADICIONADO_G"),
            ["gordura de adicao|g"] = ("Gordura de adicao", "g", "GORDURA_ADICIONADA_G"),
            ["sal de adicao|g"] = ("Sal de adicao", "g", "SAL_DE_ADICAO_G"),
            ["sodio|mg"] = ("Sodio", "mg", "SODIO_MG"),
            ["calcio|mg"] = ("Calcio", "mg", "CALCIO_MG"),
            ["ferro|mg"] = ("Ferro", "mg", "FERRO_MG"),
            ["magnesio|mg"] = ("Magnesio", "mg", "MAGNESIO_MG"),
            ["fosforo|mg"] = ("Fosforo", "mg", "FOSFORO_MG"),
            ["potassio|mg"] = ("Potassio", "mg", "POTASSIO_MG"),
            ["zinco|mg"] = ("Zinco", "mg", "ZINCO_MG"),
            ["cobre|mg"] = ("Cobre", "mg", "COBRE_MG"),
            ["manganes|mg"] = ("Manganes", "mg", "MANGANES_MG"),
            ["selenio|mcg"] = ("Selenio", "mcg", "SELENIO_MCG"),
            ["colesterol|mg"] = ("Colesterol", "mg", "COLESTEROL_MG"),
        };
        private static string Normalizar(string? value) => Regex.Replace(value ?? "", @"\s+", " ").Trim();
        private static string Texto(JsonElement root, string name) => root.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null ? Normalizar(v.ToString()) : "";
        private static string Ascii(string v) => new(v.Normalize(NormalizationForm.FormKD).Where(c => c < 128).ToArray());
        private static string Slug(string v) => Regex.Replace(Ascii(v).ToUpperInvariant(), "[^A-Z0-9]+", "_").Trim('_');
        public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
        public static string Canonico(object value)
        {
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(value, Json));
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })) Escrever(doc.RootElement, writer);
            return Encoding.UTF8.GetString(stream.ToArray());
        }
        private static void Escrever(JsonElement e, Utf8JsonWriter w)
        {
            if (e.ValueKind == JsonValueKind.Object)
            { w.WriteStartObject(); foreach (var p in e.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal)) { w.WritePropertyName(p.Name); Escrever(p.Value, w); } w.WriteEndObject(); }
            else if (e.ValueKind == JsonValueKind.Array) { w.WriteStartArray(); foreach (var v in e.EnumerateArray()) Escrever(v, w); w.WriteEndArray(); }
            else e.WriteTo(w);
        }
        private static string Grupo(string nome)
        {
            var n = Ascii(nome).ToLowerInvariant();
            if (n.Contains("fibra")) return "Fibras e digestao";
            if (new[] { "colesterol", "graxo", "lipid", "gord" }.Any(n.Contains)) return "Macronutrientes";
            if (n.Contains("vitamin")) return "Vitaminas";
            if (new[] { "calcio", "ferro", "magnesio", "fosforo", "potassio", "sodio", "zinco", "cobre", "manganes", "selenio" }.Any(n.Contains)) return "Minerais";
            return new[] { "energia", "carboidr", "prote", "lipid", "acucar", "alcool", "cinza", "umidade" }.Any(n.Contains) ? "Macronutrientes" : "Composicao geral";
        }
        private static decimal? Valor(string text) => decimal.TryParse(text.Replace(".", "").Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) && n >= 0 ? n : null;
        // Python serializa float integral com .0. Preservar a forma para hashes identicos no importador.
        private static JsonElement NumeroPython(decimal? valor)
        {
            using var doc = JsonDocument.Parse(valor.HasValue ? ((double)valor.Value).ToString("0.0################", CultureInfo.InvariantCulture) : "null");
            return doc.RootElement.Clone();
        }
        public static Alimento Ler(string line)
        {
            using var doc = JsonDocument.Parse(line); var root = doc.RootElement;
            var campos = new[] { "codigo", "nome", "descricao", "grupo", "categoria", "tipo_alimento", "nome_cientifico", "fonte_dados", "url_origem", "texto_lista" };
            var food = campos.ToDictionary(k => k, k => (object?)Texto(root, k));
            if ((string)food["fonte_dados"]! == "") food["fonte_dados"] = "TBCA";
            var raw = root.GetProperty("nutrientes").EnumerateArray().Select(n => new Dictionary<string, object?>
            { ["componente"] = Texto(n, "componente"), ["unidade"] = Texto(n, "unidade"),
                ["valor_por_100g"] = n.TryGetProperty("valor_por_100g", out var v) ? v.Clone() : null, ["valor_bruto"] = Texto(n, "valor_bruto") }).ToArray();
            food["nutrientes"] = raw;
            var payload = Canonico(food); var codigoFood = (string)food["codigo"]!;
            if (codigoFood.Length == 0 || ((string)food["nome"]!).Length == 0) throw new FormatException("Registro TBCA sem codigo ou nome.");
            var componentes = new List<Componente>(); var resumo = new List<object>();
            foreach (var n in raw)
            {
                var original = (string)n["componente"]!; var unit = (string)n["unidade"]!; var texto = (string)n["valor_bruto"]!;
                if (original.Length == 0 || unit.Length == 0) continue;
                var def = Equivalencias.GetValueOrDefault(Ascii(original).ToLowerInvariant() + "|" + unit.ToLowerInvariant(), (original, unit, Slug(original) + "_" + Slug(unit)));
                var codigo = "TBCA_" + def.Item3; var grupo = Grupo(def.Item1); var tr = texto.Equals("tr", StringComparison.OrdinalIgnoreCase); var valor = Valor(texto);
                var np = new { componente = original, unidade = unit, grupo };
                var hashN = Hash(Canonico(new { fonte = "TBCA", componente = original, unidade = unit, payload = np }));
                var rp = new Dictionary<string, object?> { ["alimento_codigo"] = codigoFood, ["alimento_nome"] = food["nome"], ["alimento_url"] = food["url_origem"],
                    ["nutriente"] = np, ["valor_original"] = texto, ["valor_numerico"] = NumeroPython(valor), ["eh_trace"] = tr };
                var hashR = Hash(Canonico(new { fonte = "TBCA", alimento_codigo = codigoFood, nutriente_codigo = codigo, valor_original = texto, payload = rp }));
                rp["hash_origem"] = hashR;
                componentes.Add(new(codigo, def.Item1, def.Item2, grupo, original, unit, texto, valor, tr, Canonico(np), hashN, Canonico(rp), hashR));
                resumo.Add(new { codigo, nome = original, unidade = unit, valor_original = texto, valor_numerico = NumeroPython(valor), eh_trace = tr });
            }
            var cache = campos.Where(c => c != "fonte_dados" && c != "texto_lista").ToDictionary(c => c, c => food[c]);
            cache["fonte"] = "TBCA"; cache["nutrientes"] = resumo; cache["trace_count"] = componentes.Count(c => c.Trace);
            return new(codigoFood, (string)food["nome"]!, (string)food["descricao"]!, (string)food["categoria"]!, (string)food["url_origem"]!,
                (string)food["grupo"]!, (string)food["tipo_alimento"]!, (string)food["nome_cientifico"]!, (string)food["texto_lista"]!, payload, Hash(payload), componentes.ToArray(), Canonico(cache));
        }
    }
}
