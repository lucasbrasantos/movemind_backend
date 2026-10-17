import { POLL_INTERVAL_MS, REVIEW_POLL_INTERVAL_MS } from "../config.js";
import { civilToday, uuid, validUuid } from "../core/format.js";
import { StaleSessionError } from "../core/api-client.js";
import { empty, button, el } from "../core/dom.js";
import { createDraft, createItem, draftPayload, validateDraft, validateReview, isWorking, foodDescription } from "./model.js";
import { renderOverview } from "./views/overview.js";
import { renderAnalysis } from "./views/analysis.js";
import { renderCatalog } from "./views/catalog.js";
import { renderMeals } from "./views/meals.js";
import { renderRecovery } from "./views/recovery.js";

export class NutricaoModule {
  sections = [
    { id: "overview", label: "Visão geral" }, { id: "analysis", label: "Foto e refeição" },
    { id: "catalog", label: "Catálogo TBCA" }, { id: "meals", label: "Refeições" },
    { id: "recovery", label: "Recuperar operação" }
  ];
  constructor(api, session, receipts) {
    this.api = api; this.session = session; this.receipts = receipts; this.reset();
    document.addEventListener("visibilitychange", () => this.schedulePoll());
  }
  reset() {
    clearTimeout(this.pollTimer); this.pollAbort?.abort();
    if (this.uploadPreview) URL.revokeObjectURL(this.uploadPreview);
    this.busy = new Set(); this.analysis = null; this.observed = new Set(); this.observations = [];
    this.draft = createDraft(); this.mealEdit = null; this.selectedMeal = null;
    this.summaryDate = civilToday(); this.summary = null; this.catalogCount = null; this.updatedAt = null;
    this.catalogFilters = { Busca: "", Pagina: 1, TamanhoPagina: 10, OrdenarPor: "nome", Direcao: "asc" };
    this.mealFilters = { Data: civilToday(), Inicio: "", Fim: "", Busca: "", Pagina: 1, TamanhoPagina: 10 };
    this.catalogResult = null; this.catalogDetail = null; this.mealsResult = null;
    this.catalogRevision = 0; this.mealsRevision = 0; this.refreshRevision = 0;
    this.analysisRevision = (this.analysisRevision || 0) + 1;
    this.catalogPick = null;
    this.analysisMode = "guiado"; this.reviewSearch = null;
    this.manualReview = false;
    this.photoUploadOpen = false; this.analysisDetailsOpen = false;
    this.candidateDetails = new Map(); this.candidateErrors = new Map(); this.candidateLoading = new Set();
    this.uploadFile = null; this.uploadPreview = null; this.uploadUuid = uuid(); this.uploadUncertain = false;
    this.automatic = true; this.awaitingReview = null; this.photo = null; this.mealPhoto = null;
    this.reprocessUuid = uuid(); this.recoveryResource = "analise"; this.recoveryIdentifier = "";
    this.receipts.activate(this.session.owner);
  }
  attach(shell) { this.shell = shell; }
  changed() { this.shell?.render(); }
  render(section) {
    if (!this.session.connected) return el("div", { class: "page-stack" },
      el("header", { class: "page-heading" }, el("div", {}, el("h1", {}, "Nutrição, ponta a ponta"),
        el("p", {}, "Conecte uma sessão para enviar uma foto, revisar os alimentos e acompanhar o registro nutricional."))),
      el("section", { class: "panel" }, empty("Sua API. Seus dados de teste.",
        "O playground opera os mesmos contratos do aplicativo. A foto só gera uma refeição depois da sua confirmação."),
      el("div", { class: "panel-body" }, button("Conectar à API", () => this.shell.dialog.showModal(), { class: "button primary" }))),
      el("div", { class: "notice" }, "Gemini identifica e correlaciona os alimentos. Nutrientes da TBCA ou estimativas identificadas. Você revisa e confirma."));
    const views = { overview: renderOverview, analysis: renderAnalysis, catalog: renderCatalog, meals: renderMeals, recovery: renderRecovery };
    return (views[section] || renderOverview)(this);
  }
  async refresh() {
    if (!this.session.connected) return;
    const generation = this.api.client.generation;
    const revision = ++this.refreshRevision;
    ++this.catalogRevision; ++this.mealsRevision;
    const jobs = [
      [() => this.api.resumo(this.summaryDate), (value) => { this.summary = value; }],
      [() => this.api.alimentos({ Pagina: 1, TamanhoPagina: 1 }), (value) => { this.catalogCount = value.totalItens; }]
    ];
    if (this.analysis) {
      const id = this.analysis.id;
      jobs.push([() => this.api.analise(id), (value) => { if (this.analysis?.id === id) this.setAnalysis(value, false); }]);
    }
    if (this.catalogResult || this.shell?.section === "catalog")
      jobs.push([() => this.api.alimentos(this.catalogFilters), (value) => { this.catalogResult = value; }]);
    if (this.mealsResult || this.shell?.section === "meals")
      jobs.push([() => this.api.refeicoes(this.activeMealFilters), (value) => { this.mealsResult = value; }]);
    if (this.selectedMeal) {
      const id = this.selectedMeal.id;
      jobs.push([() => this.api.refeicao(id), (value) => { if (this.selectedMeal?.id === id) this.selectedMeal = value; }]);
    }
    const results = await Promise.allSettled(jobs.map(([read]) => read()));
    if (generation !== this.api.client.generation || revision !== this.refreshRevision) return;
    const failures = [];
    results.forEach((result, index) => {
      if (result.status === "fulfilled") jobs[index][1](result.value);
      else if (!(result.reason instanceof StaleSessionError)) failures.push(result.reason);
    });
    this.updatedAt = new Date().toISOString(); this.changed();
    if (failures.length) throw failures[0];
  }
  get activeMealFilters() {
    return this.mealFilters.Inicio || this.mealFilters.Fim ?
      { ...this.mealFilters, Data: "" } : { ...this.mealFilters, Inicio: "", Fim: "" };
  }
  async loadCatalog(page = 1) {
    this.catalogFilters.Pagina = page;
    const revision = ++this.catalogRevision;
    const result = await this.api.alimentos({ ...this.catalogFilters });
    if (revision !== this.catalogRevision) return;
    this.catalogResult = result; this.updatedAt = new Date().toISOString(); this.changed();
  }
  async loadMeals(page = 1) {
    this.mealFilters.Pagina = page;
    const revision = ++this.mealsRevision;
    const result = await this.api.refeicoes(this.activeMealFilters);
    if (revision !== this.mealsRevision) return;
    this.mealsResult = result; this.updatedAt = new Date().toISOString(); this.changed();
  }
  async showFood(id) {
    this.catalogDetail = await this.api.alimento(id);
    this.changed();
  }
  chooseFood(food, key = null, draft = this.draft, navigate = true) {
    if (!key && this.catalogPick) { key = this.catalogPick.key; draft = this.catalogPick.draft; this.catalogPick = null; }
    if (draft.uncertain || draft.confirmed || this.busy.has("mutation")) { this.shell.notify("Aguarde ou consulte a operação anterior antes de alterar os itens.", "error"); return; }
    let item = key ? draft.itens.find((value) => value.key === key) : null;
    if (!item && !key && draft.itens.length === 1 && !draft.itens[0].id && !draft.itens[0].descricao && !draft.itens[0].gramas)
      item = draft.itens[0];
    if (!item && draft.itens.length >= 30) { this.shell.notify("A refeição aceita até 30 itens.", "error"); return; }
    if (!item) { item = createItem(); draft.itens.push(item); }
    item.kind = "catalogo"; item.analiseItemId = null; item.alimentoId = food.id; item.nomeCatalogo = foodDescription(food);
    item.alimentoSelecionado = food; item.revisado = true; item.incluido = true;
    item.opcoesAbertas = false;
    if (!item.id) item.descricao = food.nome;
    this.changed();
    if (navigate) this.shell.navigate(draft === this.draft ? "analysis" : "meals");
  }

  prefillReview() {
    if (this.draft.uncertain || this.draft.confirmed || this.busy.has("mutation")) return;
    let count = 0;
    for (const item of this.draft.itens) {
      if (!item.detectado || item.revisado || item.incluido === false) continue;
      const food = item.sugestoes.find((candidate) => candidate.id === item.detectado.alimentoSugeridoId) || item.sugestoes[0];
      if (!food) continue;
      item.kind = "catalogo"; item.analiseItemId = null; item.alimentoId = food.id; item.nomeCatalogo = foodDescription(this.candidateDetails.get(food.id) || food);
      item.alimentoSelecionado = food; item.revisado = true; item.opcoesAbertas = false; count++;
    }
    this.changed();
    this.shell.notify(count ? count + " alimento(s) pré-preenchido(s). Confira o preparo e os gramas antes de confirmar." :
      "Nenhuma sugestão pendente para pré-preencher. Use a busca ou informe o alimento manualmente.", "info");
  }

  async openAlternatives(item) {
    item.opcoesAbertas = true; this.changed();
    if (this.analysis?.versaoFluxo !== 2 || item.alternativasCarregadas) return;
    const draft = this.draft, generation = this.api.client.generation;
    const foods = await this.api.alternativas(draft.analiseId, item.detectado.itemId);
    if (this.draft !== draft || generation !== this.api.client.generation) return;
    item.sugestoes = [...new Map([...(item.alimentoSelecionado ? [item.alimentoSelecionado] : []), ...foods].map(f => [f.id, f])).values()];
    item.alternativasCarregadas = true; this.changed();
  }

  async hydrateFoods(foods) {
    const details = this.candidateDetails, errors = this.candidateErrors, loading = this.candidateLoading;
    const generation = this.api.client.generation;
    const ids = [...new Set(foods.map((food) => food.id))].filter((id) => !details.has(id) && !loading.has(id) && !errors.has(id));
    ids.forEach((id) => loading.add(id));
    // Detalhes são GETs do catálogo, inclusive para sugestões antigas que só tinham nome curto.
    for (let start = 0; start < ids.length; start += 4) {
      if (details !== this.candidateDetails || generation !== this.api.client.generation) return;
      await Promise.allSettled(ids.slice(start, start + 4).map(async (id) => {
        try {
          const food = await this.api.alimento(id);
          if (details === this.candidateDetails && generation === this.api.client.generation) details.set(id, food);
        } catch (error) {
          if (!(error instanceof StaleSessionError) && details === this.candidateDetails && generation === this.api.client.generation)
            errors.set(id, "Não foi possível consultar a descrição e a composição deste alimento.");
        } finally {
          loading.delete(id);
        }
      }));
      if (details === this.candidateDetails && generation === this.api.client.generation) this.changed();
    }
  }

  retryFood(food) { this.candidateErrors.delete(food.id); return this.hydrateFoods([food]); }

  openReviewSearch(item) {
    this.reviewSearch = { key: item.key, query: item.detectado?.nome || item.descricao || "", result: null, revision: 0 };
    this.changed();
  }

  async searchReviewFoods(page = 1) {
    const search = this.reviewSearch;
    if (!search) return;
    const revision = ++search.revision;
    const result = await this.api.alimentos({ Busca: search.query.trim(), Pagina: page, TamanhoPagina: 5 });
    if (this.reviewSearch !== search || revision !== search.revision) return;
    search.result = result; this.changed();
    await this.hydrateFoods(result.itens);
  }
  setAnalysis(analysis, prepareReview = false) {
    ++this.analysisRevision;
    const different = this.analysis?.id !== analysis.id;
    if (different) {
      this.pollAbort?.abort(); this.observed = new Set(); this.observations = []; this.photo = null;
      this.reprocessUuid = uuid();
    }
    this.analysis = analysis;
    if (!this.observed.has(analysis.estado)) {
      this.observed.add(analysis.estado);
      this.observations.push({ estado: analysis.estadoNome, observedAt: new Date().toISOString() });
    }
    if (prepareReview && [1, 2, 3].includes(analysis.estado)) {
      this.awaitingReview = analysis.id;
      if (this.draft.analiseId === analysis.id && !this.draft.uncertain) this.draft = createDraft();
    }
    if ((prepareReview || this.awaitingReview === analysis.id) && analysis.estado === 4) {
      if (!this.draft.uncertain && !(this.draft.analiseId === analysis.id && !this.draft.confirmed)) {
        this.draft = createDraft({ analysis }); this.reviewSearch = null; this.manualReview = false;
      }
      this.awaitingReview = null;
    }
    if (analysis.estado === 4 && analysis.versaoFluxo !== 2) this.hydrateFoods(analysis.alimentos.flatMap((food) => food.sugestoes || []));
    if (analysis.idRequisicao) this.receipts.track("analise", analysis.idRequisicao, analysis.id);
    this.updatedAt = new Date().toISOString(); this.schedulePoll();
  }
  schedulePoll() {
    clearTimeout(this.pollTimer);
    const coolingDown = this.analysis?.estado === 6 && this.analysis.falha?.recuperavel
      && new Date(this.analysis.falha.tentarNovamenteEmUtc).getTime() > Date.now();
    if (!this.session.connected || !this.automatic || document.hidden || (!isWorking(this.analysis) && !coolingDown)) return;
    const id = this.analysis.id;
    this.pollTimer = setTimeout(async () => {
      this.pollAbort = new AbortController();
      const revision = this.analysisRevision;
      try {
        const value = await this.api.analise(id, { signal: this.pollAbort.signal, automatic: true, timeoutMs: 20000 });
        if (this.analysis?.id !== id || revision !== this.analysisRevision) return;
        if (JSON.stringify(value) !== JSON.stringify(this.analysis)) { this.setAnalysis(value); this.changed(); }
      } catch (error) {
        if (error instanceof StaleSessionError || error.aborted) return;
        if (this.analysis?.id === id && revision === this.analysisRevision) { this.automatic = false; this.shell.notify("A consulta automática falhou: " + error.message + " Use Atualizar para retomar.", "error"); this.changed(); }
      } finally { this.schedulePoll(); }
    }, this.analysis.estado === 4 || coolingDown ? REVIEW_POLL_INTERVAL_MS : POLL_INTERVAL_MS);
  }
  selectFile(file) {
    if (!file) return;
    if (file.size > 5 * 1024 * 1024 || !["image/jpeg", "image/png", "image/webp"].includes(file.type)) {
      this.shell.notify("Selecione JPEG, PNG ou WebP de até 5 MiB. O backend também verifica o conteúdo e a resolução.", "error"); return;
    }
    if (this.uploadUncertain) { this.shell.notify("Consulte o UUID do envio anterior antes de trocar a foto.", "error"); return; }
    if (this.uploadPreview) URL.revokeObjectURL(this.uploadPreview);
    this.uploadFile = file; this.uploadPreview = URL.createObjectURL(file);
    this.uploadUuid = uuid(); this.changed();
  }
  async upload() {
    if (!this.uploadFile) throw new Error("Selecione uma foto.");
    if (!validUuid(this.uploadUuid)) throw new Error("Informe um UUID válido para o upload.");
    const generation = this.api.client.generation;
    this.receipts.track("analise", this.uploadUuid);
    try {
      const analysis = await this.api.upload(this.uploadFile, this.uploadUuid);
      this.uploadUncertain = false; this.photoUploadOpen = false; this.setAnalysis(analysis, true); this.changed(); return analysis;
    } catch (error) {
      if (generation === this.api.client.generation && error.uncertain) { this.uploadUncertain = true; this.changed(); }
      throw error;
    }
  }
  async recoverAnalysisByUuid() {
    const value = await this.api.analisePorRequisicao(this.uploadUuid);
    this.uploadUncertain = false; this.setAnalysis(value, true); this.changed(); return value;
  }
  async reprocess() {
    if (!validUuid(this.reprocessUuid)) throw new Error("Informe um UUID válido para a tentativa.");
    this.receipts.track("reprocessamento", this.reprocessUuid, this.analysis.id);
    const value = await this.api.reprocessar(this.analysis.id, this.reprocessUuid);
    this.reprocessUuid = uuid(); this.automatic = true; this.setAnalysis(value, true); this.changed();
  }
  newManual() {
    this.awaitingReview = null; this.catalogPick = null; this.reviewSearch = null;
    this.draft = createDraft(); this.manualReview = true; this.changed(); this.shell.navigate("analysis");
  }
  async preview(draft) {
    const error = validateDraft(draft, "previa"); if (error) throw new Error(error);
    const payload = draftPayload(draft);
    const signature = JSON.stringify(payload);
    const result = await this.api.previa(payload);
    // Uma resposta iniciada antes de editar os campos nao valida o rascunho mais novo.
    draft.previa = result; draft.previewSignature = signature; this.changed();
  }
  async saveDraft(draft) {
    const operation = draft.id ? "editar" : "confirmar";
    const error = validateDraft(draft, operation); if (error) throw new Error(error);
    const payload = draft.uncertain ? draft.lastSent : draftPayload(draft, operation);
    if (!draft.uncertain && draft.analiseId && this.analysis?.id === draft.analiseId && this.analysis.estado !== 4)
      throw new Error("A análise vinculada não está aguardando confirmação. Atualize os dados.");
    draft.lastSent = structuredClone(payload);
    if (!draft.id) this.receipts.track("refeicao", draft.idRequisicao);
    const generation = this.api.client.generation;
    let result;
    try {
      result = draft.id ? await this.api.atualizar(draft.id, payload) : await this.api.confirmar(payload);
    } catch (error) {
      if (generation === this.api.client.generation && error.uncertain) { draft.uncertain = true; this.changed(); }
      throw error;
    }
    draft.uncertain = false; draft.confirmed = result; this.selectedMeal = result;
    if (!draft.id) this.receipts.track("refeicao", draft.idRequisicao, result.id);
    if (draft.id) this.mealEdit = null;
    this.changed(); return result;
  }

  async confirmReview() {
    if (!this.draft.uncertain) {
      const error = validateReview(this.draft); if (error) throw new Error(error);
    }
    return this.saveDraft(this.draft);
  }
  async recoverDraft(draft) {
    if (draft.id) {
      // PUT nao possui chave de criacao; consultar o registro e sua versao antes de nova edicao.
      const meal = await this.api.refeicao(draft.id);
      this.selectedMeal = meal; this.mealEdit = createDraft({ meal }); this.changed();
      this.shell.notify("Estado atual consultado. Confira os dados e a versão antes de uma nova edição.", "info");
      return;
    }
    const meal = await this.api.refeicaoPorRequisicao(draft.idRequisicao);
    draft.uncertain = false; draft.confirmed = meal; this.selectedMeal = meal;
    this.receipts.track("refeicao", draft.idRequisicao, meal.id); this.changed();
  }
  async openMeal(id, edit = false) {
    const meal = await this.api.refeicao(id);
    this.selectedMeal = meal; this.mealPhoto = null;
    this.mealEdit = edit ? createDraft({ meal }) : null;
    this.changed(); this.shell.navigate("meals");
  }
  async recover(resource, identifier, knownId = null) {
    let value;
    if (resource === "reprocessamento") {
      if (!knownId) throw new Error("Consulte o reprocessamento pelo ID da análise.");
      value = await this.api.analise(knownId);
    } else if (validUuid(identifier)) value = resource === "analise" ? await this.api.analisePorRequisicao(identifier) : await this.api.refeicaoPorRequisicao(identifier);
    else if (/^[1-9]\d*$/.test(identifier)) value = resource === "analise" ? await this.api.analise(identifier) : await this.api.refeicao(identifier);
    else throw new Error("Informe um ID numérico positivo ou um UUID válido.");
    if (resource === "refeicao") { this.selectedMeal = value; this.mealEdit = null; this.mealPhoto = null; this.changed(); this.shell.navigate("meals"); }
    else { this.uploadUncertain = false; this.setAnalysis(value, true); this.changed(); this.shell.navigate("analysis"); }
  }
  async photoAnalysis() {
    const id = this.analysis.id, value = await this.api.fotoAnalise(id);
    if (this.analysis?.id === id) { this.photo = value; this.changed(); }
  }
  async photoMeal() {
    const id = this.selectedMeal.id, value = await this.api.fotoRefeicao(id);
    if (this.selectedMeal?.id === id) { this.mealPhoto = value; this.changed(); }
  }
}
