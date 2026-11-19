using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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

        private readonly int _maxPreCandidatos;
        public AlimentoService(ApplicationDbContext context, IOptions<AnaliseRefeicaoOptions>? options = null)
        {
            _context = context;
            _maxPreCandidatos = Math.Clamp(options?.Value.NovoFluxo.MaxPreCandidatosPorItem ?? 50, 15, 200);
        }

        private IQueryable<Alimento> Catalogo() => _context.Alimentos.AsNoTracking()
            .Where(a => a.Ativo && a.AlimentosFonte.Any(f => f.Ativo && f.FonteId ==
                _context.Fontes.Where(s => s.Ativo && s.Codigo == "TBCA").Select(s => s.Id).FirstOrDefault()));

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
                if (await _context.Alimentos.AsNoTracking().AnyAsync(a => a.VersaoIndiceBusca < BuscaAlimento.Versao, cancellationToken))
                    return ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>.Error("Indice do catalogo em preparacao. Tente novamente apos a inicializacao.", 503);
                var termos = BuscaAlimento.Termos(request.Busca);
                if (termos.Length is 0 or > 20) return ServiceResult<ResultadoPaginado<AlimentoResumoDTO>>.ValidationError("Informe entre 1 e 20 termos de busca.");
                var filtros = BuscaAlimento.Filtros(request.Busca);
                IQueryable<int>? idsBusca = null;
                // 'sem sal' ja garante o termo sal: nao repetir um INTERSECT redundante.
                foreach (var termo in termos.Where(t => !filtros.Any(f => f.EndsWith(" " + t, StringComparison.Ordinal))))
                {
                    var valor = termo;
                    var encontrados = _context.AlimentosTermosBusca.Where(t => t.Termo.StartsWith(valor)).Select(t => t.AlimentoId).Distinct();
                    idsBusca = idsBusca is null ? encontrados : idsBusca.Intersect(encontrados);
                }
                foreach (var filtro in filtros)
                {
                    var valor = filtro;
                    var encontrados = _context.AlimentosTermosBusca.Where(t => t.Tipo == 3 && t.Termo == valor).Select(t => t.AlimentoId);
                    idsBusca = idsBusca is null ? encontrados : idsBusca.Intersect(encontrados);
                }
                query = query.Where(a => idsBusca!.Contains(a.Id));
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
            var alimento = (await ObterEmLoteAsync([id], cancellationToken)).GetValueOrDefault(id);
            if (alimento is null) return ServiceResult<AlimentoResponseDTO>.NotFound("Alimento nao encontrado no catalogo TBCA.");
            return ServiceResult<AlimentoResponseDTO>.Ok(alimento);
        }

        public async Task<Dictionary<int, AlimentoResponseDTO>> ObterEmLoteAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
        {
            var distintos = ids.Distinct().ToArray();
            if (distintos.Length == 0) return [];
            if (distintos.Length > 30) throw new ArgumentException("Informe ate 30 alimentos distintos.", nameof(ids));
            var metadados = Catalogo();
            if (distintos.Length == 1) { var unico = distintos[0]; metadados = metadados.Where(a => a.Id == unico); }
            else metadados = metadados.Where(a => distintos.Contains(a.Id));
            var alimentos = await metadados.Select(a => new AlimentoResponseDTO
            {
                Id = a.Id, Nome = a.Nome, Descricao = a.Descricao, Categoria = a.Categoria,
                CodigoTBCA = a.AlimentosFonte.Where(f => f.Ativo && f.Fonte.Ativo && f.Fonte.Codigo == "TBCA")
                    .OrderBy(f => f.Id).Select(f => f.CodigoExterno).FirstOrDefault()
            }).ToDictionaryAsync(a => a.Id, cancellationToken);
            if (alimentos.Count == 0) return alimentos;
            var validos = alimentos.Keys.ToArray();
            var bases = _context.AlimentosNutrientes.AsNoTracking();
            if (validos.Length == 1) { var unico = validos[0]; bases = bases.Where(n => n.AlimentoId == unico); }
            else bases = bases.Where(n => validos.Contains(n.AlimentoId));
            var nutrientes = await bases
                .Where(n => n.Ativo && n.Nutriente.Ativo && n.FontePrincipal.Ativo && n.FontePrincipal.Codigo == "TBCA"
                    && n.AlimentoFonte != null && n.AlimentoFonte.Ativo && n.NutrienteFonte != null && n.NutrienteFonte.Ativo
                    && n.NutrienteFonte.NutrienteId == n.NutrienteId)
                .OrderBy(n => n.Nutriente.Codigo)
                .Select(n => new { n.AlimentoId, Base = new NutrienteBase
                {
                    NutrienteId = n.NutrienteId, Codigo = n.Nutriente.Codigo, Nome = n.Nutriente.Nome,
                    Unidade = n.Nutriente.UnidadePadrao, QuantidadePor100g = n.QuantidadePor100g,
                    PossuiTrace = n.PossuiTrace, Fonte = "TBCA"
                } }).ToArrayAsync(cancellationToken);
            var porAlimento = nutrientes.ToLookup(n => n.AlimentoId, n => n.Base);
            foreach (var alimento in alimentos.Values) alimento.Nutrientes = porAlimento[alimento.Id].ToArray();
            return alimentos;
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
