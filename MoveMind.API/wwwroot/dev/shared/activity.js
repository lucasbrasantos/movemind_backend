import { el, button, badge } from "../core/dom.js";
import { technicalDate } from "../core/format.js";
import { icon } from "./icons.js";

export function requestFailed(entry) {
  return !entry.status || entry.status >= 400 || entry.response?.body?.isRequestSuccessful === false || !!entry.error;
}
export function requestLabel(entry) {
  const path = entry.endpoint.split("?")[0];
  if (path.endsWith("/previa")) return "Calcular prévia nutricional";
  if (path.endsWith("/reprocessar")) return "Reprocessar foto";
  if (path.endsWith("/foto")) return "Consultar foto privada";
  if (path.includes("/analises")) return entry.method === "POST" ? "Enviar foto para análise" : entry.method === "DELETE" ? "Cancelar análise" : "Consultar análise";
  if (path.includes("/alimentos")) return /\/alimentos\/\d+$/.test(path) ? "Consultar composição do alimento" : "Buscar alimentos";
  if (path.endsWith("/resumo-diario")) return "Consultar resumo do dia";
  if (path.includes("/refeicoes")) return { POST: "Confirmar refeição", PUT: "Editar refeição", DELETE: "Excluir refeição" }[entry.method] || "Consultar refeições";
  if (path.includes("/auth")) return "Consultar sessão";
  return entry.method + " " + path;
}

export class ActivityPanel {
  constructor(root, history, inspect) {
    this.root = root; this.history = history; this.inspect = inspect;
    this.expanded = false; this.closed = false; this.showAutomatic = false; this.busy = 0; this.notices = [];
    this.live = el("div", { class: "sr-only", role: "status", "aria-live": "polite", "aria-atomic": "true" });
    history.subscribe(() => this.render()); this.render();
  }
  reset() { this.notices = []; this.busy = 0; this.live.textContent = ""; this.render(); }
  setBusy(value) { this.busy = value; this.render(); }
  notify(message, tone) {
    this.notices.unshift({ id: crypto.randomUUID(), message, tone, timestamp: new Date().toISOString() });
    this.notices = this.notices.slice(0, 5);
    this.live.textContent = message; this.render();
  }
  render() {
    const focused = this.root.contains(document.activeElement);
    const focus = focused ? document.activeElement.getAttribute("data-activity-control") || document.activeElement.getAttribute("aria-label") : null;
    const entries = this.history.entries.filter((entry) => this.showAutomatic || !entry.automatic);
    const pending = [...this.history.pending.values()].filter((entry) => this.showAutomatic || !entry.automatic);
    const count = this.history.pending.size || this.busy;
    const latest = this.notices[0];
    this.root.className = "activity-panel" + (this.closed ? " closed" : "") + (this.expanded ? " expanded" : "");
    if (this.closed) {
      const open = button("", () => { this.closed = false; this.render(); }, { class: "button activity-launcher", "aria-label": "Abrir painel de status e avisos", "data-activity-control": "open" });
      open.append(icon("activity"), "Status");
      if (count) open.append(badge(count + " em andamento", "info"));
      this.root.replaceChildren(this.live, open);
    } else {
      const toggle = button("", () => { this.expanded = !this.expanded; this.render(); }, {
        class: "button quiet icon-button", "aria-label": this.expanded ? "Recolher painel de status" : "Expandir painel de status",
        "aria-expanded": String(this.expanded), "aria-controls": "activity-details", "data-activity-control": "toggle"
      });
      toggle.append(icon(this.expanded ? "down" : "up"));
      const close = button("", () => { this.closed = true; this.render(); }, { class: "button quiet icon-button", "aria-label": "Fechar painel de status", "data-activity-control": "close" });
      close.append(icon("close"));
      const header = el("header", { class: "activity-header" },
        el("div", {}, el("h2", {}, "Status e avisos"), el("small", { class: "muted" }, count ? count + " requisição(ões) em andamento" : "Nenhuma requisição em andamento")), toggle, close);
      const notice = latest ? el("div", { class: "activity-notice " + latest.tone }, el("p", {}, latest.message),
        this.expanded ? button("Dispensar aviso", () => { this.notices = this.notices.filter((value) => value.id !== latest.id); this.render(); },
          { class: "button quiet", "aria-label": "Dispensar aviso atual" }) : null) : null;
      const latestRequest = !latest && entries[0] ? this.renderEntry(entries[0]) : null;
      const details = el("div", { id: "activity-details", class: "activity-details", hidden: !this.expanded },
        el("label", { class: "check-line" }, el("input", { type: "checkbox", checked: this.showAutomatic,
          "aria-label": "Incluir consultas automáticas no painel de status", onChange: (event) => { this.showAutomatic = event.target.checked; this.render(); } }), "Incluir consultas automáticas"),
        this.notices.length > 1 ? el("details", { class: "activity-previous" }, el("summary", {}, "Avisos anteriores"),
          ...this.notices.slice(1).map((value) => el("p", {}, value.message))) : null,
        el("div", { class: "activity-requests" },
          ...pending.map((entry) => el("div", { class: "activity-request" }, el("strong", {}, requestLabel(entry)), badge("Em andamento", "info"))),
          ...entries.slice(0, 8).map((entry) => this.renderEntry(entry))),
        !pending.length && !entries.length ? el("p", { class: "muted" }, "O status de cada requisição aparecerá aqui.") : null);
      this.root.replaceChildren(this.live, header, notice || latestRequest || el("p", { class: "activity-empty muted" }, "Avisos e requisições ficam disponíveis mesmo ao rolar a página."), details);
    }
    if (focus) {
      const target = Array.from(this.root.querySelectorAll("[aria-label]")).find((node) =>
        node.getAttribute("data-activity-control") === focus || node.getAttribute("aria-label") === focus);
      (target || this.root.querySelector("button"))?.focus({ preventScroll: true });
    }
  }
  renderEntry(entry) {
    const failed = requestFailed(entry);
    return el("div", { class: "activity-request" },
      el("div", { class: "row-between" }, button(requestLabel(entry), () => this.inspect(entry.id), { class: "activity-request-link" }),
        badge(entry.status ? "HTTP " + entry.status : "Sem resposta", failed ? "danger" : "success")),
      el("p", { class: failed ? "activity-error" : "muted" }, entry.error || entry.response?.body?.errorMessage ||
        (failed ? "A API não confirmou a operação." : "Concluída em " + entry.durationMs + " ms.")),
      el("small", { class: "muted" }, technicalDate(entry.timestamp)));
  }
}
