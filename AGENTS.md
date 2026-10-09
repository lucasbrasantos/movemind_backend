# MoveMind Backend — fluxo Git

- `master` é a branch principal; `lucas` é a branch de desenvolvimento.
- Commits e pushes autorizados pelo usuário vão para `lucas`, preservando `master` como base.
- Abrir um pull request de `lucas` para `master` exige confirmação explícita do usuário.
- Consultar `git status` antes de editar e preservar alterações existentes.

## Backend e alimentação — estado em 08/10/2026

- .NET 8, EF Core/SQL Server, Identity/JWT. Controllers finos em `Areas/API/V1`,
  DTOs/Options em `MoveMind.DAO/Models/API`, interfaces em `IService` e services
  com `ApplicationDbContext`, `ServiceResult`, `CancellationToken` e `AsNoTracking`.
- Rotas pessoais usam `/api/v1/me` e proprietário do JWT. Preservar envelope
  `ResponseObject`, paginação atual e datas civis de Brasília; datas técnicas são UTC.
- Alimentação está implementada: catálogo TBCA, foto privada Supabase, fila SQL
  com `BackgroundService`, identificação Gemini, revisão, confirmação idempotente,
  snapshots, edição, exclusão, histórico e resumo diário. Consultar
  [docs/ALIMENTACAO-BACKEND.md](docs/ALIMENTACAO-BACKEND.md) antes de evoluir o fluxo.
- Gemini identifica alimentos/porções/confiança; nutrientes vêm do catálogo ou de
  entrada manual por 100 g. Gramas são a única unidade de porção nesta versão.
- Falhas Gemini expõem diagnóstico seguro e prazo de espera em `falha`; não há
  retry/fallback de modelo automático. Reprocessamento antecipado retorna 429
  com Retry-After. Consultar [diagnóstico e cotas](docs/GEMINI-DIAGNOSTICO-E-COTAS.md).
- Ranking automático usa o nome curto; a busca manual considera nome e descrição,
  incluindo equivalências `c/`/`s/` e `com`/`sem`. O playground compara preparo e nutrientes
  por 100 g e mantém revisão/confirmação humanas. Melhorias do ranking, Open Food
  Facts, normalização de imagens e telas mobile continuam pendentes.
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
