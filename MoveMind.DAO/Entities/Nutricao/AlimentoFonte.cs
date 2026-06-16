namespace MoveMind.DAO.Entities.Nutricao
{
    public class AlimentoFonte
    {
        public int Id { get; set; }
        public int AlimentoId { get; set; }
        public int FonteId { get; set; }
        public int ImportacaoLoteId { get; set; }
        public string CodigoExterno { get; set; } = string.Empty;
        public string? UrlOrigem { get; set; }
        public string? NomeOriginal { get; set; }
        public string? GrupoOriginal { get; set; }
        public string? TipoAlimentoOriginal { get; set; }
        public string? NomeCientificoOriginal { get; set; }
        public string? TextoLista { get; set; }
        public string PayloadBruto { get; set; } = string.Empty;
        public string HashOrigem { get; set; } = string.Empty;
        public bool Ativo { get; set; } = true;
        public DateTime ImportadoEm { get; set; }

        public Alimento Alimento { get; set; } = null!;
        public Fonte Fonte { get; set; } = null!;
        public ImportacaoLote ImportacaoLote { get; set; } = null!;
        public ICollection<AlimentoNutrienteFonte> AlimentosNutrientesFonte { get; set; } = [];
        public ICollection<AlimentoNutriente> AlimentosNutrientes { get; set; } = [];
    }
}
