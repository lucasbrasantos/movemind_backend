import { el, button, field, badge, empty, panel } from "../../core/dom.js";
import { number, percent, civilDate } from "../../core/format.js";
import { icon } from "../../shared/icons.js";
import { createDraft, createItem, includedItems, foodDescription, foodResolution, validateReview, previewIsCurrent } from "../model.js";
import { totals, nutrientTable, pagination } from "./common.js";
import { renderManualNutrients } from "./editor.js";

const comparisonNutrients = [
  ["ENERGIA_KCAL", "Energia", "kcal"], ["CARBOIDRATO_DISPONIVEL_G", "Carboidratos", "g"],
  ["GORDURAS_G", "Gorduras", "g"], ["SODIO_MG", "Sódio", "mg"]
];

export function renderFoodComparison(m, food, select, { selected = false, disabled = false, itemNumber = 1 } = {}) {
  const detail = m.candidateDetails.get(food.id) || (food.nutrientesPor100g?.length ? { ...food, nutrientes: food.nutrientesPor100g } : null);
  const combined = { ...food, ...detail };
  const description = foodDescription(combined);
  const unavailable = m.candidateErrors.has(food.id);
  const hasDescription = !!combined.descricao;
  const choice = button("", select, {
    class: "candidate-option" + (selected ? " selected" : ""), disabled: disabled || (!hasDescription && !detail),
    "aria-pressed": String(selected), "aria-label": "Escolher " + description + ", item " + itemNumber + ", TBCA " + food.id
  });
  choice.append(el("span", { class: "candidate-top" },
    el("span", { class: "candidate-name" }, description),
    el("span", { class: "candidate-select" }, selected ? icon("check") : el("span", { class: "selection-circle", "aria-hidden": "true" }),
      selected ? "Selecionado" : "Escolher")),
    el("span", { class: "candidate-category" }, combined.categoria || "Catálogo TBCA"),
    el("span", { class: "candidate-base" }, "Composição por 100 g"),
    detail ? el("span", { class: "candidate-nutrients" }, comparisonNutrients.map(([code, name, unit]) => {
      const nutrient = detail.nutrientes?.find((value) => value.codigo.replace(/^TBCA_/, "") === code);
      const value = nutrient?.possuiTrace ? "Traço" : nutrient?.quantidadePor100g == null ? "Não informado" : number(nutrient.quantidadePor100g) + " " + unit;
      return el("span", {}, el("span", { class: "muted" }, name), el("strong", {}, value));
    })) : el("span", { class: "muted" }, unavailable ? "Composição indisponível" : "Carregando descrição e composição…"));
  return el("div", { class: "candidate-row" }, choice,
    unavailable ? el("div", { class: "candidate-load-error" }, el("small", {}, m.candidateErrors.get(food.id)),
      button("Tentar carregar detalhes", () => m.shell.run(() => m.retryFood(food), "", { busyKey: "food-details" }), { class: "button quiet" })) : null,
    detail ? el("details", { class: "candidate-detail" }, el("summary", {}, "Ver todos os nutrientes e identificação TBCA"),
      el("p", { class: "candidate-reference muted" }, "TBCA " + (detail.codigoTBCA || "sem código informado") + " · registro #" + food.id),
      nutrientTable(detail.nutrientes)) : null);
}

export function renderReview(m) {
  const draft = m.draft;
  if (draft.confirmed) return panel("Refeição salva", el("div", { class: "panel-body form-stack" },
    el("p", {}, "Os alimentos e nutrientes já estão no seu histórico."),
    el("div", { class: "actions" }, button("Ver refeição salva", () => m.shell.run(() => m.openMeal(draft.confirmed.id), "", { busyKey: "meal" }), { class: "button primary" }),
      button("Registrar outra refeição", () => m.newManual()))));
  const linked = draft.analiseId === m.analysis?.id;
  const allowed = !draft.analiseId || linked && m.analysis.estado === 4;
  if (!allowed && !draft.uncertain) return panel("Revisão indisponível", empty("Esta análise não aceita uma confirmação agora", "Consulte o estado acima ou inicie uma nova refeição."));
  const items = includedItems(draft);
  const selected = items.filter((item) => item.revisado || !item.detectado);
  const pending = items.filter((item) => item.detectado && !item.revisado).length;
  const locked = draft.uncertain || m.busy.has("mutation");
  return el("div", { class: "review-layout" },
    el("section", { class: "review-choices" },
      el("header", { class: "review-heading" }, el("div", {}, el("h2", {}, m.analysis?.versaoFluxo === 2 ? "Confira os alimentos identificados" : "2. Escolha o que está no prato"),
        el("p", { class: "muted" }, m.analysis?.versaoFluxo === 2 ? "A melhor correspondência já está selecionada. Ajuste os gramas ou toque em Trocar alimento se precisar." : "Clique na opção que combina com o preparo. Os valores abaixo comparam a mesma quantidade: 100 g.")),
        draft.itens.some((item) => item.detectado && !item.revisado && item.incluido !== false && item.sugestoes.length) ?
          button("Pré-preencher sugestões", () => m.prefillReview(), { disabled: locked }) : null),
      m.analysis?.versaoFluxo !== 2 && draft.itens.some((item) => item.detectado) ? el("small", { class: "prefill-help muted" },
        "Pré-preencher escolhe a sugestão indicada ou a primeira opção de cada lista. Suas escolhas anteriores são mantidas; você pode trocar qualquer alimento.") : null,
      el("div", { class: "review-foods" }, draft.itens.map((item, index) => renderReviewItem(m, draft, item, index, locked))),
      button("Adicionar alimento que faltou", () => { draft.itens.push(createItem()); m.changed(); }, { disabled: locked || draft.itens.length >= 30 })),
    el("aside", { class: "meal-review", "aria-label": "Resumo da refeição escolhida" },
      el("h2", {}, "3. Confira sua refeição"),
      m.uploadPreview && m.analysis?.idRequisicao === m.uploadUuid && draft.analiseId === m.analysis.id ?
        el("img", { class: "review-photo", src: m.uploadPreview, alt: "Foto do prato em revisão" }) : null,
      el("p", { class: "muted" }, pending ? "Faltam " + pending + " alimento(s) para escolher." : "Revise as porções e confirme para salvar."),
      badge(selected.length + " de " + items.length + " alimentos escolhidos", pending ? "info" : "success"),
      el("ul", { class: "selected-foods", "aria-live": "off" }, selected.map((item) => {
        const food = m.candidateDetails.get(Number(item.alimentoId)) || item.alimentoSelecionado;
        return el("li", {}, el("strong", {}, item.kind === "catalogo" ? foodDescription(food || { nome: item.nomeCatalogo }) : item.descricao || "Alimento manual"),
          el("span", { class: "muted" }, (item.gramas === "" ? "Informe a porção" : number(Number(item.gramas)) + " g") + " · " + (item.kind === "catalogo" ? "TBCA" : item.kind === "ia" ? "Estimativa da IA" : "Manual")));
      })),
      !selected.length ? el("p", { class: "muted" }, "Os alimentos aparecem aqui conforme você escolhe.") : null,
      field("Nome da refeição", el("input", { name: "review-meal-name", value: draft.descricao, maxLength: 255, disabled: locked,
        onInput: (event) => { draft.descricao = event.target.value; m.changed(); } })),
      el("details", { class: "review-metadata", open: draft.metadataOpen, onToggle: (event) => { draft.metadataOpen = event.target.open; } },
        el("summary", {}, "Data e informações opcionais"),
        el("div", { class: "form-stack" },
          field("Data e hora · Brasília", el("input", { type: "datetime-local", step: 1, name: "review-date", disabled: locked,
            value: draft.dataHoraRegistro.slice(0, 19), onInput: (event) => { draft.dataHoraRegistro = event.target.value; draft.dataTouched = true; } })),
          field("Categoria", el("input", { name: "review-category", value: draft.categoria, maxLength: 255, disabled: locked,
            onInput: (event) => { draft.categoria = event.target.value; } })),
          field("Observações", el("textarea", { name: "review-notes", value: draft.observacoes, rows: 2, maxLength: 512, disabled: locked,
            onInput: (event) => { draft.observacoes = event.target.value; } })))),
      el("small", { class: "muted" }, "Registro em " + civilDate(draft.dataHoraRegistro) + " · horário de Brasília"),
      draft.uncertain ? el("div", { class: "notice warning form-stack" },
        el("p", {}, "A resposta não chegou. A refeição pode ter sido salva. Consulte a confirmação antes de criar outra."),
        button("Consultar confirmação", () => m.shell.run(() => m.recoverDraft(draft), "", { refresh: true, busyKey: "recover" })),
        button("Reenviar mesma confirmação", () => m.shell.run(() => m.confirmReview(), "Confirmação recuperada.", { refresh: true }), { disabled: m.busy.has("mutation") })) :
        el("div", { class: "review-confirm-actions" },
          button(m.busy.has("mutation") ? "Salvando…" : "Confirmar refeição", () => m.shell.run(() => m.confirmReview(), "Refeição confirmada.", { refresh: true }),
            { class: "button primary", disabled: locked || !allowed || !!validateReview(draft) }),
          !pending && validateReview(draft) ? el("small", { class: "review-validation" }, validateReview(draft)) : null,
          button("Ver prévia nutricional", () => m.shell.run(() => m.preview(draft), "Prévia nutricional calculada."),
            { disabled: locked || !!validateReview(draft) }),
          el("small", { class: "muted" }, "Escolher um alimento preenche esta revisão. A refeição só é salva ao confirmar."))),
    draft.previa ? panel(previewIsCurrent(draft) ? "Prévia nutricional da sua refeição" : "Prévia anterior · recalcule após alterar",
      totals(draft.previa.totais, draft.previa.totaisCompletos)) : null);
}

function renderReviewItem(m, draft, item, index, locked) {
  const prefix = "review-" + item.key;
  if (item.incluido === false) return el("section", { class: "review-food excluded" },
    el("div", { class: "row-between" }, el("div", {}, el("h3", {}, item.detectado?.nome || item.descricao),
      el("p", { class: "muted" }, "Removido desta refeição.")),
      button("Incluir novamente", () => { item.incluido = true; m.changed(); }, { disabled: locked })));
  const chosen = item.alimentoSelecionado || m.candidateDetails.get(Number(item.alimentoId));
  const candidates = [...new Map([...(chosen ? [chosen] : []), ...item.sugestoes].map((food) => [food.id, food])).values()];
  const estimativa = item.kind === "ia";
  const manual = item.kind === "manual" && (item.revisado || !item.detectado);
  const visibleCandidates = item.revisado && !item.opcoesAbertas ? candidates.filter((food) => food.id === Number(item.alimentoId)) : candidates;
  return el("section", { class: "review-food", "aria-label": "Revisar " + (item.detectado?.nome || "alimento manual") },
    el("header", { class: "review-food-header" },
      el("div", {}, el("h3", {}, item.detectado?.nome || item.descricao || "Alimento manual"),
        item.detectado ? el("p", { class: "muted" }, "Preparo identificado: " + (item.detectado.preparo || "não informado") +
          " · Confiança da identificação: " + percent(item.detectado.confianca)) : null,
        badge(item.revisado ? "Escolhido" : item.detectado ? "Escolha uma opção abaixo" : "Preencha o alimento", item.revisado ? "success" : "info")),
      field("Porção consumida (g)", el("input", { name: prefix + "-grams", type: "number", min: .001, max: 100000, step: .001,
        value: item.gramas, disabled: locked, onInput: (event) => { item.gramas = event.target.value; m.changed(); } }),
        item.detectado ? "Estimativa da foto; ajuste se necessário." : "Informe a quantidade consumida.")),
    item.detectado ? el("p", { class: item.revisado ? "muted" : "notice warning" }, foodResolution(item.detectado,
      item.revisado ? item.kind === "catalogo" ? "TBCA" : item.kind === "manual" ? "Manual" : "IAEstimada" : undefined)) : null,
    item.detectado?.motivo ? el("p", { class: "muted" }, item.detectado.motivo) : null,
    item.detectado?.confiancaCorrelacao != null ? el("p", { class: "muted" }, "Confiança da correspondência: " + percent(item.detectado.confiancaCorrelacao)) : null,
    item.detectado?.incertezas?.length ? el("p", { class: "muted" }, "Incertezas: " + item.detectado.incertezas.join("; ")) : null,
    estimativa ? el("div", { class: "estimate-review form-stack" },
      badge("Nutrientes estimados pela IA", "warning"),
      el("p", {}, "Composição aproximada por 100 g. Revise o alimento e a porção antes de confirmar."),
      nutrientTable(item.detectado?.nutrientesEstimadosPor100g || [])) : null,
    manual ? el("div", { class: "manual-review form-stack" },
      field("Nome do alimento", el("input", { name: prefix + "-manual-name", value: item.descricao, maxLength: 255, disabled: locked,
        onInput: (event) => { item.descricao = event.target.value; m.changed(); } })),
      el("p", { class: "muted" }, "Registrado manualmente. Nutrientes são opcionais e ficam sem informação se você não preencher."),
      el("details", { open: item.alterarNutrientes }, el("summary", {}, "Informar nutrientes por 100 g (opcional)"),
        el("fieldset", { class: "editor-fields", disabled: locked },
          el("label", { class: "check-line" }, el("input", { type: "checkbox", name: prefix + "-manual-nutrients", checked: item.alterarNutrientes,
            onChange: (event) => { item.alterarNutrientes = event.target.checked; m.changed(); } }), "Usar os nutrientes informados"),
          item.alterarNutrientes ? renderManualNutrients(m, item, prefix) : null))) :
      el("div", { class: "candidate-list", role: "group", "aria-label": "Opções para " + item.detectado?.nome },
        visibleCandidates.length ? visibleCandidates.map((food) => renderFoodComparison(m, food, () => {
          m.chooseFood({ ...food, ...m.candidateDetails.get(food.id) }, item.key, draft, false);
        }, { selected: item.revisado && Number(item.alimentoId) === food.id, disabled: locked, itemNumber: index + 1 })) :
          !estimativa ? empty("Nenhuma opção sugerida", "Busque pelo nome e preparo ou registre este alimento manualmente.") : null),
    el("div", { class: "review-alternatives actions" },
      !manual && !item.opcoesAbertas || m.analysis?.versaoFluxo === 2 && !item.opcoesAbertas ? button("Trocar alimento", () => m.shell.run(() => m.openAlternatives(item), "", { busyKey: "alternatives" }), { disabled: locked || m.busy.has("alternatives") }) : null,
      button("Buscar outro alimento", () => m.openReviewSearch(item), { disabled: locked }),
      !manual ? button("Informar manualmente", () => {
        item.kind = "manual"; item.analiseItemId = null; item.alimentoId = ""; item.nomeCatalogo = ""; item.alimentoSelecionado = null;
        item.revisado = true; item.alterarNutrientes = !!item.id; m.changed();
      }, { class: "button quiet", disabled: locked }) : item.sugestoes.length ? button("Voltar às sugestões", () => {
        item.kind = "catalogo"; item.revisado = false; m.changed();
      }, { class: "button quiet", disabled: locked }) : null,
      button("Não está no prato", () => { item.incluido = false; m.changed(); }, { class: "button quiet", disabled: locked })),
    m.reviewSearch?.key === item.key ? renderReviewSearch(m, draft, item, index, locked) : null);
}

function renderReviewSearch(m, draft, item, index, locked) {
  const search = m.reviewSearch;
  return el("div", { class: "review-search form-stack" },
    el("form", { class: "form-stack", onSubmit: (event) => {
      event.preventDefault(); m.shell.run(() => m.searchReviewFoods(), "", { busyKey: "review-search" });
    } }, field("Buscar por alimento ou preparo", el("input", { type: "search", name: "review-search", value: search.query, maxLength: 255,
      placeholder: "Ex.: arroz integral cozido", disabled: locked, onInput: (event) => { search.query = event.target.value; } })),
      el("div", { class: "actions" }, el("button", { type: "submit", class: "button", disabled: locked || m.busy.has("review-search") }, "Buscar no catálogo"),
        button("Fechar busca", () => { m.reviewSearch = null; m.changed(); }))),
    search.result ? el("div", { class: "candidate-list" }, search.result.itens.length ? search.result.itens.map((food) => renderFoodComparison(m, food, () => {
      m.reviewSearch = null; m.chooseFood({ ...food, ...m.candidateDetails.get(food.id) }, item.key, draft, false);
    }, { selected: item.revisado && Number(item.alimentoId) === food.id, disabled: locked, itemNumber: index + 1 })) :
      empty("Nenhum alimento encontrado", "Tente um nome mais simples ou informe o alimento manualmente."),
      pagination(search.result, (page) => m.shell.run(() => m.searchReviewFoods(page), "", { busyKey: "review-search" }))) : null);
}

export function prepareReview(m) {
  if (m.draft.uncertain) { m.shell.notify("Consulte a confirmação anterior antes de substituir a revisão.", "error"); return; }
  if (m.draft.analiseId !== m.analysis.id || m.draft.confirmed) m.draft = createDraft({ analysis: m.analysis });
  m.awaitingReview = null; m.changed();
}
