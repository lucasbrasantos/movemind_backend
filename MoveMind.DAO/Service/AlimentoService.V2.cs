using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.Util.Helpers;

namespace MoveMind.DAO.Service
{
    public partial class AlimentoService
    {
        public async Task<AlimentoSugestaoDTO[]> SugerirAsync2(string nome, string? preparo, CancellationToken cancellationToken = default)
        {
            var alimento = new AlimentoImagem2 { Nome = nome, Preparo = preparo };
            return (await SugerirEmLoteAsync2([alimento], 15, cancellationToken))[alimento.ItemId];
        }

        public async Task<Dictionary<Guid, AlimentoSugestaoDTO[]>> SugerirEmLoteAsync2(AlimentoImagem2[] alimentos, int limite, CancellationToken cancellationToken = default)
        {
            if (alimentos.Length > 30 || alimentos.Select(a => a.ItemId).Distinct().Count() != alimentos.Length) throw new ArgumentException("Lote invalido.");
            var catalogo = await Catalogo().Select(a => new AlimentoSugestaoDTO
            {
                Id = a.Id, Nome = a.Nome, Descricao = a.Descricao, Categoria = a.Categoria,
                CodigoTBCA = a.AlimentosFonte.Where(f => f.Ativo && f.Fonte.Ativo && f.Fonte.Codigo == "TBCA")
                    .OrderBy(f => f.Id).Select(f => f.CodigoExterno).FirstOrDefault()
            }).ToArrayAsync(cancellationToken);

            if (catalogo.Length == 0 && alimentos.Length > 0) throw new IntegracaoAlimentacaoException("CATALOGO_INDISPONIVEL", false);

            var resultado = new Dictionary<Guid, AlimentoSugestaoDTO[]>();
            foreach (var item in alimentos)
            {
                var nome = Normalizar2(item.Nome);
                var termos = Termos2(nome);
                var termosAlimento = termos.Except(Preparos2).Where(t => !t.StartsWith("com ") && !t.StartsWith("sem ")).ToHashSet();
                var preparo = Termos2(Normalizar2(item.Preparo ?? "")); preparo.UnionWith(termos.Intersect(Preparos2));
                var visual = Termos2(Normalizar2(item.DescricaoVisual ?? ""));
                var selecionados = catalogo.Select(a =>
                {
                    var nomeCatalogo = Normalizar2(a.Nome); var nomeTermos = Termos2(nomeCatalogo);
                    var texto = Normalizar2($"{a.Nome} {a.Descricao}"); var ts = Termos2(texto);
                    var comum = termosAlimento.Intersect(ts).Count();
                    var incompativel = Incompativel2(preparo, ts) || PartesOvoIncompativeis2(termos, preparo, ts)
                        || FormasEspecificas2.Any(f => nomeTermos.Contains(f) && !termos.Contains(f));
                    var exato = nomeCatalogo == nome || Normalizar2(a.Descricao ?? "") == Normalizar2($"{item.Nome} {item.Preparo}");
                    var score = (exato ? 1000 : 0) + (termosAlimento.Count > 0 && comum == termosAlimento.Count ? 200 : 0)
                        + comum * 20 + termosAlimento.Intersect(nomeTermos).Count() * 250
                        + preparo.Intersect(ts).Count() * 30 + visual.Intersect(ts).Count() * 2;
                    return new { Alimento = a, Incompativel = incompativel, Score = score, Comum = comum, Exato = exato };
                }).Where(a => !a.Incompativel && a.Comum > 0 && (a.Exato || a.Comum * 2 >= termosAlimento.Count))
                    .OrderByDescending(a => a.Score).ThenBy(a => a.Alimento.Descricao, StringComparer.Ordinal)
                    .ThenBy(a => a.Alimento.Nome, StringComparer.Ordinal).ThenBy(a => a.Alimento.Id).Take(Math.Clamp(limite, 1, 30))
                    .Select(a => new AlimentoSugestaoDTO
                    {
                        Id = a.Alimento.Id, Nome = a.Alimento.Nome, Descricao = a.Alimento.Descricao, Categoria = a.Alimento.Categoria,
                        CodigoTBCA = a.Alimento.CodigoTBCA, CorrespondenciaExata = a.Exato
                    }).ToArray();
                resultado.Add(item.ItemId, selecionados);
            }
            var ids = resultado.Values.SelectMany(v => v).Select(v => v.Id).Distinct().ToArray();
            var codigos = CalculoNutricional.Resumo.Select(n => "TBCA_" + n.Codigo).ToArray();
            var nutrientes = await _context.AlimentosNutrientes.AsNoTracking()
                .Where(n => ids.Contains(n.AlimentoId) && n.Ativo && n.Nutriente.Ativo && codigos.Contains(n.Nutriente.Codigo)
                    && n.FontePrincipal.Ativo && n.FontePrincipal.Codigo == "TBCA" && n.AlimentoFonte != null && n.AlimentoFonte.Ativo
                    && n.NutrienteFonte != null && n.NutrienteFonte.Ativo && n.NutrienteFonte.NutrienteId == n.NutrienteId)
                .Select(n => new { n.AlimentoId, Base = new NutrienteBase
                {
                    NutrienteId = n.NutrienteId, Codigo = n.Nutriente.Codigo, Nome = n.Nutriente.Nome, Unidade = n.Nutriente.UnidadePadrao,
                    Fonte = "TBCA", QuantidadePor100g = n.QuantidadePor100g, PossuiTrace = n.PossuiTrace
                } }).ToArrayAsync(cancellationToken);
            var porAlimento = nutrientes.ToLookup(n => n.AlimentoId, n => n.Base);
            foreach (var candidato in resultado.Values.SelectMany(v => v)) candidato.NutrientesPor100g = porAlimento[candidato.Id].OrderBy(n => n.Codigo).ToArray();
            return resultado;
        }

        private static readonly HashSet<string> FormasEspecificas2 = ["farinha", "papa", "mingau", "mistura", "bolo", "biscoito", "pao", "sopa",
            "salada", "molho", "suco", "pure", "farofa", "omelete", "tortilha", "sanduiche", "pizza"];
        private static readonly HashSet<string> Preparos2 = ["cru", "cozido", "grelhado", "assado", "frito"];
        private static readonly Dictionary<string, string> Sinonimos2 = new(StringComparer.Ordinal)
        {
            ["aipim"] = "mandioca", ["macaxeira"] = "mandioca", ["feijoes"] = "feijao", ["ovos"] = "ovo", ["salsinha"] = "salsa",
            ["cozida"] = "cozido", ["cozidos"] = "cozido", ["cozidas"] = "cozido", ["crua"] = "cru", ["crus"] = "cru", ["cruas"] = "cru",
            ["grelhada"] = "grelhado", ["grelhados"] = "grelhado", ["grelhadas"] = "grelhado",
            ["assada"] = "assado", ["assados"] = "assado", ["assadas"] = "assado", ["frita"] = "frito", ["fritos"] = "frito", ["fritas"] = "frito"
        };
        private static string Normalizar2(string texto) => string.Join(' ', TermosBuscaCatalogo.Matches(NormalizarBuscaCatalogo(texto))
            .Select(m => Sinonimos2.GetValueOrDefault(m.Value, m.Value)));
        private static HashSet<string> Termos2(string texto) => TermosBuscaCatalogo.Matches(texto).Select(m => m.Value)
            .Where(t => t.Length > 1 && t is not ("de" or "do" or "da" or "dos" or "das" or "em" or "brasil")).ToHashSet(StringComparer.Ordinal);
        private static bool Incompativel2(HashSet<string> preparo, HashSet<string> catalogo)
        {
            var p = preparo.Intersect(Preparos2).ToArray(); var c = catalogo.Intersect(Preparos2).ToArray();
            if (p.Length > 0 && c.Length > 0 && !p.Intersect(c).Any()) return true;
            return preparo.Any(t => (t.StartsWith("com ") && catalogo.Contains("sem " + t[4..]))
                || (t.StartsWith("sem ") && catalogo.Contains("com " + t[4..])));
        }
        private static bool PartesOvoIncompativeis2(HashSet<string> nome, HashSet<string> preparo, HashSet<string> catalogo)
        {
            if (!nome.Contains("ovo") && !nome.Contains("clara") && !nome.Contains("gema")) return false;
            var partes = new[] { "clara", "gema" };
            var solicitadas = nome.Union(preparo).Intersect(partes).ToArray();
            var presentes = catalogo.Intersect(partes).ToArray();
            // Ovo sem parte especificada representa o conjunto; uma clara/gema isolada tem outra composicao.
            return solicitadas.Length == 1 ? presentes.Length != 1 || presentes[0] != solicitadas[0] : presentes.Length == 1;
        }
    }
}
