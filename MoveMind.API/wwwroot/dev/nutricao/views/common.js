import { el, badge, table, button, empty, panel } from "../../core/dom.js";
import { number, quantity, technicalDate, civilDate, percent } from "../../core/format.js";
import { stateTone, ESTADOS, foodDescription, foodResolution } from "../model.js";

export const pageHeading = (title, description, actions = []) => el("header", { class: "page-heading" },
  el("div", {}, el("h1", {}, title), el("p", {}, description)), el("div", { class: "actions" }, actions));
export const keyValues = (entries) => el("dl", { class: "key-values" },
  entries.flatMap(([label, value]) => [el("dt", {}, label), el("dd", {}, value ?? "—")]));
export function nutrientTable(nutrients, consumed = false) {
  if (!nutrients?.length) return empty("Sem composição informada", "Os valores nutricionais não foram fornecidos. Isso não equivale a zero.");
  return table(["Nutriente", consumed ? "Consumido" : "Por 100 g", "Unidade", "Fonte"], nutrients.map((item) => [
    item.nome || item.codigo, item.possuiTrace ? badge("Traço", "warning") : number(consumed ? item.quantidade : item.quantidadePor100g),
    item.unidade, item.fonte || "—"
  ]));
}
export function totals(totais, complete) {
  if (!totais?.length) return empty("Sem totais", "Execute uma prévia ou consulte uma refeição para ver os valores retornados pelo servidor.");
  return el("div", {},
    el("div", { class: "panel-body" }, badge(complete ? "Composição completa" : "Totais parciais", complete ? "success" : "warning")),
    table(["Nutriente", "Quantidade", "Cobertura"], totais.map((total) => [
      el("div", {}, total.nome, total.possuiTrace ? el("div", {}, badge("Inclui traço", "warning")) : null),
      quantity(total.quantidade, total.unidade),
      el("div", {}, badge(total.completo ? "Completo" : "Parcial", total.completo ? "success" : "warning"),
        el("small", { class: "muted" }, " " + total.itensComInformacao + "/" + total.totalItens + " itens"))
    ])));
}
export function mealDetails(meal) {
  return el("div", {},
    el("div", { class: "panel-body" }, keyValues([
      ["ID", el("span", { class: "mono" }, String(meal.id))], ["Descrição", meal.descricao],
      ["Data civil de Brasília", civilDate(meal.dataHoraRegistro)], ["Categoria", meal.categoria],
      ["Origem", meal.origemRegistroNome], ["Observações", meal.observacoes],
      ["Versão", el("span", { class: "mono" }, meal.versao)], ["UUID", el("span", { class: "mono" }, meal.idRequisicao || "—")]
    ])),
    totals(meal.totais, meal.totaisCompletos),
    ...meal.itens.map((item) => el("details", {},
      el("summary", {}, item.descricao + " · " + quantity(item.gramas, "g") + " · " + item.fonteDados),
      nutrientTable(item.nutrientes, true))));
}
export function workflow(analysis, observed, bare = false) {
  const steps = [1, 2, 3, 4, 5];
  const content = el("div", {}, el("ol", { class: "workflow", "aria-label": "Etapas da análise" }, steps.map((state, index) => el("li", {
      class: (analysis?.estado === state ? "current " : "") + (observed.has(state) ? "observed" : ""),
      "aria-current": analysis?.estado === state ? "step" : null
    }, el("span", { class: "step-dot", "aria-hidden": "true" }, String(index + 1)), ESTADOS[state]))),
    el("p", { class: "workflow-footnote" }, analysis ? [
      badge(analysis.estadoNome, stateTone(analysis.estado)),
      " · Somente os estados consultados são marcados como observados."
    ] : "Envie uma foto ou consulte uma análise para acompanhar as etapas."));
  return bare ? el("section", { class: "data-section" }, el("h3", {}, "Workflow"), content) : panel("Workflow", content);
}
export function analysisDetails(analysis, observed, details = new Map()) {
  return el("div", { class: "page-stack" },
    workflow(analysis, observed, true),
    el("section", { class: "data-section" }, el("h3", {}, "Dados da análise"), keyValues([
      ["ID / UUID", el("span", { class: "mono" }, "#" + analysis.id + " / " + (analysis.idRequisicao || "—"))],
      ["Estado", badge(analysis.estadoNome, stateTone(analysis.estado))],
      ["Implementação", analysis.versaoImplementacao || (analysis.versaoFluxo === 2 ? "2.0" : "1.0")],
      ["Etapas executadas", analysis.etapasExecutadas?.join(" → ") || "Sem diagnóstico de etapas neste registro"],
      ["Criada", technicalDate(analysis.criadaEmUtc)], ["Iniciada", technicalDate(analysis.iniciadaEmUtc)],
      ["Finalizada", technicalDate(analysis.finalizadaEmUtc)], ["Expiração", technicalDate(analysis.expiraEmUtc)],
      ["Refeição", analysis.registroRefeicaoId ? "#" + analysis.registroRefeicaoId : "Ainda não confirmada"],
      ["Código de falha", analysis.codigoFalha], ["Pode reprocessar", analysis.podeReprocessar ? "Sim" : "Não"]
    ])),
    analysis.falha ? el("section", { class: "notice warning", role: "status" },
      el("strong", {}, analysis.falha.mensagem),
      el("p", {}, analysis.falha.acaoRecomendada),
      keyValues([
        ["Modelo", analysis.falha.modelo || analysis.modeloIA],
        ["HTTP do Gemini", analysis.falha.statusHttpProvedor],
        ["Código do provedor", analysis.falha.codigoProvedor],
        ["Nova tentativa após", technicalDate(analysis.falha.tentarNovamenteEmUtc)]
      ])) : null,
    analysis.avisos?.length ? el("div", { class: "notice warning" }, analysis.avisos.map((message) => el("p", {}, message))) : null,
    el("section", { class: "data-section" }, el("h3", {}, "Alimentos identificados"), analysis.alimentos?.length ? el("div", { class: "detected-list" }, analysis.alimentos.map((food) =>
      el("div", { class: "detected-row" }, el("strong", {}, food.nome),
        el("p", {}, foodResolution(food)),
        analysis.versaoImplementacao === "2.1" ? keyValues([
          ["Alimento base / forma", [food.alimentoBase, food.forma].filter(Boolean).join(" / ")],
          ["Ingredientes visíveis", food.ingredientesVisiveis?.join(", ")],
          ["Motivo", food.codigoMotivo], ["Estimativa solicitada", food.estimativaSolicitada ? "Sim" : "Não"],
          ["Estimativa concluída", food.estimativaConcluida ? "Sim" : "Não"], ["Diagnóstico da estimativa", food.motivoEstimativa]
        ]) : null,
        el("p", { class: "muted" }, (food.preparo || "Preparo não informado") + " · " + quantity(food.gramasEstimados, "g") + " estimados · confiança " + percent(food.confianca)),
        food.alimentoPrincipal || food.sugestoes?.length ? table(["Candidato TBCA", "ID", "Correspondência"], (food.alimentoPrincipal ? [food.alimentoPrincipal] : food.sugestoes).map((candidate) => [
          foodDescription(details.get(candidate.id) || candidate), String(candidate.id), badge(candidate.correspondenciaExata ? "Nome exato" : "Sugestão", candidate.correspondenciaExata ? "success" : "neutral")
        ])) : null)))
      : empty("Nenhum alimento retornado", "Se a análise terminou, você pode montar a refeição manualmente.")));
}
export function pagination(result, onPage) {
  return el("div", { class: "pagination" },
    el("span", { class: "muted" }, result.totalItens + " resultados · página " + result.pagina + " de " + Math.max(1, result.totalPaginas)),
    el("div", { class: "actions" },
      button("Anterior", () => onPage(result.pagina - 1), { disabled: result.pagina <= 1 }),
      button("Próxima", () => onPage(result.pagina + 1), { disabled: result.pagina >= result.totalPaginas })));
}
