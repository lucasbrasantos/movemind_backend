const numberFormat = new Intl.NumberFormat("pt-BR", { maximumFractionDigits: 6 });
const brParts = (date) => new Intl.DateTimeFormat("en-CA", {
  timeZone: "America/Sao_Paulo", year: "numeric", month: "2-digit", day: "2-digit",
  hour: "2-digit", minute: "2-digit", second: "2-digit", hourCycle: "h23"
}).formatToParts(date).reduce((parts, part) => ({ ...parts, [part.type]: part.value }), {});

export function civilNow(date = new Date()) {
  const p = brParts(date);
  return p.year + "-" + p.month + "-" + p.day + "T" + p.hour + ":" + p.minute + ":" + p.second;
}
export const civilToday = () => civilNow().slice(0, 10);
export const number = (value) => value === null || value === undefined ? "—" : numberFormat.format(value);
export const percent = (value) => value === null || value === undefined ? "Não informada" : number(value * 100) + "%";
export const quantity = (value, unit = "") => number(value) + (unit ? " " + unit : "");
export function technicalDate(value) {
  if (!value) return "—";
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : new Intl.DateTimeFormat("pt-BR", {
    timeZone: "America/Sao_Paulo", dateStyle: "short", timeStyle: "medium"
  }).format(date);
}
export function civilDate(value) {
  if (!value) return "—";
  // Datas civis do dominio nao sao instantes na timezone do navegador.
  const match = /^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2})(?::(\d{2}))?)?/.exec(value);
  return match ? match[3] + "/" + match[2] + "/" + match[1] +
    (match[4] ? " " + match[4] + ":" + match[5] + ":" + (match[6] || "00") : "") : value;
}
export function numeric(value) {
  if (value === "" || value === null || value === undefined) return null;
  const parsed = Number(String(value).replace(",", "."));
  return Number.isFinite(parsed) ? parsed : null;
}
export const json = (value) => JSON.stringify(value, null, 2);
export const uuid = () => crypto.randomUUID();
export const validUuid = (value) => /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value || "") &&
  value.toLowerCase() !== "00000000-0000-0000-0000-000000000000";
