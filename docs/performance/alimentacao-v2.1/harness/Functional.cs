using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Data;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using System.Diagnostics;
using System.Text.Json;

public static class Functional
{
    public static async Task RunAsync(string connection, string output, string version, int count, int user)
    {
        var storage = new Storage(); var ia = new Identification(); var measurements = new List<Measurement>();
        AnaliseRefeicaoService Analysis(ApplicationDbContext c) => new(c, storage, ia, new AlimentoService(c),
            Options.Create(new AnaliseRefeicaoOptions()), NullLogger<AnaliseRefeicaoService>.Instance,
            Options.Create(new GeminiOptions { TimeoutSegundos = 60 }), Options.Create(new SupabaseOptions()));
        RegistroRefeicaoService Meals(ApplicationDbContext c) => new(c, new AlimentoService(c), storage);
        async Task<T> Run<T>(string name, Func<ApplicationDbContext, Task<T>> action)
        {
            var m = new Measurement { Scenario = name, Version = version, Foods = count, Concurrency = 1, Cache = "functional" };
            await using var c = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).AddInterceptors(new Probe(m)).Options);
            await c.Database.OpenConnectionAsync(); var conn = (SqlConnection)c.Database.GetDbConnection(); conn.InfoMessage += (_, e) => m.AddStatistics(e.Message);
            using (var cmd = conn.CreateCommand()) { cmd.CommandText = "SET LANGUAGE us_english; SET STATISTICS IO ON; SET STATISTICS TIME ON;"; await cmd.ExecuteNonQueryAsync(); }
            var timer = Stopwatch.StartNew(); var result = await action(c); m.ElapsedMs = timer.Elapsed.TotalMilliseconds;
            m.ResponseBytes = JsonSerializer.SerializeToUtf8Bytes(result).Length; measurements.Add(m); return result;
        }
        var photo = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGNQaFAAAAGEAMFhTfg1AAAAAElFTkSuQmCC");
        var request = Guid.NewGuid();
        var uploaded = await Run("upload", c => Analysis(c).CriarAsync(user, request, photo, "image/png"));
        if (!uploaded.Success) throw new Exception("Upload fake falhou"); var id = uploaded.Data!.Id;
        await Run("upload-idempotente", c => Analysis(c).CriarAsync(user, request, photo, "image/png"));
        await Run("worker", c => Analysis(c).ProcessarProximaAsync2());
        var result = await Run("analise-estado", c => Analysis(c).ObterAsync(user, id));
        if (!result.Success || result.Data!.Estado != EstadoAnaliseRefeicao.AguardandoConfirmacao) throw new Exception("Worker fake falhou");
        await Run("analise-requisicao", c => Analysis(c).ObterPorRequisicaoAsync(user, request));
        await Run("analise-foto", c => Analysis(c).FotoAsync(user, id));
        var items = result.Data.Alimentos.Where(a => a.FonteDados is "TBCA" or "IAEstimada").Select(a => new RefeicaoItemRequestDTO
            { AlimentoId = a.AlimentoSugeridoId, AnaliseItemId = a.FonteDados == "IAEstimada" ? a.ItemId : null, Gramas = a.GramasEstimados ?? 100 }).ToArray();
        if (items.Length != 2) throw new Exception("Fluxo funcional precisa preservar os dois itens validos.");
        await Run("alternativas", c => Analysis(c).AlternativasAsync(user, id, result.Data.Alimentos[0].ItemId!.Value));
        var confirm = new RegistroRefeicaoRequestDTO { AnaliseId = id, IdRequisicao = Guid.NewGuid(), Descricao = "Fluxo sintetico publico",
            DataHoraRegistro = new DateTime(2026, 10, 2, 12, 0, 0), Itens = items };
        await Run("previa-mista", c => Meals(c).PreviaAsync(user, confirm));
        var saved = await Run("confirmacao", c => Meals(c).CriarAsync(user, confirm));
        if (!saved.Success) throw new Exception("Confirmacao fake falhou"); var meal = saved.Data!;
        await Run("confirmacao-idempotente", c => Meals(c).CriarAsync(user, confirm));
        await Run("confirmacao-requisicao", c => Meals(c).ObterPorRequisicaoAsync(user, confirm.IdRequisicao));
        await Run("detalhe", c => Meals(c).ObterAsync(user, meal.Id));
        await Run("historico", c => Meals(c).ListarAsync(user, new() { Data = new DateOnly(2026, 10, 2) }));
        await Run("resumo", c => Meals(c).ResumoDiarioAsync(user, new DateOnly(2026, 10, 2)));
        await Run("foto", c => Meals(c).FotoAsync(user, meal.Id));
        var edit = await Run("edicao-gramas", c => Meals(c).AtualizarAsync(user, meal.Id, new RegistroRefeicaoEdicaoRequestDTO
            { Versao = meal.Versao, Descricao = "Fluxo sintetico publico", Itens = meal.Itens.Select(i => new RefeicaoItemRequestDTO
                { Id = i.Id, AlimentoId = i.AlimentoId, Descricao = i.Descricao, Gramas = i.Gramas + 10 }).ToArray() }));
        if (!edit.Success) throw new Exception("Edicao fake falhou");
        var troca = edit.Data!;
        await Run("edicao-troca-alimento", c => Meals(c).AtualizarAsync(user, meal.Id, new RegistroRefeicaoEdicaoRequestDTO
        {
            Versao = troca.Versao, Descricao = troca.Descricao, Itens = troca.Itens.Select((i, index) => new RefeicaoItemRequestDTO
            { Id = i.Id, AlimentoId = index == 0 ? 1 : i.AlimentoId, Descricao = i.Descricao, Gramas = i.Gramas }).ToArray()
        }));
        await Run("exclusao", c => Meals(c).ExcluirAsync(user, meal.Id));
        await Run("exclusao-idempotente", c => Meals(c).ExcluirAsync(user, meal.Id));
        await Run("isolamento-usuario", c => Meals(c).ObterAsync(-1, meal.Id));
        var novo = await Run("upload-cancelamento", c => Analysis(c).CriarAsync(user, Guid.NewGuid(), photo, "image/png"));
        await Run("cancelamento", c => Analysis(c).CancelarAsync(user, novo.Data!.Id));
        var failed = await Run("upload-reprocessamento", c => Analysis(c).CriarAsync(user, Guid.NewGuid(), photo, "image/png"));
        ia.Falhar = true;
        await Run("worker-falha", c => Analysis(c).ProcessarProximaAsync2());
        ia.Falhar = false;
        var retry = new ReprocessarAnaliseRequestDTO { IdRequisicao = Guid.NewGuid() };
        await Run("reprocessamento", c => Analysis(c).ReprocessarAsync(user, failed.Data!.Id, retry));
        await Run("reprocessamento-idempotente", c => Analysis(c).ReprocessarAsync(user, failed.Data!.Id, retry));
        await Run("cancelamento-reprocessamento", c => Analysis(c).CancelarAsync(user, failed.Data!.Id));
        await Run("previa-manual", c => Meals(c).PreviaAsync(user, new() { Descricao = "Manual publico", Itens = [new() { Descricao = "Preparacao manual", Gramas = 100 }] }));
        await Run("manutencao", async c => { await Analysis(c).ManutencaoAsync(); return true; });
        var dir = Path.Combine(output, $"functional-{version}-{count}"); Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(Path.Combine(dir, "measurements.json"), JsonSerializer.Serialize(measurements, new JsonSerializerOptions { WriteIndented = true }));
        await PlanCapture.SaveAsync(connection, dir, measurements);
        Console.WriteLine("Fluxo funcional: " + dir);
    }

    private sealed class Identification : IIdentificacaoImagemRefeicaoService
    {
        public bool Configurado => true;
        public bool Falhar;
        public Task<IdentificacaoImagemRefeicao> IdentificarAsync(byte[] image, string mime, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<SessaoIdentificacaoImagem2> IdentificarAsync2(byte[] image, string mime, CancellationToken ct = default)
        {
            if (Falhar) throw new IntegracaoAlimentacaoException("GEMINI_LIMITE");
            return Task.FromResult(new SessaoIdentificacaoImagem2 {
            Modelo = "fixture-offline", Alimentos = [new() { Nome = "Arroz", Preparo = "Cozido", GramasEstimados = 150 },
                new() { Nome = "Torrada com tomate e queijo", Preparo = "Tostado", GramasEstimados = 60 }, new() { Nome = "Mistura indefinida" }]
            });
        }
        public Task<ResultadoCorrelacaoImagem2> CorrelacionarAsync2(SessaoIdentificacaoImagem2 s, Dictionary<Guid, AlimentoSugestaoDTO[]> candidates, CancellationToken ct = default)
            => Task.FromResult(new ResultadoCorrelacaoImagem2 { Itens = s.Alimentos.Select((a, i) => new DecisaoCorrelacaoImagem2
            {
                ItemId = a.ItemId, AlimentoId = i == 0 ? candidates[a.ItemId].First().Id : null,
                Decisao = i == 0 ? "TBCA" : i == 1 ? "EstimarIA" : "RevisaoNecessaria", Confianca = .85m,
#if V21
                CandidatoAdequado = i == 0, IdentidadeSuficiente = i != 2, ComposicaoSuficienteParaEstimar = i != 2,
                CodigoMotivo = i == 0 ? "CANDIDATO_ADEQUADO" : i == 1 ? "SEM_EQUIVALENTE_ADEQUADO" : "IDENTIDADE_INSUFICIENTE",
#endif
                Motivo = "Fixture deterministica publica"
            }).ToArray() });
        public Task<EstimativaNutrientesImagem2[]> EstimarNutrientesAsync2(SessaoIdentificacaoImagem2 s, Guid[] ids, CancellationToken ct = default)
            => Task.FromResult(ids.Select(id => new EstimativaNutrientesImagem2 { ItemId = id, Hipoteses = ["Fixture publica"],
                Nutrientes = [new() { Codigo = "ENERGIA_KCAL", QuantidadePor100g = 180 }, new() { Codigo = "GORDURAS_G", QuantidadePor100g = 6 }] }).ToArray());
    }
}
