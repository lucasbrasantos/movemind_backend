namespace MoveMind.DAO.Entities.Identity;

public class DesafioAutenticacao
{
    public Guid Id { get; set; }
    public string AspNetUserId { get; set; } = string.Empty;
    public string Finalidade { get; set; } = string.Empty;
    public string CodigoHash { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; }
    public DateTime ExpiraEm { get; set; }
    public DateTime? ConsumidoEm { get; set; }
    public int Tentativas { get; set; }
    public byte[] Versao { get; set; } = [];
    public ApplicationUser AspNetUser { get; set; } = null!;
}
