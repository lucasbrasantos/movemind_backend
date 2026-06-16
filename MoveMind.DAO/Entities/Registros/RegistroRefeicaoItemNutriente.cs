using MoveMind.DAO.Entities.Nutricao;

namespace MoveMind.DAO.Entities.Registros
{
    public class RegistroRefeicaoItemNutriente
    {
        public int Id { get; set; }
        public int RegistroRefeicaoItemId { get; set; }
        public int NutrienteId { get; set; }
        public decimal Quantidade { get; set; }
        public string Unidade { get; set; } = string.Empty;

        public RegistroRefeicaoItem RegistroRefeicaoItem { get; set; } = null!;
        public Nutriente Nutriente { get; set; } = null!;
    }
}
