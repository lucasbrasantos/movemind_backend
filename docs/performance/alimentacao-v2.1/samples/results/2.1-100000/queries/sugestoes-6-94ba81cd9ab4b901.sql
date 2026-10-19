DECLARE @entradas nvarchar(max) = N'[{"itemId":"e9dff146-41d2-405f-bbbb-1f57b2ef892b","termo":"arroz","principal":true},{"itemId":"e9dff146-41d2-405f-bbbb-1f57b2ef892b","termo":"cozido","principal":false},{"itemId":"c846fbda-8abe-4b2f-ba63-35fb218ec26b","termo":"feijao","principal":true},{"itemId":"c846fbda-8abe-4b2f-ba63-35fb218ec26b","termo":"cozido","principal":false},{"itemId":"a2c0bf33-a6c5-41a8-babf-129c378bebaa","termo":"frango","principal":true},{"itemId":"a2c0bf33-a6c5-41a8-babf-129c378bebaa","termo":"grelhado","principal":false},{"itemId":"e636435e-a4b9-433b-aa49-422feaa7857f","termo":"tomate","principal":true},{"itemId":"e636435e-a4b9-433b-aa49-422feaa7857f","termo":"cru","principal":false},{"itemId":"285726c8-b212-48b2-a6f2-52ee90eb10ae","termo":"ovo","principal":true},{"itemId":"285726c8-b212-48b2-a6f2-52ee90eb10ae","termo":"cozido","principal":false},{"itemId":"64ebd3a7-c27e-45c0-943f-7a965880051f","termo":"mandioca","principal":true},{"itemId":"64ebd3a7-c27e-45c0-943f-7a965880051f","termo":"cozido","principal":false}]';
DECLARE @versao int = 1;
DECLARE @limite int = 50;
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
