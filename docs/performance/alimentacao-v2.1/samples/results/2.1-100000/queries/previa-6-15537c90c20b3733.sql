DECLARE @__id_0 int = 1;
SELECT CASE
    WHEN EXISTS (
        SELECT 1
        FROM [Usuario] AS [u]
        WHERE [u].[Id] = @__id_0 AND [u].[Ativo] = CAST(1 AS bit)) THEN CAST(1 AS bit)
    ELSE CAST(0 AS bit)
END