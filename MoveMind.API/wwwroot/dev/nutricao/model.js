import { civilNow, numeric, uuid, validUuid } from "../core/format.js";

export const ESTADOS = Object.freeze({
  1: "RecebendoImagem", 2: "Pendente", 3: "Processando", 4: "AguardandoConfirmacao",
  5: "Confirmada", 6: "Falhou", 7: "Cancelada", 8: "Expirada"
});
export const NUTRIENTES = Object.freeze([
  { codigo: "ENERGIA_KCAL", nome: "Energia", unidade: "kcal" },
  { codigo: "CARBOIDRATO_DISPONIVEL_G", nome: "Carboidrato disponível", unidade: "g" },
  { codigo: "PROTEINAS_G", nome: "Proteínas", unidade: "g" },
  { codigo: "GORDURAS_G", nome: "Lipídios", unidade: "g" },
  { codigo: "FIBRAS_G", nome: "Fibras", unidade: "g" },
  { codigo: "SODIO_MG", nome: "Sódio", unidade: "mg" },
  { codigo: "ACUCARES_G", nome: "Açúcares totais", unidade: "g" }
]);
export const isWorking = (analysis) => analysis && [1, 2, 3, 4].includes(analysis.estado);
export const stateTone = (state) => state === 5 ? "success" : state === 6 ? "danger" : [7, 8].includes(state) ? "warning" : "info";
export function foodResolution(food, fonteAtual = food.fonteDados) {
  if (fonteAtual === "TBCA") return "Correspondência do catálogo selecionada";
  if (fonteAtual === "Manual") return "Alimento informado manualmente";
  if (food.estimativaConcluida || fonteAtual === "IAEstimada") return "Sem equivalente adequado: composição estimada pela IA";
  if (food.codigoMotivo === "FALHA_TECNICA") return "A consulta não foi concluída. Tente analisar novamente ou escolha um alimento.";
  if (food.motivoEstimativa === "DESABILITADA") return "Alimento identificado, mas a estimativa está desativada no servidor.";
  if (food.motivoEstimativa === "FALHA_PROVEDOR") return "O alimento foi identificado, mas a estimativa falhou. Escolha um alimento ou registre manualmente.";
  if (food.motivoEstimativa === "NUTRIENTES_INSUFICIENTES") return "A estimativa não trouxe composição válida. Escolha um alimento ou registre manualmente.";
  if (food.codigoMotivo === "IDENTIDADE_INSUFICIENTE") return "Não foi possível identificar este alimento com segurança. Informe qual é.";
  if (food.codigoMotivo === "COMPOSICAO_INSUFICIENTE") return "A composição deste prato precisa de mais informações. Escolha um alimento ou descreva-o.";
  return "Escolha um alimento do catálogo ou registre manualmente.";
}
export function createItem(source = {}) {
  const nutrientes = source.nutrientes || [];
  return {
    key: uuid(), id: source.id || null, kind: source.fonteDados === "IAEstimada" ? "ia" : source.alimentoId ? "catalogo" : "manual",
    analiseItemId: source.analiseItemId || null,
    alimentoId: source.alimentoId || "", descricao: source.descricao || "", nomeCatalogo: source.descricao || "",
    gramas: source.gramas ?? "", observacoes: source.observacoes || "",
    nutrientes: Object.fromEntries(NUTRIENTES.map((nutriente) => {
      const original = nutrientes.find((value) => value.codigo === nutriente.codigo);
      return [nutriente.codigo, { tipo: original?.possuiTrace ? "tr" : original?.quantidadePor100g !== null &&
        original?.quantidadePor100g !== undefined ? "valor" : "", quantidade: original?.quantidadePor100g ?? "" }];
    })),
    alterarNutrientes: false, detectado: null, sugestoes: [], incluido: true, revisado: false, alimentoSelecionado: null
  };
}
export function createDraft({ analysis = null, meal = null } = {}) {
  const dataHoraRegistro = meal?.dataHoraRegistro || analysis?.dataHoraSugerida || civilNow();
  let itens = meal?.itens?.map(createItem);
  if (!itens && analysis) itens = analysis.alimentos.map((food) => {
    const novo = analysis.versaoFluxo === 2;
    const principal = food.alimentoPrincipal;
    return {
      ...createItem({ alimentoId: principal?.id || food.alimentoSugeridoId, descricao: food.nome,
        gramas: food.gramasEstimados, fonteDados: food.fonteDados, nutrientes: food.nutrientesEstimadosPor100g }),
      kind: food.fonteDados === "IAEstimada" ? "ia" : food.alimentoSugeridoId || food.sugestoes?.length ? "catalogo" : "manual",
      analiseItemId: food.fonteDados === "IAEstimada" ? food.itemId : null,
      detectado: food, sugestoes: principal ? [principal] : food.sugestoes || [],
      revisado: novo && (food.fonteDados === "TBCA" || food.fonteDados === "IAEstimada"),
      alimentoSelecionado: principal || null, nomeCatalogo: principal ? foodDescription(principal) : food.nome
    };
  });
  return {
    id: meal?.id || null, versao: meal?.versao || null, analiseId: analysis?.id || null,
    idRequisicao: uuid(), dataHoraRegistro, dataOriginal: dataHoraRegistro, dataTouched: false,
    descricao: meal?.descricao || "Refeição", categoria: meal?.categoria || analysis?.categoriaSugerida || "", observacoes: meal?.observacoes || analysis?.observacoesSugeridas || "",
    itens: itens?.length ? itens : [createItem()], previa: null, confirmed: null,
    uncertain: false, lastSent: null
  };
}
const optional = (value) => value?.trim() || null;
export const includedItems = (draft) => draft.itens.filter((item) => item.incluido !== false);
export function draftPayload(draft, operation = "previa") {
  const payload = {
    dataHoraRegistro: draft.dataTouched ? draft.dataHoraRegistro : draft.dataOriginal,
    descricao: draft.descricao.trim(), categoria: optional(draft.categoria), observacoes: optional(draft.observacoes),
    itens: includedItems(draft).map((item) => {
      const value = { gramas: numeric(item.gramas), observacoes: optional(item.observacoes) };
      if (item.id && operation === "editar") value.id = item.id;
      if (item.kind === "catalogo") {
        value.alimentoId = numeric(item.alimentoId);
        if (item.id) value.descricao = item.descricao;
      } else if (item.kind === "ia") {
        if (item.analiseItemId && !item.id) value.analiseItemId = item.analiseItemId;
        value.descricao = item.descricao.trim();
      } else {
        value.descricao = item.descricao.trim();
        if (item.alterarNutrientes) value.nutrientesManuaisPor100g = NUTRIENTES.flatMap(({ codigo }) => {
          const nutrient = item.nutrientes[codigo];
          if (nutrient.tipo === "tr") return [{ codigo, quantidadePor100g: null, possuiTrace: true }];
          if (nutrient.tipo === "valor") return [{ codigo, quantidadePor100g: numeric(nutrient.quantidade), possuiTrace: false }];
          return [];
        });
      }
      return value;
    })
  };
  if (operation === "confirmar") payload.idRequisicao = draft.idRequisicao;
  if (draft.analiseId && operation !== "editar") payload.analiseId = draft.analiseId;
  if (operation === "editar") payload.versao = draft.versao;
  return payload;
}
export function validateDraft(draft, operation) {
  if (!draft.descricao.trim()) return "Informe a descrição da refeição.";
  const items = includedItems(draft);
  if (!items.length || items.length > 30) return "A refeição deve ter de 1 a 30 itens.";
  if (operation === "confirmar" && !validUuid(draft.idRequisicao)) return "Informe um UUID válido para a confirmação.";
  for (const [index, item] of items.entries()) {
    const grams = numeric(item.gramas);
    if (grams === null || grams <= 0 || grams > 100000 || Math.abs(grams * 1000 - Math.round(grams * 1000)) > 0.000001)
      return "Item " + (index + 1) + ": informe gramas positivos, até 100000, com até três casas decimais.";
    if (item.kind === "catalogo" && (!Number.isInteger(numeric(item.alimentoId)) || numeric(item.alimentoId) <= 0))
      return "Item " + (index + 1) + ": selecione um alimento do catálogo.";
    if (item.kind === "manual" && !item.descricao.trim()) return "Item " + (index + 1) + ": informe a descrição manual.";
    if (item.kind === "manual" && item.alterarNutrientes) {
      for (const nutrient of Object.values(item.nutrientes)) {
        if (nutrient.tipo === "valor" && (numeric(nutrient.quantidade) === null || numeric(nutrient.quantidade) < 0 || numeric(nutrient.quantidade) > 1000000))
          return "Informe os valores dos nutrientes selecionados, de 0 a 1000000.";
      }
    }
  }
  return null;
}
export function previewIsCurrent(draft) {
  return !!draft.previa && draft.previewSignature === JSON.stringify(draftPayload(draft));
}

export function validateReview(draft) {
  const pending = includedItems(draft).filter((item) => item.detectado && !item.revisado);
  if (pending.length) return "Escolha o alimento correspondente para " + pending.length + " item(ns) da foto.";
  return validateDraft(draft, "confirmar");
}

export function foodDescription(food) {
  return (food?.descricao || food?.nome || "Alimento sem descrição")
    .replace(/\bs\s*\/\s*/gi, "sem ").replace(/\bc\s*\/\s*/gi, "com ");
}
