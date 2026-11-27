# MoveMind Backend

API .NET 8 do MoveMind. `master` é a base; desenvolvimento na `lucas`.

Cadastro pendente, confirmação/recuperação por código Gmail, Google/Firebase com
vínculo seguro e revogação de sessões: [contratos e configuração](docs/AUTH.md).
O cadastro não retorna JWT antes da confirmação. Publicar de forma coordenada
com o novo fluxo Android e conferir a conexão antes do startup/migrations.

## Developer Playground

Interface estática em /dev/nutricao/, hospedada pela própria API e habilitada
por DeveloperDashboard:Enabled (ativa em Development). Permite testar os
contratos de alimentação com formulários, workflow e inspetor HTTP, usando
autenticação real. Sem servidor/build frontend separado.
[Guia de uso e organização](docs/PLAYGROUND.md) e
[mensagem para execução apenas de backend + banco no cloud](docs/CONTEXTO-CLOUD-PLAYGROUND.md).
[Validação local e limites](docs/VALIDACAO-PLAYGROUND-2026-10-08.md):
na revisão atual, 114 testes xUnit, um teste SQL de catálogo e 30 JavaScript
aprovados. O modo simples permite escolher/pré-preencher candidatos na própria
lista, comparar preparo/nutrientes e acompanhar requisições em um painel fixo.
O ciclo real da entrega inicial e os limites da revisão com API simulada estão
separados no relatório.

## Alimentação e análise de imagens

O fluxo `Novo` executa a [V2.1](docs/ALIMENTACAO-CORRELACAO-V2.1.md), com busca
indexada no SQL, bases nutricionais em lote e decisão por evidências. Comparativo
reproduzível, consultas e planos: [performance V2.1](docs/performance/alimentacao-v2.1/README.md).

Catálogo TBCA, prévia/registro manual, análise assíncrona com Gemini, fotos
privadas no Supabase, confirmação idempotente, edição, histórico e resumo diário
estão implementados. Contratos, configuração, migration e operação estão no
[guia do módulo](docs/ALIMENTACAO-BACKEND.md). Open Food Facts e telas mobile
ficam para etapas posteriores.

Falhas Gemini possuem diagnóstico seguro e prazo de espera para reprocessamento.
Compatibilidade entre modelos e a pesquisa para um painel administrativo de
cotas estão em [Gemini: diagnóstico e cotas](docs/GEMINI-DIAGNOSTICO-E-COTAS.md).

Em 08/10/2026, a carga integral autorizada no `movemind_temp1` disponibilizou
5.869 alimentos TBCA e 240.582 relações nutricionais distintas. A
[auditoria](docs/VALIDACAO-TBCA-2026-10-08.md) registra qualidade do JSONL,
histórico preservado e limitações atuais da busca. O importador/dataset ficam no
repositório privado [movemind-tbca](https://github.com/lucasbrasantos/movemind-tbca/tree/lucas).

## Registros de Água/Sono

- Água: GET/POST `/api/v1/me/registros/agua`, PUT/DELETE `/{id}` e
  GET `/resumo-diario?data=`.
- Água mantém `Data` e o padrão hoje em Brasília. O intervalo inclusivo exige
  `Inicio` e `Fim`, início <= fim, e rejeita combinação com `Data`.
- Sono: GET/POST `/api/v1/me/registros/sono`, PUT/DELETE `/{id}` e
  GET `/resumo?inicio=&fim=`. Listagem e resumo usam a data de início por padrão.
  Com `porFimSono=true`, ambos usam a data de término em Brasília. O resumo
  atribui toda a duração do registro e o progresso da meta à data selecionada.
  Edição desconsidera o próprio ID na proteção de sobreposição.
- Endpoints autenticados isolam usuário; ID ausente/de outra conta retorna 404.
  Paginação/ordenação existentes têm desempate por ID. Edição de Água sem data
  preserva a anterior e sem origem preserva a origem. Observações usam o
  snapshot enviado, com limite de 512 caracteres. Volume é positivo.
- Resumos retornam períodos reais de meta, inclusive vigência/semana. Clientes
  devem reler resumos após criação/edição/exclusão, mesmo em registros antigos.
- Nenhuma alteração de schema/migration foi necessária nesta entrega.

A coleção atual é versionada em
[postman](postman/README.md), incluindo o JSON V2.3 e instruções de teste.
O arquivo compartilhado local continua em
`C:\tcc\movemind\postman\MoveMind - API V2.3 Onboarding.postman_collection.json`.
Ela cobre as 43 operações atuais, com 54 requisições e 30 exemplos salvos,
incluindo o fluxo de alimentação. O [guia Postman](postman/README.md)
explica configuração, upload multipart, revisão, idempotência e edição.

## Validação

```bash
dotnet build MoveMind.sln -c Release --no-restore
dotnet test MoveMind.Tests/MoveMind.Tests.csproj -c Release --no-build --no-restore
```

Em 07/10/2026, a entrega de alimentação passou por build, testes xUnit e Python,
checks no SQL Server `movemind_temp1` e ciclo HTTP real com Gemini/Supabase.
Os testes SQL exigem `$env:MOVEMIND_SQL_TESTS="true"`; sem essa variável,
são reportados como ignorados. Conferir o guia do módulo para resultados,
fixtures e requisitos. Em 08/10/2026, a coleção Postman foi atualizada e
conferida com todos os controllers V1, incluindo alimentação e PUT de água.
No fechamento, build Release sem avisos/erros e 60 testes xUnit passaram com
SQL habilitado; quatro testes do importador Python também passaram.

Estado e próximas etapas: [planejamento](docs/PLANEJAMENTO-PROJETO.md).
Fechamento V2.1 em 18/10/2026: build Release sem avisos/erros, 177 testes xUnit
aprovados e 33 JavaScript. [Fluxo e exemplos](docs/ALIMENTACAO-CORRELACAO-V2.1.md);
[performance, SQL e planos](docs/performance/alimentacao-v2.1/README.md).
Registro operacional: [changelog da alimentação](docs/changelogs/0004_backend_2026-10-08_034100_alimentacao-analise-imagens.md).
