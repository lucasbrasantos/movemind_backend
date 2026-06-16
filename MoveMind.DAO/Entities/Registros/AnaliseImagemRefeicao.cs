namespace MoveMind.DAO.Entities.Registros
{
    public class AnaliseImagemRefeicao
    {
        public int Id { get; set; }
        public int RegistroRefeicaoId { get; set; }
        public string? ImagemUrl { get; set; }
        public string DescricaoExtraida { get; set; } = string.Empty;
        public string ResultadoJson { get; set; } = string.Empty;
        public string? ModeloIA { get; set; }
        public float NivelConfianca { get; set; }
        public DateTime DataAnalise { get; set; }

        public RegistroRefeicao RegistroRefeicao { get; set; } = null!;
    }
}
