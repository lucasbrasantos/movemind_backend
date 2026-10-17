using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Nutricao;
using MoveMind.DAO.Extensions;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MoveMind.DAO.Service
{
    public partial class AlimentoService : IAlimentoService
    {
        private readonly ApplicationDbContext _context;
        private static readonly Regex AbreviacoesPreparo = new(@"\b([cs])\s*/", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
        private static readonly Regex TermosBuscaCatalogo = new(@"\b(?:com|sem) \w+|\w+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

        public AlimentoService(ApplicationDbContext context) => _context = context;

        private IQueryable<Alimento> Catalogo() => _context.Alimentos.AsNoTracking()
            .Where(a => a.Ativo && a.AlimentosFonte.Any(f => f.Ativo && f.Fonte.Ativo && f.Fonte.Codigo == "TBCA"));

        public async Task<ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>> ListarAsync(ListagemPaginadaRequest request, CancellationToken cancellationToken = default)
        {
            var erro = request.Validar();
            if (erro is not null) return ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>.ValidationError(erro);
            if (request.Busca?.Length > 255) return ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>.ValidationError("Busca deve ter no maximo 255 caracteres.");
            if (!string.IsNullOrWhiteSpace(request.OrdenarPor) && !string.Equals(request.OrdenarPor, "nome", StringComparison.OrdinalIgnoreCase))
                return ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>.ValidationError("OrdenarPor deve ser nome.");
            var query = Catalogo();
            if (!string.IsNullOrWhiteSpace(request.Busca))
            {
                // Normalizacao em memoria evita depender da collation do SQL para acentos.
                var candidatos = await query.Select(a => new { a.Id, a.Nome, a.Descricao }).ToArrayAsync(cancellationToken);
                // Mantem "com sal"/"sem sal" juntos: "com oleo, sem sal" nao corresponde a "com sal".
                var termos = TermosBuscaCatalogo.Matches(NormalizarBuscaCatalogo(request.Busca)).Select(match => match.Value).ToArray();
                var ids = candidatos.Select(a => new { a.Id, Texto = NormalizarBuscaCatalogo($"{a.Nome} {a.Descricao}") })
                    .Where(a => termos.All(a.Texto.Contains)).Select(a => a.Id).ToArray();
                query = query.Where(a => ids.Contains(a.Id));
            }
            query = request.Direcao.Equals("asc", StringComparison.OrdinalIgnoreCase)
                ? query.OrderBy(a => a.Nome).ThenBy(a => a.Id) : query.OrderByDescending(a => a.Nome).ThenByDescending(a => a.Id);
            return ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>.Ok(await query.PaginarAsync(request,
                a => new AlimentoResumoDTO
                {
                    Id = a.Id, Nome = a.Nome, Descricao = a.Descricao, Categoria = a.Categoria,
                    CodigoTBCA = a.AlimentosFonte.Where(f => f.Ativo && f.Fonte.Ativo && f.Fonte.Codigo == "TBCA")
                        .OrderBy(f => f.Id).Select(f => f.CodigoExterno).FirstOrDefault()
                }, cancellationToken));
        }

        public async Task<ServiceResult<AlimentoResponseDTO>> ObterAsync(int id, CancellationToken cancellationToken = default)
        {
            var alimento = await Catalogo().FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
            if (alimento is null) return ServiceResult<AlimentoResponseDTO>.NotFound("Alimento nao encontrado no catalogo TBCA.");
            var codigoTBCA = await _context.AlimentosFonte.AsNoTracking()
                .Where(f => f.AlimentoId == id && f.Ativo && f.Fonte.Ativo && f.Fonte.Codigo == "TBCA")
                .OrderBy(f => f.Id).Select(f => f.CodigoExterno).FirstOrDefaultAsync(cancellationToken);
            var nutrientes = await _context.AlimentosNutrientes.AsNoTracking()
                .Where(n => n.AlimentoId == id && n.Ativo && n.Nutriente.Ativo && n.FontePrincipal.Ativo && n.FontePrincipal.Codigo == "TBCA"
                    && n.AlimentoFonte != null && n.AlimentoFonte.Ativo && n.NutrienteFonte != null && n.NutrienteFonte.Ativo
                    && n.NutrienteFonte.NutrienteId == n.NutrienteId)
                .OrderBy(n => n.Nutriente.Codigo)
                .Select(n => new NutrienteBase
                {
                    NutrienteId = n.NutrienteId, Codigo = n.Nutriente.Codigo, Nome = n.Nutriente.Nome,
                    Unidade = n.Nutriente.UnidadePadrao, QuantidadePor100g = n.QuantidadePor100g,
                    PossuiTrace = n.PossuiTrace, Fonte = "TBCA"
                }).ToArrayAsync(cancellationToken);
            return ServiceResult<AlimentoResponseDTO>.Ok(new AlimentoResponseDTO
            {
                Id = alimento.Id, Nome = alimento.Nome, Descricao = alimento.Descricao, CodigoTBCA = codigoTBCA,
                Categoria = alimento.Categoria, Nutrientes = nutrientes
            });
        }

        public async Task<AlimentoSugestaoDTO[]> SugerirAsync(string nome, string? preparo, CancellationToken cancellationToken = default)
        {
            var nomeNormalizado = Normalizar(nome);
            if (nomeNormalizado.Length == 0) return [];
            var busca = Normalizar($"{nome} {preparo}");
            var termos = Termos(busca);
            var termosNome = Termos(nomeNormalizado);
            var alimentos = await Catalogo().Select(a => new AlimentoResumoDTO
            {
                Id = a.Id, Nome = a.Nome, Descricao = a.Descricao, Categoria = a.Categoria,
                CodigoTBCA = a.AlimentosFonte.Where(f => f.Ativo && f.Fonte.Ativo && f.Fonte.Codigo == "TBCA")
                    .OrderBy(f => f.Id).Select(f => f.CodigoExterno).FirstOrDefault()
            }).ToArrayAsync(cancellationToken);
            return alimentos.Select(a =>
            {
                var normalizado = Normalizar(a.Nome);
                var palavras = Termos(normalizado);
                var exata = normalizado == busca;
                var prefixo = normalizado.StartsWith(busca, StringComparison.Ordinal);
                var intersecao = termos.Intersect(palavras).Count();
                return new { Alimento = a, Exata = exata, Prefixo = prefixo, Sobreposicao = intersecao / (double)Math.Max(1, termos.Union(palavras).Count()),
                    Relevante = termosNome.Intersect(palavras).Any(), Nome = normalizado };
            }).Where(a => a.Relevante)
                .OrderByDescending(a => a.Exata).ThenByDescending(a => a.Prefixo).ThenByDescending(a => a.Sobreposicao)
                .ThenBy(a => a.Nome, StringComparer.Ordinal).ThenBy(a => a.Alimento.Id)
                .Take(5).Select(a => new AlimentoSugestaoDTO
                {
                    Id = a.Alimento.Id, Nome = a.Alimento.Nome, Descricao = a.Alimento.Descricao, CodigoTBCA = a.Alimento.CodigoTBCA,
                    Categoria = a.Alimento.Categoria, CorrespondenciaExata = a.Exata
                }).ToArray();
        }

        private static HashSet<string> Termos(string value) => value.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length > 1 && t is not "de" and not "do" and not "da" and not "em" and not "e")
            .ToHashSet(StringComparer.Ordinal);

        private static string NormalizarBuscaCatalogo(string value) => Normalizar(AbreviacoesPreparo.Replace(value,
            match => match.Groups[1].Value.Equals("s", StringComparison.OrdinalIgnoreCase) ? "sem " : "com "));

        public static string Normalizar(string value)
        {
            var texto = new StringBuilder();
            foreach (var ch in value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                texto.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            }
            return string.Join(' ', texto.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
