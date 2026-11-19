using MoveMind.Util.Enums;

namespace MoveMind.DAO.Models.API
{
    public class MetaHabitoRequestDTO
    {
        public decimal? ValorAlvo { get; set; }
        public string? Unidade { get; set; }
        public PeriodicidadeMeta? Periodicidade { get; set; }
        public DateOnly? DataInicio { get; set; }
        public DateOnly? DataFim { get; set; }
        public string? Observacoes { get; set; }
    }

    public class MetasHabitoRequestDTO
    {
        public MetaHabitoRequestDTO? Agua { get; set; }
        public MetaHabitoRequestDTO? Sono { get; set; }
    }

    public class MetaHabitoResponseDTO
    {
        public int Id { get; set; }
        public TipoHabito TipoHabito { get; set; }
        public string TipoHabitoNome { get; set; } = string.Empty;
        public decimal ValorAlvo { get; set; }
        public string Unidade { get; set; } = string.Empty;
        public PeriodicidadeMeta Periodicidade { get; set; }
        public string PeriodicidadeNome { get; set; } = string.Empty;
        public bool Ativa { get; set; }
        public DateTime DataInicioVigencia { get; set; }
        public DateTime? DataFimVigencia { get; set; }
        public DateOnly Inicio { get; set; }
        public DateOnly? Fim { get; set; }
        public string? Observacoes { get; set; }
    }

    public class MetasHabitoResponseDTO
    {
        public MetasAlimentacaoResponseDTO? Alimentacao { get; set; }
        public bool ExisteAgua { get; set; }
        public bool ExisteSono { get; set; }
        public MetaHabitoResponseDTO? Agua { get; set; }
        public MetaHabitoResponseDTO? Sono { get; set; }
        public List<MetaHabitoResponseDTO> Agendadas { get; set; } = [];
    }
}
