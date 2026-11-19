using MoveMind.DAO.Entities.Registros;

namespace MoveMind.DAO.Entities.Nutricao
{
    public class Alimento
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public string? Categoria { get; set; }
        public string? Marca { get; set; }
        public string? CodigoBarras { get; set; }
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; }
        public DateTime? AtualizadoEm { get; set; }
        public int VersaoIndiceBusca { get; set; }

        public ICollection<AlimentoFonte> AlimentosFonte { get; set; } = [];
        public ICollection<AlimentoNutriente> AlimentosNutrientes { get; set; } = [];
        public ICollection<CacheNutricional> CachesNutricionais { get; set; } = [];
        public ICollection<RegistroRefeicaoItem> RegistrosRefeicaoItem { get; set; } = [];
    }
}
