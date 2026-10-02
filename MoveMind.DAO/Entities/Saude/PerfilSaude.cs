using MoveMind.DAO.Entities.Identity;

namespace MoveMind.DAO.Entities.Saude
{
    public class PerfilSaude
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public decimal? PesoKg { get; set; }
        public decimal? AlturaCm { get; set; }
        public string? ObjetivoPrincipal { get; set; }
        public string? Preferencias { get; set; }
        public string? PreferenciasUso { get; set; }
        public string? Observacoes { get; set; }
        public DateTime AtualizadoEm { get; set; }

        public Usuario Usuario { get; set; } = null!;
    }
}
