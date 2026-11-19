using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;
using System.Data;

namespace MoveMind.DAO.Service;

public class MetaAlimentacaoService(ApplicationDbContext context) : IMetaAlimentacaoService
{
    public async Task<ServiceResult<MetasAlimentacaoResponseDTO>> ObterAsync(int usuarioId, DateOnly? data = null, CancellationToken cancellationToken = default)
    {
        if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            return ServiceResult<MetasAlimentacaoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
        return ServiceResult<MetasAlimentacaoResponseDTO>.Ok(await ConsultarAsync(context, usuarioId, data ?? MetaPeriodo.Hoje, cancellationToken));
    }

    // Leitura compartilhada pelas metas e pelo resumo, sempre com a data solicitada.
    internal static async Task<MetasAlimentacaoResponseDTO> ConsultarAsync(ApplicationDbContext context, int usuarioId, DateOnly data, CancellationToken cancellationToken)
    {
        // READ COMMITTED nao equivale a um snapshot do SELECT no SQL Server.
        // A versao e os periodos precisam pertencer a mesma leitura, inclusive
        // no estado inicial sem linhas. Os locks duram somente esta consulta.
        var relacional = context.Database.IsRelational();
        var existente = context.Database.CurrentTransaction;
        if (relacional && existente is not null &&
            existente.GetDbTransaction().IsolationLevel is not (IsolationLevel.Serializable or IsolationLevel.Snapshot))
            throw new InvalidOperationException("A consulta de metas alimentares exige uma transacao Serializable ou Snapshot.");
        await using var leitura = relacional && existente is null
            ? await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        var configuracao = await context.ConfiguracoesMetaAlimentacao.AsNoTracking()
            .Include(e => e.Periodos).AsSingleQuery().SingleOrDefaultAsync(e => e.UsuarioId == usuarioId, cancellationToken);
        var resultado = Map(configuracao, data, MetaPeriodo.Hoje);
        if (leitura is not null) await leitura.CommitAsync(cancellationToken);
        return resultado;
    }

    public async Task<ServiceResult<MetasAlimentacaoResponseDTO>> SalvarAsync(int usuarioId, MetaAlimentacaoRequestDTO request, CancellationToken cancellationToken = default)
    {
        var hoje = MetaPeriodo.Hoje;
        var erro = Validar(request, hoje);
        if (erro is not null) return ServiceResult<MetasAlimentacaoResponseDTO>.ValidationError(erro);
        if (!await UsuarioExisteAsync(usuarioId, cancellationToken))
            return ServiceResult<MetasAlimentacaoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");

        // A versao lida precisa corresponder aos periodos usados na alteracao.
        // Serializable inclui o intervalo vazio da primeira configuracao.
        var relacional = context.Database.IsRelational();
        var existente = context.Database.CurrentTransaction;
        if (relacional && existente is not null && existente.GetDbTransaction().IsolationLevel != IsolationLevel.Serializable)
            throw new InvalidOperationException("A alteracao de metas alimentares exige uma transacao Serializable.");
        await using var transacao = relacional && existente is null
            ? await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        try
        {
            var resultado = await SalvarCoreAsync(usuarioId, request, hoje, cancellationToken);
            if (resultado.Success && transacao is not null) await transacao.CommitAsync(cancellationToken);
            return resultado;
        }
        catch (DbUpdateConcurrencyException)
        {
            LimparAlteracoes();
            return Conflito();
        }
        catch (Exception ex) when (ConflitoSql(ex))
        {
            // Duas leituras Serializable podem disputar a conversao dos locks.
            // EF pode envolver o erro SQL em InvalidOperationException transitoria.
            // A vitima ja foi revertida pelo SQL Server; nao repetir PUT.
            LimparAlteracoes();
            return Conflito();
        }
    }

    private static bool ConflitoSql(Exception exception)
    {
        for (Exception? atual = exception; atual is not null; atual = atual.InnerException)
            if (atual is SqlException { Number: 1205 or 2601 or 2627 }) return true;
        return false;
    }

    private async Task<ServiceResult<MetasAlimentacaoResponseDTO>> SalvarCoreAsync(
        int usuarioId, MetaAlimentacaoRequestDTO request, DateOnly hoje, CancellationToken cancellationToken)
    {
        var configuracao = await context.ConfiguracoesMetaAlimentacao.Include(e => e.Periodos)
            .AsSingleQuery().SingleOrDefaultAsync(e => e.UsuarioId == usuarioId, cancellationToken);
        if ((configuracao?.Versao ?? 0) != request.Versao) return Conflito();
        if (configuracao is null)
        {
            configuracao = new ConfiguracaoMetaAlimentacao { UsuarioId = usuarioId };
            context.ConfiguracoesMetaAlimentacao.Add(configuracao);
        }

        var futura = configuracao.Periodos.SingleOrDefault(e => e.Inicio > hoje);
        var vigente = Aplicavel(configuracao.Periodos, hoje);
        MetaAlimentacao periodo;
        if (request.DataInicio == hoje)
        {
            if (vigente is not null && vigente.Inicio < hoje) vigente.Fim = hoje.AddDays(-1);
            periodo = vigente?.Inicio == hoje ? vigente : new MetaAlimentacao { UsuarioId = usuarioId, Inicio = hoje };
            // Uma alteracao de hoje nao apaga nem altera o alvo futuro.
            periodo.Fim = futura?.Inicio.AddDays(-1);
        }
        else
        {
            // O alvo futuro ainda nao entrou em vigor e pode ser substituido.
            periodo = futura ?? new MetaAlimentacao { UsuarioId = usuarioId };
            periodo.Inicio = request.DataInicio;
            periodo.Fim = null;
            if (vigente is not null) vigente.Fim = request.DataInicio.AddDays(-1);
        }
        periodo.CaloriasKcal = request.CaloriasKcal;
        periodo.ProteinasG = request.ProteinasG;
        periodo.CarboidratosDisponiveisG = request.CarboidratosDisponiveisG;
        periodo.GordurasG = request.GordurasG;
        if (!configuracao.Periodos.Contains(periodo)) configuracao.Periodos.Add(periodo);
        configuracao.Versao++;

        // Um unico SaveChanges dentro da mesma transacao da leitura: versao e
        // periodos gravados juntos, sem descartar o token otimista do agregado.
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult<MetasAlimentacaoResponseDTO>.Ok(Map(configuracao, hoje, hoje));
    }

    private void LimparAlteracoes()
    {
        foreach (var entry in context.ChangeTracker.Entries().Where(e => e.Entity is ConfiguracaoMetaAlimentacao or MetaAlimentacao).ToArray())
            entry.State = EntityState.Detached;
    }

    private async Task<bool> UsuarioExisteAsync(int id, CancellationToken cancellationToken) =>
        await context.Usuarios.AsNoTracking().AnyAsync(e => e.Id == id && e.Ativo, cancellationToken);

    private static string? Validar(MetaAlimentacaoRequestDTO? request, DateOnly hoje)
    {
        if (request is null) return "Informe a configuracao das metas alimentares.";
        if (request.DataInicio < hoje) return "O inicio da meta deve ser hoje ou uma data futura.";
        if (request.Versao < 0 || request.Versao == long.MaxValue) return "Versao das metas invalida. Atualize os dados.";
        foreach (var valor in new[] { request.CaloriasKcal, request.ProteinasG, request.CarboidratosDisponiveisG, request.GordurasG })
        {
            if (valor is <= 0) return "As metas informadas devem ser maiores que zero. Deixe em branco para remover.";
            if (valor.HasValue && (valor > 9999999999999999.99m || decimal.Round(valor.Value, 2) != valor))
                return "As metas aceitam ate duas casas decimais e no maximo 16 algarismos inteiros.";
        }
        return null;
    }

    private static ServiceResult<MetasAlimentacaoResponseDTO> Conflito()
    {
        var result = ServiceResult<MetasAlimentacaoResponseDTO>.Conflict("As metas alimentares foram alteradas. Atualize os dados antes de salvar novamente.");
        result.Code = "nutrition_goals_conflict";
        return result;
    }

    internal static MetaAlimentacao? Aplicavel(IEnumerable<MetaAlimentacao> periodos, DateOnly data) =>
        periodos.SingleOrDefault(e => e.Inicio <= data && (!e.Fim.HasValue || e.Fim >= data));

    private static MetasAlimentacaoResponseDTO Map(ConfiguracaoMetaAlimentacao? configuracao, DateOnly data, DateOnly hoje)
    {
        var periodos = configuracao?.Periodos ?? [];
        return new()
        {
            DataReferencia = data, Versao = configuracao?.Versao ?? 0,
            Aplicavel = MapPeriodo(Aplicavel(periodos, data)),
            Vigente = MapPeriodo(Aplicavel(periodos, hoje)),
            Agendada = MapPeriodo(periodos.SingleOrDefault(e => e.Inicio > hoje))
        };
    }

    private static MetaAlimentacaoResponseDTO? MapPeriodo(MetaAlimentacao? meta) => meta is null ? null : new()
    {
        Inicio = meta.Inicio, Fim = meta.Fim, CaloriasKcal = meta.CaloriasKcal, ProteinasG = meta.ProteinasG,
        CarboidratosDisponiveisG = meta.CarboidratosDisponiveisG, GordurasG = meta.GordurasG
    };

    public static ProgressoAlimentarDTO Progresso(MetaAlimentacaoResponseDTO? metas, TotalNutriente[] totais, bool estimativas) => new()
    {
        Calorias = Progresso("ENERGIA_KCAL", metas?.CaloriasKcal, totais, estimativas),
        Proteinas = Progresso("PROTEINAS_G", metas?.ProteinasG, totais, estimativas),
        CarboidratosDisponiveis = Progresso("CARBOIDRATO_DISPONIVEL_G", metas?.CarboidratosDisponiveisG, totais, estimativas),
        Gorduras = Progresso("GORDURAS_G", metas?.GordurasG, totais, estimativas)
    };

    private static ProgressoNutrienteDTO Progresso(string codigo, decimal? alvo, TotalNutriente[] totais, bool estimativas)
    {
        var total = totais.SingleOrDefault(e => e.Codigo == codigo);
        var consumo = total?.Quantidade;
        return new()
        {
            Consumo = consumo, Alvo = alvo,
            Percentual = alvo > 0 && consumo.HasValue ? decimal.Round(consumo.Value / alvo.Value * 100m, 2, MidpointRounding.AwayFromZero) : null,
            Parcial = total?.Completo != true, PossuiEstimativas = estimativas
        };
    }
}
