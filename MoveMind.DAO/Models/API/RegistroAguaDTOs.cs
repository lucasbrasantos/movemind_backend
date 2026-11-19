using MoveMind.Util.Enums;

namespace MoveMind.DAO.Models.API
{
    public class RegistroAguaListagemRequestDTO : ListagemPaginadaRequest
    {
        public DateOnly? Data { get; set; }
        public DateOnly? Inicio { get; set; }
        public DateOnly? Fim { get; set; }
        public OrigemRegistro? OrigemRegistro { get; set; }
    }

    public class RegistroAguaRequestDTO
    {
        public int VolumeMl { get; set; }
        public DateTime? DataHoraRegistro { get; set; }
        public OrigemRegistro? OrigemRegistro { get; set; }
        public string? Observacoes { get; set; }
    }

    public class RegistroAguaResponseDTO
    {
        public int Id { get; set; }
        public DateTime DataHoraRegistro { get; set; }
        public int VolumeMl { get; set; }
        public OrigemRegistro OrigemRegistro { get; set; }
        public string OrigemRegistroNome { get; set; } = string.Empty;
        public string? Observacoes { get; set; }
    }

    public class RegistroAguaResumoDiarioResponseDTO
    {
        public DateOnly Data { get; set; }
        public int TotalConsumidoMl { get; set; }
        public decimal MetaMl { get; set; }
        public decimal MetaLitros { get; set; }
        public decimal RestanteMl { get; set; }
        public decimal Percentual { get; set; }
        public int QuantidadeRegistros { get; set; }
        public bool MetaConfigurada { get; set; }
        public bool MetaPadraoAplicada { get; set; }
        public MetaPeriodoResumoDTO PeriodoMeta { get; set; } = new();
    }
}
