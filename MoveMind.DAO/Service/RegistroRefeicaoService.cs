using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Extensions;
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
    public class RegistroRefeicaoService : IRegistroRefeicaoService
    {
        private readonly ApplicationDbContext _context;
        private readonly IAlimentoService _alimentos;
        private readonly IImagemRefeicaoStorage _storage;

        public RegistroRefeicaoService(ApplicationDbContext context, IAlimentoService alimentos, IImagemRefeicaoStorage storage)
        {
            _context = context;
            _alimentos = alimentos;
            _storage = storage;
        }

        private IQueryable<RegistroRefeicao> Registros(int usuarioId) => _context.RegistrosRefeicao.AsNoTracking()
            .Where(r => r.UsuarioId == usuarioId && r.ExcluidoEmUtc == null);

        // Somente campos do contrato de leitura. JSON da base/proveniencia fica restrito a edicao.
        private static IQueryable<RegistroRefeicao> Leitura(IQueryable<RegistroRefeicao> query) => query.Select(r => new RegistroRefeicao
        {
            Id = r.Id, IdRequisicao = r.IdRequisicao, Versao = r.Versao, DataHoraRegistro = r.DataHoraRegistro,
            Descricao = r.Descricao, Categoria = r.Categoria, Observacoes = r.Observacoes,
            OrigemRegistro = r.OrigemRegistro, Classificacao = r.Classificacao,
            FotoObjeto = r.FotoObjeto != null ? "privada" : null, FotoUrl = r.FotoUrl != null ? "legado" : null,
            Itens = r.Itens.Select(i => new RegistroRefeicaoItem
            {
                Id = i.Id, AlimentoId = i.AlimentoId, Descricao = i.Descricao, Quantidade = i.Quantidade,
                Unidade = i.Unidade, FonteDados = i.FonteDados, Observacoes = i.Observacoes,
                Calorias = i.Calorias, Carboidratos = i.Carboidratos, Proteinas = i.Proteinas, Gorduras = i.Gorduras,
                Fibras = i.Fibras, Sodio = i.Sodio, Acucares = i.Acucares,
                Nutrientes = i.Nutrientes.Select(n => new RegistroRefeicaoItemNutriente
                {
                    Id = n.Id, NutrienteId = n.NutrienteId,
                    Codigo = n.Codigo == "" ? n.Nutriente!.Codigo : n.Codigo,
                    Nome = n.Nome == "" ? n.Nutriente!.Nome : n.Nome,
                    Unidade = n.Unidade, FonteDados = n.FonteDados, Quantidade = n.Quantidade,
                    QuantidadePor100g = n.QuantidadePor100g, PossuiTrace = n.PossuiTrace,
                    BaseQuantidade = n.BaseQuantidade, BaseUnidade = n.BaseUnidade
                }).ToList()
            }).ToList()
        });

        public async Task<ServiceResult<RegistroRefeicaoResponseDTO>> ObterAsync(int usuarioId, int id, CancellationToken cancellationToken = default)
        {
            var registro = await Leitura(Registros(usuarioId).Where(r => r.Id == id)).FirstOrDefaultAsync(cancellationToken);
            return registro is null ? ServiceResult<RegistroRefeicaoResponseDTO>.NotFound("Refeicao nao encontrada.", code: ResponseErrorCodes.MealNotFound)
                : ServiceResult<RegistroRefeicaoResponseDTO>.Ok(Map(registro));
        }

        public async Task<ServiceResult<RegistroRefeicaoResponseDTO>> ObterPorRequisicaoAsync(int usuarioId, Guid idRequisicao, CancellationToken cancellationToken = default)
        {
            var registro = await Leitura(Registros(usuarioId).Where(r => r.IdRequisicao == idRequisicao)).FirstOrDefaultAsync(cancellationToken);
            return registro is null ? ServiceResult<RegistroRefeicaoResponseDTO>.NotFound("Confirmacao nao encontrada.", code: ResponseErrorCodes.MealRequestNotFound)
                : ServiceResult<RegistroRefeicaoResponseDTO>.Ok(Map(registro));
        }

        public async Task<ServiceResult<RefeicaoPreviaResponseDTO>> PreviaAsync(int usuarioId, RefeicaoPreviaRequestDTO request, CancellationToken cancellationToken = default)
        {
            var erro = Validar(request);
            if (erro is not null) return ServiceResult<RefeicaoPreviaResponseDTO>.ValidationError(erro);
            if (!await UsuarioExisteAsync(usuarioId, cancellationToken)) return ServiceResult<RefeicaoPreviaResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            var (itens, erroItens) = await PrepararItensAsync(request.Itens, null, usuarioId, request.AnaliseId, cancellationToken);
            if (erroItens is not null) return ServiceResult<RefeicaoPreviaResponseDTO>.ValidationError(erroItens);
            return ServiceResult<RefeicaoPreviaResponseDTO>.Ok(Map(new RegistroRefeicao
            {
                DataHoraRegistro = Data(request.DataHoraRegistro), Descricao = request.Descricao.Trim(),
                Categoria = Texto(request.Categoria), Observacoes = Texto(request.Observacoes), Itens = itens
            }));
        }

        public async Task<ServiceResult<RefeicaoPreviaResponseDTO>> PreviaEdicaoAsync(int usuarioId, int id, RegistroRefeicaoEdicaoRequestDTO request, CancellationToken cancellationToken = default)
        {
            var erro = Validar(request);
            if (erro is not null) return ServiceResult<RefeicaoPreviaResponseDTO>.ValidationError(erro);
            var registro = await Registros(usuarioId).Include(r => r.Itens).ThenInclude(i => i.Nutrientes).ThenInclude(n => n.Nutriente)
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (registro is null) return ServiceResult<RefeicaoPreviaResponseDTO>.NotFound("Refeicao nao encontrada.", code: ResponseErrorCodes.MealNotFound);
            if (request.Versao == Guid.Empty || request.Versao != registro.Versao)
                return ServiceResult<RefeicaoPreviaResponseDTO>.Conflict("Refeicao alterada. Consulte a versao atual antes de editar.");
            var (itens, erroItens) = await PrepararItensAsync(request.Itens, registro, usuarioId, request.AnaliseId, cancellationToken);
            if (erroItens is not null) return ServiceResult<RefeicaoPreviaResponseDTO>.ValidationError(erroItens);
            return ServiceResult<RefeicaoPreviaResponseDTO>.Ok(Map(new RegistroRefeicao
            {
                DataHoraRegistro = request.DataHoraRegistro.HasValue ? Data(request.DataHoraRegistro) : registro.DataHoraRegistro,
                Descricao = request.Descricao.Trim(), Categoria = Texto(request.Categoria),
                Observacoes = Texto(request.Observacoes), Itens = itens
            }));
        }

        public async Task<ServiceResult<RegistroRefeicaoResponseDTO>> CriarAsync(int usuarioId, RegistroRefeicaoRequestDTO request, CancellationToken cancellationToken = default)
        {
            if (request is null || request.IdRequisicao == Guid.Empty) return ServiceResult<RegistroRefeicaoResponseDTO>.ValidationError("IdRequisicao e obrigatorio.");
            var hash = HashRequest(request);
            var anterior = await _context.RegistrosRefeicao.AsNoTracking().Include(r => r.Itens).ThenInclude(i => i.Nutrientes)
                .FirstOrDefaultAsync(r => r.UsuarioId == usuarioId && r.IdRequisicao == request.IdRequisicao, cancellationToken);
            if (anterior is not null) return Repeticao(anterior, hash);
            var erro = Validar(request);
            if (erro is not null) return ServiceResult<RegistroRefeicaoResponseDTO>.ValidationError(erro);
            if (!await UsuarioExisteAsync(usuarioId, cancellationToken)) return ServiceResult<RegistroRefeicaoResponseDTO>.NotFound("Perfil de usuario nao encontrado.");
            AnaliseImagemRefeicao? analise = null;
            if (request.AnaliseId.HasValue)
            {
                analise = await _context.AnalisesImagemRefeicao.FirstOrDefaultAsync(a => a.Id == request.AnaliseId && a.UsuarioId == usuarioId, cancellationToken);
                if (analise is null) return ServiceResult<RegistroRefeicaoResponseDTO>.NotFound("Analise nao encontrada.");
                if (analise.Estado != EstadoAnaliseRefeicao.AguardandoConfirmacao || analise.ExpiraEmUtc <= DateTime.UtcNow)
                    return ServiceResult<RegistroRefeicaoResponseDTO>.Conflict("Analise nao esta disponivel para confirmacao.");
            }
            var (itens, erroItens) = await PrepararItensAsync(request.Itens, null, usuarioId, request.AnaliseId, cancellationToken);
            if (erroItens is not null) return ServiceResult<RegistroRefeicaoResponseDTO>.ValidationError(erroItens);
            if (analise?.ExpiraEmUtc <= DateTime.UtcNow)
                return ServiceResult<RegistroRefeicaoResponseDTO>.Conflict("Analise expirou durante a revisao. Inicie outra analise ou registre manualmente.");
            var registro = new RegistroRefeicao
            {
                UsuarioId = usuarioId, IdRequisicao = request.IdRequisicao, HashConteudo = hash,
                DataHoraRegistro = Data(request.DataHoraRegistro), Descricao = request.Descricao.Trim(),
                Categoria = Texto(request.Categoria), Observacoes = Texto(request.Observacoes), Itens = itens,
                OrigemRegistro = analise is null ? OrigemRegistro.Manual : OrigemRegistro.IA,
                Classificacao = ClassificacaoRefeicao.NaoClassificada, FonteClassificacao = FonteClassificacao.Manual,
                FotoObjeto = analise?.ImagemObjeto
            };
            _context.RegistrosRefeicao.Add(registro);
            if (analise is not null)
            {
                analise.RegistroRefeicao = registro;
                analise.Estado = EstadoAnaliseRefeicao.Confirmada;
                analise.ExpiraEmUtc = null;
                analise.Versao = Guid.NewGuid();
            }
            try
            {
                // SaveChanges usa uma transacao para refeicao, itens, snapshots e analise.
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || ConflitoUnico(ex))
            {
                _context.ChangeTracker.Clear();
                anterior = await _context.RegistrosRefeicao.AsNoTracking().Include(r => r.Itens).ThenInclude(i => i.Nutrientes)
                    .FirstOrDefaultAsync(r => r.UsuarioId == usuarioId && r.IdRequisicao == request.IdRequisicao, cancellationToken);
                return anterior is not null ? Repeticao(anterior, hash)
                    : ServiceResult<RegistroRefeicaoResponseDTO>.Conflict("A analise mudou durante a confirmacao. Consulte seu estado.");
            }
            return ServiceResult<RegistroRefeicaoResponseDTO>.Created(Map(registro), "Refeicao registrada com sucesso.");
        }

        public async Task<ServiceResult<RegistroRefeicaoResponseDTO>> AtualizarAsync(int usuarioId, int id, RegistroRefeicaoEdicaoRequestDTO request, CancellationToken cancellationToken = default)
        {
            var erro = Validar(request);
            if (erro is not null) return ServiceResult<RegistroRefeicaoResponseDTO>.ValidationError(erro);
            var registro = await _context.RegistrosRefeicao.Include(r => r.Itens).ThenInclude(i => i.Nutrientes).ThenInclude(n => n.Nutriente)
                .FirstOrDefaultAsync(r => r.Id == id && r.UsuarioId == usuarioId && r.ExcluidoEmUtc == null, cancellationToken);
            if (registro is null) return ServiceResult<RegistroRefeicaoResponseDTO>.NotFound("Refeicao nao encontrada.", code: ResponseErrorCodes.MealNotFound);
            if (request.Versao == Guid.Empty || request.Versao != registro.Versao)
                return ServiceResult<RegistroRefeicaoResponseDTO>.Conflict("Refeicao alterada. Consulte a versao atual antes de editar.");
            var (novos, erroItens) = await PrepararItensAsync(request.Itens, registro, usuarioId, request.AnaliseId, cancellationToken);
            if (erroItens is not null) return ServiceResult<RegistroRefeicaoResponseDTO>.ValidationError(erroItens);
            // Remove antes de inserir nutrientes de um item substituido para respeitar os indices unicos.
            foreach (var removido in registro.Itens.Where(i => !novos.Any(n => n.Id != 0 && n.Id == i.Id)).ToArray())
                _context.RegistrosRefeicaoItem.Remove(removido);
            foreach (var novo in novos)
            {
                var existente = registro.Itens.FirstOrDefault(i => novo.Id != 0 && i.Id == novo.Id);
                if (existente is null) { registro.Itens.Add(novo); continue; }
                existente.Descricao = novo.Descricao; existente.AlimentoId = novo.AlimentoId;
                existente.Quantidade = novo.Quantidade; existente.Unidade = novo.Unidade;
                existente.FonteDados = novo.FonteDados; existente.Observacoes = novo.Observacoes;
                existente.BaseNutricionalJson = novo.BaseNutricionalJson; existente.ProvenienciaJson = novo.ProvenienciaJson;
                CopiarResumo(novo, existente);
                var novosCodigos = novo.Nutrientes.Select(n => n.Codigo).ToHashSet();
                foreach (var antigo in existente.Nutrientes.Where(n => !novosCodigos.Contains(n.Codigo)).ToArray())
                { _context.RegistrosRefeicaoItemNutriente.Remove(antigo); existente.Nutrientes.Remove(antigo); }
                foreach (var nutriente in novo.Nutrientes)
                {
                    var antigo = existente.Nutrientes.FirstOrDefault(n => n.Codigo == nutriente.Codigo);
                    if (antigo is null) existente.Nutrientes.Add(nutriente);
                    else
                    {
                        antigo.NutrienteId = nutriente.NutrienteId; antigo.Nome = nutriente.Nome;
                        antigo.Unidade = nutriente.Unidade; antigo.FonteDados = nutriente.FonteDados;
                        antigo.Quantidade = nutriente.Quantidade; antigo.QuantidadePor100g = nutriente.QuantidadePor100g;
                        antigo.PossuiTrace = nutriente.PossuiTrace; antigo.BaseQuantidade = 100; antigo.BaseUnidade = "g";
                    }
                }
            }
            registro.DataHoraRegistro = request.DataHoraRegistro.HasValue ? Data(request.DataHoraRegistro) : registro.DataHoraRegistro;
            registro.Descricao = request.Descricao.Trim(); registro.Categoria = Texto(request.Categoria); registro.Observacoes = Texto(request.Observacoes);
            registro.Versao = Guid.NewGuid();
            try { await _context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); return ServiceResult<RegistroRefeicaoResponseDTO>.Conflict("Refeicao alterada durante a edicao."); }
            _context.ChangeTracker.Clear();
            return await ObterAsync(usuarioId, id, cancellationToken);
        }

        public async Task<ServiceResult<ResultadoPaginado<RegistroRefeicaoResponseDTO>>> ListarAsync(int usuarioId, RegistroRefeicaoListagemRequestDTO request, CancellationToken cancellationToken = default)
        {
            var erro = request.Validar();
            if (erro is not null) return ServiceResult<ResultadoPaginado<RegistroRefeicaoResponseDTO>>.ValidationError(erro);
            if (request.Data.HasValue && (request.Inicio.HasValue || request.Fim.HasValue) || request.Inicio.HasValue != request.Fim.HasValue || request.Inicio > request.Fim)
                return ServiceResult<ResultadoPaginado<RegistroRefeicaoResponseDTO>>.ValidationError("Use Data ou um intervalo Inicio/Fim valido.");
            if (request.Busca?.Length > 255 || !string.IsNullOrWhiteSpace(request.OrdenarPor) && !request.OrdenarPor.Equals("datahoraregistro", StringComparison.OrdinalIgnoreCase))
                return ServiceResult<ResultadoPaginado<RegistroRefeicaoResponseDTO>>.ValidationError("Busca invalida ou OrdenarPor diferente de datahoraregistro.");
            var dia = request.Data ?? DateOnly.FromDateTime(HorarioBrasilia.Agora());
            var inicio = (request.Inicio ?? dia).ToDateTime(TimeOnly.MinValue);
            var fim = FimDia(request.Fim ?? dia);
            var query = Registros(usuarioId).Where(r => r.DataHoraRegistro >= inicio && r.DataHoraRegistro < fim);
            if (!string.IsNullOrWhiteSpace(request.Busca)) query = query.Where(r => r.Descricao.Contains(request.Busca.Trim()));
            query = request.Direcao.Equals("asc", StringComparison.OrdinalIgnoreCase)
                ? query.OrderBy(r => r.DataHoraRegistro).ThenBy(r => r.Id) : query.OrderByDescending(r => r.DataHoraRegistro).ThenByDescending(r => r.Id);
            var pagina = await query.PaginarAsync(request, r => r.Id, cancellationToken);
            var registros = await Leitura(Registros(usuarioId).Where(r => pagina.Itens.Contains(r.Id))).ToArrayAsync(cancellationToken);
            var porId = registros.ToDictionary(r => r.Id);
            return ServiceResult<ResultadoPaginado<RegistroRefeicaoResponseDTO>>.Ok(new ResultadoPaginado<RegistroRefeicaoResponseDTO>
            {
                Itens = pagina.Itens.Where(porId.ContainsKey).Select(i => Map(porId[i])).ToArray(),
                Pagina = pagina.Pagina, TamanhoPagina = pagina.TamanhoPagina, TotalItens = pagina.TotalItens, TotalPaginas = pagina.TotalPaginas
            });
        }

        public async Task<ServiceResult<RefeicaoResumoDiarioResponseDTO>> ResumoDiarioAsync(int usuarioId, DateOnly? data, CancellationToken cancellationToken = default)
        {
            var dia = data ?? DateOnly.FromDateTime(HorarioBrasilia.Agora());
            var inicio = dia.ToDateTime(TimeOnly.MinValue); var fim = FimDia(dia);
            var registros = await Registros(usuarioId).Where(r => r.DataHoraRegistro >= inicio && r.DataHoraRegistro < fim)
                .Select(r => new RegistroRefeicao
                {
                    Id = r.Id, Itens = r.Itens.Select(i => new RegistroRefeicaoItem
                    {
                        Id = i.Id, FonteDados = i.FonteDados, Calorias = i.Calorias, Carboidratos = i.Carboidratos,
                        Proteinas = i.Proteinas, Gorduras = i.Gorduras, Fibras = i.Fibras, Sodio = i.Sodio, Acucares = i.Acucares,
                        Nutrientes = i.Nutrientes.Select(n => new RegistroRefeicaoItemNutriente
                        {
                            Id = n.Id, Codigo = n.Codigo == "" ? n.Nutriente!.Codigo : n.Codigo,
                            Unidade = n.Unidade, FonteDados = n.FonteDados, Quantidade = n.Quantidade, PossuiTrace = n.PossuiTrace
                        }).ToList()
                    }).ToList()
                }).ToArrayAsync(cancellationToken);
            var totais = CalculoNutricional.Totalizar(registros.SelectMany(r => r.Itens).Select(NutrientesConsumidos));
            var metas = (await MetaAlimentacaoService.ConsultarAsync(_context, usuarioId, dia, cancellationToken)).Aplicavel;
            var estimativas = registros.SelectMany(r => r.Itens).Any(i => i.FonteDados == "IAEstimada");
            return ServiceResult<RefeicaoResumoDiarioResponseDTO>.Ok(new RefeicaoResumoDiarioResponseDTO
            {
                MetasAlimentares = metas, ProgressoAlimentar = MetaAlimentacaoService.Progresso(metas, totais, estimativas),
                Data = dia, QuantidadeRegistros = registros.Length, Totais = totais, TotaisCompletos = Completos(totais), PossuiEstimativas = registros.SelectMany(r => r.Itens).Any(i => i.FonteDados == "IAEstimada")
            });
        }

        public async Task<ServiceResult<FotoRefeicaoResponseDTO>> FotoAsync(int usuarioId, int id, CancellationToken cancellationToken = default)
        {
            var registro = await _context.RegistrosRefeicao.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && r.UsuarioId == usuarioId && r.ExcluidoEmUtc == null, cancellationToken);
            if (registro is null || registro.FotoObjeto is null) return ServiceResult<FotoRefeicaoResponseDTO>.NotFound("Foto privada nao encontrada.");
            try { return ServiceResult<FotoRefeicaoResponseDTO>.Ok(await _storage.AssinarAsync(registro.FotoObjeto, cancellationToken)); }
            catch (IntegracaoAlimentacaoException) { return ServiceResult<FotoRefeicaoResponseDTO>.Error("Nao foi possivel disponibilizar a foto.", 503); }
        }

        public async Task<ServiceResult> ExcluirAsync(int usuarioId, int id, CancellationToken cancellationToken = default)
        {
            var registro = await _context.RegistrosRefeicao.FirstOrDefaultAsync(r => r.Id == id && r.UsuarioId == usuarioId, cancellationToken);
            if (registro is null) return ServiceResult.NotFound("Refeicao nao encontrada.", code: ResponseErrorCodes.MealNotFound);
            if (registro.ExcluidoEmUtc.HasValue) return ServiceResult.NoContent();
            registro.ExcluidoEmUtc = DateTime.UtcNow;
            registro.Versao = Guid.NewGuid();
            var analises = await _context.AnalisesImagemRefeicao.Where(a => a.UsuarioId == usuarioId && a.RegistroRefeicaoId == id).ToArrayAsync(cancellationToken);
            foreach (var analise in analises)
            {
                analise.ExclusaoFotoPendente = analise.ImagemObjeto is not null;
                analise.ProximaLimpezaEmUtc = DateTime.UtcNow;
                analise.Versao = Guid.NewGuid();
            }
            try { await _context.SaveChangesAsync(cancellationToken); }
            catch (DbUpdateConcurrencyException) { _context.ChangeTracker.Clear(); return ServiceResult.Conflict("Refeicao alterada durante a exclusao. Consulte seu estado."); }
            return ServiceResult.NoContent();
        }

        private async Task<(List<RegistroRefeicaoItem> Itens, string? Erro)> PrepararItensAsync(RefeicaoItemRequestDTO[] requests, RegistroRefeicao? registro, int usuarioId, int? analiseId, CancellationToken cancellationToken)
        {
            var itens = new List<RegistroRefeicaoItem>();
            ResultadoAnaliseRefeicao2? resultadoAnalise = null;
            if (requests.Any(i => i.AnaliseItemId.HasValue))
            {
                if (!analiseId.HasValue && registro is not null)
                    analiseId = await _context.AnalisesImagemRefeicao.AsNoTracking().Where(a => a.RegistroRefeicaoId == registro.Id && a.UsuarioId == usuarioId).Select(a => (int?)a.Id).FirstOrDefaultAsync(cancellationToken);
                var analise = await _context.AnalisesImagemRefeicao.AsNoTracking().FirstOrDefaultAsync(a => a.Id == analiseId && a.UsuarioId == usuarioId, cancellationToken);
                if (analise is null || analise.VersaoFluxo != 2 || (registro is null
                    ? analise.Estado != EstadoAnaliseRefeicao.AguardandoConfirmacao || analise.ExpiraEmUtc <= DateTime.UtcNow
                    : analise.Estado != EstadoAnaliseRefeicao.Confirmada || analise.RegistroRefeicaoId != registro.Id))
                    return (itens, "Analise nao disponivel ou nao pertence a esta refeicao.");
                resultadoAnalise = JsonSerializer.Deserialize<ResultadoAnaliseRefeicao2>(analise.ResultadoJson);
                if (requests.Where(i => i.AnaliseItemId.HasValue).Select(i => i.AnaliseItemId).Distinct().Count() != requests.Count(i => i.AnaliseItemId.HasValue))
                    return (itens, "Item analisado duplicado.");
            }
            if (requests.Where(i => i.Id.HasValue).Select(i => i.Id).Distinct().Count() != requests.Count(i => i.Id.HasValue)) return (itens, "Ids de itens duplicados.");
            var antigos = registro?.Itens.ToDictionary(i => i.Id) ?? [];
            var idsCatalogo = requests.Where(r => r.AlimentoId.HasValue && !r.AnaliseItemId.HasValue
                && !(r.Id.HasValue && antigos.TryGetValue(r.Id.Value, out var anterior)
                    && anterior.AlimentoId == r.AlimentoId && r.NutrientesManuaisPor100g is null))
                .Select(r => r.AlimentoId!.Value);
            var catalogo = await _alimentos.ObterEmLoteAsync(idsCatalogo, cancellationToken);
            foreach (var request in requests)
            {
                var antigo = registro?.Itens.FirstOrDefault(i => i.Id == request.Id);
                if (request.Id.HasValue && antigo is null) return (itens, "Item nao pertence a esta refeicao.");
                if (request.Gramas <= 0 || request.Gramas > 100000 || decimal.Round(request.Gramas, 3) != request.Gramas)
                    return (itens, "Gramas devem ser maiores que zero, ate 100000, com ate tres casas decimais.");
                if (request.Descricao?.Length > 255 || request.Observacoes?.Length > 512) return (itens, "Descricao ou observacoes do item excedem o limite.");
                if (request.AlimentoId.HasValue && request.NutrientesManuaisPor100g is not null) return (itens, "Nutrientes manuais somente em itens sem AlimentoId.");
                NutrienteBase[] nutrientes;
                string descricao; string fonte; string? proveniencia = null;
                if (request.AnaliseItemId.HasValue)
                {
                    if (request.AlimentoId.HasValue || request.NutrientesManuaisPor100g is not null)
                        return (itens, "Estimativa da analise nao aceita AlimentoId ou nutrientes enviados pelo cliente.");
                    var detectado = resultadoAnalise?.Alimentos.FirstOrDefault(a => a.ItemId == request.AnaliseItemId);
                    if (detectado?.FonteDados != "IAEstimada" || !resultadoAnalise!.Proveniencias.TryGetValue(request.AnaliseItemId.Value, out var origem))
                        return (itens, "Estimativa validada nao encontrada nesta analise.");
                    nutrientes = detectado.NutrientesEstimadosPor100g; fonte = "IAEstimada";
                    descricao = Texto(request.Descricao) ?? detectado.Nome;
                    proveniencia = JsonSerializer.Serialize(origem);
                }
                else if (antigo is not null && antigo.AlimentoId == request.AlimentoId && request.NutrientesManuaisPor100g is null)
                {
                    if (antigo.Unidade != "g") return (itens, "Item legado exige conversao explicita para gramas: substitua o item.");
                    nutrientes = BaseHistorica(antigo); descricao = Texto(request.Descricao) ?? antigo.Descricao; fonte = antigo.FonteDados; proveniencia = antigo.ProvenienciaJson;
                }
                else if (request.AlimentoId.HasValue)
                {
                    if (!catalogo.TryGetValue(request.AlimentoId.Value, out var alimento)) return (itens, "Alimento nao encontrado no catalogo TBCA.");
                    nutrientes = alimento.Nutrientes; descricao = alimento.Nome; fonte = "TBCA";
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(request.Descricao)) return (itens, "Descricao e obrigatoria para alimento manual.");
                    descricao = request.Descricao.Trim(); fonte = "Manual";
                    var manuais = request.NutrientesManuaisPor100g ?? [];
                    if (manuais.Length > CalculoNutricional.Resumo.Length || manuais.Any(n => n is null) || manuais.Select(n => n.Codigo).Distinct().Count() != manuais.Length)
                        return (itens, "Nutrientes manuais duplicados ou invalidos.");
                    var bases = new List<NutrienteBase>();
                    foreach (var manual in manuais)
                    {
                        var def = CalculoNutricional.Resumo.FirstOrDefault(d => d.Codigo == manual.Codigo);
                        if (def.Codigo is null || manual.QuantidadePor100g is < 0 or > 1000000
                            || manual.QuantidadePor100g.HasValue && decimal.Round(manual.QuantidadePor100g.Value, 6) != manual.QuantidadePor100g
                            || manual.PossuiTrace && manual.QuantidadePor100g.HasValue)
                            return (itens, "Nutriente manual invalido. Use codigos do resumo, valor por 100 g ou traco sem valor numerico.");
                        bases.Add(new NutrienteBase { Codigo = def.Codigo, Nome = def.Nome, Unidade = def.Unidade,
                            Fonte = "Manual", QuantidadePor100g = manual.QuantidadePor100g, PossuiTrace = manual.PossuiTrace });
                    }
                    nutrientes = bases.ToArray();
                }
                var item = new RegistroRefeicaoItem
                {
                    Id = antigo?.Id ?? 0, AlimentoId = request.AlimentoId, Descricao = descricao, Quantidade = request.Gramas,
                    Unidade = "g", FonteDados = fonte, Observacoes = Texto(request.Observacoes), BaseNutricionalJson = JsonSerializer.Serialize(nutrientes), ProvenienciaJson = proveniencia
                };
                var consumidos = antigo is not null && antigo.AlimentoId == request.AlimentoId
                    && antigo.Quantidade == request.Gramas && request.NutrientesManuaisPor100g is null && !request.AnaliseItemId.HasValue
                    ? NutrientesConsumidos(antigo) : CalculoNutricional.Calcular(nutrientes, request.Gramas);
                item.Nutrientes = consumidos.Select(n => new RegistroRefeicaoItemNutriente
                {
                    NutrienteId = n.NutrienteId, Codigo = n.Codigo, Nome = n.Nome, Unidade = n.Unidade, FonteDados = n.Fonte,
                    Quantidade = n.Quantidade,
                    QuantidadePor100g = n.QuantidadePor100g ?? nutrientes.FirstOrDefault(b => b.Codigo == n.Codigo)?.QuantidadePor100g,
                    PossuiTrace = n.PossuiTrace
                }).ToList();
                DefinirResumo(item); itens.Add(item);
            }
            return (itens, null);
        }

        internal static NutrienteBase[] BaseHistorica(RegistroRefeicaoItem item)
        {
            if (item.BaseNutricionalJson is not null) return JsonSerializer.Deserialize<NutrienteBase[]>(item.BaseNutricionalJson) ?? [];
            // Registros anteriores sao reconstruidos somente a partir do proprio snapshot.
            var detalhes = NutrientesConsumidos(item);
            if (item.Unidade != "g" || item.Quantidade <= 0) return [];
            return detalhes.Select(n => new NutrienteBase
            {
                NutrienteId = n.NutrienteId, Codigo = n.Codigo, Nome = n.Nome, Unidade = n.Unidade, Fonte = n.Fonte,
                QuantidadePor100g = n.QuantidadePor100g ?? (n.Quantidade * 100m / item.Quantidade), PossuiTrace = n.PossuiTrace
            }).ToArray();
        }

        internal static NutrienteConsumido[] NutrientesConsumidos(RegistroRefeicaoItem item)
        {
            var detalhes = item.Nutrientes.OrderBy(n => n.Codigo).Select(n => new NutrienteConsumido
            {
                NutrienteId = n.NutrienteId, Codigo = string.IsNullOrEmpty(n.Codigo) ? n.Nutriente?.Codigo ?? "" : n.Codigo,
                Nome = string.IsNullOrEmpty(n.Nome) ? n.Nutriente?.Nome ?? "" : n.Nome, Unidade = n.Unidade, Fonte = n.FonteDados,
                Quantidade = n.Quantidade, QuantidadePor100g = n.QuantidadePor100g, PossuiTrace = n.PossuiTrace,
                BaseQuantidade = n.BaseQuantidade, BaseUnidade = n.BaseUnidade
            }).ToList();
            decimal?[] valores = [item.Calorias, item.Carboidratos, item.Proteinas, item.Gorduras, item.Fibras, item.Sodio, item.Acucares];
            foreach (var (def, i) in CalculoNutricional.Resumo.Select((d, i) => (d, i)))
            {
                if (valores[i].HasValue && !detalhes.Any(n => CalculoNutricional.CodigoResumo(n.Codigo) == def.Codigo))
                    detalhes.Add(new NutrienteConsumido { Codigo = def.Codigo, Nome = def.Nome, Unidade = def.Unidade, Fonte = item.FonteDados, Quantidade = valores[i] });
            }
            return detalhes.ToArray();
        }

        internal static RegistroRefeicaoResponseDTO Map(RegistroRefeicao registro)
        {
            var itens = registro.Itens.OrderBy(i => i.Id).Select(i => new RefeicaoItemResponseDTO
            {
                Id = i.Id, AlimentoId = i.AlimentoId, Descricao = i.Descricao, Gramas = i.Quantidade, Unidade = i.Unidade,
                FonteDados = i.FonteDados, Observacoes = i.Observacoes, Nutrientes = NutrientesConsumidos(i), PossuiEstimativas = i.FonteDados == "IAEstimada"
            }).ToArray();
            var totais = CalculoNutricional.Totalizar(itens.Select(i => i.Nutrientes));
            return new RegistroRefeicaoResponseDTO
            {
                Id = registro.Id, IdRequisicao = registro.IdRequisicao, Versao = registro.Versao,
                DataHoraRegistro = DateTime.SpecifyKind(registro.DataHoraRegistro, DateTimeKind.Unspecified), Descricao = registro.Descricao,
                Categoria = registro.Categoria, Observacoes = registro.Observacoes, Itens = itens, Totais = totais, TotaisCompletos = Completos(totais), PossuiEstimativas = itens.Any(i => i.PossuiEstimativas),
                OrigemRegistro = registro.OrigemRegistro, OrigemRegistroNome = registro.OrigemRegistro.ToString(),
                Classificacao = registro.Classificacao, PossuiFoto = registro.FotoObjeto is not null || registro.FotoUrl is not null
            };
        }

        private static void DefinirResumo(RegistroRefeicaoItem item)
        {
            decimal? Valor(string codigo) => item.Nutrientes.FirstOrDefault(n => CalculoNutricional.CodigoResumo(n.Codigo) == codigo)?.Quantidade;
            item.Calorias = Valor("ENERGIA_KCAL"); item.Carboidratos = Valor("CARBOIDRATO_DISPONIVEL_G");
            item.Proteinas = Valor("PROTEINAS_G"); item.Gorduras = Valor("GORDURAS_G"); item.Fibras = Valor("FIBRAS_G");
            item.Sodio = Valor("SODIO_MG"); item.Acucares = Valor("ACUCARES_G");
        }

        private static void CopiarResumo(RegistroRefeicaoItem de, RegistroRefeicaoItem para)
        {
            para.Calorias = de.Calorias; para.Carboidratos = de.Carboidratos; para.Proteinas = de.Proteinas;
            para.Gorduras = de.Gorduras; para.Fibras = de.Fibras; para.Sodio = de.Sodio; para.Acucares = de.Acucares;
        }

        private static ServiceResult<RegistroRefeicaoResponseDTO> Repeticao(RegistroRefeicao registro, string hash) => registro.HashConteudo != hash
            ? ServiceResult<RegistroRefeicaoResponseDTO>.Conflict("IdRequisicao ja usado com conteudo diferente.")
            : registro.ExcluidoEmUtc.HasValue ? ServiceResult<RegistroRefeicaoResponseDTO>.Conflict("Refeicao desta requisicao ja foi excluida.")
            : ServiceResult<RegistroRefeicaoResponseDTO>.Ok(Map(registro));

        internal static bool ConflitoUnico(DbUpdateException ex) => ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 };

        private static string HashRequest(RegistroRefeicaoRequestDTO request) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            request.AnaliseId, DataHoraRegistro = request.DataHoraRegistro.HasValue ? HorarioBrasilia.Normalizar(request.DataHoraRegistro.Value) : (DateTime?)null,
            Descricao = Texto(request.Descricao), Categoria = Texto(request.Categoria), Observacoes = Texto(request.Observacoes), request.Itens
        })));

        private Task<bool> UsuarioExisteAsync(int id, CancellationToken cancellationToken) => _context.Usuarios.AsNoTracking().AnyAsync(u => u.Id == id && u.Ativo, cancellationToken);
        private static bool Completos(TotalNutriente[] totais) => totais.Where(t => t.Codigo != "ACUCARES_G").All(t => t.Completo);
        private static string? Texto(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        private static DateTime Data(DateTime? data) => data.HasValue ? HorarioBrasilia.Normalizar(data.Value) : HorarioBrasilia.Agora();
        private static DateTime FimDia(DateOnly data) => data == DateOnly.MaxValue ? DateTime.MaxValue : data.AddDays(1).ToDateTime(TimeOnly.MinValue);

        private static string? Validar(RefeicaoPreviaRequestDTO request)
        {
            if (request is null || string.IsNullOrWhiteSpace(request.Descricao) || request.Descricao.Length > 255) return "Descricao da refeicao e obrigatoria e deve ter ate 255 caracteres.";
            if (request.Categoria?.Length > 255 || request.Observacoes?.Length > 512) return "Categoria ou observacoes excedem o limite.";
            if (request.Itens is null || request.Itens.Length is < 1 or > 30 || request.Itens.Any(i => i is null)) return "Informe entre 1 e 30 itens.";
            if (request.DataHoraRegistro.HasValue && Data(request.DataHoraRegistro) > HorarioBrasilia.Agora().AddMinutes(5)) return "Data e hora do registro nao podem estar no futuro.";
            return null;
        }
    }
}
