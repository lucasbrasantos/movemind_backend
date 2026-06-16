using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Registros
{
    public class RegistroAgua
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public DateTime DataHoraRegistro { get; set; }
        public int VolumeMl { get; set; }
        public OrigemRegistro OrigemRegistro { get; set; } = OrigemRegistro.Manual;
        public string? Observacoes { get; set; }

        public Usuario Usuario { get; set; } = null!;
    }
}
