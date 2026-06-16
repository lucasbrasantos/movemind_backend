namespace MoveMind.DAO.Models.API
{
    public class UsuarioResponseDTO
    {
        public int Id { get; set; }
        public string AspNetUserId { get; set; } = string.Empty;
        public string NomeCompleto { get; set; } = string.Empty;
        public string? NomeSocial { get; set; }
        public string? Email { get; set; }
        public DateTime? DataNascimento { get; set; }
        public string? FotoUrl { get; set; }
        public bool Ativo { get; set; }
        public DateTime DataCadastro { get; set; }
        public DateTime? UltimoAcessoEm { get; set; }
    }
}
