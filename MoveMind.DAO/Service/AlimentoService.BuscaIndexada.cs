using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.Util.Helpers;
using System.Text.Json;

namespace MoveMind.DAO.Service;

public partial class AlimentoService
{
    // Uma execucao parametrizada para TODO o prato, limitada POR item no SQL.
    // Preparo e identidade primaria participam do ranking antes do corte; nao ha TOP global.
    internal const string SqlCandidatos21 = """
        IF EXISTS (SELECT 1 FROM Alimento WHERE VersaoIndiceBusca < @versao)
            THROW 51021, 'Indice nutricional indisponivel', 1;
        DECLARE @fonte int = (SELECT Id FROM Fonte WHERE Codigo=N'TBCA' AND Ativo=1);
        IF @fonte IS NULL OR NOT EXISTS (SELECT 1 FROM AlimentoFonte af
            JOIN Alimento a ON a.Id=af.AlimentoId WHERE af.FonteId=@fonte AND af.Ativo=1 AND a.Ativo=1)
            THROW 51022, 'Catalogo nutricional indisponivel', 1;
        CREATE TABLE #termos (ItemId uniqueidentifier NOT NULL, Termo varchar(64) COLLATE DATABASE_DEFAULT NOT NULL,
            Principal bit NOT NULL, Oposto varchar(64) COLLATE DATABASE_DEFAULT NULL, PRIMARY KEY(ItemId,Termo));
        INSERT #termos
            SELECT ItemId,Termo,Principal,CASE WHEN Termo LIKE 'sem %' THEN 'com '+SUBSTRING(Termo,5,64)
                WHEN Termo LIKE 'com %' THEN 'sem '+SUBSTRING(Termo,5,64) END
            FROM OPENJSON(@entradas)
            WITH (ItemId uniqueidentifier '$.itemId', Termo varchar(64) '$.termo', Principal bit '$.principal');
        CREATE TABLE #itens (ItemId uniqueidentifier PRIMARY KEY, TemPreparo bit NOT NULL,
            Ovo bit NOT NULL,Clara bit NOT NULL,Gema bit NOT NULL);
        INSERT #itens SELECT ItemId,MAX(CASE WHEN Termo IN ('cru','cozido','grelhado','assado','frito','tostado') THEN 1 ELSE 0 END),
            MAX(CASE WHEN Termo IN ('ovo','clara','gema') THEN 1 ELSE 0 END),
            MAX(CASE WHEN Termo='clara' THEN 1 ELSE 0 END),MAX(CASE WHEN Termo='gema' THEN 1 ELSE 0 END)
            FROM #termos GROUP BY ItemId;
        CREATE TABLE #principais (ItemId uniqueidentifier NOT NULL, AlimentoId int NOT NULL, PRIMARY KEY(ItemId,AlimentoId));
        INSERT #principais
            SELECT e.ItemId,t.AlimentoId
            FROM #termos e JOIN AlimentoTermoBusca t ON t.Termo=e.Termo AND t.Tipo=1
            WHERE e.Principal=1
            GROUP BY e.ItemId,t.AlimentoId;
        ;WITH sinais AS (
                -- Agregacao em conjunto: os poucos termos da entrada nao sao relidos por palavra/candidato.
                SELECT p.ItemId,p.AlimentoId,
                    SUM(CASE WHEN e.Termo IS NULL THEN 0 WHEN q.Tipo=1 THEN 250 WHEN q.Tipo=3 THEN 40 ELSE 10 END) Pontos,
                    MAX(CASE WHEN q.Tipo=1 AND q.Termo IN ('farinha','papa','mingau','mistura','bolo','biscoito','pao','sopa','salada','molho','suco','pure','farofa','omelete','tortilha','sanduiche','pizza','torta')
                        AND e.Termo IS NULL THEN 1 ELSE 0 END) FormaIncompativel,
                    MAX(CASE WHEN q.Tipo=3 AND q.Termo IN ('cru','cozido','grelhado','assado','frito','tostado') THEN 1 ELSE 0 END) TemPreparo,
                    MAX(CASE WHEN q.Tipo=3 AND q.Termo IN ('cru','cozido','grelhado','assado','frito','tostado') AND e.Termo IS NOT NULL THEN 1 ELSE 0 END) PreparoCompativel,
                    MAX(CASE WHEN o.Termo IS NOT NULL THEN 1 ELSE 0 END) QualificadorIncompativel,
                    MAX(CASE WHEN q.Termo='clara' THEN 1 ELSE 0 END) Clara,
                    MAX(CASE WHEN q.Termo='gema' THEN 1 ELSE 0 END) Gema
                FROM #principais p JOIN AlimentoTermoBusca q ON q.AlimentoId=p.AlimentoId
                LEFT JOIN #termos e ON e.ItemId=p.ItemId AND e.Termo=q.Termo
                LEFT JOIN #termos o ON o.ItemId=p.ItemId AND o.Oposto=q.Termo AND q.Tipo=3
                GROUP BY p.ItemId,p.AlimentoId
        ), classificados AS (
            SELECT s.ItemId,a.Id,a.Nome,a.Descricao,a.Categoria,
                ROW_NUMBER() OVER(PARTITION BY s.ItemId ORDER BY s.Pontos DESC,a.Nome,a.Id) Posicao
            FROM sinais s JOIN #itens i ON i.ItemId=s.ItemId JOIN Alimento a ON a.Id=s.AlimentoId
            WHERE a.Ativo=1 AND EXISTS (SELECT 1 FROM AlimentoFonte af
                WHERE af.AlimentoId=a.Id AND af.Ativo=1 AND af.FonteId=@fonte)
              AND s.FormaIncompativel=0 AND s.QualificadorIncompativel=0
              AND (i.TemPreparo=0 OR s.TemPreparo=0 OR s.PreparoCompativel=1)
              AND (i.Ovo=0 OR (i.Clara=i.Gema AND s.Clara=s.Gema)
                OR (i.Clara=1 AND i.Gema=0 AND s.Clara=1 AND s.Gema=0)
                OR (i.Gema=1 AND i.Clara=0 AND s.Gema=1 AND s.Clara=0))
        )
        SELECT c.ItemId,c.Id,c.Nome,c.Descricao,c.Categoria,
            (SELECT TOP(1) af.CodigoExterno FROM AlimentoFonte af
             WHERE af.AlimentoId=c.Id AND af.Ativo=1 AND af.FonteId=@fonte ORDER BY af.Id) CodigoTBCA
        FROM classificados c WHERE c.Posicao<=@limite
        OPTION (RECOMPILE);
        DROP TABLE #principais,#itens,#termos;
        """;

    public sealed class CandidatoBuscaRow
    {
        public Guid ItemId { get; set; }
        public int Id { get; set; }
        public string Nome { get; set; } = "";
        public string? Descricao { get; set; }
        public string? Categoria { get; set; }
        public string? CodigoTBCA { get; set; }
    }

    private static string IdentidadeVisual21(AlimentoImagem2 alimento) =>
        string.IsNullOrWhiteSpace(alimento.AlimentoBase) ? alimento.Nome : alimento.AlimentoBase;

    private async Task<Dictionary<Guid, AlimentoSugestaoDTO[]>> BuscarCandidatosIndexadosAsync(AlimentoImagem2[] alimentos, CancellationToken token)
    {
        if (alimentos.Length == 0) return [];
        var entradas = alimentos.SelectMany(a =>
        {
            var identidade = BuscaAlimento.Identidade(IdentidadeVisual21(a)).ToHashSet();
            var texto = $"{a.Nome} {a.AlimentoBase} {a.Forma} {a.Preparo}";
            return BuscaAlimento.Termos(texto).Concat(BuscaAlimento.Filtros(texto)).Concat(identidade).Distinct()
                .Select(t => new { itemId = a.ItemId, termo = t, principal = identidade.Contains(t) });
        }).ToArray();
        CandidatoBuscaRow[] rows;
        if (_context.Database.IsSqlServer())
        {
            try
            {
                rows = await _context.Database.SqlQueryRaw<CandidatoBuscaRow>(SqlCandidatos21,
                    new SqlParameter("@entradas", System.Data.SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(entradas) },
                    new SqlParameter("@versao", BuscaAlimento.Versao),
                    new SqlParameter("@limite", _maxPreCandidatos)).ToArrayAsync(token);
            }
            catch (SqlException ex) when (ex.Number is 51021 or 51022)
            { throw new IntegracaoAlimentacaoException(ex.Number == 51021 ? "INDICE_CATALOGO_INDISPONIVEL" : "CATALOGO_INDISPONIVEL", true); }
        }
        else
        {
            // Apenas o provider InMemory dos testes. Consulta o indice, nunca varre o catalogo como fallback.
            if (await _context.Alimentos.AnyAsync(a => a.VersaoIndiceBusca < BuscaAlimento.Versao, token))
                throw new IntegracaoAlimentacaoException("INDICE_CATALOGO_INDISPONIVEL", true);
            if (!await Catalogo().AnyAsync(token)) throw new IntegracaoAlimentacaoException("CATALOGO_INDISPONIVEL", true);
            var termos = entradas.Select(e => e.termo).Distinct().ToArray();
            var hits = await _context.AlimentosTermosBusca.AsNoTracking().Where(t => termos.Contains(t.Termo) && t.Alimento.Ativo)
                .Select(t => new { t.AlimentoId, t.Tipo, t.Termo }).ToArrayAsync(token);
            var ids = alimentos.SelectMany(a => hits.Join(entradas.Where(e => e.itemId == a.ItemId), t => t.Termo, e => e.termo, (t, e) => new { t, e })
                .GroupBy(x => x.t.AlimentoId).Where(g => g.Any(x => x.e.principal && x.t.Tipo == 1))
                .OrderByDescending(g => g.Sum(x => x.t.Tipo == 1 ? 250 : x.t.Tipo == 3 ? 40 : 10)).ThenBy(g => g.Key)
                .Take(_maxPreCandidatos).Select(g => (a.ItemId, Id: g.Key))).ToArray();
            var distintos = ids.Select(i => i.Id).Distinct().ToArray();
            var meta = await Catalogo().Where(a => distintos.Contains(a.Id)).Select(a => new AlimentoSugestaoDTO
            {
                Id = a.Id, Nome = a.Nome, Descricao = a.Descricao, Categoria = a.Categoria,
                CodigoTBCA = a.AlimentosFonte.Where(f => f.Ativo && f.Fonte.Ativo && f.Fonte.Codigo == "TBCA").OrderBy(f => f.Id).Select(f => f.CodigoExterno).FirstOrDefault()
            }).ToDictionaryAsync(a => a.Id, token);
            rows = ids.Where(i => meta.ContainsKey(i.Id)).Select(i => new CandidatoBuscaRow { ItemId = i.ItemId, Id = i.Id,
                Nome = meta[i.Id].Nome, Descricao = meta[i.Id].Descricao, Categoria = meta[i.Id].Categoria, CodigoTBCA = meta[i.Id].CodigoTBCA }).ToArray();
        }
        return rows.GroupBy(r => r.ItemId).ToDictionary(g => g.Key, g => g.Select(r => new AlimentoSugestaoDTO
        { Id = r.Id, Nome = r.Nome, Descricao = r.Descricao, Categoria = r.Categoria, CodigoTBCA = r.CodigoTBCA }).ToArray());
    }

    internal static bool Compativel21(AlimentoImagem2 item, AlimentoSugestaoDTO candidato)
    {
        var identidade = BuscaAlimento.Identidade(IdentidadeVisual21(item));
        var nome = BuscaAlimento.Identidade(candidato.Nome);
        if (identidade.Length == 0 || !identidade.Intersect(nome).Any()) return false;
        var texto = BuscaAlimento.Termos($"{candidato.Nome} {candidato.Descricao}").ToHashSet();
        var solicitado = BuscaAlimento.Termos($"{item.Nome} {item.Forma} {item.Preparo}").ToHashSet();
        if (Incompativel2(Termos2($"{item.Nome} {item.Preparo}"), Termos2($"{candidato.Nome} {candidato.Descricao}"))
            || PartesOvoIncompativeis2(solicitado, solicitado, texto)) return false;
        // Ingredientes visiveis de uma preparacao composta nao podem desaparecer no equivalente.
        foreach (var ingrediente in item.IngredientesVisiveis)
        {
            var termosIngrediente = BuscaAlimento.Identidade(ingrediente);
            if (termosIngrediente.Length > 0 && !termosIngrediente.Intersect(texto).Any()) return false;
        }
        if (solicitado.Contains("torrada") || solicitado.Contains("tostado"))
            if (!texto.Contains("torrada") && !texto.Contains("tostado")) return false;
        return true;
    }
}
