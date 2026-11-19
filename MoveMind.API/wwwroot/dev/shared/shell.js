import { el, button, badge } from "../core/dom.js";
import { ApiError, StaleSessionError } from "../core/api-client.js";
import { HttpInspector } from "./inspector.js";
import { ActivityPanel } from "./activity.js";

const paths = {
  overview: "M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z",
  analysis: "M4 5h4l2-2h4l2 2h4v15H4z M8 12a4 4 0 1 0 8 0a4 4 0 1 0-8 0",
  catalog: "M4 3h16v18H4z M8 7h8 M8 11h8 M8 15h5",
  meals: "M5 3v7 M9 3v7 M5 7h4 M7 10v11 M17 3v18 M17 3c-5 4-5 8 0 8",
  recovery: "M4 11a8 8 0 1 1 2 7 M4 4v7h7 M12 7v5l3 2"
};
export class PlaygroundShell {
  constructor({ client, session, history, module }) {
    this.client = client; this.session = session; this.history = history; this.module = module;
    this.main = document.getElementById("main");
    this.dialog = document.getElementById("session-dialog");
    this.inspector = new HttpInspector(document.getElementById("inspector"), history);
    this.activity = new ActivityPanel(document.getElementById("activity"), history, (id) => {
      document.getElementById("workspace").classList.remove("inspector-hidden");
      const toggle = document.getElementById("inspector-toggle");
      toggle.textContent = "Ocultar inspetor HTTP"; toggle.setAttribute("aria-expanded", "true");
      this.inspector.select(id);
    });
    document.getElementById("api-origin").textContent = new URL(client.baseUrl).host;
    this.setupSessionDialog();
    document.querySelector(".skip-link").addEventListener("click", (event) => { event.preventDefault(); this.main.focus(); });
    document.getElementById("inspector-toggle").addEventListener("click", (event) => {
      const hidden = document.getElementById("workspace").classList.toggle("inspector-hidden");
      event.target.textContent = hidden ? "Mostrar inspetor HTTP" : "Ocultar inspetor HTTP";
      event.target.setAttribute("aria-expanded", String(!hidden));
    });
    session.subscribe((user, reason) => {
      if (this.confirmResolve) this.resolveConfirmation(false);
      this.activity.reset();
      this.module.reset();
      this.renderSession();
      this.render();
      if (reason) this.notify(reason, "error");
      if (user) this.module.refresh().catch((error) => this.notify("Sessão conectada; a consulta inicial falhou: " + error.message, "error"));
    });
    this.renderSession();
    window.addEventListener("hashchange", () => this.render());
    this.render();
  }
  get section() {
    const id = location.hash.slice(1);
    return this.module.sections.some((section) => section.id === id) ? id : "overview";
  }
  renderSession() {
    document.getElementById("session-controls").replaceChildren(
      this.session.connected ? el("span", { class: "session-name" }, this.session.user.email, badge("Conectado", "success")) : badge("Sem sessão", "neutral"),
      button(this.session.connected ? "Desconectar" : "Conectar", () => this.session.connected ? this.session.end() : this.dialog.showModal(), { class: "button" }));
  }
  render() {
    const active = document.activeElement;
    const focusName = this.main.contains(active) ? active.name : null;
    const focusButton = this.main.contains(active) && active.tagName === "BUTTON" ? active.getAttribute("aria-label") || active.textContent : null;
    const selection = active?.selectionStart != null ? [active.selectionStart, active.selectionEnd] : null;
    const nav = document.getElementById("navigation");
    nav.replaceChildren(...this.module.sections.map((section) => {
      const icon = document.createElementNS("http://www.w3.org/2000/svg", "svg");
      icon.setAttribute("viewBox", "0 0 24 24"); icon.setAttribute("aria-hidden", "true");
      const path = document.createElementNS("http://www.w3.org/2000/svg", "path");
      path.setAttribute("d", paths[section.id] || paths.overview); path.setAttribute("fill", "none");
      path.setAttribute("stroke", "currentColor"); path.setAttribute("stroke-width", "1.5");
      path.setAttribute("stroke-linejoin", "round"); path.setAttribute("stroke-linecap", "round"); icon.append(path);
      return button("", () => this.navigate(section.id), {
        class: "nav-button" + (this.section === section.id ? " active" : ""),
        "aria-current": this.section === section.id ? "page" : null
      }).appendChild(icon).parentElement;
    }));
    Array.from(nav.children).forEach((node, index) => node.append(document.createTextNode(this.module.sections[index].label)));
    this.main.replaceChildren(this.module.render(this.section));
    this.main.setAttribute("aria-busy", String(this.module.busy.size > 0));
    this.activity.setBusy(this.module.busy.size);
    if (focusName) {
      const next = Array.from(this.main.querySelectorAll("[name]")).find((node) => node.name === focusName);
      next?.focus({ preventScroll: true });
      if (selection && next?.setSelectionRange && !["number", "date", "datetime-local"].includes(next.type))
        next.setSelectionRange(...selection);
    }
    if (focusButton) {
      const next = Array.from(this.main.querySelectorAll("button")).find((node) => (node.getAttribute("aria-label") || node.textContent) === focusButton);
      if (next && !next.disabled) next.focus({ preventScroll: true });
      else this.main.focus({ preventScroll: true });
    }
  }
  navigate(section) {
    if (this.section === section) this.render();
    else location.hash = section;
    if (this.session.connected && section === "catalog" && !this.module.catalogResult)
      this.run(() => this.module.loadCatalog(), "", { busyKey: "catalog" });
    if (this.session.connected && section === "meals" && !this.module.mealsResult)
      this.run(() => this.module.loadMeals(), "", { busyKey: "meals" });
  }
  notify(message, tone = "info") {
    this.activity.notify(message, tone);
  }
  async run(action, success = "", { refresh = false, busyKey = "mutation" } = {}) {
    if (!this.session.connected) { this.dialog.showModal(); return null; }
    if (this.module.busy.has(busyKey)) return null;
    const generation = this.client.generation;
    this.module.busy.add(busyKey);
    this.main.setAttribute("aria-busy", "true");
    this.activity.setBusy(this.module.busy.size);
    if (busyKey === "mutation") this.render();
    try {
      const result = await action();
      if (generation !== this.client.generation) return null;
      if (success) this.notify(success, "success");
      if (refresh) {
        try { await this.module.refresh(); }
        catch { this.notify(success + " A gravação foi confirmada; a atualização dos dados falhou. Use Atualizar para consultar novamente.", "info"); }
      }
      return result;
    } catch (error) {
      if (error instanceof StaleSessionError || generation !== this.client.generation) return null;
      this.notify(error instanceof ApiError ? (error.status ? "HTTP " + error.status + ": " : "") + error.message : error.message, "error");
      const entry = this.history.entries[0];
      if (entry) this.inspector.select(entry.id);
      return null;
    } finally {
      if (generation === this.client.generation) {
        this.module.busy.delete(busyKey);
        this.main.setAttribute("aria-busy", String(this.module.busy.size > 0));
        this.activity.setBusy(this.module.busy.size);
        this.render();
      }
    }
  }
  setupSessionDialog() {
    const error = document.getElementById("session-error");
    const login = document.getElementById("login-form"), token = document.getElementById("token-form");
    const setTab = (useToken) => {
      login.hidden = useToken; token.hidden = !useToken; error.hidden = true;
      document.getElementById("login-tab").classList.toggle("active", !useToken);
      document.getElementById("token-tab").classList.toggle("active", useToken);
      document.getElementById("login-tab").setAttribute("aria-pressed", String(!useToken));
      document.getElementById("token-tab").setAttribute("aria-pressed", String(useToken));
    };
    document.getElementById("login-tab").addEventListener("click", () => setTab(false));
    document.getElementById("token-tab").addEventListener("click", () => setTab(true));
    document.getElementById("session-close").addEventListener("click", () => this.dialog.close());
    const submit = async (event, connect) => {
      event.preventDefault(); error.hidden = true;
      const buttons = this.dialog.querySelectorAll("button[type=submit]");
      buttons.forEach((node) => { node.disabled = true; });
      try { await connect(); this.dialog.close(); login.reset(); token.reset(); }
      catch (failure) { error.textContent = failure.message; error.hidden = false; }
      finally { buttons.forEach((node) => { node.disabled = false; }); document.getElementById("login-password").value = ""; document.getElementById("login-token").value = ""; }
    };
    login.addEventListener("submit", (event) => submit(event, () => this.session.login(document.getElementById("login-email").value, document.getElementById("login-password").value)));
    token.addEventListener("submit", (event) => submit(event, () => this.session.connect(document.getElementById("login-token").value)));
    const confirm = document.getElementById("confirm-dialog");
    document.getElementById("confirm-no").addEventListener("click", () => this.resolveConfirmation(false));
    document.getElementById("confirm-yes").addEventListener("click", () => this.resolveConfirmation(true));
    confirm.addEventListener("cancel", (event) => { event.preventDefault(); this.resolveConfirmation(false); });
  }
  confirm(title, description, actionLabel) {
    if (this.confirmResolve) this.resolveConfirmation(false);
    document.getElementById("confirm-title").textContent = title;
    document.getElementById("confirm-description").textContent = description;
    document.getElementById("confirm-yes").textContent = actionLabel;
    document.getElementById("confirm-dialog").showModal();
    return new Promise((resolve) => { this.confirmResolve = resolve; });
  }
  resolveConfirmation(value) {
    document.getElementById("confirm-dialog").close();
    const resolve = this.confirmResolve; this.confirmResolve = null; resolve?.(value);
  }
}
