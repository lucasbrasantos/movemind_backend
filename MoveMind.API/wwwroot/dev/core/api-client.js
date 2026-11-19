import { API_BASE_URL } from "../config.js";
import { requestBody, redact } from "./redact.js";

export class ApiError extends Error {
  constructor(message, details = {}) { super(message); this.name = "ApiError"; Object.assign(this, details); }
}
export class StaleSessionError extends Error {
  constructor() { super("Resposta de uma sessão anterior descartada."); this.name = "StaleSessionError"; }
}
export class ApiClient {
  token = "";
  generation = 0;
  controllers = new Set();
  onUnauthorized = () => {};
  constructor(history, baseUrl = API_BASE_URL, fetchImpl = globalThis.fetch.bind(globalThis)) {
    this.history = history;
    this.baseUrl = baseUrl.endsWith("/") ? baseUrl : baseUrl + "/";
    this.fetchImpl = fetchImpl;
  }
  setToken(token) {
    this.token = token;
    this.generation++;
    this.controllers.forEach((controller) => controller.abort());
    this.controllers.clear();
  }
  async request(path, options = {}) {
    const method = options.method || "GET";
    const generation = this.generation;
    const requestId = crypto.randomUUID();
    const controller = new AbortController();
    const started = performance.now();
    const url = new URL(path.replace(/^\//, ""), this.baseUrl).href;
    const headers = { Accept: "application/json" };
    const token = options.auth === false ? "" : this.token;
    if (options.auth !== false && !token) throw new ApiError("Conecte uma sessão antes de consultar a API.", { status: 401, endpoint: path });
    if (token) headers.Authorization = "Bearer " + token;
    const isMultipart = options.body instanceof FormData;
    if (options.body !== undefined && !isMultipart) headers["Content-Type"] = "application/json";
    const abort = () => controller.abort();
    options.signal?.addEventListener("abort", abort, { once: true });
    if (options.signal?.aborted) controller.abort();
    const timeout = setTimeout(abort, options.timeoutMs || 90000);
    this.controllers.add(controller);
    this.history.begin({ id: requestId, timestamp: new Date().toISOString(), method, endpoint: path, automatic: !!options.automatic });
    let status = 0, body = null, transportError = null;
    let responseHeaders = {};
    try {
      const response = await this.fetchImpl(url, {
        method, headers, signal: controller.signal, credentials: "omit",
        body: options.body === undefined ? undefined : isMultipart ? options.body : JSON.stringify(options.body)
      });
      status = response.status;
      responseHeaders = { "content-type": response.headers.get("content-type") };
      const text = await response.text();
      try { body = text ? JSON.parse(text) : null; } catch { body = text; }
      if (generation !== this.generation) throw new StaleSessionError();
      if (!response.ok || body?.isRequestSuccessful === false)
        throw new ApiError(body?.errorMessage || body?.title || "A API retornou HTTP " + status + ".", {
          status, body, endpoint: path, validationErrors: body?.errors
        });
      return body?.payload ?? body;
    } catch (error) {
      if (generation !== this.generation || error instanceof StaleSessionError) throw new StaleSessionError();
      if (error instanceof ApiError) throw error;
      transportError = error.name === "AbortError" ? "Consulta interrompida ou tempo de espera excedido." :
        "Não foi possível obter uma resposta. Confira a conexão e consulte o UUID antes de reenviar uma gravação.";
      throw new ApiError(transportError, { status, endpoint: path, aborted: error.name === "AbortError", uncertain: method !== "GET" });
    } finally {
      clearTimeout(timeout);
      options.signal?.removeEventListener("abort", abort);
      this.controllers.delete(controller);
      if (generation === this.generation) {
        this.history.finish(requestId, {
          id: requestId, timestamp: new Date().toISOString(), method, endpoint: path, url,
          request: { headers: redact(headers), body: requestBody(options.body) },
          response: { headers: responseHeaders, body: redact(body) },
          status, durationMs: Math.round(performance.now() - started), error: transportError,
          automatic: !!options.automatic
        });
        if (status === 401 && token) this.onUnauthorized();
      } else this.history.finish(requestId);
    }
  }
}
