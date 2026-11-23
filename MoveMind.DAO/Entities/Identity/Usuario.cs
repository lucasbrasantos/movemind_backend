using MoveMind.DAO.Entities.Nutricao;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Entities.Saude;

namespace MoveMind.DAO.Entities.Identity
{
    public class Usuario
    {
        public int Id { get; set; }
        public string AspNetUserId { get; set; } = string.Empty;
        public string NomeCompleto { get; set; } = string.Empty;
        public string? NomeSocial { get; set; }
        public DateTime? DataNascimento { get; set; }
        public string? FotoUrl { get; set; }
        public bool Ativo { get; set; } = true;
        public DateTime DataCadastro { get; set; }
        public DateTime? UltimoAcessoEm { get; set; }
        public bool LembretesPausados { get; set; }

        public ApplicationUser AspNetUser { get; set; } = null!;
        public PerfilSaude? PerfilSaude { get; set; }
        public ICollection<MetaHabito> MetasHabito { get; set; } = [];
        public ICollection<PrioridadeHabito> PrioridadesHabito { get; set; } = [];
        public ICollection<RegistroAgua> RegistrosAgua { get; set; } = [];
        public ICollection<RegistroSono> RegistrosSono { get; set; } = [];
        public ICollection<Medicamento> Medicamentos { get; set; } = [];
        public ICollection<Lembrete> Lembretes { get; set; } = [];
        public ICollection<Notificacao> Notificacoes { get; set; } = [];
        public ICollection<InsightGerado> InsightsGerados { get; set; } = [];
        public ICollection<LogAuditoria> LogsAuditoria { get; set; } = [];
        public ICollection<ImportacaoLote> ImportacoesLote { get; set; } = [];
        public ICollection<RegistroRefeicao> RegistrosRefeicao { get; set; } = [];
    }
}
