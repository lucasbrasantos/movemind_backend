using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Nutricao;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Enums;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MoveMind.DAO.Service
{
    public class NutricaoImportacaoService(ApplicationDbContext context, ILogger<NutricaoImportacaoService> logger)
    {
        public async Task ImportarAsync(ArquivoSeedNutricionalOptions arquivo, int tamanhoLote, CancellationToken cancellationToken = default)
        {
            if (arquivo.Fonte != "TBCA" || arquivo.Perfil != "TbcaJsonl") throw new InvalidOperationException("Perfil nutricional nao implementado.");
            // Lock de sessao mantido na mesma conexao, abrangendo todos os commits e arquivos concorrentes.
            await context.Database.OpenConnectionAsync(cancellationToken);
            var connection = (SqlConnection)context.Database.GetDbConnection(); var bloqueado = false;
            try
            {
                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText = "DECLARE @r int; EXEC @r = sp_getapplock @Resource=N'MoveMind.NutricaoSeeder', @LockMode='Exclusive', @LockOwner='Session', @LockTimeout=60000; SELECT @r;";
                    cmd.CommandTimeout = 70;
                    if (Convert.ToInt32(await cmd.ExecuteScalarAsync(cancellationToken)) < 0) throw new InvalidOperationException("Seed nutricional ocupado por outra instancia.");
                    bloqueado = true;
                }
                await ImportarArquivoAsync(arquivo.Caminho, Math.Clamp(tamanhoLote, 1, 500), cancellationToken);
            }
            finally
            {
                if (bloqueado && connection.State == System.Data.ConnectionState.Open)
                {
                    using var cmd = connection.CreateCommand();
                    cmd.CommandText = "EXEC sp_releaseapplock @Resource=N'MoveMind.NutricaoSeeder', @LockOwner='Session';";
                    await cmd.ExecuteNonQueryAsync(CancellationToken.None);
                }
                await context.Database.CloseConnectionAsync();
            }
        }

        private static Stream Abrir(string caminho)
        {
            var stream = File.OpenRead(caminho);
            return caminho.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? new GZipStream(stream, CompressionMode.Decompress) : stream;
        }

        private async Task ImportarArquivoAsync(string caminho, int tamanho, CancellationToken token)
        {
            string hash;
            await using (var stream = Abrir(caminho)) hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, token)).ToLowerInvariant();
            var fonte = await context.Fontes.SingleOrDefaultAsync(f => f.Codigo == "TBCA", token);
            if (fonte is null)
            {
                fonte = new Fonte { Codigo = "TBCA", Nome = "TBCA", Descricao = "Base Brasileira de Composicao de Alimentos", UrlBase = "https://www.tbca.net.br/" };
                context.Fontes.Add(fonte); await context.SaveChangesAsync(token);
            }
            var lote = await context.ImportacoesLote.SingleOrDefaultAsync(l => l.FonteId == fonte.Id && l.ArquivoHash == hash, token);
            if (lote is { Status: StatusImportacaoLote.Concluido, RegistrosComErro: 0 })
            { logger.LogInformation("Seed nutricional ja aplicado. Lote {LoteId} hash {Hash}", lote.Id, hash); return; }
            if (lote is null)
            {
                lote = new ImportacaoLote { FonteId = fonte.Id, ArquivoHash = hash, ArquivoNome = Path.GetFileName(caminho).Replace(".gz", ""),
                    FormatoArquivo = "JSONL", IniciadoEm = DateTime.UtcNow };
                context.ImportacoesLote.Add(lote);
            }
            var checkpoint = 0;
            if (lote.PayloadResumoJson is not null)
            {
                using var doc = JsonDocument.Parse(lote.PayloadResumoJson);
                if (doc.RootElement.TryGetProperty("perfil", out var perfil) && perfil.GetString() == "TbcaJsonl"
                    && doc.RootElement.TryGetProperty("checkpoint", out var c)) checkpoint = c.GetInt32();
                else { lote.TotalRegistros = lote.RegistrosCriados = lote.RegistrosAtualizados = lote.RegistrosIgnorados = 0; }
            }
            lote.Status = StatusImportacaoLote.Processando; lote.FinalizadoEm = null; lote.RegistrosComErro = 0;
            await context.SaveChangesAsync(token); var loteId = lote.Id; var fonteId = fonte.Id;
            try
            {
                await using var stream = Abrir(caminho); using var reader = new StreamReader(stream, Encoding.UTF8, false);
                var batch = new List<TbcaJsonlPerfil.Alimento>(); var posicao = 0;
                while (await reader.ReadLineAsync(token) is { } line)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    posicao++; if (posicao <= checkpoint) continue;
                    batch.Add(TbcaJsonlPerfil.Ler(line));
                    if (batch.Count < tamanho) continue;
                    await GravarLoteAsync(fonteId, loteId, batch, posicao, token); batch.Clear();
                }
                if (batch.Count > 0) await GravarLoteAsync(fonteId, loteId, batch, posicao, token);
                context.ChangeTracker.Clear(); lote = await context.ImportacoesLote.SingleAsync(l => l.Id == loteId, token);
                lote.Status = StatusImportacaoLote.Concluido; lote.FinalizadoEm = DateTime.UtcNow; lote.Observacoes = "Seed nutricional concluido.";
                await context.SaveChangesAsync(token);
                logger.LogInformation("Seed nutricional concluido. Lote {LoteId} registros {Total}", loteId, lote.TotalRegistros);
            }
            catch
            {
                context.ChangeTracker.Clear();
                using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                lote = await context.ImportacoesLote.SingleAsync(l => l.Id == loteId, prazo.Token);
                lote.Status = StatusImportacaoLote.ConcluidoComErro; lote.RegistrosComErro = 1;
                lote.Observacoes = "Seed interrompido. Proximo startup retoma o checkpoint confirmado.";
                await context.SaveChangesAsync(prazo.Token); throw;
            }
        }

        private async Task GravarLoteAsync(int fonteId, int loteId, List<TbcaJsonlPerfil.Alimento> batch, int checkpoint, CancellationToken token)
        {
            context.ChangeTracker.Clear();
            await using var transacao = await context.Database.BeginTransactionAsync(token);
            var lote = await context.ImportacoesLote.SingleAsync(l => l.Id == loteId, token);
            var codigos = batch.Select(a => a.Codigo).Distinct().ToArray();
            var alimentos = await context.AlimentosFonte.Include(a => a.Alimento).Where(a => a.FonteId == fonteId && codigos.Contains(a.CodigoExterno)).ToDictionaryAsync(a => a.CodigoExterno, token);
            var componentes = batch.SelectMany(a => a.Componentes).GroupBy(n => n.Codigo).Select(g => g.First()).ToArray();
            var nc = componentes.Select(n => n.Codigo).ToArray();
            var nutrientes = await context.NutrientesFonte.Include(n => n.Nutriente).Where(n => n.FonteId == fonteId && nc.Contains(n.CodigoExterno)).ToDictionaryAsync(n => n.CodigoExterno, token);
            var canonicos = await context.Nutrientes.Where(n => nc.Contains(n.Codigo)).ToDictionaryAsync(n => n.Codigo, token);
            var hashes = componentes.Select(c => c.Hash).ToArray();
            var legados = await context.NutrientesFonte.Where(n => n.FonteId == fonteId && hashes.Contains(n.HashOrigem)).ToDictionaryAsync(n => n.HashOrigem, token);
            foreach (var n in componentes)
            {
                if (!nutrientes.TryGetValue(n.Codigo, out var nf))
                {
                    if (!canonicos.TryGetValue(n.Codigo, out var canonico))
                    { canonico = new Nutriente { Codigo = n.Codigo }; context.Nutrientes.Add(canonico); canonicos[n.Codigo] = canonico; }
                    if (!legados.TryGetValue(n.Hash, out nf)) { nf = new NutrienteFonte { FonteId = fonteId }; context.NutrientesFonte.Add(nf); }
                    nf.Nutriente = canonico; nutrientes[n.Codigo] = nf;
                }
                nf.CodigoExterno = n.Codigo; nf.ImportacaoLoteId = loteId; nf.NomeOriginal = n.Original; nf.UnidadeOrigem = n.UnidadeOriginal;
                nf.GrupoOriginal = n.Grupo; nf.PayloadBruto = n.Payload; nf.HashOrigem = n.Hash; nf.Ativo = true;
                nf.Nutriente.Nome = n.Nome; nf.Nutriente.UnidadePadrao = n.Unidade; nf.Nutriente.Grupo = n.Grupo; nf.Nutriente.Ativo = true;
            }
            foreach (var a in batch)
            {
                if (!alimentos.TryGetValue(a.Codigo, out var af))
                {
                    af = new AlimentoFonte { FonteId = fonteId, CodigoExterno = a.Codigo, Alimento = new Alimento() };
                    context.AlimentosFonte.Add(af); alimentos[a.Codigo] = af; lote.RegistrosCriados++;
                }
                else lote.RegistrosAtualizados++;
                af.Alimento.Nome = a.Nome; af.Alimento.Descricao = a.Descricao; af.Alimento.Categoria = a.Categoria;
                af.Alimento.Ativo = true; af.Alimento.AtualizadoEm = DateTime.UtcNow;
                af.ImportacaoLoteId = loteId; af.UrlOrigem = a.Url; af.NomeOriginal = a.Nome; af.GrupoOriginal = a.Grupo;
                af.TipoAlimentoOriginal = a.Tipo; af.NomeCientificoOriginal = a.Cientifico; af.TextoLista = a.TextoLista;
                af.PayloadBruto = a.Payload; af.HashOrigem = a.Hash; af.Ativo = true;
            }
            await context.SaveChangesAsync(token);
            var ids = alimentos.Values.Select(a => a.AlimentoId).ToArray(); var afIds = alimentos.Values.Select(a => a.Id).ToArray();
            var relacoes = await context.AlimentosNutrientes.Where(r => ids.Contains(r.AlimentoId)).ToDictionaryAsync(r => (r.AlimentoId, r.NutrienteId), token);
            var originais = await context.AlimentosNutrientesFonte.Where(r => afIds.Contains(r.AlimentoFonteId)).ToDictionaryAsync(r => (r.AlimentoFonteId, r.NutrienteFonteId), token);
            var chaves = codigos.Select(c => "TBCA:" + c).ToArray();
            var caches = await context.CachesNutricionais.Where(c => c.FonteId == fonteId && chaves.Contains(c.ChaveBusca)).ToDictionaryAsync(c => c.ChaveBusca, token);
            foreach (var a in batch)
            {
                var af = alimentos[a.Codigo]; var vigentes = new HashSet<int>(); var nfVigentes = new HashSet<int>();
                foreach (var n in a.Componentes)
                {
                    var nf = nutrientes[n.Codigo]; vigentes.Add(nf.NutrienteId); nfVigentes.Add(nf.Id);
                    var key = (af.Id, nf.Id);
                    if (!originais.TryGetValue(key, out var raw))
                    { raw = new AlimentoNutrienteFonte { AlimentoFonteId = af.Id, NutrienteFonteId = nf.Id }; context.AlimentosNutrientesFonte.Add(raw); originais[key] = raw; }
                    raw.ImportacaoLoteId = loteId; raw.ValorOriginal = n.ValorOriginal; raw.ValorNumerico = raw.QuantidadePor100g = n.Valor;
                    raw.EhTrace = n.Trace; raw.BaseQuantidade = 100; raw.BaseUnidade = "g"; raw.ReferenciaDescricao = "por 100 g"; raw.PayloadBruto = n.PayloadRelacao;
                    var ck = (af.AlimentoId, nf.NutrienteId);
                    if (!relacoes.TryGetValue(ck, out var rel))
                    { rel = new AlimentoNutriente { AlimentoId = af.AlimentoId, NutrienteId = nf.NutrienteId, FontePrincipalId = fonteId }; context.AlimentosNutrientes.Add(rel); relacoes[ck] = rel; }
                    if (rel.FontePrincipalId != fonteId) continue;
                    rel.ImportacaoLoteId = loteId; rel.AlimentoFonteId = af.Id; rel.NutrienteFonteId = nf.Id;
                    rel.QuantidadePor100g = n.Valor; rel.QuantidadePorPorcao = null; rel.PorcaoDescricao = "por 100 g";
                    rel.PossuiTrace = n.Trace; rel.NivelConfianca = 0.98f; rel.Ativo = true; rel.AtualizadoEm = DateTime.UtcNow;
                    rel.Observacoes = n.Trace ? "Valor informado como trace na TBCA" : null;
                }
                foreach (var r in relacoes.Values.Where(r => r.AlimentoId == af.AlimentoId && r.FontePrincipalId == fonteId && !vigentes.Contains(r.NutrienteId))) r.Ativo = false;
                foreach (var r in originais.Values.Where(r => r.AlimentoFonteId == af.Id && !nfVigentes.Contains(r.NutrienteFonteId))) context.AlimentosNutrientesFonte.Remove(r);
                var chave = "TBCA:" + a.Codigo;
                if (!caches.TryGetValue(chave, out var cache))
                { cache = new CacheNutricional { FonteId = fonteId, ChaveBusca = chave }; context.CachesNutricionais.Add(cache); caches[chave] = cache; }
                cache.CodigoOrigem = a.Codigo; cache.UrlOrigem = a.Url; cache.AlimentoId = af.AlimentoId;
                cache.ResultadoJson = a.Cache; cache.PayloadBruto = a.Payload; cache.DataConsulta = DateTime.UtcNow; cache.NivelConfianca = 0.98f; cache.Ativo = true;
            }
            lote.TotalRegistros = checkpoint;
            lote.PayloadResumoJson = JsonSerializer.Serialize(new { perfil = "TbcaJsonl", checkpoint });
            await AlimentoIndiceBuscaService.AtualizarLoteAsync(context, alimentos.Values.Select(a => a.Alimento).Distinct().ToArray(), token);
            await context.SaveChangesAsync(token); await transacao.CommitAsync(token);
            logger.LogInformation("Seed nutricional lote {LoteId}: checkpoint {Checkpoint}", loteId, checkpoint);
        }
    }
}
