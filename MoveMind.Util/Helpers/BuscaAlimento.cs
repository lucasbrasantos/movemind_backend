using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MoveMind.Util.Helpers;

/// <summary>Contrato versionado compartilhado pela indexacao e pelas consultas.</summary>
public static class BuscaAlimento
{
    public const int Versao = 1;
    public static readonly HashSet<string> Preparos = ["cru", "cozido", "grelhado", "assado", "frito", "tostado"];
    public static readonly HashSet<string> Formas = ["farinha", "papa", "mingau", "mistura", "bolo", "biscoito", "pao", "sopa", "salada", "molho", "suco", "pure", "farofa", "omelete", "tortilha", "sanduiche", "pizza", "torta", "torrada"];
    private static readonly HashSet<string> Ignorados = ["de", "do", "da", "dos", "das", "em", "e", "com", "sem", "brasil"];
    private static readonly Regex Abreviacoes = new(@"\b([cs])\s*/", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Qualificadores = new(@"\b(com|sem)\s+(sal|acucar|oleo)\b", RegexOptions.Compiled);
    private static readonly Dictionary<string, string> Sinonimos = new(StringComparer.Ordinal)
    {
        ["aipim"] = "mandioca", ["macaxeira"] = "mandioca", ["feijoes"] = "feijao", ["ovos"] = "ovo", ["salsinha"] = "salsa",
        ["paes"] = "pao", ["torradas"] = "torrada", ["torrado"] = "tostado", ["torrados"] = "tostado", ["tostada"] = "tostado", ["tostados"] = "tostado",
        ["cozida"] = "cozido", ["cozidas"] = "cozido", ["cozidos"] = "cozido", ["crua"] = "cru", ["cruas"] = "cru", ["crus"] = "cru",
        ["grelhada"] = "grelhado", ["grelhadas"] = "grelhado", ["grelhados"] = "grelhado",
        ["assada"] = "assado", ["assadas"] = "assado", ["assados"] = "assado", ["frita"] = "frito", ["fritas"] = "frito", ["fritos"] = "frito"
    };
    public static string Normalizar(string? texto)
    {
        var sb = new StringBuilder();
        foreach (var c in Abreviacoes.Replace(texto ?? "", m => m.Groups[1].Value.Equals("s", StringComparison.OrdinalIgnoreCase) ? "sem " : "com ")
            .ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => Sinonimos.GetValueOrDefault(t, t)));
    }
    public static string[] Termos(string? texto) => Normalizar(texto).Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(t => t.Length is > 1 and <= 64 && !Ignorados.Contains(t)).Distinct(StringComparer.Ordinal).ToArray();
    public static string[] Filtros(string? texto) => Qualificadores.Matches(Normalizar(texto)).Select(m => m.Value).Distinct().ToArray();
    public static string[] Identidade(string? texto)
    {
        // Sal, oleo e acucar tambem sao alimentos. Remover apenas quando qualificam outro alimento.
        var termos = Termos(Qualificadores.Replace(Normalizar(texto), " ")).Except(Preparos).ToArray();
        // A forma torrada e uma apresentacao de pao; nunca equivale a torta.
        return termos.Select(t => t == "torrada" ? "pao" : t).Distinct().ToArray();
    }
}
