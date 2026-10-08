# Testar a API MoveMind no Postman

Collection atualizada: **`MoveMind - API V2.3 Onboarding.postman_collection.json`**. O arquivo existente e seu `_postman_id` foram preservados. Em 08/10/2026, a conferência dos controllers encontrou **43 operações HTTP**; todas estão representadas. A collection contém **54 requisições e 30 exemplos salvos**, incluindo variações do mesmo endpoint.

## Preparar

1. Inicie `MoveMind.API` no ambiente Development. Para os testes desta entrega, sua conexão deve apontar para **`movemind_temp1`**; confira antes de iniciar, pois o backend aplica migrations no startup.
2. Importe o JSON atualizado no Postman e atualize/substitua a collection anterior quando o aplicativo oferecer essa opção.
3. Nas variáveis da collection, configure `baseUrl`, `email` e `password`. A URL do perfil Development é `http://localhost:5013` ou `https://localhost:7077`; o arquivo mantém a URL HTTPS já existente. Se a API estiver em outra porta, ajuste a variável.
4. Execute **Auth → Login**. O script salva `token`, `usuarioId` e `aspNetUserId`. Para criar uma conta de teste, use **Auth → Register**, que também salva a sessão.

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
3. O POST retorna **202**, salva `analiseId` e disponibiliza o estado. Envie **Consultar estado e sugestões** até receber **`AguardandoConfirmacao`**. A consulta não dispara outra inferência. Confira os alimentos, preparo, gramas estimados, confiança de 0 a 1 e até cinco candidatos por item.
4. Revise `alimentoId` e `porcaoGramas`. O exemplo usa **150 g**; ele não aceita a porção da IA automaticamente. Para fotos com vários alimentos, acrescente os itens revisados ao array do body de prévia/confirmação.
5. **3 - Revisão e confirmação → Prévia com alimento TBCA**. Para 150 g de abacate, gordura detalhada = **9,315 g**, resumo = **9,32 g**. Valores ausentes e traços continuam distintos de zero.
6. Envie **Confirmar refeição revisada**. Retorna **201**, salva `refeicaoId`, `refeicaoVersao` e o formulário completo para edição. **Reenviar a mesma confirmação** deve retornar **200** com o mesmo ID.
7. **4 - Histórico e edição** permite listar, consultar detalhes, recuperar a confirmação pela chave, obter a foto privada e resumir o dia. Os endpoints de foto retornam `payload.url` e `expiraEmUtc`; abra a URL no navegador dentro de cinco minutos.
8. **Editar porção preservando o snapshot** usa o último POST/GET/PUT, conserva IDs, data, versão e os demais itens e muda os gramas do primeiro item para `porcaoEdicaoGramas` (default **200**). O body `{{refeicaoEdicaoCorpo}}` é montado pelo pre-request script; o exemplo salvo mostra o JSON completo. Troca de alimento/composição exige ajustar o formulário explicitamente. Após 409 de concorrência, consulte os detalhes novamente.
9. **7 - Cancelamento e exclusão → Excluir refeição** retorna 204 e remove a refeição do histórico imediatamente. O worker limpa a foto no Supabase. **Conferir refeição excluída** deve retornar 404. Cancelar análise é uma alternativa para análises que ainda não foram confirmadas.

Os exemplos salvos em **Examples** são ilustrativos; seus IDs/UUIDs não são registros fixos do banco. A resposta de catálogo ilustrativa reduz os nutrientes aos seis principais; a resposta real contém todos os componentes disponíveis.

**Após a carga completa:** inicie outro ciclo com novo `analiseIdRequisicao`. Sugestões de análises anteriores permanecem salvas com o catálogo disponível naquele momento. Os endpoints **02 - Consultar estado e sugestões** e **03 - Recuperar upload pela requisição** devolvem a mesma análise; o primeiro localiza por ID, o segundo pelo UUID do upload. Nenhum deles refaz a inferência/busca. Reprocessamento só é aceito para falha recuperável. A busca atual usa nomes, sem a descrição/preparo completo da TBCA; a próxima etapa avaliará melhorias.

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

## Validação desta atualização

O JSON passou no schema oficial Postman v2.1. Foram conferidas as 43 operações dos controllers, as variáveis utilizadas, a sintaxe de 65 scripts e a execução dos scripts com os 30 exemplos salvos. UUIDs estáveis e repetição do reprocessamento foram verificados sem gerar uma nova operação.

Foram exercitadas **34 requisições HTTP a partir do arquivo**, usando uma conta de teste própria no `movemind_temp1`: autenticação, catálogo, prévias, registros manuais, repetição de confirmação, edição, histórico/resumo, validações 400 e cadastro/edição/exclusão de água/sono. Os registros criados foram excluídos e a API de teste foi encerrada. O ciclo real com Gemini/Supabase já foi validado na entrega do backend; nesta atualização, seus exemplos e contratos foram conferidos, sem nova inferência. A importação/interação na interface do Postman será feita pelo usuário.
