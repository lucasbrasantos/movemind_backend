using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using System.Text.Json.Serialization;

namespace MoveMind.DAO.Models.API
{
    public class AlimentoResumoDTO
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public string? CodigoTBCA { get; set; }
        public string? Categoria { get; set; }
        public string Fonte { get; set; } = "TBCA";
    }

    public class AlimentoResponseDTO : AlimentoResumoDTO
    {
        public decimal BaseQuantidade { get; set; } = 100m;
        public string BaseUnidade { get; set; } = "g";
        public NutrienteBase[] Nutrientes { get; set; } = [];
    }

    public class AlimentoSugestaoDTO : AlimentoResumoDTO
    {
        public bool CorrespondenciaExata { get; set; }
        public NutrienteBase[] NutrientesPor100g { get; set; } = [];
    }

    public class AlimentoDetectadoDTO
    {
        public Guid? ItemId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Preparo { get; set; }
        public decimal? GramasEstimados { get; set; }
        public decimal? Confianca { get; set; }
        public int? AlimentoSugeridoId { get; set; }
        public AlimentoSugestaoDTO[] Sugestoes { get; set; } = [];
        public AlimentoSugestaoDTO? AlimentoPrincipal { get; set; }
        public decimal? ConfiancaCorrelacao { get; set; }
        public string? DescricaoVisual { get; set; }
        public string? AlimentoBase { get; set; }
        public string? Forma { get; set; }
        public string[] IngredientesVisiveis { get; set; } = [];
        public string[] Incertezas { get; set; } = [];
        public string? Decisao { get; set; }
        public string? Motivo { get; set; }
        public string? CodigoMotivo { get; set; }
        public bool? CandidatoAdequado { get; set; }
        public bool? IdentidadeSuficiente { get; set; }
        public bool? ComposicaoSuficienteParaEstimar { get; set; }
        public bool EstimativaSolicitada { get; set; }
        public bool EstimativaConcluida { get; set; }
        public string? MotivoEstimativa { get; set; }
        public bool RequerRevisao { get; set; }
        public bool TemAlternativas { get; set; }
        public string? FonteDados { get; set; }
        public NutrienteBase[] NutrientesEstimadosPor100g { get; set; } = [];
    }

    public class AnaliseRefeicaoResponseDTO
    {
        public int Id { get; set; }
        public Guid? IdRequisicao { get; set; }
        public EstadoAnaliseRefeicao Estado { get; set; }
        public string EstadoNome { get; set; } = string.Empty;
        public DateTime CriadaEmUtc { get; set; }
        public DateTime? IniciadaEmUtc { get; set; }
        public DateTime? FinalizadaEmUtc { get; set; }
        public DateTime? ExpiraEmUtc { get; set; }
        public int? RegistroRefeicaoId { get; set; }
        public string? CodigoFalha { get; set; }
        public string? ModeloIA { get; set; }
        public FalhaAnaliseRefeicaoDTO? Falha { get; set; }
        public bool PodeReprocessar { get; set; }
        public AlimentoDetectadoDTO[] Alimentos { get; set; } = [];
        public string[] Avisos { get; set; } = [];
        public int VersaoFluxo { get; set; } = 1;
        public string VersaoImplementacao { get; set; } = "1.0";
        public string[] EtapasExecutadas { get; set; } = [];
        public string? EtapaProcessamento { get; set; }
        public bool ResultadoParcial { get; set; }
        public FalhaAnaliseRefeicaoDTO[] FalhasEtapas { get; set; } = [];
        public DateTime? DataHoraSugerida { get; set; }
        public string? CategoriaSugerida { get; set; }
        public string? ObservacoesSugeridas { get; set; }
    }

    public class FalhaAnaliseRefeicaoDTO
    {
        public string Codigo { get; set; } = string.Empty;
        public string Mensagem { get; set; } = string.Empty;
        public string AcaoRecomendada { get; set; } = string.Empty;
        public int? StatusHttpProvedor { get; set; }
        public string? CodigoProvedor { get; set; }
        public string? Etapa { get; set; }
        public string? MotivoValidacao { get; set; }
        public string? Modelo { get; set; }
        public bool Recuperavel { get; set; }
        public DateTime? TentarNovamenteEmUtc { get; set; }
    }

    public class ReprocessarAnaliseRequestDTO
    {
        public Guid IdRequisicao { get; set; }
    }

    public class NutrienteManualRequestDTO
    {
        public string Codigo { get; set; } = string.Empty;
        public decimal? QuantidadePor100g { get; set; }
        public bool PossuiTrace { get; set; }
    }

    public class RefeicaoItemRequestDTO
    {
        // Omitir null preserva exatamente o hash de confirmacoes do contrato anterior.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Guid? AnaliseItemId { get; set; }
        public int? Id { get; set; }
        public int? AlimentoId { get; set; }
        public string? Descricao { get; set; }
        public decimal Gramas { get; set; }
        public NutrienteManualRequestDTO[]? NutrientesManuaisPor100g { get; set; }
        public string? Observacoes { get; set; }
    }

    public class RefeicaoPreviaRequestDTO
    {
        public int? AnaliseId { get; set; }
        public DateTime? DataHoraRegistro { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string? Observacoes { get; set; }
        public RefeicaoItemRequestDTO[] Itens { get; set; } = [];
    }

    public class RegistroRefeicaoRequestDTO : RefeicaoPreviaRequestDTO
    {
        public Guid IdRequisicao { get; set; }
    }

    public class RegistroRefeicaoEdicaoRequestDTO : RefeicaoPreviaRequestDTO
    {
        public Guid Versao { get; set; }
    }

    public class RefeicaoItemResponseDTO
    {
        public int Id { get; set; }
        public int? AlimentoId { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public decimal Gramas { get; set; }
        public string Unidade { get; set; } = "g";
        public string FonteDados { get; set; } = "Manual";
        public string? Observacoes { get; set; }
        public NutrienteConsumido[] Nutrientes { get; set; } = [];
        public bool PossuiEstimativas { get; set; }
    }

    public class RefeicaoPreviaResponseDTO
    {
        public DateTime DataHoraRegistro { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string? Observacoes { get; set; }
        public RefeicaoItemResponseDTO[] Itens { get; set; } = [];
        public TotalNutriente[] Totais { get; set; } = [];
        // Acucares totais sao opcionais; completude basica considera os seis nutrientes principais.
        public bool TotaisCompletos { get; set; }
        public bool PossuiEstimativas { get; set; }
    }

    public class RegistroRefeicaoResponseDTO : RefeicaoPreviaResponseDTO
    {
        public int Id { get; set; }
        public Guid? IdRequisicao { get; set; }
        public Guid Versao { get; set; }
        public OrigemRegistro OrigemRegistro { get; set; }
        public string OrigemRegistroNome { get; set; } = string.Empty;
        public ClassificacaoRefeicao Classificacao { get; set; }
        public bool PossuiFoto { get; set; }
    }

    public class RegistroRefeicaoListagemRequestDTO : ListagemPaginadaRequest
    {
        public DateOnly? Data { get; set; }
        public DateOnly? Inicio { get; set; }
        public DateOnly? Fim { get; set; }
    }

    public class RefeicaoResumoDiarioResponseDTO
    {
        public MetaAlimentacaoResponseDTO? MetasAlimentares { get; set; }
        public ProgressoAlimentarDTO? ProgressoAlimentar { get; set; }
        public DateOnly Data { get; set; }
        public int QuantidadeRegistros { get; set; }
        public TotalNutriente[] Totais { get; set; } = [];
        public bool TotaisCompletos { get; set; }
        public bool PossuiEstimativas { get; set; }
    }

    public class FotoRefeicaoResponseDTO
    {
        public string Url { get; set; } = string.Empty;
        public DateTime ExpiraEmUtc { get; set; }
    }
}
