namespace MoveMind.DAO.Models.API
{
    public class MetaPeriodoResumoDTO
    {
        public DateOnly Inicio { get; set; }
        public DateOnly Fim { get; set; }
        public string Periodicidade { get; set; } = string.Empty;
        public decimal Alvo { get; set; }
        public decimal Realizado { get; set; }
        public decimal Percentual { get; set; }
        public bool MetaConfigurada { get; set; }
        public bool MetaPadraoAplicada { get; set; }
    }
}
