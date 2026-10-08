using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Models.API;
using System.Linq.Expressions;

namespace MoveMind.DAO.Extensions
{
    public static class PaginacaoExtensions
    {
        public const int TamanhoPaginaMaximo = 100;

        public static string? Validar(this ListagemPaginadaRequest request)
        {
            if (request.Pagina < 1) return "Pagina deve ser maior ou igual a 1.";
            if (request.TamanhoPagina < 1) return "Tamanho da pagina deve ser maior ou igual a 1.";
            if (request.TamanhoPagina > TamanhoPaginaMaximo) return $"Tamanho da pagina deve ser no maximo {TamanhoPaginaMaximo}.";
            if ((long)(request.Pagina - 1) * request.TamanhoPagina > int.MaxValue) return "Pagina excede o limite permitido.";
            if (!string.Equals(request.Direcao, "asc", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(request.Direcao, "desc", StringComparison.OrdinalIgnoreCase))
            {
                return "Direcao deve ser asc ou desc.";
            }

            return null;
        }

        public static async Task<ResultadoPaginado<TItem>> PaginarAsync<TSource, TItem>(
            this IQueryable<TSource> query,
            ListagemPaginadaRequest request,
            Expression<Func<TSource, TItem>> selector,
            CancellationToken cancellationToken = default)
        {
            var totalItens = await query.CountAsync(cancellationToken);
            var itens = await query
                .Skip((request.Pagina - 1) * request.TamanhoPagina)
                .Take(request.TamanhoPagina)
                .Select(selector)
                .ToArrayAsync(cancellationToken);

            return new ResultadoPaginado<TItem>
            {
                Itens = itens,
                Pagina = request.Pagina,
                TamanhoPagina = request.TamanhoPagina,
                TotalItens = totalItens,
                TotalPaginas = totalItens == 0 ? 0 : (int)Math.Ceiling(totalItens / (double)request.TamanhoPagina)
            };
        }
    }
}
