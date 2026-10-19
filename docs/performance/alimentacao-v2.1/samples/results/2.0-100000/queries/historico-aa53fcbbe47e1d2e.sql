DECLARE @__usuarioId_0 int = 1;
DECLARE @__inicio_1 datetime2 = '2026-10-01T00:00:00.0000000';
DECLARE @__fim_2 datetime2 = '2026-10-02T00:00:00.0000000';
SELECT COUNT(*)
FROM [RegistroRefeicao] AS [r]
WHERE [r].[UsuarioId] = @__usuarioId_0 AND [r].[ExcluidoEmUtc] IS NULL AND [r].[DataHoraRegistro] >= @__inicio_1 AND [r].[DataHoraRegistro] < @__fim_2