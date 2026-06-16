using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Registros
{
    public class RegistroSono
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public DateTime InicioSono { get; set; }
        public DateTime FimSono { get; set; }
        public int DuracaoMinutos { get; set; }
        public OrigemRegistro OrigemRegistro { get; set; } = OrigemRegistro.Manual;
        public int? QualidadeSono { get; set; }
        public string? Observacoes { get; set; }

        public Usuario Usuario { get; set; } = null!;
    }
}
