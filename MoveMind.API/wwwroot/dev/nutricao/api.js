const base = "api/v1/me/registros/refeicoes";
function query(values) {
  const params = new URLSearchParams();
  Object.entries(values || {}).forEach(([key, value]) => {
    if (value !== null && value !== undefined && value !== "") params.set(key, value);
  });
  const suffix = params.toString();
  return suffix ? "?" + suffix : "";
}
export class NutricaoApi {
  constructor(client) { this.client = client; }
  alimentos(filters) { return this.client.request("api/v1/alimentos" + query(filters)); }
  alimento(id) { return this.client.request("api/v1/alimentos/" + id); }
  upload(imagem, idRequisicao) {
    const body = new FormData(); body.append("Imagem", imagem); body.append("IdRequisicao", idRequisicao);
    return this.client.request(base + "/analises", { method: "POST", body });
  }
  analise(id, options) { return this.client.request(base + "/analises/" + id, options); }
  analisePorRequisicao(id) { return this.client.request(base + "/analises/requisicoes/" + id); }
  alternativas(id, itemId) { return this.client.request(base + "/analises/" + id + "/alimentos/" + itemId + "/alternativas"); }
  fotoAnalise(id) { return this.client.request(base + "/analises/" + id + "/foto"); }
  reprocessar(id, idRequisicao) { return this.client.request(base + "/analises/" + id + "/reprocessar", { method: "POST", body: { idRequisicao } }); }
  cancelar(id) { return this.client.request(base + "/analises/" + id, { method: "DELETE" }); }
  previa(body) { return this.client.request(base + "/previa", { method: "POST", body }); }
  confirmar(body) { return this.client.request(base, { method: "POST", body }); }
  refeicoes(filters) { return this.client.request(base + query(filters)); }
  refeicao(id) { return this.client.request(base + "/" + id); }
  refeicaoPorRequisicao(id) { return this.client.request(base + "/requisicoes/" + id); }
  atualizar(id, body) { return this.client.request(base + "/" + id, { method: "PUT", body }); }
  excluir(id) { return this.client.request(base + "/" + id, { method: "DELETE" }); }
  fotoRefeicao(id) { return this.client.request(base + "/" + id + "/foto"); }
  resumo(data) { return this.client.request(base + "/resumo-diario" + query({ data })); }
}
