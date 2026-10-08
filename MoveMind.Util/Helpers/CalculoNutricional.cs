namespace MoveMind.Util.Helpers
{
    public class NutrienteBase
    {
        public int? NutrienteId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Unidade { get; set; } = string.Empty;
        public string Fonte { get; set; } = "Manual";
        public decimal? QuantidadePor100g { get; set; }
        public bool PossuiTrace { get; set; }
    }

    public class NutrienteConsumido : NutrienteBase
    {
        public decimal? Quantidade { get; set; }
        public decimal BaseQuantidade { get; set; } = 100m;
        public string BaseUnidade { get; set; } = "g";
    }

    public class TotalNutriente
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Unidade { get; set; } = string.Empty;
        public decimal? Quantidade { get; set; }
        public bool Completo { get; set; }
        public bool PossuiTrace { get; set; }
        public int ItensComInformacao { get; set; }
        public int TotalItens { get; set; }
    }

    public static class CalculoNutricional
    {
        public static readonly (string Codigo, string Nome, string Unidade)[] Resumo =
        [
            ("ENERGIA_KCAL", "Energia", "kcal"),
            ("CARBOIDRATO_DISPONIVEL_G", "Carboidrato disponivel", "g"),
            ("PROTEINAS_G", "Proteinas", "g"),
            ("GORDURAS_G", "Lipídios", "g"),
            ("FIBRAS_G", "Fibra alimentar", "g"),
            ("SODIO_MG", "Sodio", "mg"),
            ("ACUCARES_G", "Acucares totais", "g")
        ];

        public static string CodigoResumo(string codigo) => codigo.StartsWith("TBCA_", StringComparison.Ordinal)
            ? codigo[5..] : codigo;

        public static NutrienteConsumido[] Calcular(IEnumerable<NutrienteBase> nutrientes, decimal gramas)
        {
            if (gramas <= 0 || gramas > 100000m || decimal.Round(gramas, 3) != gramas)
                throw new ArgumentOutOfRangeException(nameof(gramas));
            return nutrientes.Select(n => new NutrienteConsumido
            {
                NutrienteId = n.NutrienteId, Codigo = n.Codigo, Nome = n.Nome, Unidade = n.Unidade,
                Fonte = n.Fonte, QuantidadePor100g = n.QuantidadePor100g, PossuiTrace = n.PossuiTrace,
                Quantidade = n.PossuiTrace || !n.QuantidadePor100g.HasValue ? null
                    : decimal.Round(n.QuantidadePor100g.Value * gramas / 100m, 6, MidpointRounding.AwayFromZero)
            }).ToArray();
        }

        public static TotalNutriente[] Totalizar(IEnumerable<IEnumerable<NutrienteConsumido>> itens)
        {
            var bases = itens.Select(i => i.ToArray()).ToArray();
            return Resumo.Select(def =>
            {
                var valores = bases.Select(i => i.FirstOrDefault(n => CodigoResumo(n.Codigo) == def.Codigo && n.Unidade == def.Unidade)).ToArray();
                var informados = valores.Where(n => n?.Quantidade.HasValue == true && !n.PossuiTrace).ToArray();
                return new TotalNutriente
                {
                    Codigo = def.Codigo, Nome = def.Nome, Unidade = def.Unidade,
                    Quantidade = informados.Length == 0 ? null
                        : decimal.Round(informados.Sum(n => n!.Quantidade!.Value), 2, MidpointRounding.AwayFromZero),
                    Completo = bases.Length > 0 && informados.Length == bases.Length,
                    PossuiTrace = valores.Any(n => n?.PossuiTrace == true),
                    ItensComInformacao = informados.Length, TotalItens = bases.Length
                };
            }).ToArray();
        }
    }
}
