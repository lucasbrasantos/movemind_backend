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
        var inicio = periodo.Inicio.ToDateTime(TimeOnly.MinValue);
        var fim = periodo.Fim.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var refeicoes = await context.RegistrosRefeicao.AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.ExcluidoEmUtc == null &&
                r.DataHoraRegistro >= inicio && r.DataHoraRegistro < fim)
            .Select(r => new
            {
                r.Id, r.DataHoraRegistro,
                Itens = r.Itens.Select(i => new RegistroRefeicaoItem
                {
                    Id = i.Id, AlimentoId = i.AlimentoId, Descricao = i.Descricao, FonteDados = i.FonteDados,
                    Calorias = i.Calorias, Carboidratos = i.Carboidratos, Proteinas = i.Proteinas, Gorduras = i.Gorduras,
                    Fibras = i.Fibras, Sodio = i.Sodio, Acucares = i.Acucares,
                    Nutrientes = i.Nutrientes.Select(n => new RegistroRefeicaoItemNutriente
                    {
                        Id = n.Id, Codigo = n.Codigo == "" ? n.Nutriente!.Codigo : n.Codigo,
                        Unidade = n.Unidade, FonteDados = n.FonteDados, Quantidade = n.Quantidade, PossuiTrace = n.PossuiTrace
                    }).ToList()
                }).ToList()
            }).ToArrayAsync(cancellationToken);
        var metas = incluirDetalhes
            ? await context.MetasAlimentacao.AsNoTracking()
                .Where(m => m.UsuarioId == usuarioId && m.Inicio <= periodo.Fim && (m.Fim == null || m.Fim >= periodo.Inicio))
                .ToArrayAsync(cancellationToken)
            : [];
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
        var fontes = incluirDetalhes ? PrincipaisFontes(refeicoes.SelectMany(r => r.Itens), codigo, unidade) : [];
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
        "PROTEINAS_G" => meta?.ProteinasG,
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
