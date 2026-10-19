DECLARE @__ids_0 nvarchar(4000) = N'[259,260,261,262,266,267,268,270,271,272,274,5977,5881,5989,6001,2274,2275,2276,2277,2279,2280,2284,2285,2286,2287,2288,2291,2293,2294,2295,820,821,188,189,190,191,192,193,194,195,276,277,278,284,285,5707,5708,5713,5714,5715,5716,4580,4581,4659,4660,5704,5705,5706,3215,3216,3228,3229,5970,5982,5994,6006,6018,6030,5886,6042,6054,6066,6078,5971,5983,5995,6007,6019,6031,6043,5887,6055,6067,6079,6091,6103,6115,6127]';
SELECT [a].[AlimentoId], [a].[NutrienteId], [n].[Codigo], [n].[Nome], [n].[UnidadePadrao] AS [Unidade], N'TBCA' AS [Fonte], [a].[QuantidadePor100g], [a].[PossuiTrace]
FROM [AlimentoNutriente] AS [a]
INNER JOIN [Nutriente] AS [n] ON [a].[NutrienteId] = [n].[Id]
INNER JOIN [Fonte] AS [f] ON [a].[FontePrincipalId] = [f].[Id]
LEFT JOIN [AlimentoFonte] AS [a0] ON [a].[AlimentoFonteId] = [a0].[Id]
LEFT JOIN [NutrienteFonte] AS [n0] ON [a].[NutrienteFonteId] = [n0].[Id]
WHERE [a].[AlimentoId] IN (
    SELECT [i].[value]
    FROM OPENJSON(@__ids_0) WITH ([value] int '$') AS [i]
) AND [a].[Ativo] = CAST(1 AS bit) AND [n].[Ativo] = CAST(1 AS bit) AND [n].[Codigo] IN (N'TBCA_ENERGIA_KCAL', N'TBCA_CARBOIDRATO_DISPONIVEL_G', N'TBCA_PROTEINAS_G', N'TBCA_GORDURAS_G', N'TBCA_FIBRAS_G', N'TBCA_SODIO_MG', N'TBCA_ACUCARES_G') AND [f].[Ativo] = CAST(1 AS bit) AND [f].[Codigo] = N'TBCA' AND [a0].[Id] IS NOT NULL AND [a0].[Ativo] = CAST(1 AS bit) AND [n0].[Id] IS NOT NULL AND [n0].[Ativo] = CAST(1 AS bit) AND [n0].[NutrienteId] = [a].[NutrienteId]