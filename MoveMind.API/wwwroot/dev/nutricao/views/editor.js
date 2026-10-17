import { el, button, field, panel, badge } from "../../core/dom.js";
import { percent } from "../../core/format.js";
import { createItem, includedItems, foodDescription, NUTRIENTES, previewIsCurrent } from "../model.js";
import { totals } from "./common.js";
import { dataViewer } from "../../shared/inspector.js";

export function renderEditor(m, draft) {
  const editing = !!draft.id;
  if (draft.confirmed) return panel("Refeição confirmada", el("div", { class: "panel-body form-stack" },
    el("p", {}, "Registro #" + draft.confirmed.id + " salvo. O histórico contém os nutrientes calculados pelo servidor."),
    button("Abrir no histórico", () => m.shell.run(() => m.openMeal(draft.confirmed.id), "", { busyKey: "meal" })),
    button("Nova refeição manual", () => m.newManual())));
  const locked = draft.uncertain || m.busy.has("mutation");
  const previewStatus = badge(previewIsCurrent(draft) ? "Prévia do rascunho atual" : "Rascunho alterado · recalcule a prévia", previewIsCurrent(draft) ? "success" : "warning");
  const form = el("form", { class: "form-stack", onInput: () => {
    previewStatus.textContent = previewIsCurrent(draft) ? "Prévia do rascunho atual" : "Rascunho alterado · recalcule a prévia";
    previewStatus.className = "badge badge-" + (previewIsCurrent(draft) ? "success" : "warning");
  }, onSubmit: (event) => {
    event.preventDefault();
    if (!draft.uncertain) m.shell.run(() => m.saveDraft(draft), editing ? "Refeição atualizada." : "Refeição confirmada.", { refresh: true });
  } });
  const input = (name, value, onInput, attrs = {}) => el("input", { name, value, onInput, ...attrs });
  const metadata = el("div", { class: "form-grid" },
    field("Descrição", input("meal-description", draft.descricao, (e) => { draft.descricao = e.target.value; }, { required: true, maxLength: 255 })),
    field("Data e hora · Brasília", input("meal-date", draft.dataHoraRegistro.slice(0, 19), (e) => {
      draft.dataHoraRegistro = e.target.value; draft.dataTouched = true;
    }, { type: "datetime-local", step: 1, required: true }), "Data civil, sem conversão para o fuso do aparelho."),
    field("Categoria (opcional)", input("meal-category", draft.categoria, (e) => { draft.categoria = e.target.value; }, { maxLength: 255 })),
    field("Observações (opcional)", el("textarea", { name: "meal-notes", value: draft.observacoes, rows: 2, maxLength: 512,
      onInput: (e) => { draft.observacoes = e.target.value; } })));
  const items = includedItems(draft).map((item, index) => renderItem(m, draft, item, index));
  const fields = el("fieldset", { class: "editor-fields form-stack", disabled: locked }, metadata, ...items,
    button("Adicionar item manual", () => {
      if (draft.itens.length >= 30) return;
      draft.itens.push(createItem()); m.changed();
    }, { disabled: draft.itens.length >= 30 }),
    !editing ? field("UUID da confirmação", input("meal-request-id", draft.idRequisicao, (e) => { draft.idRequisicao = e.target.value.trim(); },
      { class: "mono", required: true }), "A mesma operação mantém este UUID até sua resposta ser conhecida.") :
      el("small", { class: "muted mono" }, "Versão do registro: " + draft.versao));
  const allowedAnalysis = !draft.analiseId || (m.analysis?.id === draft.analiseId && m.analysis.estado === 4);
  form.append(...[fields,
    draft.uncertain ? el("div", { class: "notice warning form-stack" },
      el("p", {}, editing ? "A resposta da edição não chegou. Consulte o registro atual e confira a versão antes de editar novamente." :
        "A confirmação pode ter sido gravada. Consulte seu UUID antes de criar outra operação."),
      button(editing ? "Consultar registro atual" : "Consultar confirmação pelo UUID",
        () => m.shell.run(() => m.recoverDraft(draft), "", { refresh: !editing, busyKey: "recover" })),
      !editing ? button("Reenviar mesma confirmação", () => m.shell.run(() => m.saveDraft(draft), "Confirmação recuperada.", { refresh: true }),
        { "data-mutation": true, disabled: m.busy.has("mutation") }) : null) : null,
    el("div", { class: "editor-footer" },
      editing ? el("div", { class: "notice" }, "Itens preservados usam a composição histórica. Alterar apenas os gramas recalcula essa base. Trocar o alimento carrega uma nova composição do catálogo.") :
        el("p", { class: "muted" }, draft.analiseId ? "Vinculada à análise #" + draft.analiseId + ". Revise nomes, porções e alimentos antes de confirmar." :
          "Registro manual. O catálogo pode fornecer os nutrientes dos itens escolhidos."),
      el("div", { class: "actions" },
        !editing ? button("Calcular prévia", () => { if (form.reportValidity()) m.shell.run(() => m.preview(draft), "Prévia calculada."); },
          { "data-mutation": true, disabled: locked }) : null,
        el("button", { type: "submit", class: "button primary", "data-mutation": true, disabled: locked || !allowedAnalysis },
          editing ? "Salvar alterações" : "Confirmar refeição"),
        editing ? button("Sair da edição", () => { m.mealEdit = null; m.changed(); }, { disabled: locked }) :
          button("Nova refeição manual", () => m.newManual(), { disabled: locked })),
      !allowedAnalysis ? el("div", { class: "notice warning" }, "Esta análise não está aguardando confirmação. Atualize ou inicie um registro manual.") : null)].filter(Boolean));
  return el("div", { class: "page-stack" }, panel(editing ? "Editar refeição #" + draft.id : "Revisar e registrar", el("div", { class: "panel-body" }, form)),
    !editing && draft.previa ? panel("Prévia nutricional", el("div", {},
      el("div", { class: "panel-body" }, previewStatus),
      dataViewer(draft.previa, () => el("div", {}, totals(draft.previa.totais, draft.previa.totaisCompletos),
        ...draft.previa.itens.map((item) => el("p", { class: "panel-body" }, item.descricao + " · " + item.gramas + " g · " + item.fonteDados)))))) : null);
}

function renderItem(m, draft, item, index) {
  const prefix = "item-" + item.key + "-";
  const set = (prop) => (event) => { item[prop] = event.target.value; };
  const kind = el("select", { name: prefix + "kind", value: item.kind, onChange: (event) => {
    item.kind = event.target.value; item.analiseItemId = null;
    item.revisado = item.kind === "manual" || !!item.alimentoId;
    if (item.kind === "manual") { item.alimentoId = ""; item.alterarNutrientes = !!item.id; }
    m.changed();
  } }, el("option", { value: "catalogo", selected: item.kind === "catalogo" }, "Catálogo TBCA"),
    el("option", { value: "manual", selected: item.kind === "manual" }, "Manual"), item.kind === "ia" ? el("option", { value: "ia", selected: true }, "Estimativa da IA · base histórica") : null);
  const itemFields = el("div", { class: "form-grid" }, field("Origem dos nutrientes", kind),
    field("Porção consumida (g)", el("input", { name: prefix + "grams", type: "number", value: item.gramas,
      min: .001, max: 100000, step: .001, required: true, onInput: set("gramas") })));
  if (item.kind === "catalogo") {
    const candidates = item.sugestoes || [];
    const choices = el("select", { name: prefix + "candidate", onChange: (event) => {
      const food = candidates.find((value) => value.id === Number(event.target.value));
      if (food) m.chooseFood(food, item.key, draft);
    } }, el("option", { value: "" }, "Selecionar uma sugestão…"), candidates.map((food) =>
      el("option", { value: food.id, selected: Number(item.alimentoId) === food.id }, foodDescription(m.candidateDetails.get(food.id) || food) + " (#" + food.id + ")")));
    itemFields.append(field("ID do alimento TBCA", el("input", { name: prefix + "food", type: "number", value: item.alimentoId,
      min: 1, step: 1, required: true, onInput: (event) => {
        item.alimentoId = event.target.value; item.nomeCatalogo = ""; item.alimentoSelecionado = null;
        item.revisado = Number.isInteger(Number(item.alimentoId)) && Number(item.alimentoId) > 0;
      }, onChange: () => { if (item.revisado) m.hydrateFoods([{ id: Number(item.alimentoId) }]); } }),
    item.nomeCatalogo || "Informe o ID consultado no catálogo."),
    field("Observações do item", el("input", { name: prefix + "notes", value: item.observacoes, maxLength: 512, onInput: set("observacoes") })));
    if (candidates.length) itemFields.append(field("Candidatos da análise", choices));
    itemFields.append(el("div", { class: "actions full-width" },
      button("Buscar no catálogo", () => { m.catalogPick = { key: item.key, draft }; m.shell.navigate("catalog"); }),
      button("Ver composição", () => m.shell.run(async () => {
        if (!Number.isInteger(Number(item.alimentoId)) || Number(item.alimentoId) < 1) throw new Error("Informe um ID válido.");
        await m.showFood(item.alimentoId); m.shell.navigate("catalog");
      }, "", { busyKey: "food" }))));
  } else if (item.kind === "ia") {
    itemFields.append(el("p", { class: "notice warning" }, "Nutrientes estimados pela IA. Alterar os gramas mantém a composição histórica; para substituir, escolha Catálogo TBCA ou Manual."));
  } else {
    itemFields.append(field("Nome do alimento", el("input", { name: prefix + "description", value: item.descricao, maxLength: 255,
      required: true, onInput: set("descricao") })),
      field("Observações do item", el("input", { name: prefix + "notes", value: item.observacoes, maxLength: 512, onInput: set("observacoes") })));
    itemFields.append(el("div", { class: "full-width" },
      el("label", { class: "check-line" }, el("input", { type: "checkbox", name: prefix + "override", checked: item.alterarNutrientes,
        onChange: (event) => { item.alterarNutrientes = event.target.checked; m.changed(); } }),
      item.id ? "Substituir composição manual por 100 g" : "Informar nutrientes manuais por 100 g"),
      item.alterarNutrientes ? renderManualNutrients(m, item, prefix) :
        el("small", { class: "muted" }, item.id ? "A composição histórica será preservada." : "Opcional. Valores ausentes permanecem desconhecidos.")));
  }
  return el("section", { class: "editor-item", "aria-label": "Item " + (index + 1) },
    el("div", { class: "editor-item-header" }, el("h3", {}, "Item " + (index + 1)),
      button("Remover", () => { draft.itens = draft.itens.filter((value) => value.key !== item.key); m.changed(); },
        { class: "button quiet", disabled: draft.itens.length === 1, "aria-label": "Remover item " + (index + 1) })),
    item.detectado ? el("div", { class: "item-evidence" }, "Detectado: " + item.detectado.nome,
      "Confiança: " + percent(item.detectado.confianca), item.detectado.preparo || "Preparo não informado") : null, itemFields);
}
export function renderManualNutrients(m, item, prefix) {
  return el("div", {}, item.id ? el("p", { class: "notice warning" }, "Esta seleção substituirá a base histórica manual. Todos como “Não informado” removem essa composição.") : null,
    el("div", { class: "nutrient-inputs" }, NUTRIENTES.map(({ codigo, nome, unidade }) => {
      const nutrient = item.nutrientes[codigo], name = prefix + codigo;
      const select = el("select", { name: name + "-type", "aria-label": nome + ": tipo de informação", onChange: (event) => {
        nutrient.tipo = event.target.value; m.changed();
      } }, [["", "Não informado"], ["valor", "Valor"], ["tr", "Traço"]].map(([value, label]) =>
        el("option", { value, selected: nutrient.tipo === value }, label)));
      const value = el("input", { name: name + "-value", type: "number", value: nutrient.tipo === "valor" ? nutrient.quantidade : "",
        min: 0, max: 1000000, step: .000001, required: nutrient.tipo === "valor", disabled: nutrient.tipo !== "valor",
        "aria-label": nome + " em " + unidade + " por 100 g", onInput: (event) => { nutrient.quantidade = event.target.value; } });
      return el("div", { class: "nutrient-input" }, el("label", { htmlFor: name + "-select" }, nome + " (" + unidade + "/100 g)"),
        el("div", {}, Object.assign(select, { id: name + "-select" }), value));
    })));
}
