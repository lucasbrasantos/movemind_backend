using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Saude
{
    public class LogAuditoria
    {
        public int Id { get; set; }
        public int? UsuarioId { get; set; }
        public string Entidade { get; set; } = string.Empty;
        public string EntidadeId { get; set; } = string.Empty;
        public AcaoAuditoria Acao { get; set; }
        public string Origem { get; set; } = string.Empty;
        public DateTime DataHora { get; set; }
        public string? AntesJson { get; set; }
        public string? DepoisJson { get; set; }
        public string? Ip { get; set; }
        public string? UserAgent { get; set; }
        public string? CorrelationId { get; set; }

        public Usuario? Usuario { get; set; }
    }
}
