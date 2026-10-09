import { el, button, panel, field, table, empty } from "../../core/dom.js";
import { dataViewer } from "../../shared/inspector.js";
import { pageHeading, nutrientTable, pagination, keyValues } from "./common.js";
import { foodDescription } from "../model.js";

export function renderCatalog(module) {
  const search = el("input", { type: "search", name: "catalog-search", value: module.catalogFilters.Busca,
    placeholder: "Ex.: arroz integral cozido", maxLength: 255, onInput: (event) => { module.catalogFilters.Busca = event.target.value; } });
  const rows = module.catalogResult?.itens.map((food) => [
    el("div", {}, el("strong", {}, foodDescription(food)), el("div", { class: "muted" }, food.categoria || "Sem categoria")),
    el("span", { class: "mono" }, "#" + food.id), food.fonte,
    el("div", { class: "actions" }, button("Composição", () => module.shell.run(() => module.showFood(food.id), "", { busyKey: "food" })),
      button("Usar", () => module.chooseFood(food)))
  ]);
  return el("div", { class: "page-stack" },
    pageHeading("Catálogo TBCA", "Busque equivalentes e confira a composição por 100 g antes de escolher.",
      [button("Atualizar", () => module.shell.run(() => module.loadCatalog(module.catalogFilters.Pagina), "", { busyKey: "catalog" }))]),
    panel("Buscar alimentos", el("div", {},
      el("form", { class: "filters", onSubmit: (event) => {
        event.preventDefault(); module.shell.run(() => module.loadCatalog(), "", { busyKey: "catalog" });
      } }, field("Busca por nome ou preparo", search), el("button", { type: "submit", class: "button primary" }, "Buscar")),
      rows?.length ? table(["Alimento", "ID", "Fonte", "Ações"], rows) : empty("Nenhum resultado carregado", "Busque pelo nome ou consulte o catálogo sem filtro."),
      module.catalogResult ? pagination(module.catalogResult, (page) => module.shell.run(() => module.loadCatalog(page), "", { busyKey: "catalog" })) : null)),
    module.catalogDetail ? panel(module.catalogDetail.nome, dataViewer(module.catalogDetail, () => el("div", {},
      el("div", { class: "panel-body" }, keyValues([
        ["ID", "#" + module.catalogDetail.id], ["Descrição / preparo", module.catalogDetail.descricao],
        ["Categoria", module.catalogDetail.categoria], ["Fonte", module.catalogDetail.fonte],
        ["Base", module.catalogDetail.baseQuantidade + " " + module.catalogDetail.baseUnidade]
      ])), nutrientTable(module.catalogDetail.nutrientes)), "catalog"),
      [button("Usar na refeição", () => module.chooseFood(module.catalogDetail), { class: "button primary" })]) : null);
}
