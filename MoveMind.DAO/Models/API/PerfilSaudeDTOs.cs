namespace MoveMind.DAO.Models.API
{
    public class PerfilSaudeRequestDTO
    {
        public decimal? PesoKg { get; set; }
        public decimal? AlturaCm { get; set; }
        public string? ObjetivoPrincipal { get; set; }
        public string? Preferencias { get; set; }
        public List<string>? PreferenciasUso { get; set; }
        public string? Observacoes { get; set; }
    }

    public class PerfilSaudeResponseDTO
    {
        public int Id { get; set; }
        public decimal? PesoKg { get; set; }
        public decimal? AlturaCm { get; set; }
        public string? ObjetivoPrincipal { get; set; }
        public string? Preferencias { get; set; }
        public List<string> PreferenciasUso { get; set; } = [];
        public string? Observacoes { get; set; }
        public DateTime AtualizadoEm { get; set; }
    }

    public class PerfilSaudeStatusResponseDTO
    {
        public bool Existe { get; set; }
        public bool PerfilCompleto { get; set; }
        public PerfilSaudeResponseDTO? Perfil { get; set; }
    }
}
