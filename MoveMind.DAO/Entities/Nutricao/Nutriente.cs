using MoveMind.DAO.Entities.Registros;

namespace MoveMind.DAO.Entities.Nutricao
{
    public class Nutriente
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string UnidadePadrao { get; set; } = string.Empty;
        public string? Grupo { get; set; }
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; }

        public ICollection<NutrienteFonte> NutrientesFonte { get; set; } = [];
        public ICollection<AlimentoNutriente> AlimentosNutrientes { get; set; } = [];
        public ICollection<RegistroRefeicaoItemNutriente> RegistrosRefeicaoItemNutriente { get; set; } = [];
    }
}
