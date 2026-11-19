import { el, button, field, panel, badge } from "../../core/dom.js";
import { number, technicalDate, uuid } from "../../core/format.js";
import { stateTone } from "../model.js";
import { pageHeading, analysisDetails } from "./common.js";
import { renderEditor } from "./editor.js";
import { dataViewer } from "../../shared/inspector.js";
import { renderReview, prepareReview } from "./review.js";

export function renderPhoto(photo, alt) {
  return el("div", { class: "photo-box" }, el("img", { class: "analysis-photo", src: photo.url, alt,
    referrerPolicy: "no-referrer", onError: (event) => {
      event.target.hidden = true;
      event.target.parentElement.append(el("p", { class: "notice warning" }, "A foto não carregou. Renove o acesso temporário."));
    } }), el("small", { class: "photo-meta" }, "Acesso privado válido até " + technicalDate(photo.expiraEmUtc) + "."));
}
export function renderAnalysis(m) {
  return m.analysisMode === "tecnico" ? renderTechnicalAnalysis(m) : renderGuidedAnalysis(m);
}

function modeButton(m) {
  return button(m.analysisMode === "tecnico" ? "Modo simples" : "Detalhes técnicos", () => {
    m.analysisMode = m.analysisMode === "tecnico" ? "guiado" : "tecnico"; m.changed();
  });
}

function renderGuidedAnalysis(m) {
  const active = m.analysis;
  const sent = active?.idRequisicao === m.uploadUuid;
  const locked = m.uploadUncertain || m.busy.has("mutation");
  const upload = el("form", { class: "guided-upload form-stack", onSubmit: (event) => {
    event.preventDefault(); m.shell.run(() => m.upload(), "Foto recebida. Assim que a análise terminar, escolha os alimentos abaixo.");
  } }, el("div", { class: "guided-upload-main" },
    m.uploadPreview ? el("img", { class: "upload-thumbnail", src: m.uploadPreview, alt: "Foto selecionada para esta refeição" }) : null,
    el("div", { class: "form-stack" }, field("Escolha uma foto do prato", el("input", { type: "file", name: "upload-photo",
      accept: "image/jpeg,image/png,image/webp", disabled: locked, class: "upload-drop",
      onChange: (event) => m.selectFile(event.target.files[0]) }), "JPEG, PNG ou WebP de até 5 MiB."),
      m.uploadFile ? el("small", { class: "muted" }, m.uploadFile.name) : null),
    el("button", { type: "submit", class: "button primary", disabled: !m.uploadFile || m.busy.has("mutation") || sent && !m.uploadUncertain },
      m.uploadUncertain ? "Reenviar mesma foto" : "Analisar foto")),
    m.uploadUncertain ? el("div", { class: "notice warning form-stack" },
      el("p", {}, "A resposta do envio não chegou. Consulte a análise antes de reenviar a mesma foto."),
      button("Consultar envio", () => m.shell.run(() => m.recoverAnalysisByUuid(), "", { busyKey: "recover" }))) : null,
    el("details", { class: "upload-technical" }, el("summary", {}, "Identificação e recuperação do envio"),
      el("div", { class: "form-stack" }, field("UUID do envio", el("input", { name: "upload-request-id", class: "mono", value: m.uploadUuid,
        disabled: locked, onInput: (event) => { m.uploadUuid = event.target.value.trim(); } })),
        el("div", { class: "actions" },
          button("Consultar este UUID", () => m.shell.run(() => m.recoverAnalysisByUuid(), "", { busyKey: "recover" })),
          button("Novo UUID", () => { m.uploadUuid = uuid(); m.changed(); }, { disabled: locked })))));
  const statusNames = { 1: "Recebendo a foto", 2: "Foto na fila", 3: "Identificando os alimentos", 4: "Pronto para revisar",
    5: "Refeição confirmada", 6: "Não foi possível analisar", 7: "Análise cancelada", 8: "Análise expirada" };
  const reviewVisible = m.draft.confirmed || m.manualReview || m.draft.analiseId === active?.id;
  return el("div", { class: "page-stack guided-page" },
    pageHeading("Foto e refeição", "Envie a foto, confira os alimentos e os gramas, e confirme a refeição.",
      [modeButton(m), button("Atualizar", () => m.shell.run(() => { m.automatic = true; return m.refresh(); }, "", { busyKey: "refresh" }))]),
    sent ? el("details", { class: "panel sent-photo", open: m.photoUploadOpen, onToggle: (event) => { m.photoUploadOpen = event.target.open; } },
      el("summary", {}, "1. Foto enviada · escolher outra foto"), el("div", { class: "panel-body" }, upload)) :
      panel("1. Envie uma foto", el("div", { class: "panel-body" }, upload)),
    active ? el("section", { class: "analysis-status", "aria-label": "Estado da análise" },
      el("div", { class: "row-between" }, el("h2", {}, statusNames[active.estado] || active.estadoNome),
        badge("Análise #" + active.id, stateTone(active.estado))),
      [1, 2, 3].includes(active.estado) ? el("p", { class: "muted", role: "status" },
        ({ Identificacao: "Identificando alimentos na foto…", Catalogo: "Buscando correspondências na TBCA…", Correlacao: "Conferindo a foto com os alimentos do catálogo…", Estimativa: "Estimando os itens sem correspondência adequada…" }[active.etapaProcessamento]
          || "A foto está sendo processada. A lista aparecerá aqui quando estiver pronta.")) : null,
      active.falha ? el("div", { class: "notice warning form-stack" }, el("strong", {}, active.falha.mensagem),
        el("p", {}, active.falha.acaoRecomendada),
        active.falha.tentarNovamenteEmUtc && !active.podeReprocessar ? el("small", {}, "Nova tentativa a partir de " + technicalDate(active.falha.tentarNovamenteEmUtc)) : null) : null,
      el("div", { class: "actions" },
        active.estado === 4 && !reviewVisible ? button("Revisar alimentos desta foto", () => prepareReview(m), { disabled: m.busy.has("mutation") }) : null,
        active.podeReprocessar ? button("Tentar analisar novamente", () => m.shell.run(() => m.reprocess(), "Nova tentativa solicitada."), { disabled: m.busy.has("mutation") }) : null,
        active.registroRefeicaoId ? button("Ver refeição salva", () => m.shell.run(() => m.openMeal(active.registroRefeicaoId), "", { busyKey: "meal" })) : null,
        !reviewVisible && ![1, 2, 3].includes(active.estado) ? button("Registrar sem foto", () => m.newManual()) : null),
      el("details", { class: "analysis-technical", open: m.analysisDetailsOpen, onToggle: (event) => { m.analysisDetailsOpen = event.target.open; } },
        el("summary", {}, "Detalhes da análise" + (active.avisos?.length ? " e avisos (" + active.avisos.length + ")" : "")),
        active.avisos?.length ? el("div", { class: "notice warning" }, ...active.avisos.map((message) => el("p", {}, message))) : null,
        el("label", { class: "check-line" }, el("input", { type: "checkbox", checked: m.automatic, onChange: (event) => {
          m.automatic = event.target.checked; m.schedulePoll();
        } }), "Consultar estado automaticamente"),
        el("div", { class: "actions" },
          button("Ver foto armazenada", () => m.shell.run(() => m.photoAnalysis(), "", { busyKey: "photo" })),
          ![5, 7, 8].includes(active.estado) ? button("Cancelar análise", async () => {
            if (await m.shell.confirm("Cancelar esta análise?", "A foto será removida e esta análise não aceitará uma confirmação.", "Cancelar análise"))
              m.shell.run(async () => { await m.api.cancelar(active.id); m.photo = null; m.awaitingReview = null; }, "Análise cancelada.", { refresh: true });
          }, { class: "button danger", disabled: m.busy.has("mutation") }) : null),
        m.photo ? renderPhoto(m.photo, "Foto privada da análise") : null,
        dataViewer(active, () => analysisDetails(active, m.observed, m.candidateDetails), "analysis"))) : null,
    reviewVisible ? renderReview(m) : !active ? el("div", { class: "manual-start" }, el("span", { class: "muted" }, "Prefere preencher sem foto?"),
      button("Registrar manualmente", () => m.newManual())) : null);
}

function renderTechnicalAnalysis(m) {
  const submit = el("form", { class: "form-stack", onSubmit: (event) => {
    event.preventDefault();
    m.shell.run(() => m.upload(), "Foto recebida. Acompanhe o processamento abaixo.");
  } }, field("Foto do alimento", el("input", { type: "file", name: "upload-photo", accept: "image/jpeg,image/png,image/webp",
    disabled: m.uploadUncertain || m.busy.has("mutation"), onChange: (event) => m.selectFile(event.target.files[0]) }),
  "JPEG, PNG ou WebP · até 5 MiB · máximo de 32 megapixels verificado pelo backend."),
  m.uploadFile ? el("div", { class: "photo-box" }, el("small", { class: "photo-meta" }, m.uploadFile.name + " · " + number(m.uploadFile.size / 1024) + " KiB"),
    el("img", { class: "analysis-photo", src: m.uploadPreview, alt: "Prévia da foto selecionada" })) : null,
  field("UUID do envio", el("input", { name: "upload-request-id", class: "mono", value: m.uploadUuid, required: true,
    disabled: m.uploadUncertain || m.busy.has("mutation"), onInput: (event) => { m.uploadUuid = event.target.value.trim(); } }),
  "Identifica este upload. Consultar o UUID recupera a análise sem reenviar a imagem."),
  el("div", { class: "actions" },
    el("button", { type: "submit", class: "button primary", "data-mutation": true,
      disabled: !m.uploadFile || m.busy.has("mutation") }, m.uploadUncertain ? "Reenviar mesma foto e UUID" : "Enviar para análise"),
    button("Consultar este UUID", () => m.shell.run(() => m.recoverAnalysisByUuid(), "", { busyKey: "recover" })),
    button("Novo UUID", () => { m.uploadUuid = uuid(); m.changed(); }, { disabled: m.uploadUncertain || m.busy.has("mutation") })),
  m.uploadUncertain ? el("div", { class: "notice warning" }, "A resposta do upload não chegou. Consulte o UUID. Se não for encontrado, o reenvio explícito mantém a mesma foto e chave.") : null);
  const active = m.analysis;
  return el("div", { class: "page-stack" },
    pageHeading("Análise e registro", "Foto → identificação → revisão → confirmação. A fila roda no backend; esta página consulta seus estados.",
      [modeButton(m), button("Atualizar", () => m.shell.run(() => { m.automatic = true; return m.refresh(); }, "", { busyKey: "refresh" }))]),
    panel("1. Enviar uma foto", el("div", { class: "panel-body" }, submit)),
    active ? panel("2. Análise #" + active.id,
      el("div", { class: "page-stack" },
        el("div", { class: "panel-body form-stack" },
          el("div", { class: "row-between" }, badge(active.estadoNome, stateTone(active.estado)),
            el("label", { class: "check-line" }, el("input", { type: "checkbox", checked: m.automatic,
              onChange: (event) => { m.automatic = event.target.checked; m.schedulePoll(); } }), "Consulta automática")),
          el("small", { class: "muted" }, "Consulta a cada 2 s durante o processamento e a cada 15 s durante a revisão ou espera do provedor. Pausa com a aba oculta. Consultar não chama o Gemini novamente."),
          el("div", { class: "actions" },
            active.estado === 4 ? button("Usar resultado na revisão", () => {
              prepareReview(m);
            }, { disabled: m.busy.has("mutation") || m.draft.uncertain }) : null,
            active.registroRefeicaoId ? button("Abrir refeição", () => m.shell.run(() => m.openMeal(active.registroRefeicaoId), "", { busyKey: "meal" })) : null,
            button("Ver foto privada", () => m.shell.run(() => m.photoAnalysis(), "", { busyKey: "photo" })),
            ![5, 7, 8].includes(active.estado) ? button("Cancelar análise", async () => {
              const confirmed = await m.shell.confirm("Cancelar análise #" + active.id + "?", "A análise deixará de aceitar confirmação e sua foto será removida pelo backend.", "Cancelar análise");
              if (confirmed) m.shell.run(async () => {
                await m.api.cancelar(active.id);
                m.photo = null; m.awaitingReview = null;
              }, "Análise cancelada.", { refresh: true });
            }, { class: "button danger", "data-mutation": true, disabled: m.busy.has("mutation") }) : null),
          m.photo ? renderPhoto(m.photo, "Foto privada da análise #" + active.id) : null,
          active.podeReprocessar ? el("form", { class: "form-stack", onSubmit: (event) => {
            event.preventDefault(); m.shell.run(() => m.reprocess(), "Nova tentativa solicitada.");
          } }, field("UUID da nova tentativa", el("input", { name: "reprocess-id", class: "mono", value: m.reprocessUuid, required: true,
            onInput: (event) => { m.reprocessUuid = event.target.value.trim(); } }), "Sem repetição automática da chamada ao Gemini."),
          el("button", { type: "submit", class: "button", "data-mutation": true, disabled: m.busy.has("mutation") }, "Reprocessar mesma foto")) : null),
        dataViewer(active, () => analysisDetails(active, m.observed, m.candidateDetails), "analysis"))) : null,
    renderEditor(m, m.draft));
}
