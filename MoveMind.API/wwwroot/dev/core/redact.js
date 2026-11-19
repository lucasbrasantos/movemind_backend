const sensitive = /^(authorization|senha|password|token|accessToken|refreshToken|apiKey|secretKey|chave)$/i;
export function redact(value, key = "") {
  if (sensitive.test(key)) return "[oculto]";
  if (typeof value === "string") {
    if (/\/storage\/v1\/object\/sign\//i.test(value) || /[?&](token|apikey|api_key|signature|sig)=/i.test(value))
      return "[URL temporária ocultada]";
    return value;
  }
  if (Array.isArray(value)) return value.map((item) => redact(item));
  if (value && typeof value === "object")
    return Object.fromEntries(Object.entries(value).map(([name, item]) => [name, redact(item, name)]));
  return value;
}
export function requestBody(body) {
  if (typeof FormData !== "undefined" && body instanceof FormData) {
    return Object.fromEntries(Array.from(body.entries(), ([key, value]) => [key,
      typeof value === "string" ? redact(value, key) : {
        nome: value.name, tipo: value.type, tamanhoBytes: value.size
      }]));
  }
  return redact(body ?? null);
}
