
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
    INNER JOIN [Fonte] AS [f] ON [a0].[FonteId] = [f].[Id]
    WHERE [a].[Id] = [a0].[AlimentoId] AND [a0].[Ativo] = CAST(1 AS bit) AND [f].[Ativo] = CAST(1 AS bit) AND [f].[Codigo] = N'TBCA')