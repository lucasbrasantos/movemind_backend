# Testar a API MoveMind no Postman

Para disparar o aviso de teste do Android pelo Postman ou Swagger, siga o [guia de push](../docs/PUSH.md).

Home V2 (23/10/2026): **Metas → Alimentação** acrescenta consulta, snapshot completo
e remoção dos quatro alvos. Execute GET antes do PUT para capturar
`alimentacaoMetasVersao`; ajuste valores/data manualmente e não repita PUT após
falha de comunicação. `null` remove, campo omitido é validação e versão antiga
retorna 409. A coleção atual contém **73 requisições e 49 exemplos salvos**.
Exemplos e regras em [METAS-ALIMENTARES.md](../docs/METAS-ALIMENTARES.md).

Etapa 1: a coleção gera `X-Request-ID` por chamada e confere seu retorno. A pasta
**Diagnostico - exemplos de erros** acrescenta cinco GETs e exemplos 404 de rota,
refeição, confirmação e análises. Antes da Home V2 eram 70 requisições e 46 exemplos; os IDs
dos exemplos são ilustrativos. Códigos e implantação em
[ERROS-E-DIAGNOSTICO.md](../docs/ERROS-E-DIAGNOSTICO.md). Publicar a API primeiro.

Collection atualizada: **`MoveMind - API V2.3 Onboarding.postman_collection.json`**. O arquivo existente e seu `_postman_id` foram preservados. Atualizada em 23/10/2026 com metas alimentares, cadastro pendente, códigos, Google e diagnóstico HTTP, preservando a prévia de edição histórica, fluxo V2, alternativas e exemplos de IAEstimada. A collection contém **73 requisições e 49 exemplos salvos**, incluindo variações do mesmo endpoint. A prévia de edição continua documentada no Swagger.

## Preparar

1. Inicie `MoveMind.API` no ambiente Development. Para os testes desta entrega, sua conexão deve apontar para **`movemind_temp1`**; confira antes de iniciar, pois o backend aplica migrations no startup.
2. Importe o JSON atualizado no Postman e atualize/substitua a collection anterior quando o aplicativo oferecer essa opção.
3. Nas variáveis da collection, configure `baseUrl`, `email` e `password`. A URL do perfil Development é `http://localhost:5013` ou `https://localhost:7077`; o arquivo mantém a URL HTTPS já existente. Se a API estiver em outra porta, ajuste a variável.
4. Execute **Auth → 02 - Login por senha**. Conta confirmada salva `token`, `usuarioId` e `aspNetUserId`. Se retornar desafio, preencha `authCodigo` localmente e use **03 - Confirmar email e entrar**. Cadastro em **01 - Cadastro pendente** salva somente `authDesafioId`, sem JWT.

## Autenticação por código e Google (22/10/2026)

A coleção agora possui 70 requisições. Cadastro, confirmação, reenvio,
recuperação, Google/vínculo e métodos de acesso estão na pasta Auth. O restante
dos fluxos e os exemplos de alimentação foram preservados.

`authDesafioId` é preenchido automaticamente a partir do payload, inclusive em
erro de envio ou confirmação pendente. `authCodigo`, `authNovaSenha` e
`firebaseIdToken` devem ser informados apenas no ambiente local de teste.
Não exportar tokens, senhas ou códigos preenchidos. O token Firebase deve vir
do SDK no fluxo Google e não é um access token Google nem o JWT MoveMind.
Após recuperação bem-sucedida, o script remove o token da coleção; entre de novo.

O vínculo exige um `token` MoveMind de autenticação recente e Google com o mesmo
e-mail. Para nome Google ausente, preencher `authNomeGoogle` e repetir a entrada.
Gmail dedicado requer configuração SMTP no backend, conforme [guia](../docs/AUTH.md).

As credenciais Gemini/Supabase continuam no `appsettings.json` do servidor. Não é necessário configurá-las no Postman. Datas auxiliares são calculadas em Brasília; `dataConsulta` vazia usa hoje. Datas de registros civis são enviadas sem `Z`.

## Primeiro teste, sem foto

Abra **Alimentação → 5 - Registro manual**:

1. Envie **01 - Prévia manual sem nutrientes**. Retorna 200 sem gravar, com totais incompletos.
2. Envie **02 - Registrar manual sem nutrientes**. Retorna 201 e salva `refeicaoManualId`. Repetir a mesma requisição retorna 200 com o mesmo registro.
3. Os exemplos **03/04** usam seis nutrientes informados **por 100 g**. Funcionam sem depender de Gemini, Supabase ou catálogo TBCA.

Para consultar/excluir esses registros pelas rotas da pasta de histórico, copie o ID manual desejado para `refeicaoId` e execute **Detalhes e versão atual** antes de editar. Essa troca substitui a seleção do fluxo principal.

## Teste completo com imagem

Use **Alimentação**, na ordem:

1. **1 - Catálogo TBCA → Buscar alimentos (abacate)**. A busca salva o primeiro resultado em `alimentoId`; confira o alimento selecionado. **Nutrientes por 100 g** mostra sua composição. O `movemind_temp1` recebeu a carga completa em 08/10/2026: 5.869 alimentos. O abacate continua sendo um controle com 41 componentes. Altere `Busca` para testar outros nomes; variantes podem ter o mesmo nome curto, então confira `descricao` no detalhe antes de selecionar seu ID.
2. **2 - Análise da foto → Enviar foto para análise**. Em **Body → form-data**, mantenha `Imagem` como **File** e selecione uma foto JPEG, PNG ou WebP de até 5 MiB. `IdRequisicao` usa o UUID gerado pelo script. Deixe o Postman preencher o `Content-Type`/boundary.
3. O POST retorna **202**, salva `analiseId` e disponibiliza o estado. Envie **Consultar estado e sugestões** até receber **`AguardandoConfirmacao`**. A consulta não dispara outra inferência. Confira os alimentos, preparo, gramas estimados, confiança de 0 a 1. No Novo, cada item traz um principal preenchido ou uma estimativa identificada; no Legado, até cinco candidatos por item.
4. Revise `alimentoId` e `porcaoGramas`. O exemplo usa **150 g**; ele não aceita a porção da IA automaticamente. Para fotos com vários alimentos, acrescente os itens revisados ao array do body de prévia/confirmação.
5. **3 - Revisão e confirmação → Prévia com alimento TBCA**. Para 150 g de abacate, gordura detalhada = **9,315 g**, resumo = **9,32 g**. Valores ausentes e traços continuam distintos de zero.
6. Envie **Confirmar refeição revisada**. Retorna **201**, salva `refeicaoId`, `refeicaoVersao` e o formulário completo para edição. **Reenviar a mesma confirmação** deve retornar **200** com o mesmo ID.
7. **4 - Histórico e edição** permite listar, consultar detalhes, recuperar a confirmação pela chave, obter a foto privada e resumir o dia. Os endpoints de foto retornam `payload.url` e `expiraEmUtc`; abra a URL no navegador dentro de cinco minutos.
8. **Editar porção preservando o snapshot** usa o último POST/GET/PUT, conserva IDs, data, versão e os demais itens e muda os gramas do primeiro item para `porcaoEdicaoGramas` (default **200**). O body `{{refeicaoEdicaoCorpo}}` é montado pelo pre-request script; o exemplo salvo mostra o JSON completo. Troca de alimento/composição exige ajustar o formulário explicitamente. Após 409 de concorrência, consulte os detalhes novamente.
9. **7 - Cancelamento e exclusão → Excluir refeição** retorna 204 e remove a refeição do histórico imediatamente. O worker limpa a foto no Supabase. **Conferir refeição excluída** deve retornar 404. Cancelar análise é uma alternativa para análises que ainda não foram confirmadas.

Os exemplos salvos em **Examples** são ilustrativos; seus IDs/UUIDs não são registros fixos do banco. A resposta de catálogo ilustrativa reduz os nutrientes aos seis principais; a resposta real contém todos os componentes disponíveis.

**Após a carga completa:** inicie outro ciclo com novo `analiseIdRequisicao`. Sugestões de análises anteriores permanecem salvas com o catálogo disponível naquele momento. Os endpoints **02 - Consultar estado e sugestões** e **03 - Recuperar upload pela requisição** devolvem a mesma análise; o primeiro localiza por ID, o segundo pelo UUID do upload. Nenhum deles refaz a inferência/busca. Reprocessamento explícito exige falha recuperável e respeito ao prazo indicado; no V2 também atende resultado parcial com falha de provedor. A busca V2 considera nome, descrição/preparo e sinônimos antes da correlação com foto/contexto.

## Fluxo Novo: principais já preenchidos

O contrato mantém `versaoFluxo=2`. Resultados V2.1 acrescentam
`versaoImplementacao="2.1"`, `etapasExecutadas`, evidências da correlação e
`estimativaSolicitada`/`estimativaConcluida`/`motivoEstimativa` por item. As mesmas
requisições continuam funcionando; consulte o [guia V2.1](../docs/ALIMENTACAO-CORRELACAO-V2.1.md).

1. Configure `AnaliseRefeicao:Fluxo=Novo` no backend e reinicie a API.
2. Faça upload e consulte a análise até `AguardandoConfirmacao` (versão 2).
   Os scripts dos GETs 02/03 preparam `refeicaoAnaliseV2` uma vez por análise,
   sem substituir o formulário editado durante consultas repetidas.
3. Revise a variável `refeicaoAnaliseV2`: gramas, descrição, categoria e itens.
   Itens TBCA usam `alimentoId`; estimados usam `analiseItemId`. Não enviar
   nutrientes junto de `analiseItemId`; o servidor resolve a base validada.
   Itens pendentes exigem escolha ou entrada manual; gramas null devem ser preenchidos.
4. Abra **8 - Correlação V2 (fluxo Novo)** para calcular a prévia e confirmar.
   O mesmo UUID/corpo permite repetir uma confirmação sem duplicar a refeição.
5. Para trocar, use **2 - Análise da foto → 05 - Alternativas V2 do item**, com
   `analiseItemId` igual ao `itemId` do alimento desejado. Retorna até cinco
   alternativas sem outra inferência. Também pode pesquisar o catálogo.
6. Histórico, edição e exclusão são os mesmos contratos. `possuiEstimativas`
   identifica valores IA separadamente de completude. A edição de gramas
   mantém a base histórica e a fonte da estimativa.

Os exemplos V2 são ilustrativos e reduzem os nutrientes para facilitar leitura;
IDs/UUIDs devem vir do teste real. Categoria/observações são sugestões editáveis.
Ao iniciar outro ciclo, limpe também `refeicaoV2AnaliseId` e `refeicaoAnaliseV2`.
O playground faz essa composição interativa sem editar JSON. Veja
[Alimentação V2 e seeder](../docs/ALIMENTACAO-CORRELACAO-V2.md).

## Reenvio, nova operação e falhas

Os UUIDs são criados **uma vez quando a variável está vazia**. Para repetir uma operação após uma resposta perdida, mantenha chave e conteúdo. Para iniciar outra operação, limpe sua chave na collection:

| Operação | Variável |
|---|---|
| Novo upload | `analiseIdRequisicao` |
| Nova confirmação com análise | `refeicaoIdRequisicao` |
| Nova tentativa da mesma foto | `reprocessamentoIdRequisicao` |
| Novo registro manual sem nutrientes | `refeicaoManualIdRequisicao` |
| Novo registro manual com nutrientes | `refeicaoManualNutrientesIdRequisicao` |

Para começar outro ciclo com foto, limpe também `analiseId`, `analiseEstado`, `analisePodeReprocessar`, `refeicaoId`, `refeicaoVersao`, `refeicaoSnapshotEdicao` e as chaves de confirmação/reprocessamento. Execute upload/consulta novamente. O script nunca gera outro UUID só porque você clicou Send novamente.

**Recuperar upload pela requisição** não depende de `analiseId`; **Recuperar confirmação pela requisição** não depende de `refeicaoId`. Use essas consultas após uma resposta perdida.

Em **6 - Reprocessamento e validações**:

- Reprocessar exige uma consulta que retorne `Falhou` e `podeReprocessar=true`. Usa a mesma imagem e retorna 202; repetir uma chave já aceita não cria outra tentativa. Não há retry automático.
- Confirmar com chave já usada e descrição diferente retorna 409.
- Prévia com zero gramas e nutrientes manuais junto de `AlimentoId` retornam 400, sem gravar.

Análises sem confirmação expiram em 24 horas. Uma análise expirada/cancelada não aceita resultado atrasado nem confirmação; refeição manual continua disponível.

Use estas pastas de forma interativa: aguarde o processamento e revise os itens. As variações manuais, falhas e exclusões não formam um único cenário de execução integral no Runner. Os scripts interrompem requisições com IDs obrigatórios ausentes usando [`pm.execution.skipRequest`](https://learning.postman.com/docs/tests-and-scripts/write-scripts/postman-sandbox-reference/pm-execution/).

## Outros endpoints conferidos

Sistema, Auth, Me, prioridades, perfil de saúde, metas, registros de água/sono e Admin já estavam representados. Foi incluído **Registros → Agua → Atualizar Agua (PUT)**.

Os POSTs de água/sono agora salvam `registroAguaId`/`registroSonoId`. A edição de sono envia `OrigemRegistro: 1` e usa datas da última noite encerrada em Brasília; ajuste o intervalo se houver um registro sobreposto. As listagens/resumos têm filtros de datas/paginação prontos, com alternativas de intervalo desativadas para evitar combinação inválida. Admin exige token com role `Admin`.

Detalhes do backend: [contratos, configuração e operação](../docs/ALIMENTACAO-BACKEND.md).

A mesma coleção/guia também é versionada em `postman/` no repositório do backend,
com credenciais vazias, para testes em outros ambientes. Ao atualizar esta pasta
compartilhada, sincronizar a cópia do backend antes do commit.

## Validação desta atualização anterior (08/10/2026)

O JSON passou no schema oficial Postman v2.1. Foram conferidas as 43 operações dos controllers, as variáveis utilizadas, a sintaxe de 65 scripts e a execução dos scripts com os 30 exemplos salvos. UUIDs estáveis e repetição do reprocessamento foram verificados sem gerar uma nova operação.

Foram exercitadas **34 requisições HTTP a partir do arquivo**, usando uma conta de teste própria no `movemind_temp1`: autenticação, catálogo, prévias, registros manuais, repetição de confirmação, edição, histórico/resumo, validações 400 e cadastro/edição/exclusão de água/sono. Os registros criados foram excluídos e a API de teste foi encerrada. O ciclo real com Gemini/Supabase já foi validado na entrega do backend; nesta atualização, seus exemplos e contratos foram conferidos, sem nova inferência. A importação/interação na interface do Postman será feita pelo usuário.

## Validação V2 (09/10/2026)

Sintaxe dos 71 scripts e cobertura das 44 operações conferidas contra o Swagger. O ciclo
real foi testado no movemind_temp1: Supabase, Gemini nas três etapas, prévia,
confirmação no playground, repetição idempotente, histórico, edição mantendo
IAEstimada, foto temporária e exclusão. A importação na UI do Postman fica
para o usuário; requisições/exemplos foram preparados na collection.

## V2.1 (18/10/2026)

Rotas e requests da collection continuam válidos; o contrato novo é aditivo.
Use novo UUID de upload e confira `versaoImplementacao=2.1`. Os campos de evidência
e `motivoEstimativa` explicam TBCA, terceira chamada ou revisão necessária.
O [guia completo](../docs/ALIMENTACAO-CORRELACAO-V2.1.md) traz o exemplo misto
TBCA/IA e o passo a passo até edição/exclusão; SQL e planos estão no
[relatório](../docs/performance/alimentacao-v2.1/README.md).
# Prévia de edição para o mobile

Na pasta **Alimentação → Histórico e edição**, execute **04b - Prévia de edição
com base histórica (sem gravar)** antes do PUT. Usa `refeicaoId`, a `versao` e
os IDs dos itens atuais. Altere os gramas no corpo para conferir o cálculo sem
gravar. Não atualiza as variáveis da refeição; uma versão antiga retorna 409.

## Metas guiadas e prioridade alimentar

Metas → Alimentacao → 04 calcula uma prévia de manutenção para um adulto de
25 anos/70 kg/175 cm, sem gravar ou atualizar variáveis de metas. A aceitação
continua explícita no aplicativo. Prioridades aceita os três domínios.
Contrato, fontes e implantação: [Metas alimentares](../docs/METAS-ALIMENTARES.md).
