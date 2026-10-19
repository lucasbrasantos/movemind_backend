DECLARE @__usuarioId_0 int = 1;
DECLARE @__pagina_Itens_1 nvarchar(4000) = N'[50,49,48,47,46,45,44,43,42,41,40,39,38,37,36,35,34,33,32,31]';
SELECT [r].[Id], [r].[Categoria], [r].[Classificacao], [r].[DataHoraRegistro], [r].[Descricao], [r].[ExcluidoEmUtc], [r].[FonteClassificacao], [r].[FotoObjeto], [r].[FotoUrl], [r].[HashConteudo], [r].[IdRequisicao], [r].[NivelConfianca], [r].[Observacoes], [r].[OrigemRegistro], [r].[UsuarioId], [r].[Versao], [t0].[Id], [t0].[Acucares], [t0].[AlimentoId], [t0].[BaseNutricionalJson], [t0].[Calorias], [t0].[Carboidratos], [t0].[Descricao], [t0].[Fibras], [t0].[FonteDados], [t0].[Gorduras], [t0].[NivelConfianca], [t0].[Observacoes], [t0].[Proteinas], [t0].[ProvenienciaJson], [t0].[Quantidade], [t0].[RegistroRefeicaoId], [t0].[Sodio], [t0].[Unidade], [t0].[Id0], [t0].[BaseQuantidade], [t0].[BaseUnidade], [t0].[Codigo], [t0].[FonteDados0], [t0].[Nome], [t0].[NutrienteId], [t0].[PossuiTrace], [t0].[Quantidade0], [t0].[QuantidadePor100g], [t0].[RegistroRefeicaoItemId], [t0].[Unidade0], [t0].[Id00], [t0].[Ativo], [t0].[Codigo0], [t0].[CriadoEm], [t0].[Grupo], [t0].[Nome0], [t0].[UnidadePadrao]
FROM [RegistroRefeicao] AS [r]
LEFT JOIN (
    SELECT [r0].[Id], [r0].[Acucares], [r0].[AlimentoId], [r0].[BaseNutricionalJson], [r0].[Calorias], [r0].[Carboidratos], [r0].[Descricao], [r0].[Fibras], [r0].[FonteDados], [r0].[Gorduras], [r0].[NivelConfianca], [r0].[Observacoes], [r0].[Proteinas], [r0].[ProvenienciaJson], [r0].[Quantidade], [r0].[RegistroRefeicaoId], [r0].[Sodio], [r0].[Unidade], [t].[Id] AS [Id0], [t].[BaseQuantidade], [t].[BaseUnidade], [t].[Codigo], [t].[FonteDados] AS [FonteDados0], [t].[Nome], [t].[NutrienteId], [t].[PossuiTrace], [t].[Quantidade] AS [Quantidade0], [t].[QuantidadePor100g], [t].[RegistroRefeicaoItemId], [t].[Unidade] AS [Unidade0], [t].[Id0] AS [Id00], [t].[Ativo], [t].[Codigo0], [t].[CriadoEm], [t].[Grupo], [t].[Nome0], [t].[UnidadePadrao]
    FROM [RegistroRefeicaoItem] AS [r0]
    LEFT JOIN (
        SELECT [r1].[Id], [r1].[BaseQuantidade], [r1].[BaseUnidade], [r1].[Codigo], [r1].[FonteDados], [r1].[Nome], [r1].[NutrienteId], [r1].[PossuiTrace], [r1].[Quantidade], [r1].[QuantidadePor100g], [r1].[RegistroRefeicaoItemId], [r1].[Unidade], [n].[Id] AS [Id0], [n].[Ativo], [n].[Codigo] AS [Codigo0], [n].[CriadoEm], [n].[Grupo], [n].[Nome] AS [Nome0], [n].[UnidadePadrao]
        FROM [RegistroRefeicaoItemNutriente] AS [r1]
        LEFT JOIN [Nutriente] AS [n] ON [r1].[NutrienteId] = [n].[Id]
    ) AS [t] ON [r0].[Id] = [t].[RegistroRefeicaoItemId]
) AS [t0] ON [r].[Id] = [t0].[RegistroRefeicaoId]
WHERE [r].[UsuarioId] = @__usuarioId_0 AND [r].[ExcluidoEmUtc] IS NULL AND [r].[Id] IN (
    SELECT [p].[value]
    FROM OPENJSON(@__pagina_Itens_1) WITH ([value] int '$') AS [p]
)
ORDER BY [r].[Id], [t0].[Id], [t0].[Id0]