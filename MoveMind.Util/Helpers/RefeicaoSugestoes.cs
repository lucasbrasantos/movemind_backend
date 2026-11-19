namespace MoveMind.Util.Helpers
{
    public static class RefeicaoSugestoes
    {
        public static string Categoria(DateTime horarioCivil) => horarioCivil.Hour switch
        {
            >= 5 and < 11 => "Café da manhã",
            >= 11 and < 15 => "Almoço",
            >= 15 and < 18 => "Lanche",
            >= 18 and < 23 => "Jantar",
            _ => "Ceia"
        };

        public static bool ValidarEstimativa(IReadOnlyDictionary<string, decimal?> valores)
        {
            if (valores.Count == 0 || valores.Any(v => !ResumoCodigos.Contains(v.Key) || v.Value < 0
                || v.Value.HasValue && decimal.Round(v.Value.Value, 6) != v.Value.Value)) return false;
            foreach (var (codigo, valor) in valores)
                if (valor > (codigo == "ENERGIA_KCAL" ? 1000m : codigo == "SODIO_MG" ? 100000m : 100m)) return false;
            var massa = new[] { "PROTEINAS_G", "GORDURAS_G", "CARBOIDRATO_DISPONIVEL_G", "FIBRAS_G" }
                .Sum(c => valores.GetValueOrDefault(c) ?? 0m);
            if (massa > 100m) return false;
            var acucar = valores.GetValueOrDefault("ACUCARES_G");
            var carboidrato = valores.GetValueOrDefault("CARBOIDRATO_DISPONIVEL_G");
            return (!acucar.HasValue || !carboidrato.HasValue || acucar <= carboidrato)
                && valores.Any(v => v.Key != "ACUCARES_G" && v.Value.HasValue);
        }

        private static readonly HashSet<string> ResumoCodigos = CalculoNutricional.Resumo.Select(n => n.Codigo).ToHashSet();
    }
}
