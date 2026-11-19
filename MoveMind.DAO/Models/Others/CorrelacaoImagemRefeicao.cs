using System.Text.Json;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Helpers;

namespace MoveMind.DAO.Models.Others
{
    public class AlimentoImagem2 : IdentificacaoAlimentoImagem
    {
        public Guid ItemId { get; set; } = Guid.NewGuid();
        public string? DescricaoVisual { get; set; }
        public string? AlimentoBase { get; set; }
        public string? Forma { get; set; }
        public string[] IngredientesVisiveis { get; set; } = [];
        public string[] Incertezas { get; set; } = [];
    }

    // Historico exclusivo da execucao: nunca persistir imagem, steps ou assinaturas no SQL/log.
    public class SessaoIdentificacaoImagem2
    {
        public string Modelo { get; set; } = string.Empty;
        public List<JsonElement> Historico { get; set; } = [];
        public string ChamadaId { get; set; } = string.Empty;
        public AlimentoImagem2[] Alimentos { get; set; } = [];
        public string[] Avisos { get; set; } = [];
    }

    public class DecisaoCorrelacaoImagem2
    {
        public Guid ItemId { get; set; }
        public string Decisao { get; set; } = "RevisaoNecessaria";
        public int? AlimentoId { get; set; }
        public decimal? Confianca { get; set; }
        public string? Motivo { get; set; }
        public string? CodigoMotivo { get; set; }
        public bool? CandidatoAdequado { get; set; }
        public bool? IdentidadeSuficiente { get; set; }
        public bool? ComposicaoSuficienteParaEstimar { get; set; }
    }

    public class ResultadoCorrelacaoImagem2
    {
        public DecisaoCorrelacaoImagem2[] Itens { get; set; } = [];
        public string? Observacoes { get; set; }
        public string[] Avisos { get; set; } = [];
    }

    public class EstimativaNutrientesImagem2
    {
        public Guid ItemId { get; set; }
        public string[] Hipoteses { get; set; } = [];
        public NutrienteManualRequestDTO[] Nutrientes { get; set; } = [];
    }

    public class ProvenienciaEstimativa
    {
        public int AnaliseId { get; set; }
        public Guid ItemId { get; set; }
        public string Modelo { get; set; } = string.Empty;
        public string VersaoPrompt { get; set; } = "nutricao-v2.1";
        public DateTime GeradaEmUtc { get; set; }
        public string[] Hipoteses { get; set; } = [];
    }

    public class ResultadoAnaliseRefeicao2
    {
        // Null ao desserializar registros V2 antigos; o contrato infere 2.0.
        public string? VersaoImplementacao { get; set; }
        public string[] EtapasExecutadas { get; set; } = [];
        public AlimentoDetectadoDTO[] Alimentos { get; set; } = [];
        public string[] Avisos { get; set; } = [];
        public string? ObservacoesSugeridas { get; set; }
        public bool ResultadoParcial { get; set; }
        public FalhaAnaliseRefeicaoDTO[] FalhasEtapas { get; set; } = [];
        public Dictionary<Guid, AlimentoSugestaoDTO[]> Candidatos { get; set; } = [];
        public Dictionary<Guid, ProvenienciaEstimativa> Proveniencias { get; set; } = [];
    }
}
