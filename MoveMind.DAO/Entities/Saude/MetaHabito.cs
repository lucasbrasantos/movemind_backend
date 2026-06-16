using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Saude
{
    public class MetaHabito
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public TipoHabito TipoHabito { get; set; }
        public decimal ValorAlvo { get; set; }
        public string Unidade { get; set; } = string.Empty;
        public PeriodicidadeMeta Periodicidade { get; set; }
        public DateTime DataInicioVigencia { get; set; }
        public DateTime? DataFimVigencia { get; set; }
        public bool Ativa { get; set; } = true;
        public string? Observacoes { get; set; }

        public Usuario Usuario { get; set; } = null!;
    }
}
