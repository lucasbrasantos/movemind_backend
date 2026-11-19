DECLARE @__validos_0 nvarchar(4000) = N'[1,2,3,4,5,6]';
SELECT [a].[AlimentoId], [a].[NutrienteId], [n].[Codigo], [n].[Nome], [n].[UnidadePadrao] AS [Unidade], [a].[QuantidadePor100g], [a].[PossuiTrace], N'TBCA' AS [Fonte]
FROM [AlimentoNutriente] AS [a]
INNER JOIN [Nutriente] AS [n] ON [a].[NutrienteId] = [n].[Id]
INNER JOIN [Fonte] AS [f] ON [a].[FontePrincipalId] = [f].[Id]
LEFT JOIN [AlimentoFonte] AS [a0] ON [a].[AlimentoFonteId] = [a0].[Id]
LEFT JOIN [NutrienteFonte] AS [n0] ON [a].[NutrienteFonteId] = [n0].[Id]
WHERE [a].[AlimentoId] IN (
    SELECT [v].[value]
    FROM OPENJSON(@__validos_0) WITH ([value] int '$') AS [v]
) AND [a].[Ativo] = CAST(1 AS bit) AND [n].[Ativo] = CAST(1 AS bit) AND [f].[Ativo] = CAST(1 AS bit) AND [f].[Codigo] = N'TBCA' AND [a0].[Id] IS NOT NULL AND [a0].[Ativo] = CAST(1 AS bit) AND [n0].[Id] IS NOT NULL AND [n0].[Ativo] = CAST(1 AS bit) AND [n0].[NutrienteId] = [a].[NutrienteId]
ORDER BY [n].[Codigo]