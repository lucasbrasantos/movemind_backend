using MoveMind.DAO.Entities.Identity;

namespace MoveMind.DAO.Entities.Saude;

public sealed class InstalacaoPush
{
    public Guid Id { get; set; }
    public int UsuarioId { get; set; }
    public string Fid { get; set; } = string.Empty;
    public bool Ativa { get; set; }
    public DateTime AtualizadaEmUtc { get; set; }
    public byte[] Versao { get; set; } = [];
    public Usuario Usuario { get; set; } = null!;
}
