using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service;

public sealed class InsightsService(ApplicationDbContext context, TimeProvider clock) : IInsightsService
{
    private const string Energia = "ENERGIA_KCAL";
    private const string Proteinas = "PROTEINAS_G";
    private const int MinimoDiasParaSugestao = 3;

    public Task<ServiceResult<InsightsResumoDTO>> ObterResumoAsync(
        int usuarioId, string? periodo, CancellationToken cancellationToken) =>
        ConsultarAsync(usuarioId, periodo, async janela =>
        {
            var agua = await ConsultarAguaAsync(usuarioId, janela, cancellationToken);
            var sono = await ConsultarSonoAsync(usuarioId, janela, cancellationToken);
            var alimentacao = await ConsultarAlimentacaoAsync(usuarioId, janela, Energia, "kcal",
                incluirDetalhes: false, cancellationToken);
            return new InsightsResumoDTO(janela, agua.Resumo, sono.Resumo, alimentacao.Resumo);
        }, cancellationToken);

    public Task<ServiceResult<InsightsRecomendacoesDTO>> ObterRecomendacoesAsync(
        int usuarioId, CancellationToken cancellationToken) =>
        ConsultarAsync(usuarioId, "7d", async janela =>
        {
            var agua = await ConsultarAguaAsync(usuarioId, janela, cancellationToken);
            var sono = await ConsultarSonoAsync(usuarioId, janela, cancellationToken);
            var hoje = janela.DataReferencia;
            var hojeUtc = MetaPeriodo.ParaUtc(hoje);
            var metasHabitos = await context.MetasHabito.AsNoTracking()
                .Where(m => m.UsuarioId == usuarioId && m.DataInicioVigencia <= hojeUtc)
                .ToArrayAsync(cancellationToken);
            var refeicoes = await CarregarRefeicoesAsync(usuarioId, janela, cancellationToken);
            var metasAlimentacao = await CarregarMetasAlimentacaoAsync(usuarioId, janela.Inicio, hoje, cancellationToken);
            var energia = ResumirAlimentacao(janela, Energia, "kcal", refeicoes, [], incluirFontes: false);
            var proteina = ResumirAlimentacao(janela, Proteinas, "g", refeicoes, metasAlimentacao, incluirFontes: false);

            return new InsightsRecomendacoesDTO(janela,
                RecomendarAgua(agua, MetaDiaria(metasHabitos.Where(m => m.TipoHabito == TipoHabito.Agua), hoje, 0)),
                RecomendarSono(sono, MetaDiaria(metasHabitos.Where(m => m.TipoHabito == TipoHabito.Sono), hoje, 0)),
                RecomendarAlimentacao(energia, proteina, MetaAlimentacaoService.Aplicavel(metasAlimentacao, hoje)?.ProteinasG));
        }, cancellationToken);

    private static InsightsSugestaoDTO RecomendarAgua(InsightsAguaDTO agua, InsightsMetaDiariaDTO? meta)
    {
        var resumo = agua.Resumo;
        if (resumo.DiasComRegistros < MinimoDiasParaSugestao)
            return new(resumo, "Anote o próximo copo de água",
                "Registre a quantidade quando beber. Três dias registrados ajudam a comparar seu consumo com a meta.");
        if (meta is { PadraoAplicado: true })
            return new(resumo, "Defina sua meta de água",
                "Em Perfil → Metas, escolha o volume que quer acompanhar por dia.");
        if (meta is null)
            return new(resumo, "Separe uma pausa para beber água",
                "Deixe uma garrafa à vista no intervalo da tarde. Confira o total na sua meta semanal.");

        var dias = agua.Dias.Where(d => d.VolumeMl.HasValue && d.MetaDiaria == meta).ToArray();
        if (dias.Length < MinimoDiasParaSugestao)
            return new(resumo, "Registre a água com a meta atual",
                "Anote quanto beber nos próximos dias para comparar com sua meta diária.");

        var abaixo = dias.Where(d => d.VolumeMl < meta.Alvo).ToArray();
        var alcance = $"{dias.Length - abaixo.Length} de {dias.Length} dias na meta";
        if (abaixo.Length == 0)
            return new(resumo, "Mantenha suas pausas para água",
                "Repita os momentos em que já costuma beber e registre os volumes.", alcance);

        var falta = abaixo.Average(d => meta.Alvo - d.VolumeMl!.Value);
        var passo = (int)Math.Min(500, Math.Floor(falta / 50) * 50);
        if (passo == 0)
            return new(resumo, "Mantenha suas pausas para água",
                "Nos dias abaixo da meta, faltaram menos de 50 mL em média.", alcance);
        if (passo > 250)
        {
            var primeiraPausa = passo / 2;
            return new(resumo, $"Acrescente {passo} mL ao longo do dia",
                $"Nos dias abaixo da meta, experimente {primeiraPausa} mL depois do café da manhã e {passo - primeiraPausa} mL na pausa da tarde.", alcance);
        }

        return new(resumo, $"Acrescente {passo} mL em uma pausa",
            "Experimente na pausa da tarde, nos dias em que seu consumo estiver abaixo da meta.", alcance);
    }

    private static InsightsSugestaoDTO RecomendarSono(InsightsSonoDTO sono, InsightsMetaDiariaDTO? meta)
    {
        var resumo = sono.Resumo;
        if (resumo.DiasComRegistros < MinimoDiasParaSugestao)
            return new(resumo, "Registre seu próximo sono ao acordar",
                "Anote quando dormiu e quando acordou. Repita em três dias para comparar sua rotina.");
        if (meta is null or { PadraoAplicado: true })
            return new(resumo, "Escolha sua meta de duração",
                "Em Perfil → Metas, defina quanto tempo de sono quer acompanhar por dia.");

        var dias = sono.Dias.Where(d => d.DuracaoMinutos.HasValue && d.MetaDiaria == meta).ToArray();
        if (dias.Length < MinimoDiasParaSugestao)
            return new(resumo, "Registre o sono com a meta atual",
                "Anote os horários das próximas noites para comparar com a duração que escolheu.");

        var abaixo = dias.Where(d => d.DuracaoMinutos < meta.Alvo).ToArray();
        var alcance = $"{dias.Length - abaixo.Length} de {dias.Length} dias na meta";
        if (abaixo.Length == 0)
            return new(resumo, "Mantenha seu horário de descanso",
                "Tente repetir os horários das noites em que atingiu sua meta.", alcance);

        var falta = abaixo.Average(d => meta.Alvo - d.DuracaoMinutos!.Value);
        var passo = (int)Math.Min(30, Math.Floor(falta / 5) * 5);
        if (passo == 0)
            return new(resumo, "Mantenha seu horário de descanso",
                "Nos dias abaixo da meta, faltaram menos de 5 min em média.", alcance);
        var horario = HorarioHabitualDeSono(abaixo);
        if (horario.HasValue)
            return new(resumo, $"Tente deitar {passo} min mais cedo",
                $"Nos dias abaixo da meta, você costumou deitar perto de {horario:HH\\:mm}. Experimente {horario.Value.AddMinutes(-passo):HH\\:mm}.", alcance);

        return new(resumo, $"Tente deitar {passo} min mais cedo",
            "Comece na próxima noite em que puder manter o horário habitual de acordar.", alcance);
    }

    private static TimeOnly? HorarioHabitualDeSono(InsightsSonoDiaDTO[] dias)
    {
        if (dias.Length < MinimoDiasParaSugestao) return null;

        var inicios = dias.Select(d => d.Sessoes.MaxBy(s => s.DuracaoMinutos)!.InicioSono)
            .Select(h => h.Hour * 60 + h.Minute).ToArray();
        // Alinha os horários em torno do registro mais recente para comparar
        // 23h50 com 00h10 como 20 minutos, inclusive na virada do dia.
        const int minutosDoDia = 24 * 60;
        var referencia = inicios[^1];
        var desvios = inicios.Select(h => (h - referencia + 3 * minutosDoDia / 2) % minutosDoDia - minutosDoDia / 2)
            .Order().ToArray();
        if (desvios[^1] - desvios[0] > 90) return null;

        return TimeOnly.MinValue.AddMinutes(referencia + desvios[desvios.Length / 2]);
    }

    private static InsightsSugestaoDTO RecomendarAlimentacao(
        InsightsAlimentacaoDTO energia, InsightsAlimentacaoDTO proteina, decimal? meta)
    {
        var resumo = energia.Resumo;
        if (resumo.DiasComRegistros < MinimoDiasParaSugestao)
            return new(resumo, "Registre os alimentos da próxima refeição",
                "Inclua o prato, os acompanhamentos e as porções que consumiu.");
        if (meta is null)
            return new(resumo, "Defina uma meta de proteína",
                "Se quiser acompanhar proteína, escolha uma meta em Perfil → Metas de alimentação.");

        var dias = proteina.Dias.Where(d =>
            d.MetaDiaria == meta && d.Valor.HasValue && !d.Parcial && d.QuantidadeRefeicoes >= 2).ToArray();
        if (dias.Length < MinimoDiasParaSugestao)
            return new(resumo, "Confira a proteína da próxima refeição",
                "Registre a porção de cada alimento e preencha a proteína quando souber o valor.");

        var abaixo = dias.Where(d => d.Valor < meta).ToArray();
        var alcance = $"{dias.Length - abaixo.Length} de {dias.Length} dias na meta de proteína";
        if (abaixo.Length == 0)
            return new(resumo, "Mantenha as fontes de proteína que já usa",
                "Confira no gráfico quais alimentos mais contribuíram para sua meta.", alcance);

        var falta = abaixo.Average(d => meta.Value - d.Valor!.Value);
        var passo = (int)Math.Min(15, Math.Floor(falta));
        return passo < 1
            ? new(resumo, "Mantenha suas porções de proteína",
                "Nos dias abaixo da meta, faltou menos de 1 g de proteína em média.", alcance)
            : new(resumo, $"Inclua cerca de {passo} g a mais de proteína",
                "Se ainda estiver abaixo da sua meta de hoje, escolha na próxima refeição uma fonte de proteína que já usa.", alcance);
    }

    public Task<ServiceResult<InsightsAguaDTO>> ObterAguaAsync(
        int usuarioId, string? periodo, CancellationToken cancellationToken) =>
        ConsultarAsync(usuarioId, periodo, janela => ConsultarAguaAsync(usuarioId, janela, cancellationToken), cancellationToken);

    public Task<ServiceResult<InsightsSonoDTO>> ObterSonoAsync(
        int usuarioId, string? periodo, CancellationToken cancellationToken) =>
        ConsultarAsync(usuarioId, periodo, janela => ConsultarSonoAsync(usuarioId, janela, cancellationToken), cancellationToken);

    public Task<ServiceResult<InsightsAlimentacaoDTO>> ObterAlimentacaoAsync(
        int usuarioId, string? periodo, string? nutriente, CancellationToken cancellationToken)
    {
        var codigo = nutriente?.Trim().ToUpperInvariant() ?? Energia;
        var metrica = CalculoNutricional.Resumo.FirstOrDefault(n => n.Codigo == codigo);
        if (metrica.Codigo is null)
            return Task.FromResult(ServiceResult<InsightsAlimentacaoDTO>.ValidationError("Nutriente invalido para Insights."));

        return ConsultarAsync(usuarioId, periodo, janela => ConsultarAlimentacaoAsync(
            usuarioId, janela, metrica.Codigo, metrica.Unidade, incluirDetalhes: true, cancellationToken), cancellationToken);
    }

    private async Task<ServiceResult<T>> ConsultarAsync<T>(
        int usuarioId, string? periodo, Func<InsightsPeriodoDTO, Task<T>> consultar, CancellationToken cancellationToken)
    {
        var hoje = DateOnly.FromDateTime(HorarioBrasilia.Normalizar(clock.GetUtcNow().UtcDateTime));
        var janela = periodo?.Trim().ToLowerInvariant() switch
        {
            "hoje" => new InsightsPeriodoDTO("hoje", hoje, hoje, hoje),
            null or "7d" => new InsightsPeriodoDTO("7d", hoje, hoje.AddDays(-7), hoje.AddDays(-1)),
            "30d" => new InsightsPeriodoDTO("30d", hoje, hoje.AddDays(-30), hoje.AddDays(-1)),
            _ => null
        };
        if (janela is null)
            return ServiceResult<T>.ValidationError("Use hoje, 7d ou 30d como periodo.");

        if (!await context.Usuarios.AsNoTracking().AnyAsync(u => u.Id == usuarioId && u.Ativo, cancellationToken))
            return ServiceResult<T>.NotFound("Perfil de usuario nao encontrado.");

        return ServiceResult<T>.Ok(await consultar(janela));
    }

    private async Task<InsightsAguaDTO> ConsultarAguaAsync(
        int usuarioId, InsightsPeriodoDTO periodo, CancellationToken cancellationToken)
    {
        var metas = await MetasHabitoAsync(usuarioId, TipoHabito.Agua, MetaPeriodo.Semana(periodo.Fim).Fim, cancellationToken);
        var datas = Datas(periodo);
        var semanas = datas.Where(data => MetaPeriodo.Vigente(metas, data)?.Periodicidade == PeriodicidadeMeta.Semanal)
            .Select(MetaPeriodo.Semana).Distinct().ToArray();
        // Inclui os dias antes da janela, pois a meta semanal usa a semana civil inteira.
        var inicio = semanas.Select(s => s.Inicio).Append(periodo.Inicio).Min().ToDateTime(TimeOnly.MinValue);
        var fim = periodo.Fim.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var registros = await context.RegistrosAgua.AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.DataHoraRegistro >= inicio && r.DataHoraRegistro < fim)
            .Select(r => new { r.DataHoraRegistro, r.VolumeMl }).ToArrayAsync(cancellationToken);
        var porDia = registros.ToLookup(r => DateOnly.FromDateTime(r.DataHoraRegistro));
        var dias = datas.Select(data =>
        {
            var itens = porDia[data].ToArray();
            return new InsightsAguaDiaDTO(data, itens.Length == 0 ? null : itens.Sum(r => r.VolumeMl),
                itens.Length, MetaDiaria(metas, data, RegistroAguaService.MetaPadraoMl));
        }).ToArray();
        var periodosSemanais = semanas.Select(semana => MetaPeriodo.Resumir(metas, semana.Inicio, semana.Fim,
            RegistroAguaService.MetaPadraoMl, registros.Where(r =>
                DateOnly.FromDateTime(r.DataHoraRegistro) >= semana.Inicio &&
                DateOnly.FromDateTime(r.DataHoraRegistro) <= semana.Fim).Sum(r => r.VolumeMl))).ToArray();
        var media = Resumir("mL", dias.Select(d => (decimal?)d.VolumeMl), dias.Count(d => d.VolumeMl.HasValue));
        var diasNaMeta = dias.Count(d => d.MetaDiaria is { PadraoAplicado: false } meta && d.VolumeMl >= meta.Alvo);
        return new(periodo, media, dias, diasNaMeta, periodosSemanais);
    }

    private async Task<InsightsSonoDTO> ConsultarSonoAsync(
        int usuarioId, InsightsPeriodoDTO periodo, CancellationToken cancellationToken)
    {
        var inicio = periodo.Inicio.ToDateTime(TimeOnly.MinValue);
        var fim = periodo.Fim.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var sessoes = await context.RegistrosSono.AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.InicioSono >= inicio && r.InicioSono < fim)
            .OrderBy(r => r.InicioSono).ThenBy(r => r.Id)
            .Select(r => new InsightsSonoSessaoDTO(r.Id, r.InicioSono, r.FimSono, r.DuracaoMinutos, r.QualidadeSono))
            .ToArrayAsync(cancellationToken);
        var metas = await MetasHabitoAsync(usuarioId, TipoHabito.Sono, periodo.Fim, cancellationToken);
        var porDia = sessoes.ToLookup(r => DateOnly.FromDateTime(r.InicioSono));
        var dias = Datas(periodo).Select(data =>
        {
            var itens = porDia[data].ToArray();
            return new InsightsSonoDiaDTO(data, itens.Length == 0 ? null : itens.Sum(r => r.DuracaoMinutos), itens,
                MetaDiaria(metas, data, RegistroSonoService.MetaPadraoHoras * 60m));
        }).ToArray();
        var media = Resumir("min", dias.Select(d => (decimal?)d.DuracaoMinutos), dias.Count(d => d.DuracaoMinutos.HasValue));
        var qualidades = Enumerable.Range(1, 5).Select(q => sessoes.Count(s => s.QualidadeSono == q)).ToArray();
        return new(periodo, media, dias, qualidades, sessoes.Count(s => s.QualidadeSono is null));
    }

    private async Task<InsightsAlimentacaoDTO> ConsultarAlimentacaoAsync(
        int usuarioId, InsightsPeriodoDTO periodo, string codigo, string unidade, bool incluirDetalhes,
        CancellationToken cancellationToken)
    {
        var refeicoes = await CarregarRefeicoesAsync(usuarioId, periodo, cancellationToken);
        var metas = incluirDetalhes
            ? await CarregarMetasAlimentacaoAsync(usuarioId, periodo.Inicio, periodo.Fim, cancellationToken)
            : [];
        return ResumirAlimentacao(periodo, codigo, unidade, refeicoes, metas, incluirDetalhes);
    }

    private sealed record RefeicaoInsights(DateTime DataHoraRegistro, List<RegistroRefeicaoItem> Itens);

    private async Task<RefeicaoInsights[]> CarregarRefeicoesAsync(
        int usuarioId, InsightsPeriodoDTO periodo, CancellationToken cancellationToken)
    {
        var inicio = periodo.Inicio.ToDateTime(TimeOnly.MinValue);
        var fim = periodo.Fim.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return await context.RegistrosRefeicao.AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.ExcluidoEmUtc == null &&
                r.DataHoraRegistro >= inicio && r.DataHoraRegistro < fim)
            .Select(r => new RefeicaoInsights(
                r.DataHoraRegistro,
                r.Itens.Select(i => new RegistroRefeicaoItem
                {
                    Id = i.Id, AlimentoId = i.AlimentoId, Descricao = i.Descricao, FonteDados = i.FonteDados,
                    Calorias = i.Calorias, Carboidratos = i.Carboidratos, Proteinas = i.Proteinas, Gorduras = i.Gorduras,
                    Fibras = i.Fibras, Sodio = i.Sodio, Acucares = i.Acucares,
                    Nutrientes = i.Nutrientes.Select(n => new RegistroRefeicaoItemNutriente
                    {
                        Id = n.Id, Codigo = n.Codigo == "" ? n.Nutriente!.Codigo : n.Codigo,
                        Unidade = n.Unidade, FonteDados = n.FonteDados, Quantidade = n.Quantidade, PossuiTrace = n.PossuiTrace
                    }).ToList()
                }).ToList()))
            .ToArrayAsync(cancellationToken);
    }

    private Task<MetaAlimentacao[]> CarregarMetasAlimentacaoAsync(
        int usuarioId, DateOnly inicio, DateOnly fim, CancellationToken cancellationToken) =>
        context.MetasAlimentacao.AsNoTracking()
            .Where(m => m.UsuarioId == usuarioId && m.Inicio <= fim && (m.Fim == null || m.Fim >= inicio))
            .ToArrayAsync(cancellationToken);

    private static InsightsAlimentacaoDTO ResumirAlimentacao(
        InsightsPeriodoDTO periodo, string codigo, string unidade, RefeicaoInsights[] refeicoes,
        MetaAlimentacao[] metas, bool incluirFontes)
    {
        var porDia = refeicoes.ToLookup(r => DateOnly.FromDateTime(r.DataHoraRegistro));
        var dias = Datas(periodo).Select(data =>
        {
            var refeicoesDia = porDia[data].ToArray();
            var itens = refeicoesDia.SelectMany(r => r.Itens).ToArray();
            var total = CalculoNutricional.Totalizar(itens.Select(RegistroRefeicaoService.NutrientesConsumidos))
                .Single(n => n.Codigo == codigo);
            var estimativas = itens.Any(i => i.FonteDados == "IAEstimada" && ValorNutriente(i, codigo, unidade).HasValue);
            return new InsightsAlimentacaoDiaDTO(data, total.Quantidade,
                AlvoNutricional(MetaAlimentacaoService.Aplicavel(metas, data), codigo), refeicoesDia.Length,
                total.ItensComInformacao, total.TotalItens, refeicoesDia.Length > 0 && !total.Completo, estimativas);
        }).ToArray();
        var media = Resumir(unidade, dias.Select(d => d.Valor), dias.Count(d => d.QuantidadeRefeicoes > 0)) with
        {
            Parcial = dias.Any(d => d.Parcial),
            PossuiEstimativas = dias.Any(d => d.PossuiEstimativas)
        };
        var fontes = incluirFontes ? PrincipaisFontes(refeicoes.SelectMany(r => r.Itens), codigo, unidade) : [];
        return new(periodo, codigo, media, dias, fontes);
    }

    private Task<MetaHabito[]> MetasHabitoAsync(
        int usuarioId, TipoHabito tipo, DateOnly fim, CancellationToken cancellationToken)
    {
        var fimUtc = MetaPeriodo.ParaUtc(fim);
        return context.MetasHabito.AsNoTracking().Where(m =>
            m.UsuarioId == usuarioId && m.TipoHabito == tipo && m.DataInicioVigencia <= fimUtc)
            .ToArrayAsync(cancellationToken);
    }

    private static InsightsMetaDiariaDTO? MetaDiaria(IEnumerable<MetaHabito> metas, DateOnly data, decimal alvoPadrao)
    {
        var meta = MetaPeriodo.Vigente(metas, data);
        if (meta is null) return new(alvoPadrao, PadraoAplicado: true);
        return meta.Periodicidade == PeriodicidadeMeta.Diaria ? new(MetaPeriodo.ValorBase(meta), PadraoAplicado: false) : null;
    }

    private static decimal? AlvoNutricional(MetaAlimentacao? meta, string codigo) => codigo switch
    {
        Energia => meta?.CaloriasKcal,
        Proteinas => meta?.ProteinasG,
        "CARBOIDRATO_DISPONIVEL_G" => meta?.CarboidratosDisponiveisG,
        "GORDURAS_G" => meta?.GordurasG,
        _ => null
    };

    private static decimal? ValorNutriente(RegistroRefeicaoItem item, string codigo, string unidade)
    {
        var nutriente = RegistroRefeicaoService.NutrientesConsumidos(item)
            .FirstOrDefault(n => CalculoNutricional.CodigoResumo(n.Codigo) == codigo && n.Unidade == unidade);
        return nutriente is { PossuiTrace: false } ? nutriente.Quantidade : null;
    }

    private static InsightsFonteAlimentarDTO[] PrincipaisFontes(
        IEnumerable<RegistroRefeicaoItem> itens, string codigo, string unidade) =>
        itens.Select(i => new { i.Id, i.AlimentoId, i.Descricao, Valor = ValorNutriente(i, codigo, unidade) })
            .Where(i => i.Valor > 0)
            .GroupBy(i => new { i.AlimentoId, NomeManual = i.AlimentoId.HasValue ? null : i.Descricao.Trim().ToUpperInvariant() })
            .Select(g => new InsightsFonteAlimentarDTO(g.Key.AlimentoId, g.OrderByDescending(i => i.Id).First().Descricao.Trim(),
                Arredondar(g.Sum(i => i.Valor!.Value))))
            .OrderByDescending(f => f.Valor).ThenBy(f => f.Nome, StringComparer.Ordinal).ThenBy(f => f.AlimentoId)
            .Take(10).ToArray();

    private static DateOnly[] Datas(InsightsPeriodoDTO periodo) =>
        Enumerable.Range(0, periodo.Fim.DayNumber - periodo.Inicio.DayNumber + 1).Select(periodo.Inicio.AddDays).ToArray();

    private static InsightsMetricaDTO Resumir(string unidade, IEnumerable<decimal?> valores, int diasComRegistros)
    {
        var diasComValor = valores.OfType<decimal>().ToArray();
        var media = diasComValor.Length == 0 ? (decimal?)null : Arredondar(diasComValor.Average());
        return new(unidade, media, diasComRegistros, diasComValor.Length);
    }

    private static decimal Arredondar(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
