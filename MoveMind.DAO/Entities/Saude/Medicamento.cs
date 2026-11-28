using MoveMind.DAO.Entities.Identity;

namespace MoveMind.DAO.Entities.Saude
{
    public class Medicamento
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Dose { get; set; } = string.Empty;
        public string Frequencia { get; set; } = string.Empty;
        public TimeSpan? HorarioPadrao { get; set; }
        public bool Ativo { get; set; } = true;
        public string? Observacoes { get; set; }
        public string? RotinaJson { get; set; }
        public DateTime? CriadoEmUtc { get; set; }

        public Usuario Usuario { get; set; } = null!;
    }
}
