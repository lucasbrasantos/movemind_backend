using MoveMind.DAO.Entities.Identity;

namespace MoveMind.DAO.Entities.Saude;

// A versao pertence a toda a linha do tempo, inclusive quando nao existe alvo vigente.
public class ConfiguracaoMetaAlimentacao
{
    public int UsuarioId { get; set; }
    public long Versao { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public ICollection<MetaAlimentacao> Periodos { get; set; } = [];
}

public class MetaAlimentacao
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly? Fim { get; set; }
    public decimal? CaloriasKcal { get; set; }
    public decimal? ProteinasG { get; set; }
    public decimal? CarboidratosDisponiveisG { get; set; }
    public decimal? GordurasG { get; set; }
    public ConfiguracaoMetaAlimentacao Configuracao { get; set; } = null!;
}
