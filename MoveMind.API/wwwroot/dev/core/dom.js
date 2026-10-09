let nextId = 0;
export function el(tag, attrs = {}, ...children) {
  const node = document.createElement(tag);
  for (const [key, value] of Object.entries(attrs)) {
    if (value === null || value === undefined || value === false) continue;
    if (key.startsWith("on") && typeof value === "function") node.addEventListener(key.slice(2).toLowerCase(), value);
    else if (key === "class") node.className = value;
    else if (key === "text") node.textContent = value;
    else if (key in node && !key.startsWith("aria") && key !== "role") node[key] = value;
    else node.setAttribute(key, value === true ? "" : String(value));
  }
  children.flat(Infinity).forEach((child) => {
    if (child === null || child === undefined || child === false) return;
    node.append(child instanceof Node ? child : document.createTextNode(String(child)));
  });
  return node;
}
export const button = (label, action, attrs = {}) => el("button", { type: "button", class: "button", onClick: action, ...attrs }, label);
export function field(label, input, help = "") {
  input.id ||= "field-" + ++nextId;
  const helpId = input.id + "-help";
  if (help) input.setAttribute("aria-describedby", helpId);
  return el("div", { class: "field" }, el("label", { htmlFor: input.id }, label), input,
    help ? el("small", { id: helpId, class: "muted" }, help) : null);
}
export const badge = (label, tone = "neutral") => el("span", { class: "badge badge-" + tone }, label);
export const empty = (title, description) => el("div", { class: "empty" }, el("h3", {}, title), el("p", { class: "muted" }, description));
export const panel = (title, content, actions = []) => el("section", { class: "panel" },
  el("header", { class: "panel-header" }, el("h2", {}, title), el("div", { class: "actions" }, actions)), content);
export function table(headers, rows) {
  return el("div", { class: "table-scroll", tabIndex: 0, "aria-label": "Tabela, rolagem horizontal quando necessária" },
    el("table", {}, el("thead", {}, el("tr", {}, headers.map((header) => el("th", { scope: "col" }, header)))),
      el("tbody", {}, rows.map((row) => el("tr", {}, row.map((cell) => el("td", {}, cell)))))));
}
export async function copy(value) {
  try { await navigator.clipboard.writeText(value); return true; }
  catch { return false; }
}
