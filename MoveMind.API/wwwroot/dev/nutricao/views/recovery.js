import { el, button, field, panel, empty, badge } from "../../core/dom.js";
import { technicalDate } from "../../core/format.js";
import { pageHeading } from "./common.js";

export function renderRecovery(module) {
  const kind = el("select", { name: "recovery-resource", onChange: (event) => { module.recoveryResource = event.target.value; } },
    el("option", { value: "analise", selected: module.recoveryResource === "analise" }, "Análise"),
    el("option", { value: "refeicao", selected: module.recoveryResource === "refeicao" }, "Refeição"));
  const identifier = el("input", { name: "recovery-id", value: module.recoveryIdentifier, required: true,
    placeholder: "ID ou UUID da requisição", onInput: (event) => { module.recoveryIdentifier = event.target.value.trim(); } });
  const receipts = module.receipts.entries;
  return el("div", { class: "page-stack" },
    pageHeading("Recuperar operação", "Consulte pelo ID ou UUID quando uma resposta se perder. Essa consulta não executa a IA nem cria uma refeição."),
    panel("Consulta direta", el("form", { class: "panel-body form-grid", onSubmit: (event) => {
      event.preventDefault(); module.shell.run(() => module.recover(module.recoveryResource, module.recoveryIdentifier), "Operação recuperada.", { busyKey: "recovery" });
    } }, field("Recurso", kind), field("Identificador", identifier),
      el("div", { class: "actions full-width" }, el("button", { type: "submit", class: "button primary" }, "Consultar operação")))),
    panel("UUIDs desta aba", receipts.length ? el("div", { class: "panel-body" }, receipts.map((entry) =>
      el("div", { class: "receipt" }, el("div", {}, badge(entry.resource, "info"),
        el("div", { class: "mono" }, entry.idRequisicao),
        el("small", { class: "muted" }, (entry.id ? "ID #" + entry.id + " · " : "") + technicalDate(entry.timestamp))),
        button("Consultar", () => module.shell.run(() => module.recover(entry.resource, entry.idRequisicao, entry.id), "Operação recuperada.", { busyKey: "recovery" })))))
      : empty("Nenhum UUID registrado nesta aba", "Os identificadores são guardados antes do envio, separados pelo usuário autenticado.")),
    el("div", { class: "notice" }, "O histórico HTTP fica em memória. Esta lista guarda somente IDs, UUIDs e horários no sessionStorage; não guarda tokens, fotos ou formulários."));
}
