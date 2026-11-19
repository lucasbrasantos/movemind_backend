DECLARE @__usuarioId_0 int = 1;
DECLARE @__inicio_1 datetime2 = '2026-10-01T00:00:00.0000000';
DECLARE @__fim_2 datetime2 = '2026-10-02T00:00:00.0000000';
DECLARE @__p_3 int = 0;
DECLARE @__p_4 int = 20;
SELECT [r].[Id]
FROM [RegistroRefeicao] AS [r]
WHERE [r].[UsuarioId] = @__usuarioId_0 AND [r].[ExcluidoEmUtc] IS NULL AND [r].[DataHoraRegistro] >= @__inicio_1 AND [r].[DataHoraRegistro] < @__fim_2
ORDER BY [r].[DataHoraRegistro] DESC, [r].[Id] DESC
OFFSET @__p_3 ROWS FETCH NEXT @__p_4 ROWS ONLY