// Apenas UUIDs/IDs e horários; tokens, fotos e formulários nunca são persistidos.
export class OperationReceipts {
  constructor(storage) {
    try { this.storage = storage || globalThis.sessionStorage; } catch { this.storage = null; }
    this.owner = ""; this.entries = [];
  }
  activate(owner) {
    this.owner = owner;
    try { this.entries = owner ? JSON.parse(this.storage.getItem(this.key) || "[]") : []; }
    catch { this.entries = []; }
    if (!Array.isArray(this.entries)) this.entries = [];
    this.entries = this.entries.filter((entry) => entry && ["analise", "refeicao", "reprocessamento"].includes(entry.resource) &&
      typeof entry.idRequisicao === "string" && typeof entry.timestamp === "string").slice(0, 20);
  }
  get key() { return "movemind.playground.receipts." + this.owner; }
  track(resource, idRequisicao, id = null) {
    if (!this.owner) return;
    const existing = this.entries.find((entry) => entry.resource === resource && entry.idRequisicao === idRequisicao);
    if (existing) existing.id = id ?? existing.id;
    else this.entries.unshift({ resource, idRequisicao, id, timestamp: new Date().toISOString() });
    this.entries = this.entries.slice(0, 20);
    try { this.storage.setItem(this.key, JSON.stringify(this.entries)); } catch { /* Continua em memória se o navegador bloquear storage. */ }
  }
}
