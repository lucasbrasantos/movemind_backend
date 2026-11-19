# MoveMind — planejamento e estado atual

Atualizado em 08/10/2026. Este arquivo descreve o estado de desenvolvimento;
documentos acadêmicos e prompts visuais preservam a proposta inicial.

## Entregas concluídas

- Backend .NET 8, EF Core/SQL Server, Identity/JWT, perfil, metas e prioridades.
- Água/Sono: criação, edição, exclusão, histórico paginado e resumos.
- Mobile Flutter: autenticação/sessão, onboarding, Home, Perfil/Configurações,
  tema Sistema/Dark/Light, registro rápido e Água/Sono integrados.
- Backend de alimentação: catálogo TBCA, foto privada no Supabase, análise Gemini
  em fila SQL, revisão, confirmação idempotente, snapshots nutricionais,
  edição/exclusão, histórico e resumo diário. Porções em gramas, nutrientes
  manuais opcionais por 100 g; classificação `NaoClassificada`.
- Migration `CicloAnaliseRefeicoes` gerada pelo tooling EF Core e aplicada
  somente no `movemind_temp1`.
- Carga completa autorizada do JSONL existente: 5.869 alimentos TBCA e 240.582
  relações nutricionais distintas no `movemind_temp1`, zero erros. Sem scraping
  e sem carga no banco `movemind`.
- Coleção Postman: 43 operações HTTP, 54 requisições e 30 exemplos; cópia
  versionada no backend. Importador/dataset no repositório privado `movemind-tbca`.

## Referências atuais

O Developer Playground nutricional também foi implementado e validado
localmente. O usuário autorizou o commit na branch lucas; fará o push manualmente.
Hospedado pela própria API em /dev/nutricao/, com flag, autenticação,
formulários reais, acompanhamento da análise e inspetor HTTP.
[Guia](PLAYGROUND.md), [validação](VALIDACAO-PLAYGROUND-2026-10-08.md) e
[contexto para backend + banco no cloud](CONTEXTO-CLOUD-PLAYGROUND.md).

- [Contratos e operação do backend](https://github.com/lucasbrasantos/movemind_backend/blob/lucas/docs/ALIMENTACAO-BACKEND.md).
- [Auditoria da carga](https://github.com/lucasbrasantos/movemind_backend/blob/lucas/docs/VALIDACAO-TBCA-2026-10-08.md).
- [Postman](https://github.com/lucasbrasantos/movemind_backend/tree/lucas/postman).
- [Importador e JSONL TBCA](https://github.com/lucasbrasantos/movemind-tbca/tree/lucas), privado.
- Changelog desta entrega na pasta compartilhada `changelogs/`, com cópia
  versionada em `docs/changelogs/` do backend.

## Próximas etapas a planejar

1. Avaliar fotos novamente com o catálogo completo, usando novo upload/UUID.
   Sugestões antigas são persistidas e não se atualizam por GET.
2. Planejar busca/correspondência: descrição, preparo, variantes, sinônimos,
   apresentação dos candidatos e critérios de qualidade. A busca atual usa
   nome curto e pode sugerir variantes inadequadas.
3. Revisar oito alimentos do JSONL com componentes repetidos, incluindo 105
   repetições divergentes. Payload original preservado; valor consolidado é a
   última ocorrência. Não executar nova coleta ou corrigir por inferência.
4. Publicar manualmente o playground entregue e executar apenas backend + banco
   no cloud. Planejar novos módulos conforme a necessidade.
5. Avaliar Open Food Facts e eventual correlação por IA, sem substituir nutrientes
   do catálogo por valores inventados silenciosamente.
6. Definir normalização/redimensionamento de fotos de celulares. Hoje o backend
   valida JPEG/PNG/WebP até 5 MiB, 32 milhões de pixels e 10.000 pixels por lado;
   não compacta/redimensiona.
7. Planejar e implementar telas/integração mobile de alimentação com revisão
   explícita dos itens, porções e candidatos; depois avançar os demais domínios.

Estas evoluções ainda não foram implementadas. Não iniciar mudanças sem o
alinhamento da próxima etapa. Commits/pushes autorizados vão para `lucas`;
`master` no backend e `main` no mobile permanecem como bases.

## Validação do fechamento

Build Release com zero avisos/erros; 60 testes xUnit aprovados, incluindo quatro
testes SQL habilitados; quatro testes Python aprovados. Auditoria completa do
JSONL contra as relações SQL e comparação por hash do histórico existente.
Vinte e nove consultas dos services reais contra o catálogo completo, sem nova
inferência Gemini. O ciclo real Gemini/Supabase foi validado na entrega anterior.
Telas de alimentação e sua validação em dispositivo ainda estão pendentes.

A entrega posterior do playground passou por build Release, 63 testes xUnit,
19 testes JavaScript, ciclo real na interface com Gemini/Supabase/TBCA e revisão
desktop/móvel em viewports emuladas. Conferir o relatório específico para a falha
inicial do Gemini, recuperação explícita, limpeza dos dados de QA e limites.

A revisão seguinte adicionou escolha/pré-preenchimento na lista, descrições e
comparação nutricional por 100 g, busca manual por preparo e painel fixo de
requisições. Build, 114 testes xUnit, um teste SQL somente leitura e 30 testes
JavaScript passaram. A interface dessa revisão foi validada com API simulada,
sem consumir provedores ou gravar novas refeições no banco.
