namespace MoveMind.DAO.Entities.Nutricao
{
    public class Fonte
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public string? UrlBase { get; set; }
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; }

        public ICollection<ImportacaoLote> ImportacoesLote { get; set; } = [];
        public ICollection<AlimentoFonte> AlimentosFonte { get; set; } = [];
        public ICollection<NutrienteFonte> NutrientesFonte { get; set; } = [];
        public ICollection<AlimentoNutriente> AlimentosNutrientesPrincipais { get; set; } = [];
        public ICollection<CacheNutricional> CachesNutricionais { get; set; } = [];
    }
}
