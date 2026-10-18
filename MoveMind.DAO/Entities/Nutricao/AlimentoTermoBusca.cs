namespace MoveMind.DAO.Entities.Nutricao;

public class AlimentoTermoBusca
{
    public int AlimentoId { get; set; }
    // 1 = nome, 2 = descricao, 3 = preparo/qualificador.
    public byte Tipo { get; set; }
    public string Termo { get; set; } = string.Empty;
    public Alimento Alimento { get; set; } = null!;
}
