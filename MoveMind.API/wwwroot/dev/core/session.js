export class Session {
  user = null;
  listeners = new Set();
  constructor(client, history) {
    this.client = client;
    this.history = history;
    client.onUnauthorized = () => this.end("Sessão expirada. Conecte novamente.");
  }
  get connected() { return !!this.user; }
  get owner() { return this.user?.aspNetUserId || ""; }
  async login(email, senha) {
    this.end();
    const result = await this.client.request("api/v1/auth/login", { method: "POST", body: { email, senha }, auth: false });
    await this.connect(result.token);
  }
  async connect(token) {
    this.end();
    this.client.setToken(token.trim().replace(/^Bearer\s+/i, ""));
    const generation = this.client.generation;
    try {
      const user = await this.client.request("api/v1/auth/session");
      if (!user?.autenticado || !user?.usuarioId) throw new Error("A sessão não possui um perfil de usuário válido.");
      this.user = user;
      this.notify();
    } catch (error) { if (generation === this.client.generation) this.end(); throw error; }
  }
  end(reason = "") {
    this.client.setToken("");
    this.user = null;
    this.history.clear();
    this.notify(reason);
  }
  subscribe(listener) { this.listeners.add(listener); return () => this.listeners.delete(listener); }
  notify(reason = "") { this.listeners.forEach((listener) => listener(this.user, reason)); }
}
