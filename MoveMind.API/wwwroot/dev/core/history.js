import { HISTORY_LIMIT, AUTOMATIC_HISTORY_LIMIT } from "../config.js";
import { redact } from "./redact.js";

export class RequestHistory {
  entries = [];
  pending = new Map();
  listeners = new Set();
  begin(entry) { this.pending.set(entry.id, redact(entry)); this.notify(); }
  finish(id, entry = null) {
    this.pending.delete(id);
    if (entry) this.add(entry); else this.notify();
  }
  add(entry) {
    // O historico nunca retém o corpo original com credenciais.
    this.entries.unshift(redact(entry));
    this.entries = this.entries.filter((item, index, all) => {
      const count = all.slice(0, index + 1).filter((previous) => previous.automatic === item.automatic).length;
      return count <= (item.automatic ? AUTOMATIC_HISTORY_LIMIT : HISTORY_LIMIT);
    });
    this.notify();
  }
  clear() { this.entries = []; this.pending.clear(); this.notify(); }
  subscribe(listener) { this.listeners.add(listener); return () => this.listeners.delete(listener); }
  notify() { this.listeners.forEach((listener) => listener(this.entries)); }
}
