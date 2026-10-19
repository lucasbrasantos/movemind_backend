DECLARE @__id_0 int = 1;
SELECT TOP(1) [a].[CodigoExterno]
FROM [AlimentoFonte] AS [a]
INNER JOIN [Fonte] AS [f] ON [a].[FonteId] = [f].[Id]
WHERE [a].[AlimentoId] = @__id_0 AND [a].[Ativo] = CAST(1 AS bit) AND [f].[Ativo] = CAST(1 AS bit) AND [f].[Codigo] = N'TBCA'
ORDER BY [a].[Id]