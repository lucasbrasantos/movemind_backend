using MoveMind.DAO.Models.API;

namespace MoveMind.DAO.Models.Others
{
    public class IdentificacaoAlimentoImagem
    {
        public string Nome { get; set; } = string.Empty;
        public string? Preparo { get; set; }
        public decimal? GramasEstimados { get; set; }
        public decimal? Confianca { get; set; }
    }

    public class IdentificacaoImagemRefeicao
    {
        public string Modelo { get; set; } = string.Empty;
        public IdentificacaoAlimentoImagem[] Alimentos { get; set; } = [];
        public string[] Avisos { get; set; } = [];
    }

    public class IntegracaoAlimentacaoException : Exception
    {
        public string Codigo { get; }
        public bool Recuperavel { get; }
        public FalhaAnaliseRefeicaoDTO? Detalhes { get; }

        public IntegracaoAlimentacaoException(string codigo, bool recuperavel = true, FalhaAnaliseRefeicaoDTO? detalhes = null) : base(codigo)
        {
            Codigo = codigo;
            Recuperavel = recuperavel;
            Detalhes = detalhes;
        }
    }
}
