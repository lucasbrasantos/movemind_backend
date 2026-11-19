# Alimentação, análise de imagens e catálogo TBCA

- Data: 2026-10-08 03:41:00
- Stack: backend
- Identificador: alimentacao-analise-imagens

## Resumo

Backend completo para foto → Gemini → candidatos TBCA → revisão → confirmação
→ histórico nutricional. Fotos privadas ficam no Supabase, com URLs temporárias;
nutrientes são calculados no servidor e preservados em snapshots. A carga completa
autorizada do JSONL disponibilizou 5.869 alimentos no banco de teste.

## Principais entregas

- Catálogo, prévia e registro manual, análise assíncrona em fila SQL e confirmação
  idempotente, com autenticação e isolamento pelo usuário do JWT.
- Histórico, edição por versão/base histórica, resumo diário e exclusão com
  limpeza posterior da foto pelo worker. Porções em gramas, manual por 100 g.
- Migration `20261008023003_CicloAnaliseRefeicoes`, gerada pelo CLI EF Core,
  com preenchimento dos dados legados; aplicada apenas no `movemind_temp1`.
- Importador com equivalências de componente/unidade, traços preservados,
  dry-run transacional e reconciliação dos vínculos da origem TBCA.
- JPEG/PNG/WebP até 5 MiB, 32 milhões de pixels e 10.000 pixels por lado;
  mensagens distintas para resolução, formato e MIME. Sem redimensionamento.
- Coleção Postman com 43 operações, 54 requisições, 30 exemplos e guia de teste;
  cópia versionada no backend para cloud, sem credenciais reais.
- Documentação operacional, planejamento, handoffs e notas mobile atualizados.
  Importador/JSONL organizados no repositório privado `movemind-tbca`.

## Itens alterados

- Endpoints: catálogo em `/api/v1/alimentos`; análises, prévia, confirmação,
  refeições e fotos em `/api/v1/me/registros/refeicoes`.
- Backend: controllers V1, DTOs/Options, interfaces/services, entidades/DbContext,
  migration, worker, helpers de cálculo/validação e testes de alimentação.
- Guias: `docs/ALIMENTACAO-BACKEND.md`, `docs/VALIDACAO-TBCA-2026-10-08.md`,
  `postman/README.md`, `PLANNING.md` e orientações por repositório.
- Mobile: somente README/AGENTS; telas de alimentação ainda não implementadas.

## Validação executada

- Build Release: zero avisos/erros. xUnit: 60 aprovados, incluindo quatro testes
  SQL opt-in. Importador: quatro testes Python aprovados.
- Top1, dry-run e reimportação validados anteriormente. Carga completa autorizada:
  lote 2 concluído, 5.868 alimentos criados, um atualizado, zero erros/ignorados.
- Auditoria integral SQL/JSONL: 240.582 relações distintas por camada, 41
  componentes/unidades, valores brutos, unidades, traços e payload preservados.
- Backup com checksum verificado antes da carga; 11 refeições, 11 itens e 335
  snapshots anteriores comparados por hash e preservados.
- Vinte e nove consultas com services reais no SQL; abacate 150 g mantém 9,315 g
  de lipídios e quatro traços. Sem nova inferência na carga/auditoria.
- Ciclo HTTP real Gemini/Supabase validado na entrega do módulo, incluindo
  falha/reprocessamento explícito e exclusão da foto. Postman validado anteriormente
  com 34 requisições HTTP; interação no aplicativo Postman fica com o usuário.

## Observações para próximas threads

- Apenas `movemind_temp1` recebeu a carga; não assumir atualização de `movemind`.
- Sugestões antigas ficam persistidas. Reteste da base completa exige novo
  upload/UUID; reprocessar atende somente falhas recuperáveis.
- Busca atual usa nome curto, sem descrição. Preparo/variantes podem gerar
  candidatos inadequados; melhorias serão planejadas em outra etapa.
- JSONL possui 273 componentes repetidos em oito alimentos, 105 divergentes.
  Última ocorrência consolidada; payload completo preservado. Revisão pendente.
- Open Food Facts, correlação por IA, normalização de fotos, telas mobile e
  developer dashboard/API playground permanecem pendentes.
- Chaves Gemini/Supabase locais preservadas, sem inclusão nos commits.
  Commits/pushes desta entrega autorizados para `lucas`; nenhuma PR autorizada.
