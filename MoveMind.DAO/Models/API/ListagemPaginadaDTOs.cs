namespace MoveMind.DAO.Models.API
{
    public class ListagemPaginadaRequest
    {
        public int Pagina { get; set; } = 1;
        public int TamanhoPagina { get; set; } = 20;
        public string? Busca { get; set; }
        public string? OrdenarPor { get; set; }
        public string Direcao { get; set; } = "desc";
    }

    public class ResultadoPaginado<TItem>
    {
        public TItem[] Itens { get; set; } = [];
        public int Pagina { get; set; }
        public int TamanhoPagina { get; set; }
        public int TotalItens { get; set; }
        public int TotalPaginas { get; set; }
    }
}
