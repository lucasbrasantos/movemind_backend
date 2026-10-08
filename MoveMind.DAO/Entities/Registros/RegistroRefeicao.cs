using MoveMind.DAO.Entities.Identity;
using MoveMind.Util.Enums;

namespace MoveMind.DAO.Entities.Registros
{
    public class RegistroRefeicao
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public DateTime DataHoraRegistro { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string? FotoUrl { get; set; }
        public string? FotoObjeto { get; set; }
        public Guid? IdRequisicao { get; set; }
        public string? HashConteudo { get; set; }
        public DateTime? ExcluidoEmUtc { get; set; }
        public Guid Versao { get; set; } = Guid.NewGuid();
        public ClassificacaoRefeicao Classificacao { get; set; } = ClassificacaoRefeicao.NaoClassificada;
        public FonteClassificacao FonteClassificacao { get; set; } = FonteClassificacao.IA;
        public OrigemRegistro OrigemRegistro { get; set; } = OrigemRegistro.Manual;
        public float? NivelConfianca { get; set; }
        public string? Observacoes { get; set; }

        public Usuario Usuario { get; set; } = null!;
        public ICollection<RegistroRefeicaoItem> Itens { get; set; } = [];
        public ICollection<AnaliseImagemRefeicao> AnalisesImagem { get; set; } = [];
    }
}
