using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;
using System.Security.Cryptography;
using System.Text.Json;

namespace MoveMind.DAO.Service
{
    public partial class AnaliseRefeicaoService : IAnaliseRefeicaoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IImagemRefeicaoStorage _storage;
        private readonly IIdentificacaoImagemRefeicaoService _identificacao;
        private readonly IAlimentoService _alimentos;
        private readonly AnaliseRefeicaoOptions _options;
        private readonly int _processamentoLimiteSegundos;
        private readonly int _processamentoNovoLimiteSegundos;
        private readonly ILogger<AnaliseRefeicaoService> _logger;

        public AnaliseRefeicaoService(ApplicationDbContext context, IImagemRefeicaoStorage storage,
            IIdentificacaoImagemRefeicaoService identificacao, IAlimentoService alimentos,
            IOptions<AnaliseRefeicaoOptions> options, ILogger<AnaliseRefeicaoService> logger,
            IOptions<GeminiOptions> geminiOptions, IOptions<SupabaseOptions> supabaseOptions)
        {
            _context = context; _storage = storage; _identificacao = identificacao;
            _alimentos = alimentos; _options = options.Value; _logger = logger;
            // A reserva precisa cobrir leitura da foto, inferencia e gravacao, inclusive em varias instancias.
            var tempoIntegracoes = Math.Clamp(geminiOptions.Value.TimeoutSegundos, 1, GeminiOptions.TimeoutMaximoSegundos)
                + Math.Clamp(supabaseOptions.Value.TimeoutSegundos, 1, 300) + 30;
            _processamentoLimiteSegundos = Math.Max(Math.Clamp(_options.ProcessamentoLimiteSegundos, 120, 3600), tempoIntegracoes);
            _processamentoNovoLimiteSegundos = Math.Max(Math.Clamp(_options.NovoFluxo.ProcessamentoLimiteSegundos, 240, 7200),
                3 * Math.Clamp(geminiOptions.Value.TimeoutSegundos, 1, GeminiOptions.TimeoutMaximoSegundos)
                + Math.Clamp(supabaseOptions.Value.TimeoutSegundos, 1, 300) + 30);
        }

        public async Task<ServiceResult<AnaliseRefeicaoResponseDTO>> CriarAsync(int usuarioId, Guid idRequisicao, byte[] imagem, string contentType, CancellationToken cancellationToken = default)
        {
            if (idRequisicao == Guid.Empty) return ServiceResult<AnaliseRefeicaoResponseDTO>.ValidationError("IdRequisicao e obrigatorio.");
            if (imagem is null || imagem.Length == 0 || imagem.Length > _options.ImagemMaxBytes)
                return ServiceResult<AnaliseRefeicaoResponseDTO>.ValidationError("Imagem obrigatoria, com tamanho maximo de 5 MiB.");
            var limitePixels = Math.Clamp(_options.ImagemMaxPixels, 1, 100000000);
            var validacaoImagem = ValidacaoImagemRefeicao.Validar(imagem, limitePixels);
            if (validacaoImagem.ExcedeLimiteDimensoes)
                return ServiceResult<AnaliseRefeicaoResponseDTO>.ValidationError($"Imagem com {validacaoImagem.Largura}x{validacaoImagem.Altura} pixels excede o limite de {limitePixels} pixels ou 10000 pixels por lado.");
            var mime = validacaoImagem.ContentType;
            if (mime is null)
                return ServiceResult<AnaliseRefeicaoResponseDTO>.ValidationError("O conteudo do arquivo nao e uma imagem JPEG, PNG ou WebP valida.");
            if (!mime.Equals(contentType, StringComparison.OrdinalIgnoreCase))
                return ServiceResult<AnaliseRefeicaoResponseDTO>.ValidationError($"O Content-Type do arquivo nao corresponde ao seu conteudo. Para esta imagem, use {mime}.");
            var hash = Convert.ToHexString(SHA256.HashData(imagem));
            var anterior = await _context.AnalisesImagemRefeicao.AsNoTracking()
                .FirstOrDefaultAsync(a => a.UsuarioId == usuarioId && a.IdRequisicao == idRequisicao, cancellationToken);
            if (anterior is not null) return Repeticao(anterior, hash);
            if (!_storage.Configurado || !_identificacao.Configurado)
                return ServiceResult<AnaliseRefeicaoResponseDTO>.Error("Analise por imagem ainda nao configurada. O registro manual esta disponivel.", 503);
            if (!await _context.Usuarios.AsNoTracking().AnyAsync(u => u.Id == usuarioId && u.Ativo, cancellationToken))
                return ServiceResult<AnaliseRefeicaoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            var agora = DateTime.UtcNow;
            var extensao = mime switch { "image/png" => "png", "image/webp" => "webp", _ => "jpg" };
            var analise = new AnaliseImagemRefeicao
            {
                UsuarioId = usuarioId, IdRequisicao = idRequisicao, HashConteudo = hash, CriadaEmUtc = agora,
                ExpiraEmUtc = agora.AddHours(Math.Clamp(_options.ExpiracaoHoras, 1, 168)), DataAnalise = agora,
                ImagemContentType = mime, ImagemObjeto = $"{usuarioId}/{Guid.NewGuid():N}.{extensao}"
            };
            _context.AnalisesImagemRefeicao.Add(analise);
            try { await _context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateException ex) when (RegistroRefeicaoService.ConflitoUnico(ex))
            {
                _context.ChangeTracker.Clear();
                anterior = await _context.AnalisesImagemRefeicao.AsNoTracking().FirstAsync(a => a.UsuarioId == usuarioId && a.IdRequisicao == idRequisicao, cancellationToken);
                return Repeticao(anterior, hash);
            }
            try
            {
                await _storage.EnviarAsync(analise.ImagemObjeto, imagem, mime, cancellationToken);
                analise.ImagemDisponivel = true;
                analise.Estado = EstadoAnaliseRefeicao.Pendente;
                analise.Versao = Guid.NewGuid();
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                return await ObterAsync(usuarioId, analise.Id, CancellationToken.None);
            }
            catch (Exception ex) when (ex is IntegracaoAlimentacaoException or OperationCanceledException)
            {
                _context.ChangeTracker.Clear();
                using var gravacao = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                var atual = await _context.AnalisesImagemRefeicao.FirstOrDefaultAsync(a => a.Id == analise.Id, gravacao.Token);
                if (atual is not null && atual.Estado == EstadoAnaliseRefeicao.RecebendoImagem)
                {
                    Falhar(atual, ex is IntegracaoAlimentacaoException integracao ? integracao.Codigo : "UPLOAD_INTERROMPIDO", false);
                    AgendarLimpeza(atual);
                    try { await _context.SaveChangesAsync(gravacao.Token); } catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); }
                }
                return ServiceResult<AnaliseRefeicaoResponseDTO>.Ok(Map(atual ?? analise), "Envio interrompido. Consulte a analise antes de iniciar outra requisicao.", statusCode: 202);
            }
            Log(analise);
            return ServiceResult<AnaliseRefeicaoResponseDTO>.Ok(Map(analise), "Imagem recebida. Analise agendada.", statusCode: 202);
        }

        public async Task<ServiceResult<AnaliseRefeicaoResponseDTO>> ObterAsync(int usuarioId, int id, CancellationToken cancellationToken = default)
        {
            var analise = await _context.AnalisesImagemRefeicao.FirstOrDefaultAsync(a => a.Id == id && a.UsuarioId == usuarioId, cancellationToken);
            return analise is null ? ServiceResult<AnaliseRefeicaoResponseDTO>.NotFound("Analise nao encontrada.", code: ResponseErrorCodes.AnalysisNotFound)
                : ServiceResult<AnaliseRefeicaoResponseDTO>.Ok(Map(await ExpirarSeNecessarioAsync(analise, cancellationToken)));
        }

        public async Task<ServiceResult<AnaliseRefeicaoResponseDTO>> ObterPorRequisicaoAsync(int usuarioId, Guid idRequisicao, CancellationToken cancellationToken = default)
        {
            var id = await _context.AnalisesImagemRefeicao.AsNoTracking().Where(a => a.UsuarioId == usuarioId && a.IdRequisicao == idRequisicao)
                .Select(a => (int?)a.Id).FirstOrDefaultAsync(cancellationToken);
            return id.HasValue ? await ObterAsync(usuarioId, id.Value, cancellationToken) : ServiceResult<AnaliseRefeicaoResponseDTO>.NotFound("Requisicao de analise nao encontrada.", code: ResponseErrorCodes.AnalysisRequestNotFound);
        }

        public async Task<ServiceResult<AnaliseRefeicaoResponseDTO>> ReprocessarAsync(int usuarioId, int id, ReprocessarAnaliseRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (request is null || request.IdRequisicao == Guid.Empty) return ServiceResult<AnaliseRefeicaoResponseDTO>.ValidationError("IdRequisicao e obrigatorio para reprocessar.");
            var analise = await _context.AnalisesImagemRefeicao.FirstOrDefaultAsync(a => a.Id == id && a.UsuarioId == usuarioId, cancellationToken);
            if (analise is null) return ServiceResult<AnaliseRefeicaoResponseDTO>.NotFound("Analise nao encontrada.", code: ResponseErrorCodes.AnalysisNotFound);
            analise = await ExpirarSeNecessarioAsync(analise, cancellationToken);
            var requisicoes = JsonSerializer.Deserialize<List<Guid>>(analise.ReprocessamentosJson) ?? [];
            if (requisicoes.Contains(request.IdRequisicao)) return ServiceResult<AnaliseRefeicaoResponseDTO>.Ok(Map(analise), statusCode: 202);
            var falhaAnterior = ObterFalha(analise);
            if (falhaAnterior?.TentarNovamenteEmUtc > DateTime.UtcNow)
                return ServiceResult<AnaliseRefeicaoResponseDTO>.New(false,
                    $"Aguarde até {falhaAnterior.TentarNovamenteEmUtc:O} antes de reprocessar. {falhaAnterior.AcaoRecomendada}",
                    Map(analise), ServiceResultType.Error, statusCode: 429);
            if (!PodeReprocessar(analise)) return ServiceResult<AnaliseRefeicaoResponseDTO>.Conflict("Analise nao pode ser reprocessada neste estado.");
            if (!_storage.Configurado || !_identificacao.Configurado) return ServiceResult<AnaliseRefeicaoResponseDTO>.Error("Integracao de imagem indisponivel.", 503);
            requisicoes.Add(request.IdRequisicao);
            analise.ReprocessamentosJson = JsonSerializer.Serialize(requisicoes);
            analise.Estado = EstadoAnaliseRefeicao.Pendente; analise.CodigoFalha = null; analise.FalhaRecuperavel = false;
            analise.IniciadaEmUtc = null; analise.FinalizadaEmUtc = null; analise.ResultadoJson = string.Empty;
            analise.NivelConfianca = null; analise.Versao = Guid.NewGuid();
            analise.ModeloIA = null;
            analise.VersaoFluxo = 1; analise.EtapaProcessamento = null; analise.ProcessamentoExpiraEmUtc = null;
            try { await _context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                var atual = await _context.AnalisesImagemRefeicao.AsNoTracking().FirstAsync(a => a.Id == id, cancellationToken);
                if (JsonSerializer.Deserialize<List<Guid>>(atual.ReprocessamentosJson)!.Contains(request.IdRequisicao))
                    return ServiceResult<AnaliseRefeicaoResponseDTO>.Ok(Map(atual), statusCode: 202);
                return ServiceResult<AnaliseRefeicaoResponseDTO>.Conflict("Estado da analise mudou. Consulte antes de reprocessar.");
            }
            Log(analise);
            return ServiceResult<AnaliseRefeicaoResponseDTO>.Ok(Map(analise), "Reprocessamento agendado.", statusCode: 202);
        }

        public async Task<ServiceResult> CancelarAsync(int usuarioId, int id, CancellationToken cancellationToken = default)
        {
            var analise = await _context.AnalisesImagemRefeicao.FirstOrDefaultAsync(a => a.Id == id && a.UsuarioId == usuarioId, cancellationToken);
            if (analise is null) return ServiceResult.NotFound("Analise nao encontrada.", code: ResponseErrorCodes.AnalysisNotFound);
            if (analise.Estado == EstadoAnaliseRefeicao.Confirmada) return ServiceResult.Conflict("Analise confirmada. Exclua a refeicao para remover sua foto.");
            if (analise.Estado is EstadoAnaliseRefeicao.Cancelada or EstadoAnaliseRefeicao.Expirada) return ServiceResult.NoContent();
            analise.Estado = EstadoAnaliseRefeicao.Cancelada; analise.FinalizadaEmUtc = DateTime.UtcNow;
            analise.Versao = Guid.NewGuid(); AgendarLimpeza(analise);
            try { await _context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); return ServiceResult.Conflict("Estado da analise mudou durante o cancelamento."); }
            Log(analise);
            return ServiceResult.NoContent();
        }

        public async Task<ServiceResult<FotoRefeicaoResponseDTO>> FotoAsync(int usuarioId, int id, CancellationToken cancellationToken = default)
        {
            var analise = await _context.AnalisesImagemRefeicao.FirstOrDefaultAsync(a => a.Id == id && a.UsuarioId == usuarioId, cancellationToken);
            if (analise is null) return ServiceResult<FotoRefeicaoResponseDTO>.NotFound("Foto nao encontrada.");
            analise = await ExpirarSeNecessarioAsync(analise, cancellationToken);
            if (!analise.ImagemDisponivel || analise.ImagemObjeto is null || analise.ExclusaoFotoPendente
                || analise.Estado is EstadoAnaliseRefeicao.Cancelada or EstadoAnaliseRefeicao.Expirada)
                return ServiceResult<FotoRefeicaoResponseDTO>.NotFound("Foto nao disponivel.");
            try { return ServiceResult<FotoRefeicaoResponseDTO>.Ok(await _storage.AssinarAsync(analise.ImagemObjeto, cancellationToken)); }
            catch (IntegracaoAlimentacaoException) { return ServiceResult<FotoRefeicaoResponseDTO>.Error("Nao foi possivel disponibilizar a foto.", 503); }
        }

        public async Task<bool> ProcessarProximaAsync(CancellationToken cancellationToken = default)
        {
            var agora = DateTime.UtcNow;
            var analise = await _context.AnalisesImagemRefeicao.Where(a => a.Estado == EstadoAnaliseRefeicao.Pendente
                && a.ImagemDisponivel && a.ImagemObjeto != null && a.ExpiraEmUtc > agora)
                .OrderBy(a => a.CriadaEmUtc).ThenBy(a => a.Id).FirstOrDefaultAsync(cancellationToken);
            if (analise is null) return false;
            analise.Estado = EstadoAnaliseRefeicao.Processando; analise.IniciadaEmUtc = agora;
            analise.Tentativas++; analise.Versao = Guid.NewGuid();
            try { await _context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); return true; }
            var reserva = analise.Versao;
            Log(analise);
            try
            {
                var imagem = await _storage.LerAsync(analise.ImagemObjeto!, cancellationToken);
                if (ValidacaoImagemRefeicao.ContentType(imagem, _options.ImagemMaxPixels) != analise.ImagemContentType)
                    throw new IntegracaoAlimentacaoException("IMAGEM_ARMAZENADA_INVALIDA", false);
                _context.ChangeTracker.Clear();
                if (await ResultadoAindaValidoAsync(analise.Id, reserva, cancellationToken) is null) return true;
                var resultado = await _identificacao.IdentificarAsync(imagem, analise.ImagemContentType!, cancellationToken);
                var detectados = new List<AlimentoDetectadoDTO>();
                foreach (var alimento in resultado.Alimentos)
                {
                    var sugestoes = await _alimentos.SugerirAsync(alimento.Nome, alimento.Preparo, cancellationToken);
                    var exatas = sugestoes.Where(s => s.CorrespondenciaExata).ToArray();
                    detectados.Add(new AlimentoDetectadoDTO
                    {
                        Nome = alimento.Nome, Preparo = alimento.Preparo, GramasEstimados = alimento.GramasEstimados, Confianca = alimento.Confianca,
                        Sugestoes = sugestoes, AlimentoSugeridoId = exatas.Length == 1 ? exatas[0].Id : null
                    });
                }
                _context.ChangeTracker.Clear();
                var atual = await ResultadoAindaValidoAsync(analise.Id, reserva, cancellationToken);
                if (atual is null) return true;
                atual.Estado = EstadoAnaliseRefeicao.AguardandoConfirmacao;
                atual.FinalizadaEmUtc = DateTime.UtcNow; atual.DataAnalise = atual.FinalizadaEmUtc.Value;
                atual.ModeloIA = resultado.Modelo;
                atual.DescricaoExtraida = string.Join(", ", detectados.Select(d => d.Nome));
                if (atual.DescricaoExtraida.Length > 1000) atual.DescricaoExtraida = atual.DescricaoExtraida[..1000];
                atual.ResultadoJson = JsonSerializer.Serialize(new ResultadoAnalise { Alimentos = detectados.ToArray(), Avisos = resultado.Avisos });
                var confiancas = detectados.Where(d => d.Confianca.HasValue).Select(d => d.Confianca!.Value).ToArray();
                atual.NivelConfianca = confiancas.Length == 0 ? null : (float)confiancas.Average();
                atual.Versao = Guid.NewGuid();
                try { await _context.SaveChangesAsync(cancellationToken); Log(atual); }
                catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Mantem Processando para a recuperacao apos reinicio, sem repetir a chamada ao provedor.
                throw;
            }
            catch (Exception ex)
            {
                _context.ChangeTracker.Clear();
                var atual = await ResultadoAindaValidoAsync(analise.Id, reserva, cancellationToken);
                if (atual is not null)
                {
                    Falhar(atual, ex is IntegracaoAlimentacaoException integracao ? integracao.Codigo : "PROCESSAMENTO_FALHOU",
                        ex is not IntegracaoAlimentacaoException falha || falha.Recuperavel,
                        (ex as IntegracaoAlimentacaoException)?.Detalhes);
                    try { await _context.SaveChangesAsync(cancellationToken); Log(atual); } catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); }
                }
            }
            return true;
        }

        private async Task<AnaliseImagemRefeicao?> ResultadoAindaValidoAsync(int id, Guid reserva, CancellationToken cancellationToken)
        {
            var analise = await _context.AnalisesImagemRefeicao.FirstOrDefaultAsync(a => a.Id == id && a.Estado == EstadoAnaliseRefeicao.Processando && a.Versao == reserva, cancellationToken);
            if (analise is null) return null;
            var atual = await ExpirarSeNecessarioAsync(analise, cancellationToken);
            return atual.Estado == EstadoAnaliseRefeicao.Processando && atual.Versao == reserva ? atual : null;
        }

        public async Task ManutencaoAsync(CancellationToken cancellationToken = default)
        {
            var agora = DateTime.UtcNow;
            var limite = agora.AddSeconds(-_processamentoLimiteSegundos);
            var incompletas = await _context.AnalisesImagemRefeicao.Where(a => a.Estado != EstadoAnaliseRefeicao.Confirmada
                && a.Estado != EstadoAnaliseRefeicao.Cancelada && a.Estado != EstadoAnaliseRefeicao.Expirada
                && (a.ExpiraEmUtc <= agora || a.Estado == EstadoAnaliseRefeicao.Processando && (a.VersaoFluxo == 2 ? a.ProcessamentoExpiraEmUtc <= agora : a.IniciadaEmUtc < limite)
                    || a.Estado == EstadoAnaliseRefeicao.RecebendoImagem && a.CriadaEmUtc < limite))
                .OrderBy(a => a.Id).Take(100).ToArrayAsync(cancellationToken);
            foreach (var analise in incompletas)
            {
                if (analise.ExpiraEmUtc <= agora) Expirar(analise);
                else if (analise.Estado == EstadoAnaliseRefeicao.Processando) Falhar(analise, "PROCESSAMENTO_INTERROMPIDO", true);
                else { Falhar(analise, "UPLOAD_INTERROMPIDO", false); AgendarLimpeza(analise); }
                try { await _context.SaveChangesAsync(cancellationToken); Log(analise); }
                catch (DbUpdateConcurrencyException) { _context.Entry(analise).State = EntityState.Detached; }
            }
            _context.ChangeTracker.Clear();
            var fotos = await _context.AnalisesImagemRefeicao.Where(a => a.ExclusaoFotoPendente && a.ImagemObjeto != null
                && (a.ProximaLimpezaEmUtc == null || a.ProximaLimpezaEmUtc <= agora)).OrderBy(a => a.Id).Take(20).ToArrayAsync(cancellationToken);
            foreach (var analise in fotos)
            {
                if (_context.Entry(analise).State == EntityState.Detached) _context.Attach(analise);
                // Reserva a limpeza e aguarda eventual upload em voo antes da exclusao.
                analise.ProximaLimpezaEmUtc = DateTime.UtcNow.AddSeconds(120); analise.Versao = Guid.NewGuid();
                try { await _context.SaveChangesAsync(cancellationToken); }
                catch (DbUpdateConcurrencyException) { _context.Entry(analise).State = EntityState.Detached; continue; }
                try
                {
                    await _storage.ExcluirAsync(analise.ImagemObjeto!, cancellationToken);
                    if (analise.RegistroRefeicaoId.HasValue)
                    {
                        var registro = await _context.RegistrosRefeicao.FirstOrDefaultAsync(r => r.Id == analise.RegistroRefeicaoId && r.ExcluidoEmUtc != null, cancellationToken);
                        if (registro is not null) { registro.FotoObjeto = null; registro.Versao = Guid.NewGuid(); }
                    }
                    analise.ImagemObjeto = null; analise.ImagemDisponivel = false; analise.ExclusaoFotoPendente = false;
                    analise.ProximaLimpezaEmUtc = null; analise.Versao = Guid.NewGuid();
                    await _context.SaveChangesAsync(cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                catch (Exception)
                {
                    _logger.LogWarning("Limpeza de foto pendente. Analise {AnaliseId}", analise.Id);
                    // Reserva persistida garante nova tentativa, mantendo a referencia no banco.
                }
                _context.ChangeTracker.Clear();
            }
        }

        private async Task<AnaliseImagemRefeicao> ExpirarSeNecessarioAsync(AnaliseImagemRefeicao analise, CancellationToken cancellationToken)
        {
            if (analise.Estado is EstadoAnaliseRefeicao.Confirmada or EstadoAnaliseRefeicao.Cancelada or EstadoAnaliseRefeicao.Expirada
                || !analise.ExpiraEmUtc.HasValue || analise.ExpiraEmUtc > DateTime.UtcNow) return analise;
            Expirar(analise);
            try { await _context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException)
            {
                _context.ChangeTracker.Clear();
                return await _context.AnalisesImagemRefeicao.FirstAsync(a => a.Id == analise.Id, cancellationToken);
            }
            return analise;
        }

        private static void Expirar(AnaliseImagemRefeicao analise)
        {
            analise.Estado = EstadoAnaliseRefeicao.Expirada; analise.FinalizadaEmUtc = DateTime.UtcNow;
            analise.Versao = Guid.NewGuid(); AgendarLimpeza(analise);
        }

        private static void AgendarLimpeza(AnaliseImagemRefeicao analise)
        {
            analise.ExclusaoFotoPendente = analise.ImagemObjeto is not null;
            analise.ProximaLimpezaEmUtc = DateTime.UtcNow.AddSeconds(120);
        }

        private static void Falhar(AnaliseImagemRefeicao analise, string codigo, bool recuperavel, FalhaAnaliseRefeicaoDTO? detalhes = null)
        {
            analise.Estado = EstadoAnaliseRefeicao.Falhou; analise.CodigoFalha = codigo; analise.FalhaRecuperavel = recuperavel;
            analise.FinalizadaEmUtc = DateTime.UtcNow; analise.Versao = Guid.NewGuid();
            var falha = detalhes ?? FalhasAnaliseRefeicao.Criar(codigo, recuperavel);
            analise.ResultadoJson = JsonSerializer.Serialize(new ResultadoAnalise { Falha = falha,
                VersaoImplementacao = analise.VersaoFluxo == 2 ? VersaoImplementacao(analise) : null });
            if (falha.Modelo is not null) analise.ModeloIA = falha.Modelo;
        }

        private static bool PodeReprocessar(AnaliseImagemRefeicao analise) => PodeReprocessar(analise, ObterFalha(analise));
        private static bool PodeReprocessar(AnaliseImagemRefeicao analise, FalhaAnaliseRefeicaoDTO? falha) =>
            (analise.Estado == EstadoAnaliseRefeicao.Falhou && analise.FalhaRecuperavel
                || analise.Estado == EstadoAnaliseRefeicao.AguardandoConfirmacao && analise.VersaoFluxo == 2 && falha?.Recuperavel == true)
            && analise.ImagemDisponivel && analise.ImagemObjeto is not null && !analise.ExclusaoFotoPendente && analise.ExpiraEmUtc > DateTime.UtcNow
            && !(falha?.TentarNovamenteEmUtc > DateTime.UtcNow);

        private static FalhaAnaliseRefeicaoDTO? ObterFalha(AnaliseImagemRefeicao analise)
        {
            if (analise.Estado == EstadoAnaliseRefeicao.AguardandoConfirmacao && analise.VersaoFluxo == 2)
                try { return JsonSerializer.Deserialize<ResultadoAnaliseRefeicao2>(analise.ResultadoJson)?.FalhasEtapas.FirstOrDefault(); }
                catch (JsonException) { return null; }
            if (analise.Estado != EstadoAnaliseRefeicao.Falhou) return null;
            if (!string.IsNullOrEmpty(analise.ResultadoJson))
                try
                {
                    var detalhes = JsonSerializer.Deserialize<ResultadoAnalise>(analise.ResultadoJson)?.Falha;
                    if (detalhes is not null) return detalhes;
                }
                catch (JsonException) { /* Falhas antigas possuem somente CodigoFalha. */ }
            return FalhasAnaliseRefeicao.Criar(analise.CodigoFalha ?? "PROCESSAMENTO_FALHOU", analise.FalhaRecuperavel);
        }

        private static AnaliseRefeicaoResponseDTO Map(AnaliseImagemRefeicao analise)
        {
            ResultadoAnalise? resultado = null;
            ResultadoAnaliseRefeicao2? novo = null;
            if (analise.Estado is EstadoAnaliseRefeicao.AguardandoConfirmacao or EstadoAnaliseRefeicao.Confirmada && !string.IsNullOrEmpty(analise.ResultadoJson))
            {
                try {
                    if (analise.VersaoFluxo == 2) novo = JsonSerializer.Deserialize<ResultadoAnaliseRefeicao2>(analise.ResultadoJson);
                    else resultado = JsonSerializer.Deserialize<ResultadoAnalise>(analise.ResultadoJson);
                } catch (JsonException) { /* Formato legado preservado. */ }
            }
            var falha = novo is not null && analise.Estado == EstadoAnaliseRefeicao.AguardandoConfirmacao
                ? novo.FalhasEtapas.FirstOrDefault() : ObterFalha(analise);
            return new AnaliseRefeicaoResponseDTO
            {
                Id = analise.Id, IdRequisicao = analise.IdRequisicao, Estado = analise.Estado, EstadoNome = analise.Estado.ToString(),
                CriadaEmUtc = Utc(analise.CriadaEmUtc), IniciadaEmUtc = Utc(analise.IniciadaEmUtc), FinalizadaEmUtc = Utc(analise.FinalizadaEmUtc), ExpiraEmUtc = Utc(analise.ExpiraEmUtc),
                RegistroRefeicaoId = analise.RegistroRefeicaoId, CodigoFalha = analise.CodigoFalha, PodeReprocessar = PodeReprocessar(analise, falha),
                ModeloIA = analise.ModeloIA, Falha = falha,
                Alimentos = novo?.Alimentos ?? resultado?.Alimentos ?? [], Avisos = novo?.Avisos ?? resultado?.Avisos ?? [],
                VersaoFluxo = analise.VersaoFluxo, EtapaProcessamento = analise.EtapaProcessamento,
                VersaoImplementacao = novo?.VersaoImplementacao ?? VersaoImplementacao(analise),
                EtapasExecutadas = novo?.EtapasExecutadas ?? [],
                ResultadoParcial = novo?.ResultadoParcial ?? false, FalhasEtapas = novo?.FalhasEtapas ?? [],
                DataHoraSugerida = analise.VersaoFluxo == 2 ? HorarioBrasilia.Normalizar(Utc(analise.CriadaEmUtc)) : null,
                CategoriaSugerida = analise.VersaoFluxo == 2 ? RefeicaoSugestoes.Categoria(HorarioBrasilia.Normalizar(Utc(analise.CriadaEmUtc))) : null,
                ObservacoesSugeridas = novo?.ObservacoesSugeridas
            };
        }

        private static string VersaoImplementacao(AnaliseImagemRefeicao analise)
        {
            if (!string.IsNullOrEmpty(analise.ResultadoJson))
                try
                {
                    using var doc = JsonDocument.Parse(analise.ResultadoJson);
                    if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("VersaoImplementacao", out var v) && v.ValueKind == JsonValueKind.String
                        && v.GetString() is "2.1" or "2.0" or "1.0") return v.GetString()!;
                }
                catch (JsonException) { /* Registros historicos sem marcador. */ }
            return analise.VersaoFluxo == 2 ? "2.0" : "1.0";
        }

        private static DateTime Utc(DateTime date) => DateTime.SpecifyKind(date, DateTimeKind.Utc);
        private static DateTime? Utc(DateTime? date) => date.HasValue ? Utc(date.Value) : null;
        private static ServiceResult<AnaliseRefeicaoResponseDTO> Repeticao(AnaliseImagemRefeicao analise, string hash) => analise.HashConteudo != hash
            ? ServiceResult<AnaliseRefeicaoResponseDTO>.Conflict("IdRequisicao ja usado com outra imagem.")
            : ServiceResult<AnaliseRefeicaoResponseDTO>.Ok(Map(analise), statusCode: 202);
        private void Log(AnaliseImagemRefeicao analise)
        {
            var falha = ObterFalha(analise);
            _logger.LogInformation("Analise {AnaliseId} estado {Estado} tentativa {Tentativa} falha {CodigoFalha} modelo {Modelo} HTTP {StatusHttpProvedor} provedor {CodigoProvedor} nova tentativa apos {TentarNovamenteEmUtc}",
                analise.Id, analise.Estado, analise.Tentativas, analise.CodigoFalha, analise.ModeloIA,
                falha?.StatusHttpProvedor, falha?.CodigoProvedor, falha?.TentarNovamenteEmUtc);
        }

        private class ResultadoAnalise
        {
            [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
            public string? VersaoImplementacao { get; set; }
            public AlimentoDetectadoDTO[] Alimentos { get; set; } = [];
            public string[] Avisos { get; set; } = [];
            public FalhaAnaliseRefeicaoDTO? Falha { get; set; }
        }
    }
}
