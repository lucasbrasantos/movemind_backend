using MoveMind.Util.Enums;

namespace MoveMind.DAO.Models.API
{
    public class RegistroSonoListagemRequestDTO : ListagemPaginadaRequest
    {
        public DateOnly? Inicio { get; set; }
        public DateOnly? Fim { get; set; }
        public bool PorFimSono { get; set; }
        public int? QualidadeSono { get; set; }
        public OrigemRegistro? OrigemRegistro { get; set; }
    }

    public class RegistroSonoRequestDTO
    {
        public DateTime InicioSono { get; set; }
        public DateTime FimSono { get; set; }
        public OrigemRegistro? OrigemRegistro { get; set; }
        public int? QualidadeSono { get; set; }
        public string? Observacoes { get; set; }
    }

    public class RegistroSonoResponseDTO
    {
        public int Id { get; set; }
        public DateTime InicioSono { get; set; }
        public DateTime FimSono { get; set; }
        public int DuracaoMinutos { get; set; }
        public decimal DuracaoHoras { get; set; }
        public OrigemRegistro OrigemRegistro { get; set; }
        public string OrigemRegistroNome { get; set; } = string.Empty;
        public int? QualidadeSono { get; set; }
        public string? Observacoes { get; set; }
    }

    public class RegistroSonoResumoResponseDTO
    {
        public DateOnly Inicio { get; set; }
        public DateOnly Fim { get; set; }
        public int TotalMinutos { get; set; }
        public decimal TotalHoras { get; set; }
        public decimal MediaMinutos { get; set; }
        public decimal MediaHoras { get; set; }
        public decimal? MetaDiariaMinutos { get; set; }
        public decimal? MetaDiariaHoras { get; set; }
        public decimal? DeficitMedioMinutos { get; set; }
        public decimal? SuperavitMedioMinutos { get; set; }
        public decimal? PercentualMedio { get; set; }
        public List<MetaPeriodoResumoDTO> PeriodosMeta { get; set; } = [];
        public int QuantidadeRegistros { get; set; }
        public decimal? MediaQualidade { get; set; }
        public bool MetaConfigurada { get; set; }
        public bool MetaPadraoAplicada { get; set; }
    }
}
