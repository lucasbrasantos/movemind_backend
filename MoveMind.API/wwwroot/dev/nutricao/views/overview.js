import { el, button, panel, badge, empty, field } from "../../core/dom.js";
import { technicalDate } from "../../core/format.js";
import { dataViewer } from "../../shared/inspector.js";
import { pageHeading, totals, workflow } from "./common.js";

export function renderOverview(module) {
  const date = el("input", { type: "date", name: "summary-date", value: module.summaryDate, onChange: (event) => { module.summaryDate = event.target.value; } });
  const stat = (label, value, note) => el("div", { class: "stat" }, el("div", { class: "stat-label" }, label),
    el("div", { class: "stat-value" }, value ?? "—"), el("div", { class: "stat-note" }, note));
  return el("div", { class: "page-stack" },
    pageHeading("Nutrição", "Veja a análise selecionada, os registros do dia e as próximas ações.",
      [button("Atualizar dados", () => module.shell.run(() => module.refresh(), "", { busyKey: "refresh" })),
        button("Nova foto ou refeição", () => module.shell.navigate("analysis"), { class: "button primary" })]),
    panel("Agora", el("div", { class: "panel-body" },
      el("div", { class: "stats" },
        stat("Análise selecionada", module.analysis ? "#" + module.analysis.id : "Nenhuma", module.analysis?.estadoNome || "Envie ou recupere uma análise"),
        stat("Alimentos no catálogo", module.catalogCount?.toLocaleString("pt-BR"), "Total retornado pela TBCA ativa"),
        stat("Refeições no dia", module.summary?.quantidadeRegistros?.toLocaleString("pt-BR"), module.summary?.data || module.summaryDate)),
      el("div", { class: "actions" }, badge("Usuário #" + module.session.user.usuarioId, "neutral"),
        el("small", { class: "muted" }, "Última atualização: " + technicalDate(module.updatedAt))))),
    workflow(module.analysis, module.observed),
    panel("Resumo nutricional diário", el("div", {},
      el("form", { class: "filters", onSubmit: (event) => {
        event.preventDefault(); module.shell.run(() => module.refresh(), "", { busyKey: "refresh" });
      } }, field("Dia de Brasília", date), el("button", { type: "submit", class: "button" }, "Consultar dia")),
      module.summary ? dataViewer(module.summary, () => totals(module.summary.totais, module.summary.totaisCompletos), "summary") :
        empty("Resumo ainda não consultado", "Use Atualizar dados para carregar o dia selecionado."))),
    panel("Próximas ações", el("div", { class: "panel-body form-stack" },
      el("p", { class: "muted" }, "A inferência sugere alimentos e gramas. A revisão escolhe a composição usada no registro."),
      el("div", { class: "actions" },
        button("Enviar foto", () => module.shell.navigate("analysis")),
        button("Registro manual", () => module.newManual()),
        button("Explorar catálogo", () => { module.shell.navigate("catalog"); module.shell.run(() => module.loadCatalog(), "", { busyKey: "catalog" }); }),
        button("Consultar refeições", () => { module.shell.navigate("meals"); module.shell.run(() => module.loadMeals(), "", { busyKey: "meals" }); })))),
    module.analysis?.avisos?.length ? el("div", { class: "notice warning" }, module.analysis.avisos.map((message) => el("p", {}, message))) : null);
}
