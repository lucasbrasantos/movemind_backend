import { el, button, field, panel, table, empty } from "../../core/dom.js";
import { civilDate } from "../../core/format.js";
import { createDraft } from "../model.js";
import { dataViewer } from "../../shared/inspector.js";
import { pageHeading, mealDetails, pagination } from "./common.js";
import { renderEditor } from "./editor.js";
import { renderPhoto } from "./analysis.js";

export function renderMeals(m) {
  const filters = m.mealFilters;
  const filter = (label, key, type = "date") => field(label, el("input", { name: "meals-" + key, type, value: filters[key],
    maxLength: type === "text" ? 255 : undefined, onInput: (event) => { filters[key] = event.target.value; } }));
  const form = el("form", { class: "form-stack", onSubmit: (event) => {
    event.preventDefault(); m.shell.run(() => m.loadMeals(), "", { busyKey: "meals" });
  } }, el("div", { class: "form-grid" }, filter("Dia", "Data"), filter("Buscar descrição", "Busca", "text"),
    filter("Início do período", "Inicio"), filter("Fim do período", "Fim")),
    el("small", { class: "muted" }, "Preencher um período substitui o filtro por dia. Datas civis de Brasília."),
    el("div", { class: "actions" }, el("button", { type: "submit", class: "button" }, "Consultar histórico"),
      button("Limpar período", () => { filters.Inicio = ""; filters.Fim = ""; m.changed(); })));
  const result = m.mealsResult;
  const meal = m.selectedMeal;
  return el("div", { class: "page-stack" },
    pageHeading("Refeições", "Histórico pessoal com composição preservada. Apenas refeições confirmadas aparecem aqui.",
      [button("Atualizar", () => m.shell.run(() => m.refresh(), "", { busyKey: "refresh" })), button("Registro manual", () => m.newManual())]),
    panel("Buscar registros", el("div", { class: "panel-body" }, form)),
    panel("Histórico", result ? el("div", {},
      result.itens.length ? table(["Refeição", "Data · Brasília", "Origem", "Ações"], result.itens.map((value) => [
        el("div", {}, el("strong", {}, value.descricao), el("div", { class: "muted mono" }, "#" + value.id)),
        civilDate(value.dataHoraRegistro), value.origemRegistroNome,
        button("Detalhes", () => m.shell.run(() => m.openMeal(value.id), "", { busyKey: "meal" }))
      ])) : empty("Nenhum registro no filtro", "Ajuste a data ou confirme uma refeição."),
      pagination(result, (page) => m.shell.run(() => m.loadMeals(page), "", { busyKey: "meals" }))) :
      empty("Consulte seu histórico", "Use os filtros para carregar os registros.")),
    meal ? panel("Refeição #" + meal.id, el("div", {},
      el("div", { class: "panel-body actions" },
        button("Editar", () => { m.mealEdit = createDraft({ meal }); m.changed(); }, { disabled: m.busy.has("mutation") }),
        meal.possuiFoto ? button("Ver foto privada", () => m.shell.run(() => m.photoMeal(), "", { busyKey: "photo" })) : null,
        button("Excluir refeição", async () => {
          const confirmed = await m.shell.confirm("Excluir refeição #" + meal.id + "?", "O registro será excluído e a foto privada será removida pelo backend.", "Excluir refeição");
          if (confirmed) m.shell.run(async () => {
            await m.api.excluir(meal.id);
            m.selectedMeal = null; m.mealEdit = null; m.mealPhoto = null;
            if (m.draft.confirmed?.id === meal.id) m.draft = createDraft();
            m.changed();
          }, "Refeição excluída.", { refresh: true });
        }, { class: "button danger", "data-mutation": true, disabled: m.busy.has("mutation") })),
      m.mealPhoto ? el("div", { class: "panel-body" }, renderPhoto(m.mealPhoto, "Foto privada da refeição #" + meal.id)) : null,
      dataViewer(meal, () => mealDetails(meal), "meal"))) : null,
    m.mealEdit ? renderEditor(m, m.mealEdit) : null);
}
