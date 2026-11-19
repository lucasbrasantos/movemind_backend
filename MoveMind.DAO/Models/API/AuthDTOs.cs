namespace MoveMind.DAO.Models.API
{
    public class RegisterRequestDTO
    {
        public string NomeCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
    }

    public class LoginRequestDTO
    {
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
    }

    public class AuthResponseDTO
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public UsuarioResponseDTO Usuario { get; set; } = new();
        public string[] Roles { get; set; } = [];
    }

    public class SessionResponseDTO
    {
        public bool Autenticado { get; set; }
        public string? AspNetUserId { get; set; }
        public int? UsuarioId { get; set; }
        public string? Email { get; set; }
        public string[] Roles { get; set; } = [];
    }
}
