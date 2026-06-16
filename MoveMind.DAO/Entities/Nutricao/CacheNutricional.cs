namespace MoveMind.DAO.Entities.Nutricao
{
    public class CacheNutricional
    {
        public int Id { get; set; }
        public string ChaveBusca { get; set; } = string.Empty;
        public int FonteId { get; set; }
        public string? CodigoOrigem { get; set; }
        public string? UrlOrigem { get; set; }
        public int? AlimentoId { get; set; }
        public string ResultadoJson { get; set; } = string.Empty;
        public string? PayloadBruto { get; set; }
        public DateTime DataConsulta { get; set; }
        public DateTime? DataExpiracao { get; set; }
        public float? NivelConfianca { get; set; }
        public bool Ativo { get; set; } = true;

        public Fonte Fonte { get; set; } = null!;
        public Alimento? Alimento { get; set; }
    }
}
