DECLARE @__usuarioId_0 int = 1;
DECLARE @__inicio_1 datetime2 = '2026-10-01T00:00:00.0000000';
DECLARE @__fim_2 datetime2 = '2026-10-02T00:00:00.0000000';
SELECT [r].[Id], [t0].[Id], [t0].[FonteDados], [t0].[Calorias], [t0].[Carboidratos], [t0].[Proteinas], [t0].[Gorduras], [t0].[Fibras], [t0].[Sodio], [t0].[Acucares], [t0].[Id0], [t0].[Codigo], [t0].[Unidade], [t0].[FonteDados0], [t0].[Quantidade], [t0].[PossuiTrace], [t0].[Id00]
FROM [RegistroRefeicao] AS [r]
LEFT JOIN (
    SELECT [r0].[Id], [r0].[FonteDados], [r0].[Calorias], [r0].[Carboidratos], [r0].[Proteinas], [r0].[Gorduras], [r0].[Fibras], [r0].[Sodio], [r0].[Acucares], [t].[Id] AS [Id0], [t].[Codigo], [t].[Unidade], [t].[FonteDados] AS [FonteDados0], [t].[Quantidade], [t].[PossuiTrace], [t].[Id0] AS [Id00], [r0].[RegistroRefeicaoId]
    FROM [RegistroRefeicaoItem] AS [r0]
    LEFT JOIN (
        SELECT [r1].[Id], CASE
            WHEN [r1].[Codigo] = N'' THEN [n].[Codigo]
            ELSE [r1].[Codigo]
        END AS [Codigo], [r1].[Unidade], [r1].[FonteDados], [r1].[Quantidade], [r1].[PossuiTrace], [n].[Id] AS [Id0], [r1].[RegistroRefeicaoItemId]
        FROM [RegistroRefeicaoItemNutriente] AS [r1]
        LEFT JOIN [Nutriente] AS [n] ON [r1].[NutrienteId] = [n].[Id]
    ) AS [t] ON [r0].[Id] = [t].[RegistroRefeicaoItemId]
) AS [t0] ON [r].[Id] = [t0].[RegistroRefeicaoId]
WHERE [r].[UsuarioId] = @__usuarioId_0 AND [r].[ExcluidoEmUtc] IS NULL AND [r].[DataHoraRegistro] >= @__inicio_1 AND [r].[DataHoraRegistro] < @__fim_2
ORDER BY [r].[Id], [t0].[Id], [t0].[Id0]