namespace MoveMind.DAO.Entities.Nutricao
{
    public class AlimentoNutrienteFonte
    {
        public int Id { get; set; }
        public int AlimentoFonteId { get; set; }
        public int NutrienteFonteId { get; set; }
        public int ImportacaoLoteId { get; set; }
        public string ValorOriginal { get; set; } = string.Empty;
        public bool EhTrace { get; set; }
        public decimal? ValorNumerico { get; set; }
        public decimal BaseQuantidade { get; set; } = 100;
        public string BaseUnidade { get; set; } = "g";
        public string? ReferenciaDescricao { get; set; }
        public decimal? QuantidadePor100g { get; set; }
        public decimal? QuantidadePorPorcao { get; set; }
        public string? PayloadBruto { get; set; }
        public DateTime ImportadoEm { get; set; }

        public AlimentoFonte AlimentoFonte { get; set; } = null!;
        public NutrienteFonte NutrienteFonte { get; set; } = null!;
        public ImportacaoLote ImportacaoLote { get; set; } = null!;
    }
}
