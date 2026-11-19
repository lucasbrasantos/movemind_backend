using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Entities.Nutricao;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class AlimentacaoTests
{
    internal static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGNQaFAAAAGEAMFhTfg1AAAAAElFTkSuQmCC");

    internal sealed class Storage : IImagemRefeicaoStorage
    {
        public bool Configurado { get; set; } = true;
        public Dictionary<string, byte[]> Objetos { get; } = [];
        public bool FalharExclusao { get; set; }
        public int Assinaturas { get; private set; }
        public Task EnviarAsync(string objeto, byte[] imagem, string contentType, CancellationToken cancellationToken = default)
        { Objetos.Add(objeto, imagem); return Task.CompletedTask; }
        public Task<byte[]> LerAsync(string objeto, CancellationToken cancellationToken = default) => Task.FromResult(Objetos[objeto]);
        public Task<FotoRefeicaoResponseDTO> AssinarAsync(string objeto, CancellationToken cancellationToken = default)
        { Assinaturas++; return Task.FromResult(new FotoRefeicaoResponseDTO { Url = "https://storage.test/signed", ExpiraEmUtc = DateTime.UtcNow.AddMinutes(5) }); }
        public Task ExcluirAsync(string objeto, CancellationToken cancellationToken = default)
        { if (FalharExclusao) throw new IntegracaoAlimentacaoException("STORAGE_TIMEOUT"); Objetos.Remove(objeto); return Task.CompletedTask; }
    }

    internal sealed class Identificacao : IIdentificacaoImagemRefeicaoService
    {
        public bool Configurado { get; set; } = true;
        public int Chamadas { get; private set; }
        public string? Falha { get; set; }
        public IntegracaoAlimentacaoException? FalhaDetalhada { get; set; }
        public TaskCompletionSource? Iniciou { get; set; }
        public TaskCompletionSource? Continuar { get; set; }
        public IdentificacaoImagemRefeicao Resultado { get; set; } = new()
        {
            Modelo = "fake", Alimentos = [new() { Nome = "Abacate", GramasEstimados = 150, Confianca = 0.87m }]
        };
        public async Task<IdentificacaoImagemRefeicao> IdentificarAsync(byte[] imagem, string contentType, CancellationToken cancellationToken = default)
        {
            Chamadas++; Iniciou?.TrySetResult();
            if (Continuar is not null) await Continuar.Task.WaitAsync(cancellationToken);
            if (FalhaDetalhada is not null) throw FalhaDetalhada;
            if (Falha is not null) throw new IntegracaoAlimentacaoException(Falha);
            return Resultado;
        }
        public async Task<SessaoIdentificacaoImagem2> IdentificarAsync2(byte[] imagem, string contentType, CancellationToken cancellationToken = default)
        {
            var r = await IdentificarAsync(imagem, contentType, cancellationToken);
            return new() { Modelo = r.Modelo, Avisos = r.Avisos, Alimentos = r.Alimentos.Select(a => new AlimentoImagem2
                { Nome = a.Nome, Preparo = a.Preparo, GramasEstimados = a.GramasEstimados, Confianca = a.Confianca }).ToArray() };
        }
        public Task<ResultadoCorrelacaoImagem2> CorrelacionarAsync2(SessaoIdentificacaoImagem2 sessao, Dictionary<Guid, AlimentoSugestaoDTO[]> candidatos, CancellationToken cancellationToken = default)
            => Task.FromResult(new ResultadoCorrelacaoImagem2 { Itens = sessao.Alimentos.Select(a => new DecisaoCorrelacaoImagem2
                { ItemId = a.ItemId, CandidatoAdequado = candidatos[a.ItemId].Length > 0, IdentidadeSuficiente = true, ComposicaoSuficienteParaEstimar = false, CodigoMotivo = candidatos[a.ItemId].Length > 0 ? "CANDIDATO_ADEQUADO" : "COMPOSICAO_INSUFICIENTE", AlimentoId = candidatos[a.ItemId].FirstOrDefault()?.Id }).ToArray() });
        public Task<EstimativaNutrientesImagem2[]> EstimarNutrientesAsync2(SessaoIdentificacaoImagem2 sessao, Guid[] itens, CancellationToken cancellationToken = default)
            => Task.FromResult(Array.Empty<EstimativaNutrientesImagem2>());

    }

    internal sealed class Fixture : IAsyncDisposable
    {
        public DbContextOptions<ApplicationDbContext> Options { get; } = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        public ApplicationDbContext Context { get; }
        public Storage Fotos { get; } = new();
        public Identificacao IA { get; } = new();
        public AlimentoService Catalogo { get; }
        public RegistroRefeicaoService Refeicoes { get; }
        public AnaliseRefeicaoService Analises { get; }
        public Fixture()
        {
            Context = new(Options); Catalogo = new(Context); Refeicoes = new(Context, Catalogo, Fotos); Analises = Service(Context);
        }
        public AnaliseRefeicaoService Service(ApplicationDbContext context) => new(context, Fotos, IA, new AlimentoService(context),
            Microsoft.Extensions.Options.Options.Create(new AnaliseRefeicaoOptions()), NullLogger<AnaliseRefeicaoService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new GeminiOptions { TimeoutSegundos = 60 }),
            Microsoft.Extensions.Options.Options.Create(new SupabaseOptions()));
        public async Task Seed()
        {
            Context.Usuarios.AddRange(new Usuario { Id = 1, AspNetUserId = "alimentacao-1", NomeCompleto = "Um" }, new Usuario { Id = 2, AspNetUserId = "alimentacao-2", NomeCompleto = "Dois" });
            var fonte = new Fonte { Codigo = "TBCA", Nome = "TBCA", Ativo = true };
            var lote = new ImportacaoLote { Fonte = fonte, ArquivoNome = "fixture", ArquivoHash = "fixture", FormatoArquivo = "JSONL" };
            var alimento = new Alimento { Nome = "Abacate", Ativo = true };
            var af = new AlimentoFonte { Alimento = alimento, Fonte = fonte, ImportacaoLote = lote, CodigoExterno = "BRC0001C", HashOrigem = "food", PayloadBruto = "{}", Ativo = true };
            decimal?[] valores = [76, 1.81m, 1.15m, 6.21m, 4.03m, null, null];
            foreach (var (def, i) in CalculoNutricional.Resumo.Select((d, i) => (d, i)).Take(6))
            {
                var nutriente = new Nutriente { Codigo = "TBCA_" + def.Codigo, Nome = def.Nome, UnidadePadrao = def.Unidade, Ativo = true };
                var nf = new NutrienteFonte { Nutriente = nutriente, Fonte = fonte, ImportacaoLote = lote, CodigoExterno = nutriente.Codigo, NomeOriginal = def.Nome, UnidadeOrigem = def.Unidade, PayloadBruto = "{}", HashOrigem = def.Codigo, Ativo = true };
                Context.AlimentosNutrientes.Add(new AlimentoNutriente { Alimento = alimento, AlimentoFonte = af, Nutriente = nutriente, NutrienteFonte = nf,
                    FontePrincipal = fonte, QuantidadePor100g = valores[i], PossuiTrace = i == 5, Ativo = true });
            }
            await Context.SaveChangesAsync(); await Indexar(); Context.ChangeTracker.Clear();
        }
        public async Task Indexar() => await AlimentoIndiceBuscaService.AtualizarLoteAsync(Context, await Context.Alimentos.ToArrayAsync());
        public ValueTask DisposeAsync() => Context.DisposeAsync();
    }

    private static RegistroRefeicaoRequestDTO Request(int? alimentoId = 1) => new()
    {
        IdRequisicao = Guid.NewGuid(), Descricao = "Almoco", DataHoraRegistro = HorarioBrasilia.Agora().AddDays(-1),
        Itens = [new() { AlimentoId = alimentoId, Descricao = alimentoId.HasValue ? null : "Preparacao caseira", Gramas = 150 }]
    };

    [Fact]
    public async Task PreviaCalculaDecimalPreservaTracoEInformacaoAusente()
    {
        await using var f = new Fixture(); await f.Seed();
        var previa = await f.Refeicoes.PreviaAsync(1, Request()); Assert.True(previa.Success);
        Assert.Empty(f.Context.RegistrosRefeicao);
        var item = Assert.Single(previa.Data!.Itens);
        Assert.Equal(9.315m, item.Nutrientes.Single(n => n.Codigo == "TBCA_GORDURAS_G").Quantidade);
        Assert.Equal(9.32m, previa.Data.Totais.Single(n => n.Codigo == "GORDURAS_G").Quantidade);
        var sodio = previa.Data.Totais.Single(n => n.Codigo == "SODIO_MG");
        Assert.Null(sodio.Quantidade); Assert.True(sodio.PossuiTrace); Assert.False(sodio.Completo);
        Assert.Null(previa.Data.Totais.Single(n => n.Codigo == "ACUCARES_G").Quantidade);
        Assert.False(previa.Data.TotaisCompletos);
    }

    [Fact]
    public async Task ManualIndependeDosProvedoresENaoCriaAlimentoGlobal()
    {
        await using var f = new Fixture(); await f.Seed(); f.Fotos.Configurado = false; f.IA.Configurado = false;
        var request = Request(null); request.Itens[0].NutrientesManuaisPor100g = [new() { Codigo = "ENERGIA_KCAL", QuantidadePor100g = 100 }];
        var resultado = await f.Refeicoes.CriarAsync(1, request);
        Assert.True(resultado.Success); Assert.Equal(150, resultado.Data!.Totais.Single(n => n.Codigo == "ENERGIA_KCAL").Quantidade);
        Assert.Equal("Manual", resultado.Data.Itens[0].Nutrientes[0].Fonte);
        Assert.Null(resultado.Data.Itens[0].Nutrientes[0].NutrienteId);
        Assert.Single(f.Context.Alimentos);
        var vazio = await f.Refeicoes.CriarAsync(1, Request(null)); Assert.True(vazio.Success);
        Assert.All(vazio.Data!.Totais, n => Assert.Null(n.Quantidade));
    }

    [Fact]
    public async Task ConfirmaIdempotenteConteudoDivergenteConflitaEIsolaUsuario()
    {
        await using var f = new Fixture(); await f.Seed(); var request = Request();
        var a = (await f.Refeicoes.CriarAsync(1, request)).Data!;
        var b = (await f.Refeicoes.CriarAsync(1, request)).Data!; Assert.Equal(a.Id, b.Id); Assert.Single(f.Context.RegistrosRefeicao);
        request.Itens[0].Gramas = 200; Assert.Equal(ServiceResultType.Conflict, (await f.Refeicoes.CriarAsync(1, request)).Type);
        Assert.Equal(ServiceResultType.NotFound, (await f.Refeicoes.ObterAsync(2, a.Id)).Type);
        Assert.Equal(ServiceResultType.NotFound, (await f.Refeicoes.ObterPorRequisicaoAsync(2, a.IdRequisicao!.Value)).Type);
        Assert.Equal(ServiceResultType.NotFound, (await f.Refeicoes.ExcluirAsync(2, a.Id)).Type);
        await f.Refeicoes.ExcluirAsync(1, a.Id); Assert.Equal(ServiceResultType.NotFound, (await f.Refeicoes.ObterAsync(1, a.Id)).Type);
        Assert.Equal(ServiceResultType.Conflict, (await f.Refeicoes.CriarAsync(1, request)).Type);
    }

    [Fact]
    public async Task EdicaoDeGramasUsaBaseHistoricaETrocaDeAlimentoCarregaOutraBase()
    {
        await using var f = new Fixture(); await f.Seed(); var original = (await f.Refeicoes.CriarAsync(1, Request())).Data!;
        var gordura = await f.Context.AlimentosNutrientes.SingleAsync(n => n.Nutriente.Codigo == "TBCA_GORDURAS_G"); gordura.QuantidadePor100g = 50;
        await f.Context.SaveChangesAsync(); f.Context.ChangeTracker.Clear();
        var edit = new RegistroRefeicaoEdicaoRequestDTO { Versao = original.Versao, Descricao = "Editado",
            Itens = [new() { Id = original.Itens[0].Id, AlimentoId = 1, Gramas = 200 }] };
        var atualizado = await f.Refeicoes.AtualizarAsync(1, original.Id, edit); Assert.True(atualizado.Success);
        Assert.Equal(12.42m, atualizado.Data!.Totais.Single(n => n.Codigo == "GORDURAS_G").Quantidade);
        Assert.Equal(original.DataHoraRegistro, atualizado.Data.DataHoraRegistro);
        Assert.Equal(original.Itens[0].Id, atualizado.Data.Itens[0].Id);
        Assert.Equal(ServiceResultType.Conflict, (await f.Refeicoes.AtualizarAsync(1, original.Id, edit)).Type);
        edit.Versao = atualizado.Data.Versao; edit.Itens[0] = new() { Gramas = 100, Descricao = "Manual", NutrientesManuaisPor100g = [new() { Codigo = "GORDURAS_G", QuantidadePor100g = 2 }] };
        var manual = await f.Refeicoes.AtualizarAsync(1, original.Id, edit); Assert.True(manual.Success);
        Assert.Equal(2, manual.Data!.Totais.Single(n => n.Codigo == "GORDURAS_G").Quantidade);
        Assert.Single(await f.Context.RegistrosRefeicaoItem.ToArrayAsync());
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(100001)] [InlineData(0.0001)]
    public async Task QuantidadesInvalidasSaoRejeitadas(decimal gramas)
    {
        await using var f = new Fixture(); await f.Seed(); var request = Request(); request.Itens[0].Gramas = gramas;
        Assert.Equal(ServiceResultType.ValidationError, (await f.Refeicoes.CriarAsync(1, request)).Type); Assert.Empty(f.Context.RegistrosRefeicao);
    }

    [Fact]
    public async Task NutrientesManuaisNaoPodemSobrescreverTbcaNemAcucarAdicionado()
    {
        await using var f = new Fixture(); await f.Seed(); var request = Request();
        request.Itens[0].NutrientesManuaisPor100g = [new() { Codigo = "GORDURAS_G", QuantidadePor100g = 200 }];
        Assert.Equal(ServiceResultType.ValidationError, (await f.Refeicoes.CriarAsync(1, request)).Type);
        request = Request(null); request.Itens[0].NutrientesManuaisPor100g = [new() { Codigo = "ACUCAR_ADICIONADO_G", QuantidadePor100g = 5 }];
        Assert.Equal(ServiceResultType.ValidationError, (await f.Refeicoes.CriarAsync(1, request)).Type);
    }

    [Fact]
    public async Task EdicaoDeDescricaoPreservaQuantidadeExataDoSnapshotLegado()
    {
        await using var f = new Fixture(); await f.Seed();
        var registro = new RegistroRefeicao { UsuarioId = 1, Descricao = "Legado", DataHoraRegistro = HorarioBrasilia.Agora().AddDays(-1),
            Itens = [new RegistroRefeicaoItem { Descricao = "Manual legado", Quantidade = 31.3m, Unidade = "g", Calorias = 1.001m, Gorduras = 0.21m,
                Nutrientes = [new() { Codigo = "ENERGIA_KCAL", Nome = "Energia", Unidade = "kcal", Quantidade = 1.001m, QuantidadePor100g = 3.198083m }] }] };
        f.Context.RegistrosRefeicao.Add(registro); await f.Context.SaveChangesAsync();
        var antes = (await f.Refeicoes.ObterAsync(1, registro.Id)).Data!;
        var result = await f.Refeicoes.AtualizarAsync(1, registro.Id, new() { Versao = antes.Versao, Descricao = "Apenas descricao",
            Itens = [new() { Id = antes.Itens[0].Id, Descricao = "Manual legado", Gramas = 31.3m }] });
        Assert.True(result.Success);
        Assert.Equal(1.001m, result.Data!.Itens[0].Nutrientes.Single(n => n.Codigo == "ENERGIA_KCAL").Quantidade);
        Assert.Equal(0.21m, result.Data.Itens[0].Nutrientes.Single(n => n.Codigo == "GORDURAS_G").Quantidade);
    }

    [Fact]
    public async Task PaginacaoMuitoAltaERecusadaSemOverflow()
    {
        await using var f = new Fixture(); await f.Seed();
        var result = await f.Catalogo.ListarAsync(new() { Pagina = int.MaxValue, TamanhoPagina = 100 });
        Assert.Equal(ServiceResultType.ValidationError, result.Type);
    }

    [Fact]
    public async Task AnaliseRetorna202AntesDaIaEConfirmaFotoComFonteTbca()
    {
        await using var f = new Fixture(); await f.Seed(); var idReq = Guid.NewGuid();
        var envio = await f.Analises.CriarAsync(1, idReq, Png, "image/png"); Assert.True(envio.Success); Assert.Equal(202, envio.StatusCode);
        Assert.Equal(EstadoAnaliseRefeicao.Pendente, envio.Data!.Estado); Assert.Equal(0, f.IA.Chamadas);
        Assert.Equal(envio.Data.Id, (await f.Analises.CriarAsync(1, idReq, Png, "image/png")).Data!.Id);
        Assert.Equal(envio.Data.Id, (await f.Analises.ObterPorRequisicaoAsync(1, idReq)).Data!.Id);
        Assert.Empty(f.Context.RegistrosRefeicao);
        Assert.True(await f.Analises.ProcessarProximaAsync());
        var resultado = (await f.Analises.ObterAsync(1, envio.Data.Id)).Data!;
        Assert.Equal(EstadoAnaliseRefeicao.AguardandoConfirmacao, resultado.Estado); Assert.Equal(0.87m, resultado.Alimentos[0].Confianca);
        Assert.Equal(1, resultado.Alimentos[0].AlimentoSugeridoId);
        var request = Request(); request.AnaliseId = envio.Data.Id;
        var refeicao = (await f.Refeicoes.CriarAsync(1, request)).Data!; Assert.True(refeicao.PossuiFoto); Assert.Equal(OrigemRegistro.IA, refeicao.OrigemRegistro);
        Assert.Equal(ClassificacaoRefeicao.NaoClassificada, refeicao.Classificacao); Assert.Equal("TBCA", refeicao.Itens[0].FonteDados);
        Assert.Null((await f.Context.RegistrosRefeicaoItem.SingleAsync()).NivelConfianca);
        Assert.Equal(EstadoAnaliseRefeicao.Confirmada, (await f.Analises.ObterAsync(1, envio.Data.Id)).Data!.Estado);
        Assert.Equal(ServiceResultType.Conflict, (await f.Analises.CancelarAsync(1, envio.Data.Id)).Type);
    }

    [Fact]
    public async Task FalhaNaoDisparaRetryAutomaticoReprocessamentoEIdempotente()
    {
        await using var f = new Fixture(); await f.Seed(); f.IA.Falha = "GEMINI_LIMITE";
        var analise = (await f.Analises.CriarAsync(1, Guid.NewGuid(), Png, "image/png")).Data!;
        await f.Analises.ProcessarProximaAsync(); Assert.False(await f.Analises.ProcessarProximaAsync()); Assert.Equal(1, f.IA.Chamadas);
        var falhou = (await f.Analises.ObterAsync(1, analise.Id)).Data!; Assert.True(falhou.PodeReprocessar); Assert.Equal("GEMINI_LIMITE", falhou.CodigoFalha);
        f.IA.Falha = null; var retry = new ReprocessarAnaliseRequestDTO { IdRequisicao = Guid.NewGuid() };
        Assert.True((await f.Analises.ReprocessarAsync(1, analise.Id, retry)).Success);
        Assert.True((await f.Analises.ReprocessarAsync(1, analise.Id, retry)).Success);
        await f.Analises.ProcessarProximaAsync(); Assert.Equal(2, f.IA.Chamadas);
        Assert.Equal(2, (await f.Context.AnalisesImagemRefeicao.SingleAsync()).Tentativas);
    }

    [Fact]
    public async Task FalhaDetalhadaPersisteImpedeReenvioPrecoceEMantemIsolamento()
    {
        await using var f = new Fixture(); await f.Seed();
        var prazo = DateTime.UtcNow.AddMinutes(1);
        f.IA.FalhaDetalhada = new IntegracaoAlimentacaoException("GEMINI_LIMITE", true, new FalhaAnaliseRefeicaoDTO
        {
            Codigo = "GEMINI_LIMITE", Mensagem = "Aguarde o provedor.", AcaoRecomendada = "Aguarde e reprocesse.", Recuperavel = true,
            Modelo = "gemini-3.6-flash", StatusHttpProvedor = 429, CodigoProvedor = "too_many_requests", TentarNovamenteEmUtc = prazo
        });
        var analise = (await f.Analises.CriarAsync(1, Guid.NewGuid(), Png, "image/png")).Data!;
        await f.Analises.ProcessarProximaAsync(); f.Context.ChangeTracker.Clear();
        var falhou = (await f.Analises.ObterAsync(1, analise.Id)).Data!;
        Assert.Equal(prazo, falhou.Falha!.TentarNovamenteEmUtc); Assert.Equal(429, falhou.Falha.StatusHttpProvedor);
        Assert.Equal("gemini-3.6-flash", falhou.ModeloIA); Assert.False(falhou.PodeReprocessar);
        Assert.Equal(ServiceResultType.NotFound, (await f.Analises.ObterAsync(2, analise.Id)).Type);
        var requisicao = new ReprocessarAnaliseRequestDTO { IdRequisicao = Guid.NewGuid() };
        var rejeitado = await f.Analises.ReprocessarAsync(1, analise.Id, requisicao);
        Assert.Equal(429, rejeitado.StatusCode); Assert.False(rejeitado.Success); Assert.NotNull(rejeitado.Data!.Falha);
        Assert.False(await f.Analises.ProcessarProximaAsync()); Assert.Equal(1, f.IA.Chamadas);
        var salvo = await f.Context.AnalisesImagemRefeicao.SingleAsync();
        Assert.DoesNotContain(requisicao.IdRequisicao.ToString(), salvo.ReprocessamentosJson);
        var resultado = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.Nodes.JsonObject>(salvo.ResultadoJson)!;
        resultado["Falha"]!["TentarNovamenteEmUtc"] = DateTime.UtcNow.AddSeconds(-1);
        salvo.ResultadoJson = resultado.ToJsonString(); await f.Context.SaveChangesAsync();
        f.IA.FalhaDetalhada = null;
        Assert.True((await f.Analises.ReprocessarAsync(1, analise.Id, requisicao)).Success);
        Assert.True((await f.Analises.ReprocessarAsync(1, analise.Id, requisicao)).Success);
        await f.Analises.ProcessarProximaAsync();
        var sucesso = (await f.Analises.ObterAsync(1, analise.Id)).Data!;
        Assert.Equal(EstadoAnaliseRefeicao.AguardandoConfirmacao, sucesso.Estado); Assert.Null(sucesso.Falha); Assert.Equal(2, f.IA.Chamadas);
    }

    [Fact]
    public async Task CredencialInvalidaNaoPermiteReprocessarERespostaLegadaGanhaMensagem()
    {
        await using var f = new Fixture(); await f.Seed();
        f.IA.FalhaDetalhada = new IntegracaoAlimentacaoException("GEMINI_CREDENCIAIS", false);
        var analise = (await f.Analises.CriarAsync(1, Guid.NewGuid(), Png, "image/png")).Data!;
        await f.Analises.ProcessarProximaAsync();
        var falhou = (await f.Analises.ObterAsync(1, analise.Id)).Data!;
        Assert.False(falhou.PodeReprocessar); Assert.NotEmpty(falhou.Falha!.Mensagem);
        var salvo = await f.Context.AnalisesImagemRefeicao.SingleAsync(); salvo.ResultadoJson = string.Empty;
        await f.Context.SaveChangesAsync();
        var legado = (await f.Analises.ObterAsync(1, analise.Id)).Data!;
        Assert.NotEmpty(legado.Falha!.AcaoRecomendada); Assert.Null(legado.Falha.StatusHttpProvedor);
        Assert.Equal(ServiceResultType.Conflict, (await f.Analises.ReprocessarAsync(1, analise.Id, new() { IdRequisicao = Guid.NewGuid() })).Type);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task ResultadoTardioNaoReabreAnaliseCanceladaOuExpirada(bool expirar)
    {
        await using var f = new Fixture(); await f.Seed();
        var analise = (await f.Analises.CriarAsync(1, Guid.NewGuid(), Png, "image/png")).Data!;
        f.IA.Iniciou = new(TaskCreationOptions.RunContinuationsAsynchronously); f.IA.Continuar = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var trabalho = new ApplicationDbContext(f.Options); var processamento = f.Service(trabalho).ProcessarProximaAsync();
        await f.IA.Iniciou.Task.WaitAsync(TimeSpan.FromSeconds(10));
        f.Context.ChangeTracker.Clear();
        if (expirar)
        {
            var row = await f.Context.AnalisesImagemRefeicao.SingleAsync(); row.ExpiraEmUtc = DateTime.UtcNow.AddSeconds(-1); row.Versao = Guid.NewGuid(); await f.Context.SaveChangesAsync();
            await f.Analises.ObterAsync(1, analise.Id);
        }
        else await f.Analises.CancelarAsync(1, analise.Id);
        f.IA.Continuar.TrySetResult(); await processamento;
        f.Context.ChangeTracker.Clear(); var final = (await f.Analises.ObterAsync(1, analise.Id)).Data!;
        Assert.Equal(expirar ? EstadoAnaliseRefeicao.Expirada : EstadoAnaliseRefeicao.Cancelada, final.Estado); Assert.Empty(final.Alimentos);
    }

    [Fact]
    public async Task ReinicioMantemPendentesEMarcaTrabalhoInterrompidoSemRepetirIa()
    {
        await using var f = new Fixture(); await f.Seed();
        var analise = (await f.Analises.CriarAsync(1, Guid.NewGuid(), Png, "image/png")).Data!;
        var row = await f.Context.AnalisesImagemRefeicao.SingleAsync(); row.Estado = EstadoAnaliseRefeicao.Processando; row.IniciadaEmUtc = DateTime.UtcNow.AddMinutes(-3); await f.Context.SaveChangesAsync();
        await using var reinicio = new ApplicationDbContext(f.Options); await f.Service(reinicio).ManutencaoAsync();
        f.Context.ChangeTracker.Clear(); var atual = (await f.Analises.ObterAsync(1, analise.Id)).Data!;
        Assert.Equal(EstadoAnaliseRefeicao.Falhou, atual.Estado); Assert.True(atual.PodeReprocessar); Assert.Equal("PROCESSAMENTO_INTERROMPIDO", atual.CodigoFalha);
        Assert.Equal(0, f.IA.Chamadas);
    }

    [Fact]
    public async Task LimpezaPendentePreservaReferenciaAteExcluirObjetoEIsolaFoto()
    {
        await using var f = new Fixture(); await f.Seed();
        var analise = (await f.Analises.CriarAsync(1, Guid.NewGuid(), Png, "image/png")).Data!;
        Assert.Equal(ServiceResultType.NotFound, (await f.Analises.FotoAsync(2, analise.Id)).Type); Assert.Equal(0, f.Fotos.Assinaturas);
        Assert.True((await f.Analises.FotoAsync(1, analise.Id)).Success);
        await f.Analises.ProcessarProximaAsync(); var request = Request(); request.AnaliseId = analise.Id;
        var refeicao = (await f.Refeicoes.CriarAsync(1, request)).Data!; await f.Refeicoes.ExcluirAsync(1, refeicao.Id);
        Assert.Equal(ServiceResultType.NotFound, (await f.Refeicoes.FotoAsync(1, refeicao.Id)).Type);
        f.Fotos.FalharExclusao = true; await f.Analises.ManutencaoAsync();
        var row = await f.Context.AnalisesImagemRefeicao.SingleAsync(); Assert.True(row.ExclusaoFotoPendente); Assert.NotNull(row.ImagemObjeto);
        row.ProximaLimpezaEmUtc = DateTime.UtcNow.AddSeconds(-1); await f.Context.SaveChangesAsync(); f.Fotos.FalharExclusao = false;
        await f.Analises.ManutencaoAsync(); Assert.Empty(f.Fotos.Objetos);
        row = await f.Context.AnalisesImagemRefeicao.SingleAsync(); Assert.Null(row.ImagemObjeto); Assert.False(row.ExclusaoFotoPendente);
    }

    [Fact]
    public async Task BuscaOrdenaExatasPrefixosETermosSemDuplicarCandidatos()
    {
        await using var f = new Fixture(); await f.Seed();
        var fonte = await f.Context.Fontes.SingleAsync(); var lote = await f.Context.ImportacoesLote.SingleAsync();
        foreach (var nome in new[] { "Abacate, cru", "Abacate, com leite", "Abacate, sem açúcar", "Abacate, polpa", "Abacate, batido", "Abacate, maduro" })
        {
            var alimento = new Alimento { Nome = nome }; f.Context.AlimentosFonte.Add(new AlimentoFonte { Alimento = alimento, Fonte = fonte, ImportacaoLote = lote,
                CodigoExterno = Guid.NewGuid().ToString(), HashOrigem = Guid.NewGuid().ToString(), PayloadBruto = "{}" });
        }
        await f.Context.SaveChangesAsync(); var sugestoes = await f.Catalogo.SugerirAsync("abacate", null);
        Assert.Equal(5, sugestoes.Length); Assert.True(sugestoes[0].CorrespondenciaExata); Assert.Equal("Abacate", sugestoes[0].Nome);
        Assert.Equal(5, sugestoes.Select(s => s.Id).Distinct().Count()); Assert.Empty(await f.Catalogo.SugerirAsync("feijoada", null));
    }

    [Fact]
    public async Task NomesCurtosIguaisExibemDescricaoECodigoEPermitemBuscarPreparo()
    {
        await using var f = new Fixture(); await f.Seed();
        var fonte = await f.Context.Fontes.SingleAsync(); var lote = await f.Context.ImportacoesLote.SingleAsync();
        foreach (var (descricao, codigo) in new[] { ("Arroz, farinha, Brasil", "FARINHA"), ("Arroz, integral, cozido, c/óleo, s/ sal", "INTEGRAL"),
            ("Arroz, integral, cozido, c/óleo, c/sal", "INTEGRAL_SAL") })
            f.Context.AlimentosFonte.Add(new AlimentoFonte
            {
                Alimento = new Alimento { Nome = "Arroz", Descricao = descricao }, Fonte = fonte, ImportacaoLote = lote,
                CodigoExterno = codigo, HashOrigem = codigo, PayloadBruto = "{}"
            });
        await f.Context.SaveChangesAsync();
        var sugestoes = await f.Catalogo.SugerirAsync("arroz", "cozido");
        Assert.Equal(3, sugestoes.Length); Assert.Equal(3, sugestoes.Select(s => s.Descricao).Distinct().Count());
        Assert.All(sugestoes, s => Assert.NotEmpty(s.CodigoTBCA!));
        await f.Indexar();
        var busca = await f.Catalogo.ListarAsync(new() { Busca = "arroz integral cozido sem sal", Pagina = 1, TamanhoPagina = 5 });
        var item = Assert.Single(busca.Data!.Itens); Assert.Equal("INTEGRAL", item.CodigoTBCA);
        Assert.Equal("Arroz, integral, cozido, c/óleo, s/ sal", item.Descricao);
        Assert.Equal(item.Descricao, (await f.Catalogo.ObterAsync(item.Id)).Data!.Descricao);
        var comSal = await f.Catalogo.ListarAsync(new() { Busca = "arroz integral com sal", Pagina = 1, TamanhoPagina = 5 });
        Assert.Equal("INTEGRAL_SAL", Assert.Single(comSal.Data!.Itens).CodigoTBCA);
        var abreviado = await f.Catalogo.ListarAsync(new() { Busca = "arroz integral s/sal", Pagina = 1, TamanhoPagina = 5 });
        Assert.Equal(item.Id, Assert.Single(abreviado.Data!.Itens).Id);
    }

    [Fact]
    public async Task ManutencaoRespeitaTimeoutDe180SegundosAntesDeRecuperarTrabalho()
    {
        await using var f = new Fixture(); await f.Seed();
        var id = (await f.Analises.CriarAsync(1, Guid.NewGuid(), Png, "image/png")).Data!.Id;
        var row = await f.Context.AnalisesImagemRefeicao.SingleAsync();
        row.Estado = EstadoAnaliseRefeicao.Processando; row.IniciadaEmUtc = DateTime.UtcNow.AddSeconds(-200);
        await f.Context.SaveChangesAsync(); f.Context.ChangeTracker.Clear();
        var service = new AnaliseRefeicaoService(f.Context, f.Fotos, f.IA, f.Catalogo,
            Microsoft.Extensions.Options.Options.Create(new AnaliseRefeicaoOptions()), NullLogger<AnaliseRefeicaoService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new GeminiOptions { TimeoutSegundos = 180 }),
            Microsoft.Extensions.Options.Options.Create(new SupabaseOptions { TimeoutSegundos = 30 }));
        await service.ManutencaoAsync();
        Assert.Equal(EstadoAnaliseRefeicao.Processando, (await service.ObterAsync(1, id)).Data!.Estado);
        row = await f.Context.AnalisesImagemRefeicao.SingleAsync(); row.IniciadaEmUtc = DateTime.UtcNow.AddSeconds(-245);
        await f.Context.SaveChangesAsync(); f.Context.ChangeTracker.Clear();
        await service.ManutencaoAsync();
        Assert.Equal("PROCESSAMENTO_INTERROMPIDO", (await service.ObterAsync(1, id)).Data!.CodigoFalha);
        Assert.Equal(0, f.IA.Chamadas);
    }
}
