import test from "node:test";
import assert from "node:assert/strict";
import { createDraft, createItem, draftPayload, previewIsCurrent, validateDraft, validateReview, foodDescription, foodResolution, ESTADOS } from "../../MoveMind.API/wwwroot/dev/nutricao/model.js";
import { civilNow, civilDate } from "../../MoveMind.API/wwwroot/dev/core/format.js";
import { OperationReceipts } from "../../MoveMind.API/wwwroot/dev/core/receipts.js";
import { ApiClient, ApiError, StaleSessionError } from "../../MoveMind.API/wwwroot/dev/core/api-client.js";
import { RequestHistory } from "../../MoveMind.API/wwwroot/dev/core/history.js";
import { Session } from "../../MoveMind.API/wwwroot/dev/core/session.js";
import { redact } from "../../MoveMind.API/wwwroot/dev/core/redact.js";
import { NutricaoApi } from "../../MoveMind.API/wwwroot/dev/nutricao/api.js";
import { NutricaoModule } from "../../MoveMind.API/wwwroot/dev/nutricao/module.js";
import { requestFailed, requestLabel } from "../../MoveMind.API/wwwroot/dev/shared/activity.js";
import { PlaygroundShell } from "../../MoveMind.API/wwwroot/dev/shared/shell.js";

test("módulo e todas as views carregam sem erros de importação", () => {
  assert.equal(typeof NutricaoModule, "function");
});

test("busca volta a habilitar suas ações depois de concluir ou falhar", async () => {
  for (const fail of [false, true]) {
    let release; const renderedBusy = [], notices = [];
    const shell = Object.assign(Object.create(PlaygroundShell.prototype), {
      session: { connected: true }, client: { generation: 1 }, module: { busy: new Set() },
      main: { setAttribute() {} }, activity: { setBusy() {} }, history: { entries: [] },
      notify(message) { notices.push(message); }, render() { renderedBusy.push(this.module.busy.has("review-search")); }
    });
    const operation = shell.run(() => new Promise((resolve, reject) => { release = () => fail ? reject(new Error("Busca indisponível")) : resolve([]); }), "", { busyKey: "review-search" });
    assert.equal(shell.module.busy.has("review-search"), true);
    release(); await operation;
    assert.equal(shell.module.busy.has("review-search"), false);
    assert.equal(renderedBusy.at(-1), false);
    assert.equal(notices.length, fail ? 1 : 0);
  }
});

const reviewAnalysis = () => ({ id: 3, estado: 4, alimentos: [
  { nome: "Arroz", gramasEstimados: 150, alimentoSugeridoId: null, sugestoes: [
    { id: 1, nome: "Arroz", descricao: "Arroz, farinha, Brasil" }, { id: 2, nome: "Arroz", descricao: "Arroz, integral, cozido, s/ sal" }
  ] }, { nome: "Feijão", gramasEstimados: 100, alimentoSugeridoId: 5, sugestoes: [
    { id: 4, nome: "Feijão", descricao: "Feijão, cru" }, { id: 5, nome: "Feijão", descricao: "Feijão, cozido, c/ sal" }
  ] }
] });
function reviewModule() {
  const analysis = reviewAnalysis();
  return Object.assign(Object.create(NutricaoModule.prototype), {
    analysis, draft: createDraft({ analysis }), busy: new Set(), candidateDetails: new Map(), candidateErrors: new Map(), candidateLoading: new Set(),
    shell: { notify() {}, navigate() {} }, changed() {}, receipts: { track() {} }, api: { client: { generation: 1 } }
  });
}

test("escolher na lista preenche uma única linha; somente a confirmação chama POST", async () => {
  const module = reviewModule(); let posts = 0, sent;
  module.api.confirmar = async (payload) => { posts++; sent = payload; return { id: 99 }; };
  const [arroz, feijao] = module.draft.itens;
  assert.match(validateReview(module.draft), /Escolha/);
  module.chooseFood(arroz.sugestoes[0], arroz.key, module.draft, false);
  module.chooseFood(arroz.sugestoes[1], arroz.key, module.draft, false);
  module.chooseFood(feijao.sugestoes[1], feijao.key, module.draft, false);
  assert.equal(posts, 0); assert.equal(module.draft.itens.length, 2); assert.equal(arroz.gramas, 150);
  assert.equal(arroz.nomeCatalogo, "Arroz, integral, cozido, sem sal"); assert.equal(validateReview(module.draft), null);
  await module.confirmReview();
  assert.equal(posts, 1); assert.equal(sent.itens[0].alimentoId, 2); assert.equal(sent.itens[1].alimentoId, 5);
  assert.equal(sent.analiseId, 3); assert.equal(module.draft.confirmed.id, 99);
});

test("pré-preenchimento respeita escolhas, usa sugestão exata e mantém manual pendente", () => {
  const module = reviewModule(); const [arroz, feijao] = module.draft.itens;
  module.chooseFood(arroz.sugestoes[1], arroz.key, module.draft, false);
  module.draft.itens.push({ ...createItem({ descricao: "Receita", gramas: 20 }), detectado: { nome: "Receita" } });
  module.prefillReview();
  assert.equal(arroz.alimentoId, 2); assert.equal(feijao.alimentoId, 5); assert.equal(feijao.revisado, true);
  assert.equal(module.draft.itens[2].revisado, false); assert.match(validateReview(module.draft), /Escolha/);
});

test("remover da foto é reversível e exclui o item do payload sem criar zeros", () => {
  const module = reviewModule(); const [arroz, feijao] = module.draft.itens;
  module.chooseFood(arroz.sugestoes[1], arroz.key, module.draft, false); feijao.incluido = false;
  assert.equal(validateReview(module.draft), null); assert.equal(draftPayload(module.draft).itens.length, 1);
  feijao.incluido = true; assert.match(validateReview(module.draft), /Escolha/);
  assert.equal(feijao.gramas, 100);
});

test("polling da mesma análise preserva alimento escolhido, gramas e UUID", () => {
  const module = reviewModule(); const item = module.draft.itens[0], requestId = module.draft.idRequisicao;
  module.chooseFood(item.sugestoes[1], item.key, module.draft, false); item.gramas = 175;
  module.observed = new Set([4]); module.observations = []; module.analysisRevision = 1;
  module.schedulePoll = () => {}; module.hydrateFoods = () => {};
  module.setAnalysis(reviewAnalysis(), true); module.setAnalysis(reviewAnalysis(), false);
  assert.equal(module.draft.itens[0].alimentoId, 2); assert.equal(module.draft.itens[0].gramas, 175);
  assert.equal(module.draft.idRequisicao, requestId);
});

test("reprocessamento explícito prepara um novo resultado sem reutilizar as escolhas antigas", () => {
  const module = reviewModule(); const item = module.draft.itens[0];
  module.chooseFood(item.sugestoes[1], item.key, module.draft, false);
  module.observed = new Set([4]); module.observations = []; module.analysisRevision = 1;
  module.schedulePoll = () => {}; module.hydrateFoods = () => {};
  module.setAnalysis({ ...reviewAnalysis(), estado: 2, estadoNome: "Pendente" }, true);
  assert.equal(module.draft.analiseId, null);
  const result = reviewAnalysis(); result.alimentos[0].nome = "Novo arroz";
  module.setAnalysis(result, false);
  assert.equal(module.draft.analiseId, 3); assert.equal(module.draft.itens[0].detectado.nome, "Novo arroz");
  assert.equal(module.draft.itens[0].revisado, false);
});

test("composição das sugestões descarta dados de outra sessão e evita GETs duplicados", async () => {
  const module = reviewModule(); let release, reads = 0;
  module.api.alimento = async () => { reads++; return new Promise((resolve) => { release = resolve; }); };
  const hydration = module.hydrateFoods([{ id: 1 }, { id: 1 }]);
  assert.equal(reads, 1);
  module.candidateDetails = new Map(); module.api.client.generation++;
  release({ id: 1, descricao: "Arroz da sessão anterior", nutrientes: [] }); await hydration;
  assert.equal(module.candidateDetails.size, 0);
});

test("comparação usa descrição completa e traduz abreviações sem inventar preparo", () => {
  assert.equal(foodDescription({ nome: "Arroz", descricao: "Arroz, basmati, cozido, s/ óleo, c/ sal" }), "Arroz, basmati, cozido, sem óleo, com sal");
  assert.equal(foodDescription({ nome: "Arroz" }), "Arroz");
});

test("painel distingue erro de negócio em HTTP 200 e identifica requisições", () => {
  assert.equal(requestFailed({ status: 200, response: { body: { isRequestSuccessful: false } } }), true);
  assert.equal(requestFailed({ status: 202, response: { body: { isRequestSuccessful: true } } }), false);
  assert.equal(requestLabel({ method: "POST", endpoint: "api/v1/me/registros/refeicoes/analises" }), "Enviar foto para análise");
  assert.equal(requestLabel({ method: "GET", endpoint: "api/v1/alimentos/2" }), "Consultar composição do alimento");
});

test("histórico expõe requisição pendente, conclui sem duplicar e limpa na troca de sessão", async () => {
  let release;
  const history = new RequestHistory(), client = new ApiClient(history, "http://localhost/", () => new Promise((resolve) => { release = resolve; }));
  client.setToken("jwt"); const read = client.request("api/test");
  assert.equal(history.pending.size, 1); assert.equal(history.entries.length, 0);
  release(envelope({ ok: true })); await read;
  assert.equal(history.pending.size, 0); assert.equal(history.entries.length, 1);
  history.clear(); assert.equal(history.entries.length, 0);
});

test("espera do Gemini consulta apenas o estado e libera a ação após o prazo", async () => {
  const originalDocument = globalThis.document;
  const originalSetTimeout = globalThis.setTimeout;
  const originalClearTimeout = globalThis.clearTimeout;
  let nextCallback, reads = 0, mutations = 0;
  globalThis.document = { hidden: false };
  globalThis.setTimeout = (callback) => { nextCallback = callback; return 1; };
  globalThis.clearTimeout = () => {};
  try {
    const module = Object.create(NutricaoModule.prototype);
    module.analysis = { id: 7, estado: 6, podeReprocessar: false,
      falha: { recuperavel: true, tentarNovamenteEmUtc: new Date(Date.now() + 60000).toISOString() } };
    module.session = { connected: true }; module.automatic = true; module.analysisRevision = 1;
    module.api = { analise: async () => {
      reads++;
      return { ...module.analysis, podeReprocessar: true,
        falha: { recuperavel: true, tentarNovamenteEmUtc: new Date(Date.now() - 1000).toISOString() } };
    }, reprocessar: async () => { mutations++; } };
    module.setAnalysis = (value) => { module.analysis = value; }; module.changed = () => {};
    module.schedulePoll(); assert.equal(typeof nextCallback, "function");
    const callback = nextCallback; nextCallback = undefined;
    await callback();
    assert.equal(reads, 1); assert.equal(mutations, 0); assert.equal(module.analysis.podeReprocessar, true);
    assert.equal(nextCallback, undefined);
  } finally {
    globalThis.document = originalDocument; globalThis.setTimeout = originalSetTimeout; globalThis.clearTimeout = originalClearTimeout;
  }
});

const envelope = (payload, status = 200) => new Response(JSON.stringify({ isRequestSuccessful: true, payload }), {
  status, headers: { "Content-Type": "application/json" }
});
const meal = () => ({
  id: 7, versao: crypto.randomUUID(), dataHoraRegistro: "2026-10-08T12:03:04.1234567", descricao: "Almoço",
  itens: [{ id: 12, alimentoId: null, descricao: "Receita", gramas: 150,
    nutrientes: [{ codigo: "ENERGIA_KCAL", quantidadePor100g: 120, quantidade: 180, possuiTrace: false }] }]
});
test("edição conserva data civil, IDs, versão e base histórica omitida", () => {
  const original = meal(), draft = createDraft({ meal: original });
  draft.itens[0].gramas = 200;
  const payload = draftPayload(draft, "editar");
  assert.equal(payload.dataHoraRegistro, original.dataHoraRegistro);
  assert.equal(payload.versao, original.versao);
  assert.equal(payload.itens[0].id, 12);
  assert.equal(payload.itens[0].gramas, 200);
  assert.ok(!("nutrientesManuaisPor100g" in payload.itens[0]));
  assert.ok(!("idRequisicao" in payload));
});
test("nutrientes distinguem zero, traço e ausência; override vazio é explícito", () => {
  const draft = createDraft(); Object.assign(draft.itens[0], { descricao: "Teste", gramas: 100, alterarNutrientes: true });
  draft.itens[0].nutrientes.ENERGIA_KCAL = { tipo: "valor", quantidade: 0 };
  draft.itens[0].nutrientes.SODIO_MG = { tipo: "tr", quantidade: "" };
  assert.deepEqual(draftPayload(draft).itens[0].nutrientesManuaisPor100g, [
    { codigo: "ENERGIA_KCAL", quantidadePor100g: 0, possuiTrace: false },
    { codigo: "SODIO_MG", quantidadePor100g: null, possuiTrace: true }
  ]);
  const edited = createDraft({ meal: meal() }); edited.itens[0].alterarNutrientes = true;
  Object.values(edited.itens[0].nutrientes).forEach((nutrient) => { nutrient.tipo = ""; });
  assert.deepEqual(draftPayload(edited, "editar").itens[0].nutrientesManuaisPor100g, []);
});
test("catálogo nunca envia nutrientes manuais, nem IDs de itens na criação", () => {
  const draft = createDraft(); draft.itens = [createItem({ id: 12, alimentoId: 3, gramas: 50 })]; draft.itens[0].alterarNutrientes = true;
  const payload = draftPayload(draft, "confirmar");
  assert.equal(payload.itens[0].alimentoId, 3);
  assert.ok(!("nutrientesManuaisPor100g" in payload.itens[0])); assert.ok(!("id" in payload.itens[0]));
  assert.equal(payload.idRequisicao, draft.idRequisicao);
});
test("prévia fica desatualizada se o rascunho muda; chave não muda", () => {
  const draft = createDraft(), id = draft.idRequisicao;
  draft.previa = { totais: [] }; draft.previewSignature = JSON.stringify(draftPayload(draft));
  assert.equal(previewIsCurrent(draft), true); draft.itens[0].gramas = 150;
  assert.equal(previewIsCurrent(draft), false); assert.equal(draft.idRequisicao, id);
});
test("candidatos ambíguos exigem seleção; não viram registros manuais silenciosamente", () => {
  const draft = createDraft({ analysis: { id: 3, alimentos: [
    { nome: "Ovo", gramasEstimados: 50, alimentoSugeridoId: null, sugestoes: [{ id: 4, nome: "Ovo" }, { id: 5, nome: "Ovo" }] }
  ] } });
  assert.equal(draft.itens[0].kind, "catalogo");
  assert.match(validateDraft(draft, "confirmar"), /catálogo/);
  draft.itens[0].alimentoId = 4; assert.equal(validateDraft(draft, "confirmar"), null);
});
test("validações de porção não substituem a validação da API", () => {
  const draft = createDraft(); draft.itens[0].descricao = "Teste";
  for (const grams of [null, "", 0, -1, 100001, .0001]) {
    draft.itens[0].gramas = grams; assert.match(validateDraft(draft, "confirmar"), /gramas/);
  }
  draft.itens[0].gramas = "150,25"; assert.equal(validateDraft(draft, "confirmar"), null);
  draft.itens[0].alimentoId = 1.5; draft.itens[0].kind = "catalogo"; assert.match(validateDraft(draft, "confirmar"), /catálogo/);
});
test("datas civis Brasília independem do fuso do navegador e estados são os oito reais", () => {
  assert.equal(civilNow(new Date("2026-10-08T15:03:04Z")), "2026-10-08T12:03:04");
  assert.equal(civilDate("2026-10-08T12:03:04"), "08/10/2026 12:03:04");
  assert.equal(ESTADOS[4], "AguardandoConfirmacao"); assert.equal(Object.keys(ESTADOS).length, 8);
});
test("recibos são separados por proprietário e mantêm apenas identificação", () => {
  const data = new Map(), storage = { getItem: (key) => data.get(key), setItem: (key, value) => data.set(key, value) };
  const receipts = new OperationReceipts(storage), id = crypto.randomUUID();
  receipts.activate("user-a"); receipts.track("analise", id); receipts.track("analise", id, 10);
  assert.equal(receipts.entries.length, 1); assert.equal(receipts.entries[0].id, 10);
  receipts.activate("user-b"); assert.equal(receipts.entries.length, 0);
  receipts.activate(""); assert.equal(receipts.entries.length, 0);
  receipts.activate("user-a"); assert.equal(receipts.entries[0].idRequisicao, id);
  assert.deepEqual(Object.keys(receipts.entries[0]).sort(), ["id", "idRequisicao", "resource", "timestamp"]);
});
test("histórico limita polling separado e mascara segredos sem alterar o original", () => {
  const history = new RequestHistory();
  const value = { token: "segredo", senha: "senha", nested: { Authorization: "Bearer jwt" }, url: "https://x/storage/v1/object/sign/b/a?token=secret" };
  assert.equal(redact(value).nested.Authorization, "[oculto]"); assert.equal(value.token, "segredo");
  for (let i = 0; i < 150; i++) history.add({ id: i, automatic: false, response: value });
  for (let i = 0; i < 70; i++) history.add({ id: i, automatic: true });
  assert.equal(history.entries.filter((entry) => !entry.automatic).length, 100);
  assert.equal(history.entries.filter((entry) => entry.automatic).length, 40);
  assert.ok(!JSON.stringify(history.entries).includes("secret"));
});
test("multipart registra metadados e deixa o navegador criar o boundary", async () => {
  const history = new RequestHistory(), id = crypto.randomUUID();
  const client = new ApiClient(history, "https://host/prefix/", async (url, request) => {
    assert.equal(url, "https://host/prefix/api/v1/me/registros/refeicoes/analises");
    assert.ok(!("Content-Type" in request.headers)); assert.equal(request.body.get("IdRequisicao"), id);
    return envelope({ id: 8, estado: 2 }, 202);
  });
  client.setToken("jwt");
  await new NutricaoApi(client).upload(new File([new Uint8Array([1, 2, 3])], "foto.png", { type: "image/png" }), id);
  assert.deepEqual(history.entries[0].request.body.Imagem, { nome: "foto.png", tipo: "image/png", tamanhoBytes: 3 });
  assert.equal(history.entries[0].request.headers.Authorization, "[oculto]");
});
test("resposta 204 não exige JSON", async () => {
  const client = new ApiClient(new RequestHistory(), "http://localhost/", async () => new Response(null, { status: 204 }));
  client.setToken("jwt"); assert.equal(await new NutricaoApi(client).excluir(1), null);
});
test("erros ResponseObject permanecem disponíveis ao inspetor", async () => {
  const history = new RequestHistory();
  const client = new ApiClient(history, "http://localhost/", async () => new Response(JSON.stringify({
    isRequestSuccessful: false, errorMessage: "UUID divergente"
  }), { status: 409 }));
  client.setToken("jwt");
  await assert.rejects(client.request("api/test"), (error) => error instanceof ApiError && error.status === 409 && error.message === "UUID divergente");
  assert.equal(history.entries[0].status, 409);
});
test("falha de transporte em gravação exige recuperação; GET não é gravação incerta", async () => {
  const client = new ApiClient(new RequestHistory(), "http://localhost/", async () => { throw new TypeError("offline"); });
  client.setToken("jwt");
  await assert.rejects(client.request("api/test", { method: "POST", body: {} }), (error) => error.uncertain === true);
  await assert.rejects(client.request("api/test"), (error) => error.uncertain === false);
});
test("troca de sessão descarta respostas tardias e histórico anterior", async () => {
  let release;
  const history = new RequestHistory(), client = new ApiClient(history, "http://localhost/", () => new Promise((resolve) => { release = resolve; }));
  client.setToken("user-a"); const response = client.request("api/test");
  client.setToken("user-b"); release(envelope({ privado: "a" }));
  await assert.rejects(response, StaleSessionError); assert.equal(history.entries.length, 0);
});
test("401 encerra sessão e limpa histórico", async () => {
  const history = new RequestHistory();
  const client = new ApiClient(history, "http://localhost/", async () => new Response("{}", { status: 401 }));
  const session = new Session(client, history); session.user = { aspNetUserId: "a" }; client.setToken("jwt");
  await assert.rejects(client.request("api/test"), ApiError);
  assert.equal(session.connected, false); assert.equal(history.entries.length, 0); assert.equal(client.token, "");
});
test("validação antiga de JWT não encerra uma sessão mais nova", async () => {
  let release;
  const history = new RequestHistory();
  const client = new ApiClient(history, "http://localhost/", async (_url, request) => {
    if (request.headers.Authorization === "Bearer old") return new Promise((resolve) => { release = resolve; });
    return envelope({ autenticado: true, usuarioId: 2, aspNetUserId: "new" });
  });
  const session = new Session(client, history);
  const older = session.connect("old");
  const olderResult = assert.rejects(older, StaleSessionError);
  await session.connect("new");
  release(envelope({ autenticado: true, usuarioId: 1, aspNetUserId: "old" }));
  await olderResult;
  assert.equal(session.owner, "new"); assert.equal(client.token, "new");
});
test("timeout cancela a requisição sem repetir a gravação", async () => {
  let calls = 0;
  const client = new ApiClient(new RequestHistory(), "http://localhost/", async (_url, request) => {
    calls++;
    return new Promise((_resolve, reject) => request.signal.addEventListener("abort", () => reject(new DOMException("timeout", "AbortError"))));
  });
  client.setToken("jwt");
  await assert.rejects(client.request("api/test", { method: "POST", body: {}, timeoutMs: 5 }), (error) => error.aborted && error.uncertain);
  assert.equal(calls, 1);
});
test("reenvio explícito de POST incerto mantém payload e UUID mesmo após confirmação da análise", async () => {
  const draft = createDraft(); draft.itens[0].descricao = "Receita"; draft.itens[0].gramas = 150; draft.analiseId = 3;
  draft.lastSent = structuredClone(draftPayload(draft, "confirmar")); draft.uncertain = true;
  const sent = structuredClone(draft.lastSent);
  const module = Object.create(NutricaoModule.prototype);
  module.api = { client: { generation: 1 }, confirmar: async (body) => { assert.deepEqual(body, sent); return { id: 4 }; } };
  module.receipts = { track() {} }; module.changed = () => {};
  module.analysis = { id: 3, estado: 5 };
  await module.saveDraft(draft);
  assert.equal(draft.confirmed.id, 4); assert.equal(draft.idRequisicao, sent.idRequisicao);
});


test("V2 apresenta um principal pronto e envia a referencia da estimativa sem nutrientes inventados", () => {
  const analysis = { id: 50, estado: 4, versaoFluxo: 2, categoriaSugerida: "Almoço", observacoesSugeridas: "Prato misto", alimentos: [
    { itemId: "6a4d0d4a-3f43-461b-8b8b-fef6cf3a1a11", nome: "Arroz", gramasEstimados: 100, fonteDados: "TBCA", alimentoSugeridoId: 12,
      alimentoPrincipal: { id: 12, nome: "Arroz", descricao: "Arroz, cozido, sem sal", nutrientesPor100g: [] }, sugestoes: [] },
    { itemId: "6a4d0d4a-3f43-461b-8b8b-fef6cf3a1a12", nome: "Receita caseira", gramasEstimados: 100, fonteDados: "IAEstimada",
      nutrientesEstimadosPor100g: [{ codigo: "ENERGIA_KCAL", quantidadePor100g: 150 }], sugestoes: [] }
  ] };
  const draft = createDraft({ analysis });
  assert.equal(validateReview(draft), null); assert.equal(draft.categoria, "Almoço");
  const payload = draftPayload(draft); assert.equal(payload.analiseId, 50);
  assert.equal(payload.itens[0].alimentoId, 12);
  assert.equal(payload.itens[1].analiseItemId, analysis.alimentos[1].itemId);
  assert.equal(payload.itens[1].nutrientesManuaisPor100g, undefined);
  assert.equal(payload.itens[1].alimentoId, undefined);
});

test("V2 busca alternativas somente ao trocar e nao apaga o rascunho durante polling", async () => {
  const module = reviewModule(); const item = module.draft.itens[0]; let calls = 0;
  module.analysis.versaoFluxo = 2; item.detectado.itemId = "fake-item";
  module.api.alternativas = async () => { calls++; return [{ id: 25, nome: "Arroz", descricao: "Cozido" }]; };
  await module.openAlternatives(item); await module.openAlternatives(item);
  assert.equal(calls, 1); assert.equal(item.sugestoes[0].id, 25);
});


test("V2.1 distingue ausencia de equivalente, estimativa concluida e falha tecnica", () => {
  assert.match(foodResolution({ fonteDados: "IAEstimada", estimativaConcluida: true }), /composição estimada/);
  assert.match(foodResolution({ codigoMotivo: "FALHA_TECNICA" }), /consulta não foi concluída/);
  assert.match(foodResolution({ motivoEstimativa: "DESABILITADA" }), /desativada/);
  assert.match(foodResolution({ codigoMotivo: "IDENTIDADE_INSUFICIENTE" }), /Informe qual/);
  assert.match(foodResolution({ codigoMotivo: "COMPOSICAO_INSUFICIENTE" }), /mais informações/);
  assert.match(foodResolution({ fonteDados: "IAEstimada", estimativaConcluida: true }, "TBCA"), /catálogo selecionada/);
  assert.match(foodResolution({ fonteDados: "IAEstimada", estimativaConcluida: true }, "Manual"), /manualmente/);
  const analysis = { versaoFluxo: 2, versaoImplementacao: "2.1", alimentos: [
    { nome: "Torrada", itemId: "item-torrada", fonteDados: "IAEstimada", estimativaConcluida: true, gramasEstimados: 60 },
    { nome: "Mistura", decisao: "RevisaoNecessaria", requerRevisao: true }
  ] };
  const draft = createDraft({ analysis });
  assert.equal(draft.itens[0].revisado, true);
  assert.equal(draft.itens[1].revisado, false);
  assert.match(validateReview(draft), /1 item/);
});
