DECLARE @__ids_0 nvarchar(4000) = N'[259,260,261,262,266,267,268,270,271,272,274,15877,15889,15901,15913,2274,2275,2276,2277,2279,2280,2284,2285,2286,2287,2288,2291,2293,2294,2295,820,821,276,277,278,284,285,665,666,857,2193,2194,2222,2223,2361,5707,5708,5713,5714,5715,5716,5704,5705,5706,1864,1865,1866,1867,3215,3216,3228,3229,15870,6870,15882,15894,15906,15918,15930,15942,15954,15966,5970,15871,15883,6871,15895,15907,15919,15931,15943,15955,15967,15979,15991,16003,6883,16015]';
DECLARE @__codigos_1 nvarchar(4000) = N'["TBCA_ENERGIA_KCAL","TBCA_CARBOIDRATO_DISPONIVEL_G","TBCA_PROTEINAS_G","TBCA_GORDURAS_G","TBCA_FIBRAS_G","TBCA_SODIO_MG","TBCA_ACUCARES_G"]';
SELECT [a].[AlimentoId], [a].[NutrienteId], [n].[Codigo], [n].[Nome], [n].[UnidadePadrao] AS [Unidade], N'TBCA' AS [Fonte], [a].[QuantidadePor100g], [a].[PossuiTrace]
FROM [AlimentoNutriente] AS [a]
INNER JOIN [Nutriente] AS [n] ON [a].[NutrienteId] = [n].[Id]
INNER JOIN [Fonte] AS [f] ON [a].[FontePrincipalId] = [f].[Id]
LEFT JOIN [AlimentoFonte] AS [a0] ON [a].[AlimentoFonteId] = [a0].[Id]
LEFT JOIN [NutrienteFonte] AS [n0] ON [a].[NutrienteFonteId] = [n0].[Id]
WHERE [a].[AlimentoId] IN (
    SELECT [i].[value]
    FROM OPENJSON(@__ids_0) WITH ([value] int '$') AS [i]
) AND [a].[Ativo] = CAST(1 AS bit) AND [n].[Ativo] = CAST(1 AS bit) AND [n].[Codigo] IN (
    SELECT [c].[value]
    FROM OPENJSON(@__codigos_1) WITH ([value] nvarchar(64) '$') AS [c]
) AND [f].[Ativo] = CAST(1 AS bit) AND [f].[Codigo] = N'TBCA' AND [a0].[Id] IS NOT NULL AND [a0].[Ativo] = CAST(1 AS bit) AND [n0].[Id] IS NOT NULL AND [n0].[Ativo] = CAST(1 AS bit) AND [n0].[NutrienteId] = [a].[NutrienteId]