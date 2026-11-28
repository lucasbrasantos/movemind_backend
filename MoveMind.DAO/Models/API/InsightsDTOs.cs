namespace MoveMind.DAO.Models.API;

public sealed record InsightsPeriodoDTO(string Periodo, DateOnly DataReferencia, DateOnly Inicio, DateOnly Fim);

public sealed record InsightsMetricaDTO(
    string Unidade, decimal? MediaDiaria, int DiasComRegistros, int DiasComValor,
    bool Parcial = false, bool PossuiEstimativas = false);

public sealed record InsightsResumoDTO(
    InsightsPeriodoDTO Periodo, InsightsMetricaDTO Agua, InsightsMetricaDTO Sono, InsightsMetricaDTO Alimentacao);

public sealed record InsightsSugestaoDTO(InsightsMetricaDTO Metrica, string Titulo, string Texto, string? Destaque = null);

public sealed record InsightsRecomendacoesDTO(
    InsightsPeriodoDTO Periodo, InsightsSugestaoDTO Agua, InsightsSugestaoDTO Sono, InsightsSugestaoDTO Alimentacao);

public sealed record InsightsMetaDiariaDTO(decimal Alvo, bool PadraoAplicado);

public sealed record InsightsAguaDiaDTO(
    DateOnly Data, int? VolumeMl, int QuantidadeRegistros, InsightsMetaDiariaDTO? MetaDiaria);

public sealed record InsightsAguaDTO(
    InsightsPeriodoDTO Periodo, InsightsMetricaDTO Resumo, InsightsAguaDiaDTO[] Dias,
    int DiasComMetaDiariaAlcancada, MetaPeriodoResumoDTO[] PeriodosComMetaSemanal);

public sealed record InsightsSonoSessaoDTO(
    int Id, DateTime InicioSono, DateTime FimSono, int DuracaoMinutos, int? QualidadeSono);

public sealed record InsightsSonoDiaDTO(
    DateOnly Data, int? DuracaoMinutos, InsightsSonoSessaoDTO[] Sessoes, InsightsMetaDiariaDTO? MetaDiaria);

public sealed record InsightsSonoDTO(
    InsightsPeriodoDTO Periodo, InsightsMetricaDTO Resumo, InsightsSonoDiaDTO[] Dias,
    int[] ContagemPorQualidade, int SessoesSemAvaliacao);

public sealed record InsightsAlimentacaoDiaDTO(
    DateOnly Data, decimal? Valor, decimal? MetaDiaria, int QuantidadeRefeicoes,
    int ItensComValor, int TotalItens, bool Parcial, bool PossuiEstimativas);

public sealed record InsightsFonteAlimentarDTO(int? AlimentoId, string Nome, decimal Valor);

public sealed record InsightsAlimentacaoDTO(
    InsightsPeriodoDTO Periodo, string CodigoNutriente, InsightsMetricaDTO Resumo,
    InsightsAlimentacaoDiaDTO[] Dias, InsightsFonteAlimentarDTO[] PrincipaisFontes);
