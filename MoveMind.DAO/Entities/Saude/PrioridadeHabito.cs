using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Saude
{
    public class PrioridadeHabito
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public TipoHabito TipoHabito { get; set; }
        public Usuario Usuario { get; set; } = null!;
    }
}
