namespace MoveMind.DAO.Entities.Nutricao
{
    public class AlimentoNutriente
    {
        public int Id { get; set; }
        public int AlimentoId { get; set; }
        public int NutrienteId { get; set; }
        public int FontePrincipalId { get; set; }
        public int? ImportacaoLoteId { get; set; }
        public int? AlimentoFonteId { get; set; }
        public int? NutrienteFonteId { get; set; }
        public decimal? QuantidadePor100g { get; set; }
        public decimal? QuantidadePorPorcao { get; set; }
        public string? PorcaoDescricao { get; set; }
        public bool PossuiTrace { get; set; }
        public float? NivelConfianca { get; set; }
        public DateTime AtualizadoEm { get; set; }
        public bool Ativo { get; set; } = true;
        public string? Observacoes { get; set; }

        public Alimento Alimento { get; set; } = null!;
        public Nutriente Nutriente { get; set; } = null!;
        public Fonte FontePrincipal { get; set; } = null!;
        public ImportacaoLote? ImportacaoLote { get; set; }
        public AlimentoFonte? AlimentoFonte { get; set; }
        public NutrienteFonte? NutrienteFonte { get; set; }
    }
}
