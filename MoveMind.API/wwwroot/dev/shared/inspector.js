import { el, button, badge, empty, copy, table } from "../core/dom.js";
import { json, technicalDate } from "../core/format.js";
import { redact } from "../core/redact.js";

const viewModes = new Map();
export function dataViewer(data, formatted, key = null) {
  const content = el("div");
  const formattedButton = button("Formatado", () => select(false), { class: "segment active", "aria-pressed": "true" });
  const rawButton = button("JSON", () => select(true), { class: "segment", "aria-pressed": "false" });
  function select(raw) {
    if (key) viewModes.set(key, raw);
    formattedButton.classList.toggle("active", !raw);
    rawButton.classList.toggle("active", raw);
    formattedButton.setAttribute("aria-pressed", String(!raw));
    rawButton.setAttribute("aria-pressed", String(raw));
    content.replaceChildren(raw ? el("pre", { class: "json-view", tabIndex: 0 }, json(redact(data))) : formatted());
  }
  select(key ? viewModes.get(key) || false : false);
  return el("div", { class: "data-viewer" }, el("div", { class: "segments" }, formattedButton, rawButton), content);
}
export class HttpInspector {
  selectedId = null;
  showAutomatic = false;
  constructor(root, history) {
    this.root = root; this.history = history;
    history.subscribe(() => this.render());
    this.render();
  }
  select(id) { this.selectedId = id; this.render(); }
  render() {
    const entries = this.history.entries.filter((entry) => this.showAutomatic || !entry.automatic);
    const selected = this.history.entries.find((entry) => entry.id === this.selectedId) || entries[0];
    const auto = el("input", { type: "checkbox", checked: this.showAutomatic, onChange: (event) => {
      this.showAutomatic = event.target.checked; this.render();
    } });
    const header = el("header", { class: "panel-header" }, el("h2", {}, "Inspetor HTTP"),
      button("Limpar", () => { this.history.clear(); this.selectedId = null; }, { class: "button quiet" }));
    const details = selected ? el("div", { class: "http-details" },
      el("div", { class: "http-summary" }, badge(selected.method, "info"),
        badge(selected.status ? "HTTP " + selected.status : "Sem resposta", selected.status >= 400 || !selected.status ? "danger" : "success"),
        el("span", { class: "mono muted" }, selected.durationMs + " ms")),
      el("p", { class: "endpoint" }, selected.endpoint),
      el("small", { class: "muted" }, technicalDate(selected.timestamp)),
      selected.error ? el("p", { class: "inline-error", role: "alert" }, selected.error) : null,
      this.jsonSection("Request", selected.request),
      this.jsonSection("Response", selected.response)
    ) : empty("Nenhuma requisição", "Os requests e as respostas aparecerão aqui quando você usar a API.");
    const rows = entries.slice(0, 100).map((entry) => [
      button(entry.method + " " + entry.endpoint, () => this.select(entry.id), {
        class: "request-link" + (selected?.id === entry.id ? " selected" : ""), title: technicalDate(entry.timestamp)
      }), String(entry.status || "—"), entry.durationMs + " ms"
    ]);
    this.root.replaceChildren(header,
      el("label", { class: "check-line" }, auto, "Incluir consultas automáticas"),
      details, el("details", { class: "request-list", open: true },
        el("summary", {}, "Histórico da sessão (" + entries.length + ")"),
        rows.length ? table(["Operação", "Status", "Tempo"], rows) : el("p", { class: "muted" }, "Histórico vazio.")),
      el("small", { class: "muted inspector-note" }, "Credenciais e URLs assinadas ficam ocultadas. Histórico limitado e local à sessão."));
  }
  jsonSection(title, value) {
    const feedback = el("small", { class: "muted", role: "status" });
    return el("section", { class: "http-json" },
      el("div", { class: "row-between" }, el("h3", {}, title),
        button("Copiar", async () => { feedback.textContent = await copy(json(value)) ? "Copiado." : "Selecione o JSON para copiar."; }, { class: "button quiet" })),
      feedback, el("pre", { class: "json-view", tabIndex: 0 }, json(value)));
  }
}
