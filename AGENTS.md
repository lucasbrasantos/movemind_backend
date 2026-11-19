# MoveMind Backend — fluxo Git

- `master` é a branch principal; `lucas` é a branch de desenvolvimento.
- Commits e pushes autorizados pelo usuário vão para `lucas`, preservando `master` como base.
- Abrir um pull request de `lucas` para `master` exige confirmação explícita do usuário.
- Consultar `git status` antes de editar e preservar alterações existentes.

## Backend e alimentação — estado em 18/10/2026

- .NET 8, EF Core/SQL Server, Identity/JWT. Controllers finos em `Areas/API/V1`,
  DTOs/Options em `MoveMind.DAO/Models/API`, interfaces em `IService` e services
  com `ApplicationDbContext`, `ServiceResult`, `CancellationToken` e `AsNoTracking`.
- Rotas pessoais usam `/api/v1/me` e proprietário do JWT. Preservar envelope
  `ResponseObject`, paginação atual e datas civis de Brasília; datas técnicas são UTC.
- Alimentação está implementada: catálogo TBCA, foto privada Supabase, fila SQL
  com `BackgroundService`, identificação Gemini, revisão, confirmação idempotente,
  snapshots, edição, exclusão, histórico e resumo diário. Consultar
  [docs/ALIMENTACAO-BACKEND.md](docs/ALIMENTACAO-BACKEND.md) antes de evoluir o fluxo.
- Dois fluxos selecionáveis por AnaliseRefeicao:Fluxo (Legado/Novo). Manter os
  métodos originais intactos; V2 está nos partials .V2.cs, usando identificação
  com function calling, busca em lote, correlação com foto/contexto e terceira
  chamada opcional de estimativa. Um principal preenchido; alternativas sob demanda.
  Confirmação humana obrigatória. Guia: [Alimentação V2](docs/ALIMENTACAO-CORRELACAO-V2.md).
- Nutrientes vêm de TBCA, Manual ou IAEstimada; estimativa não se confunde com dado
  do catálogo. Gramas e bases por 100 g. Preservar proveniência e snapshots nas edições.
- Falhas Gemini expõem diagnóstico seguro e prazo de espera em `falha`; não há
  retry/fallback de modelo automático. Reprocessamento antecipado retorna 429
  com Retry-After. Consultar [diagnóstico e cotas](docs/GEMINI-DIAGNOSTICO-E-COTAS.md).
- O fluxo Novo agora executa V2.1; o baseline V2 está no commit 6880026.
  Preservar versaoFluxo=2 e identificar novos resultados por versaoImplementacao=2.1.
  Guia: docs/ALIMENTACAO-CORRELACAO-V2.1.md. Performance/planos reproduzíveis em
  docs/performance/alimentacao-v2.1. Prévia TBCA usa três SELECTs por refeição,
  independentemente dos itens; edições preservam snapshots históricos.
- Desde 20/10, resultados brutos do benchmark ficam em ZIP externo com SHA-256;
  versionar apenas executor, consolidados e exemplos. Ver EVIDENCIAS.json e
  samples/INDEX.csv na pasta de performance. Nao adicionar results/ ou ZIP ao Git.
  Melhoria de temperos/composição está adiada em docs/PLANO-ESTIMATIVAS-ANCORADAS.md.
- Busca Novo e manual usam AlimentoTermoBusca. Bootstrap versionado/transacional
  independe do toggle SeedNutricional. Atualizar os termos no commit da importação;
  importadores externos devem invalidar VersaoIndiceBusca nos alimentos alterados.
  Índice indisponível é falha recuperável, nunca ausência/fallback de catálogo inteiro.
- Busca SQL usa temporárias locais com COLLATE DATABASE_DEFAULT e agregação em
  conjunto; o limite é por item. Falha SQL no catálogo/nutrientes preserva a
  identificação como CATALOGO_CONSULTA_FALHOU e não autoriza estimativa IA.
- Ranking V2 considera nome/descrição/preparo e sinônimos, com filtros para
  preparo, receitas e partes de ovo. V1 mantém seu ranking. Open Food Facts,
  normalização de imagens e telas mobile continuam pendentes.
- NutricaoSeeder no bootstrap após migrations/Identity; SeedNutricional:Enabled
  é false por padrão. Dataset gzip em MoveMind.API/Data/TBCA, fora de wwwroot.
  Reutiliza fonte/lote/hash com o Python e checkpoint transacional; não executar
  scraping. Outras fontes precisam de adapters próprios.
- O importador/dataset estão no repo privado `lucasbrasantos/movemind-tbca`.
  A carga completa foi validada apenas no `movemind_temp1`; não assumir carga em `movemind`.
- Nunca versionar chaves Gemini/Supabase, tokens, URLs assinadas ou imagens de usuários.
  Configurar integrações por ambiente; configuração local real deve ser preservada.
- Gerar migrations pelo tooling oficial do EF Core (`dotnet ef migrations add`
  ou `Add-Migration`), nunca criar manualmente o arquivo. Migrations são a fonte
  oficial do schema; a API aplica migrations no startup, exigindo conferir a conexão.
- Para validar com o Debug em uso: build/test Release. Testes SQL são opt-in com
  `MOVEMIND_SQL_TESTS=true` e acessam somente `movemind_temp1`. Não ampliar para outra base.
- A coleção e exemplos atuais estão em [postman/README.md](postman/README.md).
- Playground estático em MoveMind.API/wwwroot/dev, começando por nutricao.
  core/shared são reutilizáveis; cada domínio possui seu módulo/views/API.
  Servido em /dev/nutricao/ somente com DeveloperDashboard:Enabled=true.
  Não adicionar middleware estático global que contorne essa flag. Usar os
  contratos autenticados atuais; nenhuma regra nutricional ou chave no browser.
  Operação/configuração em [docs/PLAYGROUND.md](docs/PLAYGROUND.md).
