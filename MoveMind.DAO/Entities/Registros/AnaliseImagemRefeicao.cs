using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Registros
{
    public class AnaliseImagemRefeicao
    {
        public int Id { get; set; }
        public int? RegistroRefeicaoId { get; set; }
        public int UsuarioId { get; set; }
        public Guid? IdRequisicao { get; set; }
        public string? HashConteudo { get; set; }
        public EstadoAnaliseRefeicao Estado { get; set; } = EstadoAnaliseRefeicao.RecebendoImagem;
        public Guid Versao { get; set; } = Guid.NewGuid();
        public string? ImagemObjeto { get; set; }
        public string? ImagemContentType { get; set; }
        public bool ImagemDisponivel { get; set; }
        public bool ExclusaoFotoPendente { get; set; }
        public DateTime? ProximaLimpezaEmUtc { get; set; }
        public DateTime CriadaEmUtc { get; set; } = DateTime.UtcNow;
        public DateTime? IniciadaEmUtc { get; set; }
        public DateTime? FinalizadaEmUtc { get; set; }
        public DateTime? ExpiraEmUtc { get; set; }
        public string? CodigoFalha { get; set; }
        public bool FalhaRecuperavel { get; set; }
        public int Tentativas { get; set; }
        public int VersaoFluxo { get; set; } = 1;
        public string? EtapaProcessamento { get; set; }
        public DateTime? ProcessamentoExpiraEmUtc { get; set; }
        public string ReprocessamentosJson { get; set; } = "[]";
        public string? ImagemUrl { get; set; }
        public string DescricaoExtraida { get; set; } = string.Empty;
        public string ResultadoJson { get; set; } = string.Empty;
        public string? ModeloIA { get; set; }
        public float? NivelConfianca { get; set; }
        public DateTime DataAnalise { get; set; }

        public RegistroRefeicao? RegistroRefeicao { get; set; }
        public Usuario Usuario { get; set; } = null!;
    }
}
