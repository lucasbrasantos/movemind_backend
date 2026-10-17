using MoveMind.DAO.Entities.Nutricao;

namespace MoveMind.DAO.Entities.Registros
{
    public class RegistroRefeicaoItem
    {
        public int Id { get; set; }
        public int RegistroRefeicaoId { get; set; }
        public int? AlimentoId { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public decimal Quantidade { get; set; }
        public string Unidade { get; set; } = string.Empty;
        public decimal? Calorias { get; set; }
        public decimal? Carboidratos { get; set; }
        public decimal? Proteinas { get; set; }
        public decimal? Gorduras { get; set; }
        public decimal? Fibras { get; set; }
        public decimal? Sodio { get; set; }
        public decimal? Acucares { get; set; }
        public string FonteDados { get; set; } = "Manual";
        public float? NivelConfianca { get; set; }
        public string? Observacoes { get; set; }
        // Base historica por 100 g, inclusive para itens manuais sem catalogo.
        public string? BaseNutricionalJson { get; set; }
        public string? ProvenienciaJson { get; set; }

        public RegistroRefeicao RegistroRefeicao { get; set; } = null!;
        public Alimento? Alimento { get; set; }
        public ICollection<RegistroRefeicaoItemNutriente> Nutrientes { get; set; } = [];
    }
}
