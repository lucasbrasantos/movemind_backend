namespace MoveMind.DAO.Models.API;

public class GoogleAuthRequestDTO
{
    public string FirebaseIdToken { get; set; } = string.Empty;
    public string? NomeCompleto { get; set; }
}

public class CodigoAuthRequestDTO
{
    public Guid DesafioId { get; set; }
    public string Codigo { get; set; } = string.Empty;
}

public class ReenvioAuthRequestDTO
{
    public Guid DesafioId { get; set; }
}

public class RecuperarSenhaRequestDTO
{
    public string Email { get; set; } = string.Empty;
}

public class RedefinirSenhaRequestDTO : CodigoAuthRequestDTO
{
    public string Senha { get; set; } = string.Empty;
}

public record DesafioAuthDTO(Guid DesafioId, string EmailMascarado, DateTime ExpiraEm, DateTime ReenviarEm);
public record MetodosAcessoDTO(bool PossuiSenha, bool GoogleVinculado);
public record IdentidadeGoogle(string Subject, string Email, string Nome, long AutenticadoEm);

public class FirebaseAdminOptions
{
    public string ProjectId { get; set; } = "movemind-520a8";
    public string ServiceAccountJsonPath { get; set; } = string.Empty;
    public string ServiceAccountJsonBase64 { get; set; } = string.Empty;
}

public class SmtpOptions
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "MoveMind";
}
