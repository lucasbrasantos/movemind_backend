using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Saude
{
    public class Lembrete
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public ModuloDestino ModuloDestino { get; set; }
        public RecorrenciaLembrete Recorrencia { get; set; } = RecorrenciaLembrete.Recorrente;
        public string Titulo { get; set; } = string.Empty;
        public string? Mensagem { get; set; }
        public TimeSpan Horario { get; set; }
        public string HorariosAdicionais { get; set; } = string.Empty;
        public DateOnly? DataUnica { get; set; }
        public DateTime? ProximoEnvioEmUtc { get; set; }
        public DateTime? ExcluidoEmUtc { get; set; }
        public Guid VersaoAgenda { get; set; }
        public Guid? ChaveCadastro { get; set; }
        public int? MedicamentoId { get; set; }
        public Medicamento? Medicamento { get; set; }
        public string DiasSemana { get; set; } = string.Empty;
        public string? ReferenciaTipo { get; set; }
        public string? ReferenciaId { get; set; }
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; }

        public Usuario Usuario { get; set; } = null!;
        public ICollection<Notificacao> Notificacoes { get; set; } = [];
    }
}
