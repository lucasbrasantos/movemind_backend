// A API e o playground compartilham a origem. O calculo preserva um eventual PathBase.
// Para outra origem, ajustar tambem CSP/CORS no servidor; nunca inserir credenciais aqui.
export const API_BASE_URL = new URL("../", import.meta.url).href;
export const HISTORY_LIMIT = 100;
export const AUTOMATIC_HISTORY_LIMIT = 40;
export const POLL_INTERVAL_MS = 2000;
export const REVIEW_POLL_INTERVAL_MS = 15000;
