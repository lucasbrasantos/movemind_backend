using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Saude
{
    public class InsightGerado
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public TipoInsight TipoInsight { get; set; }
        public FonteInsight FonteInsight { get; set; }
        public string? RegraCodigo { get; set; }
        public string Mensagem { get; set; } = string.Empty;
        public DateTime? PeriodoInicio { get; set; }
        public DateTime? PeriodoFim { get; set; }
        public int NivelPrioridade { get; set; } = 1;
        public DateTime DataGeracao { get; set; }
        public DateTime? LidoEm { get; set; }

        public Usuario Usuario { get; set; } = null!;
    }
}
