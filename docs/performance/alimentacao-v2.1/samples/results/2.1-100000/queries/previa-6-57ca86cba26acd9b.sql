DECLARE @__distintos_0 nvarchar(4000) = N'[1,2,3,4,5,6]';
SELECT [a].[Id], [a].[Nome], [a].[Descricao], [a].[Categoria], (
    SELECT TOP(1) [a1].[CodigoExterno]
    FROM [AlimentoFonte] AS [a1]
    INNER JOIN [Fonte] AS [f0] ON [a1].[FonteId] = [f0].[Id]
    WHERE [a].[Id] = [a1].[AlimentoId] AND [a1].[Ativo] = CAST(1 AS bit) AND [f0].[Ativo] = CAST(1 AS bit) AND [f0].[Codigo] = N'TBCA'
    ORDER BY [a1].[Id]) AS [CodigoTBCA]
FROM [Alimento] AS [a]
WHERE [a].[Ativo] = CAST(1 AS bit) AND EXISTS (
    SELECT 1
    FROM [AlimentoFonte] AS [a0]
    WHERE [a].[Id] = [a0].[AlimentoId] AND [a0].[Ativo] = CAST(1 AS bit) AND [a0].[FonteId] = COALESCE((
        SELECT TOP(1) [f].[Id]
        FROM [Fonte] AS [f]
        WHERE [f].[Ativo] = CAST(1 AS bit) AND [f].[Codigo] = N'TBCA'), 0)) AND [a].[Id] IN (
    SELECT [d].[value]
    FROM OPENJSON(@__distintos_0) WITH ([value] int '$') AS [d]
)