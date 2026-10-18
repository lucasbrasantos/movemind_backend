using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;
using System.Text.Json;

namespace MoveMind.DAO.Service
{
    public partial class AnaliseRefeicaoService
    {
        public async Task<bool> ProcessarProximaAsync2(CancellationToken cancellationToken = default)
        {
            var agora = DateTime.UtcNow;
            var analise = await _context.AnalisesImagemRefeicao.Where(a => a.Estado == EstadoAnaliseRefeicao.Pendente
                && a.ImagemDisponivel && a.ImagemObjeto != null && a.ExpiraEmUtc > agora)
                .OrderBy(a => a.CriadaEmUtc).ThenBy(a => a.Id).FirstOrDefaultAsync(cancellationToken);

            if (analise is null) return false;

            analise.Estado = EstadoAnaliseRefeicao.Processando; analise.IniciadaEmUtc = agora;
            analise.VersaoFluxo = 2; analise.EtapaProcessamento = "Identificacao";
            analise.ResultadoJson = JsonSerializer.Serialize(new ResultadoAnaliseRefeicao2 { VersaoImplementacao = "2.1" });
            analise.ProcessamentoExpiraEmUtc = agora.AddSeconds(_processamentoNovoLimiteSegundos);
            analise.Tentativas++; analise.Versao = Guid.NewGuid();
            try {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException) {
                _context.ChangeTracker.Clear(); return true;
            }


            var reserva = analise.Versao;
            using var prazo = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            prazo.CancelAfter(TimeSpan.FromSeconds(_processamentoNovoLimiteSegundos));
            var token = prazo.Token;
            try
            {
                var imagem = await _storage.LerAsync(analise.ImagemObjeto!, token);
                if (ValidacaoImagemRefeicao.ContentType(imagem, _options.ImagemMaxPixels) != analise.ImagemContentType)
                    throw new IntegracaoAlimentacaoException("IMAGEM_ARMAZENADA_INVALIDA", false);
                if (!await Etapa2Async(analise.Id, reserva, "Identificacao", token)) return true;

                var sessao = await _identificacao.IdentificarAsync2(imagem, analise.ImagemContentType!, token);
                var resultado = new ResultadoAnaliseRefeicao2 { Avisos = sessao.Avisos,
                    VersaoImplementacao = "2.1", EtapasExecutadas = ["Identificacao"] };

                if (sessao.Alimentos.Length > 0)
                {
                    if (!await Etapa2Async(analise.Id, reserva, "Catalogo", token)) return true;

                    resultado.EtapasExecutadas = [.. resultado.EtapasExecutadas, "Catalogo"];
                    var catalogoDisponivel = true;
                    try
                    {
                        resultado.Candidatos = await _alimentos.SugerirEmLoteAsync2(sessao.Alimentos,
                            _options.NovoFluxo.MaxCandidatosInternos, token);
                    }
                    catch (IntegracaoAlimentacaoException ex)
                    {
                        catalogoDisponivel = false;
                        resultado.Candidatos = sessao.Alimentos.ToDictionary(a => a.ItemId, _ => Array.Empty<AlimentoSugestaoDTO>());
                        resultado.FalhasEtapas = [ex.Detalhes ?? FalhasAnaliseRefeicao.Criar(ex.Codigo, ex.Recuperavel)];
                        resultado.ResultadoParcial = true;
                    }
                    ResultadoCorrelacaoImagem2 correlacao;
                    if (!await Etapa2Async(analise.Id, reserva, "Correlacao", token)) return true;

                    try {
                        if (!catalogoDisponivel) throw new IntegracaoAlimentacaoException("INDICE_CATALOGO_INDISPONIVEL", true);
                        resultado.EtapasExecutadas = [.. resultado.EtapasExecutadas, "Correlacao"];
                        correlacao = await _identificacao.CorrelacionarAsync2(sessao, resultado.Candidatos, token);
                    }
                    catch (IntegracaoAlimentacaoException ex)
                    {
                        // Falha do provedor nao significa ausencia no catalogo e nao dispara estimativa.
                        if (resultado.FalhasEtapas.Length == 0)
                            resultado.FalhasEtapas = [ex.Detalhes ?? FalhasAnaliseRefeicao.Criar(ex.Codigo, ex.Recuperavel)];
                        resultado.ResultadoParcial = true;
                        correlacao = new ResultadoCorrelacaoImagem2 { Itens = sessao.Alimentos.Select(a =>
                        {
                            var exatas = resultado.Candidatos[a.ItemId].Where(c => c.CorrespondenciaExata).ToArray();
                            return new DecisaoCorrelacaoImagem2 { ItemId = a.ItemId,
                                Decisao = exatas.Length == 1 ? "TBCA" : "RevisaoNecessaria",
                                AlimentoId = exatas.Length == 1 ? exatas[0].Id : null,
                                CandidatoAdequado = exatas.Length == 1, IdentidadeSuficiente = exatas.Length == 1,
                                ComposicaoSuficienteParaEstimar = false, CodigoMotivo = "FALHA_TECNICA",
                                Motivo = "Correlacao indisponivel. Correspondencia local sujeita a revisao." };
                        }).ToArray() };
                    }

                    resultado.ObservacoesSugeridas = correlacao.Observacoes;
                    resultado.Avisos = resultado.Avisos.Concat(correlacao.Avisos).ToArray();
                    resultado.Alimentos = sessao.Alimentos.Select(a =>
                    {
                        var decisao = correlacao.Itens.Single(i => i.ItemId == a.ItemId);
                        var principal = resultado.Candidatos[a.ItemId].SingleOrDefault(c => c.Id == decisao.AlimentoId);
                        var decisaoFinal = Decidir21(a, decisao, principal);
                        if (decisao.CandidatoAdequado == true && decisaoFinal != "TBCA" && decisao.CodigoMotivo != "FALHA_TECNICA")
                        {
                            decisao.CodigoMotivo = decisaoFinal == "EstimarIA" ? "SEM_EQUIVALENTE_ADEQUADO" : "COMPOSICAO_INSUFICIENTE";
                            var motivo = "Candidato descartado pela validacao de identidade, forma, preparo ou ingredientes visiveis. " + decisao.Motivo;
                            decisao.Motivo = motivo[..Math.Min(512, motivo.Length)];
                        }
                        if (decisaoFinal != "TBCA") principal = null;
                        return new AlimentoDetectadoDTO { ItemId = a.ItemId, Nome = a.Nome, Preparo = a.Preparo,
                            GramasEstimados = a.GramasEstimados, Confianca = a.Confianca, DescricaoVisual = a.DescricaoVisual,
                            AlimentoBase = a.AlimentoBase, Forma = a.Forma, IngredientesVisiveis = a.IngredientesVisiveis,
                            Incertezas = a.Incertezas, Decisao = decisaoFinal, Motivo = decisao.Motivo, CodigoMotivo = decisao.CodigoMotivo,
                            CandidatoAdequado = principal is not null, IdentidadeSuficiente = decisao.IdentidadeSuficiente,
                            ComposicaoSuficienteParaEstimar = decisao.ComposicaoSuficienteParaEstimar,
                            MotivoEstimativa = decisaoFinal == "TBCA" ? "NAO_NECESSARIA" : decisaoFinal == "EstimarIA"
                                ? (_options.NovoFluxo.EstimativaIAHabilitada ? "ELEGIVEL" : "DESABILITADA") : decisao.CodigoMotivo,
                            ConfiancaCorrelacao = decisao.Confianca, AlimentoPrincipal = principal, AlimentoSugeridoId = principal?.Id,
                            FonteDados = principal is null ? null : "TBCA", RequerRevisao = principal is null || a.GramasEstimados is null || resultado.FalhasEtapas.Length > 0,
                            TemAlternativas = resultado.Candidatos[a.ItemId].Any(c => c.Id != principal?.Id) };
                    }).ToArray();

                    var estimar = resultado.Alimentos.Where(a => a.Decisao == "EstimarIA").Select(a => a.ItemId!.Value).ToArray();
                    if (estimar.Length > 0 && _options.NovoFluxo.EstimativaIAHabilitada)
                    {
                        if (!await Etapa2Async(analise.Id, reserva, "Estimativa", token)) return true;
                        resultado.EtapasExecutadas = [.. resultado.EtapasExecutadas, "Estimativa"];
                        foreach (var item in resultado.Alimentos.Where(a => estimar.Contains(a.ItemId!.Value)))
                        { item.EstimativaSolicitada = true; item.MotivoEstimativa = "SOLICITADA"; }
                        try
                        {
                            var estimativas = await _identificacao.EstimarNutrientesAsync2(sessao, estimar, token);
                            foreach (var estimativa in estimativas)
                            {
                                var item = resultado.Alimentos.Single(a => a.ItemId == estimativa.ItemId);
                                if (!EstimativaValida2(estimativa)) {
                                    item.MotivoEstimativa = "NUTRIENTES_INSUFICIENTES";
                                    item.Motivo = "Estimativa invalida. Escolha um alimento ou informe manualmente."; continue; }
                                item.EstimativaConcluida = true; item.MotivoEstimativa = "CONCLUIDA";
                                item.FonteDados = "IAEstimada";
                                item.NutrientesEstimadosPor100g = estimativa.Nutrientes.Select(n =>
                                {
                                    var def = CalculoNutricional.Resumo.Single(d => d.Codigo == n.Codigo);
                                    return new NutrienteBase { Codigo = def.Codigo, Nome = def.Nome, Unidade = def.Unidade,
                                        Fonte = "IAEstimada", QuantidadePor100g = n.QuantidadePor100g };
                                }).ToArray();
                                item.RequerRevisao = item.GramasEstimados is null;
                                resultado.Proveniencias[item.ItemId!.Value] = new ProvenienciaEstimativa { AnaliseId = analise.Id,
                                    ItemId = item.ItemId.Value, Modelo = sessao.Modelo, VersaoPrompt = "nutricao21-estimativa-r1",
                                    GeradaEmUtc = DateTime.UtcNow, Hipoteses = estimativa.Hipoteses };
                            }
                        }
                        catch (IntegracaoAlimentacaoException ex)
                        {
                            resultado.FalhasEtapas = [ex.Detalhes ?? FalhasAnaliseRefeicao.Criar(ex.Codigo, ex.Recuperavel)];
                            resultado.ResultadoParcial = true;
                            foreach (var item in resultado.Alimentos.Where(a => a.EstimativaSolicitada && !a.EstimativaConcluida))
                                item.MotivoEstimativa = "FALHA_PROVEDOR";
                        }
                    }
                    resultado.ResultadoParcial |= resultado.Alimentos.Any(a => a.RequerRevisao);
                }
                else resultado.Avisos = resultado.Avisos.Append("Nenhum alimento identificado. Registre manualmente ou envie outra foto.").ToArray();

                _context.ChangeTracker.Clear();
                var atual = await ResultadoAindaValidoAsync(analise.Id, reserva, token);
                if (atual is null || atual.ProcessamentoExpiraEmUtc <= DateTime.UtcNow) return true;
                atual.Estado = EstadoAnaliseRefeicao.AguardandoConfirmacao; atual.EtapaProcessamento = "Concluida";
                atual.FinalizadaEmUtc = DateTime.UtcNow; atual.ModeloIA = sessao.Modelo;
                atual.ResultadoJson = JsonSerializer.Serialize(resultado);
                atual.NivelConfianca = (float?)sessao.Alimentos.Where(a => a.Confianca.HasValue).Select(a => a.Confianca).DefaultIfEmpty(null).Average();
                atual.Versao = Guid.NewGuid();
                try { await _context.SaveChangesAsync(token); Log(atual); }
                catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                _context.ChangeTracker.Clear();
                var atual = await ResultadoAindaValidoAsync(analise.Id, reserva, cancellationToken);
                if (atual is not null)
                {
                    Falhar(atual, ex is IntegracaoAlimentacaoException integracao ? integracao.Codigo
                        : ex is OperationCanceledException ? "PROCESSAMENTO_INTERROMPIDO" : "PROCESSAMENTO_FALHOU",
                        ex is not IntegracaoAlimentacaoException falha || falha.Recuperavel,
                        (ex as IntegracaoAlimentacaoException)?.Detalhes);
                    try { await _context.SaveChangesAsync(cancellationToken); Log(atual); }
                    catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); }
                }
            }
            return true;
        }

        internal static string Decidir21(AlimentoImagem2 alimento, DecisaoCorrelacaoImagem2 evidencia, AlimentoSugestaoDTO? candidato)
        {
            if (evidencia.CandidatoAdequado == true && evidencia.IdentidadeSuficiente == true && candidato is not null
                && AlimentoService.Compativel21(alimento, candidato)) return "TBCA";
            if (evidencia.CodigoMotivo != "FALHA_TECNICA" && evidencia.IdentidadeSuficiente == true
                && evidencia.ComposicaoSuficienteParaEstimar == true) return "EstimarIA";
            return "RevisaoNecessaria";
        }

        private async Task<bool> Etapa2Async(int id, Guid reserva, string etapa, CancellationToken cancellationToken)
        {
            _context.ChangeTracker.Clear();
            var atual = await ResultadoAindaValidoAsync(id, reserva, cancellationToken);
            if (atual is null || atual.ProcessamentoExpiraEmUtc <= DateTime.UtcNow) return false;
            atual.EtapaProcessamento = etapa;
            try { await _context.SaveChangesAsync(cancellationToken); return true; }
            catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); return false; }
        }

        internal static bool EstimativaValida2(EstimativaNutrientesImagem2 item) => item.Nutrientes is { Length: > 0 and <= 7 }
            && item.Nutrientes.All(n => n is not null && !n.PossuiTrace)
            && item.Nutrientes.Select(n => n.Codigo).Distinct().Count() == item.Nutrientes.Length
            && item.Hipoteses is { Length: <= 5 } && item.Hipoteses.All(h => h is not null && h.Length <= 512)
            && RefeicaoSugestoes.ValidarEstimativa(item.Nutrientes.ToDictionary(n => n.Codigo, n => n.QuantidadePor100g));

        public async Task<ServiceResult<AlimentoSugestaoDTO[]>> AlternativasAsync(int usuarioId, int id, Guid itemId, CancellationToken cancellationToken = default)
        {
            var analise = await _context.AnalisesImagemRefeicao.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id && a.UsuarioId == usuarioId, cancellationToken);
            if (analise is null) return ServiceResult<AlimentoSugestaoDTO[]>.NotFound("Analise nao encontrada.");
            if (analise.VersaoFluxo != 2 || analise.Estado is not (EstadoAnaliseRefeicao.AguardandoConfirmacao or EstadoAnaliseRefeicao.Confirmada)
                || analise.ExpiraEmUtc <= DateTime.UtcNow) return ServiceResult<AlimentoSugestaoDTO[]>.Conflict("Analise nao disponivel para revisao.");
            var resultado = JsonSerializer.Deserialize<ResultadoAnaliseRefeicao2>(analise.ResultadoJson);
            var item = resultado?.Alimentos.FirstOrDefault(a => a.ItemId == itemId);
            if (item is null) return ServiceResult<AlimentoSugestaoDTO[]>.NotFound("Item analisado nao encontrado.");
            return ServiceResult<AlimentoSugestaoDTO[]>.Ok(resultado!.Candidatos.GetValueOrDefault(itemId, [])
                .Where(c => c.Id != item.AlimentoSugeridoId).Take(5).ToArray());
        }
    }
}
