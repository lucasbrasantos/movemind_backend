DECLARE @__id_0 int = 1;
SELECT TOP(1) [a].[Id], [a].[Ativo], [a].[AtualizadoEm], [a].[Categoria], [a].[CodigoBarras], [a].[CriadoEm], [a].[Descricao], [a].[Marca], [a].[Nome]
FROM [Alimento] AS [a]
WHERE [a].[Ativo] = CAST(1 AS bit) AND EXISTS (
    SELECT 1
    FROM [AlimentoFonte] AS [a0]
    INNER JOIN [Fonte] AS [f] ON [a0].[FonteId] = [f].[Id]
    WHERE [a].[Id] = [a0].[AlimentoId] AND [a0].[Ativo] = CAST(1 AS bit) AND [f].[Ativo] = CAST(1 AS bit) AND [f].[Codigo] = N'TBCA') AND [a].[Id] = @__id_0