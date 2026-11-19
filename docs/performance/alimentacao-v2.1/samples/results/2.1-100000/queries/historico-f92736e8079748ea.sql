DECLARE @__usuarioId_0 int = 1;
DECLARE @__pagina_Itens_1 nvarchar(4000) = N'[50,49,48,47,46,45,44,43,42,41,40,39,38,37,36,35,34,33,32,31]';
SELECT [r].[Id], [r].[IdRequisicao], [r].[Versao], [r].[DataHoraRegistro], [r].[Descricao], [r].[Categoria], [r].[Observacoes], [r].[OrigemRegistro], [r].[Classificacao], CASE
    WHEN [r].[FotoObjeto] IS NOT NULL THEN N'privada'
    ELSE NULL
END, CASE
    WHEN [r].[FotoUrl] IS NOT NULL THEN N'legado'
    ELSE NULL
END, [t0].[Id], [t0].[AlimentoId], [t0].[Descricao], [t0].[Quantidade], [t0].[Unidade], [t0].[FonteDados], [t0].[Observacoes], [t0].[Calorias], [t0].[Carboidratos], [t0].[Proteinas], [t0].[Gorduras], [t0].[Fibras], [t0].[Sodio], [t0].[Acucares], [t0].[Id0], [t0].[NutrienteId], [t0].[Codigo], [t0].[Nome], [t0].[Unidade0], [t0].[FonteDados0], [t0].[Quantidade0], [t0].[QuantidadePor100g], [t0].[PossuiTrace], [t0].[BaseQuantidade], [t0].[BaseUnidade], [t0].[Id00]
FROM [RegistroRefeicao] AS [r]
LEFT JOIN (
    SELECT [r0].[Id], [r0].[AlimentoId], [r0].[Descricao], [r0].[Quantidade], [r0].[Unidade], [r0].[FonteDados], [r0].[Observacoes], [r0].[Calorias], [r0].[Carboidratos], [r0].[Proteinas], [r0].[Gorduras], [r0].[Fibras], [r0].[Sodio], [r0].[Acucares], [t].[Id] AS [Id0], [t].[NutrienteId], [t].[Codigo], [t].[Nome], [t].[Unidade] AS [Unidade0], [t].[FonteDados] AS [FonteDados0], [t].[Quantidade] AS [Quantidade0], [t].[QuantidadePor100g], [t].[PossuiTrace], [t].[BaseQuantidade], [t].[BaseUnidade], [t].[Id0] AS [Id00], [r0].[RegistroRefeicaoId]
    FROM [RegistroRefeicaoItem] AS [r0]
    LEFT JOIN (
        SELECT [r1].[Id], [r1].[NutrienteId], CASE
            WHEN [r1].[Codigo] = N'' THEN [n].[Codigo]
            ELSE [r1].[Codigo]
        END AS [Codigo], CASE
            WHEN [r1].[Nome] = N'' THEN [n].[Nome]
            ELSE [r1].[Nome]
        END AS [Nome], [r1].[Unidade], [r1].[FonteDados], [r1].[Quantidade], [r1].[QuantidadePor100g], [r1].[PossuiTrace], [r1].[BaseQuantidade], [r1].[BaseUnidade], [n].[Id] AS [Id0], [r1].[RegistroRefeicaoItemId]
        FROM [RegistroRefeicaoItemNutriente] AS [r1]
        LEFT JOIN [Nutriente] AS [n] ON [r1].[NutrienteId] = [n].[Id]
    ) AS [t] ON [r0].[Id] = [t].[RegistroRefeicaoItemId]
) AS [t0] ON [r].[Id] = [t0].[RegistroRefeicaoId]
WHERE [r].[UsuarioId] = @__usuarioId_0 AND [r].[ExcluidoEmUtc] IS NULL AND [r].[Id] IN (
    SELECT [p].[value]
    FROM OPENJSON(@__pagina_Itens_1) WITH ([value] int '$') AS [p]
)
ORDER BY [r].[Id], [t0].[Id], [t0].[Id0]