using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Saude
{
    public class Notificacao
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public int? LembreteId { get; set; }
        public CanalNotificacao Canal { get; set; }
        public StatusNotificacao Status { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Mensagem { get; set; } = string.Empty;
        public DateTime DataHoraEnvio { get; set; }
        public DateTime? LidaEm { get; set; }
        public DateTime? ArquivadaEm { get; set; }
        public string? TipoPush { get; set; }

        public Usuario Usuario { get; set; } = null!;
        public Lembrete? Lembrete { get; set; }
    }
}
