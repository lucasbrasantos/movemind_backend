# Alimentação V2.1: busca indexada e decisão por evidências

A opção `AnaliseRefeicao:Fluxo=Novo` executa a V2.1. `Legado` continua usando os
métodos originais. A V2 anterior está preservada no commit `6880026`; não há um
terceiro fluxo configurável. Open Food Facts e telas mobile continuam pendentes.

Organização de 20/10: [metodologia e evidências](performance/alimentacao-v2.1/README.md)
mantêm consolidados e exemplos no Git; resultados brutos foram arquivados em ZIP
externo verificável. O [plano de estimativas ancoradas](PLANO-ESTIMATIVAS-ANCORADAS.md)
registra a melhoria futura do abacate/temperos, sem alterar esta implementação.

## Configuração e atualização do banco

```json
{
  "AnaliseRefeicao": {
    "Fluxo": "Novo",
    "NovoFluxo": {
      "EstimativaIAHabilitada": true,
      "MaxPreCandidatosPorItem": 50,
      "MaxCandidatosInternos": 15,
      "ProcessamentoLimiteSegundos": 240
    }
  },
  "SeedNutricional": { "Enabled": false }
}
```

Esses limites já têm defaults nas Options. O modelo e as credenciais continuam nas
configurações existentes do servidor. As credenciais locais não foram alteradas.
Reinicie a API após mudar as opções. O prazo efetivo continua cobrindo até três
chamadas Gemini, armazenamento e margem; não há repetição ou troca automática de modelo.

A migration `BuscaNutricionalV21` foi gerada com o tooling oficial EF Core 8.0.6.
Ela adiciona `Alimento.VersaoIndiceBusca` e `AlimentoTermoBusca`, sem mudar refeições
anteriores. O índice tem chave única por alimento/tipo/termo e acesso por
termo/tipo/alimento; outro índice localiza alimentos ainda não indexados.
A migration `CoberturaLeiturasNutricaoV21`, também gerada pelo EF, acrescenta
INCLUDEs aos índices existentes de AlimentoFonte e AlimentoNutriente para reduzir
lookups. Ambas foram aplicadas e testadas primeiro no `movemind_temp1`.

Após migrations, Identity e o seeder opcional, o bootstrap preenche o índice em
lotes transacionais de 250 alimentos, sob o mesmo `sp_getapplock` do importador.
O preenchimento independe de `SeedNutricional:Enabled`: bancos já importados pelo
Python também são indexados. Cada alimento guarda a versão concluída; um reinício
retoma os pendentes. O importador .NET atualiza os termos no mesmo commit dos
dados e checkpoint do lote. Repetir a indexação não duplica termos.

Se a indexação for interrompida, a API mantém o registro manual acessível; a busca
informa indisponibilidade recuperável e o próximo startup retoma o índice. Não há
varredura completa do catálogo como fallback de uma requisição. Importadores
externos que alterarem nomes/descrições após esta versão devem invalidar
`VersaoIndiceBusca=0` nos alimentos afetados e executar o bootstrap antes da busca.

## Fluxo completo: controller, SQL, Gemini e revisão

1. `POST /api/v1/me/registros/refeicoes/analises`, multipart com `Imagem` e
   `IdRequisicao`: o controller obtém o proprietário do JWT e chama `CriarAsync`.
   Idempotência e validação da imagem permanecem. A análise é persistida, a foto
   vai ao bucket privado e somente depois o trabalho fica pendente. Resposta 202.
2. O worker cria escopos e chama `ProcessarProximaAsync2`. A reserva no SQL usa
   versão de concorrência; somente quem gravar a reserva processa a análise.
   As consultas de controle em cada etapa impedem publicar resultado após
   cancelamento, expiração ou perda da reserva.
3. `IdentificarAsync2` faz a **primeira chamada Gemini**, com foto e uma função
   estruturada para todos os itens. Além de nome, preparo, gramas e confiança,
   solicita `alimentoBase`, `forma` e `ingredientesVisiveis`. São evidências
   visuais, sem inventar sal, óleo ou ingredientes ocultos. O servidor gera os IDs.
4. `SugerirEmLoteAsync2` normaliza os termos do prato, incluindo equivalências
   como aipim/macaxeira/mandioca e torrado/tostado. Um comando parametrizado com
   `OPENJSON`, temporárias da sessão, CTE e `ROW_NUMBER ... PARTITION BY ItemId` recupera até **50 linhas
   por item**, priorizando a identidade no nome e o preparo. Forma, preparo,
   qualificadores e partes do ovo são filtrados antes do corte. Não há TOP global.
   Somente esses registros passam pelo ranking em C#. Ele exige identidade
   primária, compatibilidade de forma/preparo, partes de ovo e ingredientes
   visíveis de uma preparação composta. Torta com pão não representa torrada.
   Termos e validações são agregados em conjunto no SQL; as temporárias são
   removidas ao final. `alimentoBase` vazio usa o nome identificado. Sal, óleo e
   açúcar só são retirados da identidade quando aparecem como qualificadores.
5. O ranking mantém até 15 candidatos internos distintos por item. Uma segunda
   consulta carrega os sete nutrientes do resumo apenas para os IDs finais
   distintos. As sugestões incluem a composição por 100 g; não são a base inteira.
6. `CorrelacionarAsync2` faz a **segunda chamada Gemini para o prato inteiro**.
   Reenvia foto, steps originais, assinaturas e resultado da função. `store=false`:
   esse contexto fica em memória no backend e precisa acompanhar cada chamada.
   Não há memória implícita do provedor nem uma chamada por alimento.
7. O retorno traz candidato escolhido, adequação nutricional, suficiência da
   identidade/composição, código do motivo e confiança. O backend valida o
   contrato, os IDs permitidos e a compatibilidade, e deriva a decisão pública.
   Uma confiança alta sozinha não aprova um alimento.
8. Se existir item elegível e `EstimativaIAHabilitada=true`,
   `EstimarNutrientesAsync2` faz **uma terceira chamada com todos os elegíveis**.
   Só então pede nutrientes por 100 g. Quantidades, unidades, precisão, limites e
   coerência da massa são validados. Zero, ausência e traço permanecem distintos.
   Uma resposta sem composição válida não se torna confirmável como estimativa.
9. O resultado fica `AguardandoConfirmacao`. O playground já preenche cada
   principal TBCA ou estimativa validada; alternativas ficam em **Trocar alimento**.
   A pessoa confere porções, ajusta o que precisar e confirma uma única vez.
10. Prévia e confirmação resolvem a base no servidor. IDs TBCA novos são lidos em
    lote; referências IA usam somente o resultado validado da análise daquele
    proprietário. `CriarAsync` grava refeição, itens, snapshots e associação da
    análise atomicamente. Repetições idênticas retornam a refeição existente.
11. Histórico e resumo usam projeções de leitura, sem transportar os JSONs internos
    da base/proveniência repetidos a cada nutriente. A edição de gramas usa a base
    histórica; troca de alimento carrega a base atual do novo ID. Exclusão retira
    o registro do histórico e o worker conclui a remoção idempotente da foto.

Foto sem alimento termina após uma chamada. Um prato com alimentos normalmente
usa duas; a terceira atende todos os elegíveis juntos. Indisponibilidade do
catálogo/correlação não significa ausência de equivalente e não dispara uma
estimativa especulativa. Itens válidos são preservados nas falhas parciais.
Uma falha SQL na busca de candidatos ou nutrientes gera
`CATALOGO_CONSULTA_FALHOU`, preservando a identificação sem disparar estimativa.

```mermaid
sequenceDiagram
    participant App
    participant API
    participant SQL
    participant Storage as Supabase privado
    participant Worker
    participant Gemini
    App->>API: POST analises (foto + UUID)
    API->>SQL: Criar analise recebendo imagem
    API->>Storage: Upload privado
    API->>SQL: Disponibilizar como pendente
    API-->>App: 202 + ID
    Worker->>SQL: Reservar trabalho com concorrencia
    Worker->>Storage: Ler foto
    Worker->>Gemini: IdentificarAsync2 (foto)
    Gemini-->>Worker: Nome, base, forma, preparo, ingredientes, gramas
    Worker->>SQL: Batch de candidatos para o prato
    SQL-->>Worker: Ate 50 por item antes do ranking C#
    Worker->>SQL: Nutrientes dos IDs finais distintos
    Worker->>Gemini: CorrelacionarAsync2 (foto + contexto + candidatos)
    Gemini-->>Worker: Evidencias por item
    opt Identidade e composicao suficientes, sem equivalente adequado
        Worker->>Gemini: EstimarNutrientesAsync2 (um lote dos elegiveis)
        Gemini-->>Worker: Nutrientes por 100 g + hipoteses
    end
    Worker->>SQL: Salvar resultado aguardando confirmacao
    App->>API: GET analises/ID
    API-->>App: Principal pronto ou pendencia explicada
    App->>API: POST refeicoes (itens revisados + UUID)
    API->>SQL: Refeicao + itens + snapshots em transacao
    API-->>App: 201 + refeicao e nutrientes
```

## As três situações após a correlação

| Evidência validada | Decisão pública | Consequência |
|---|---|---|
| Candidato permitido, compatível e nutricionalmente adequado | `TBCA` | Principal preenchido; duas chamadas |
| Sem candidato adequado, identidade e composição suficientes | `EstimarIA` | Terceira chamada opcional; fonte `IAEstimada` se válida |
| Identidade ou composição insuficiente | `RevisaoNecessaria` | Solicitar informação/escolha; não estimar às cegas |

Essas situações podem ocorrer no **mesmo prato**, por item. A confirmação humana
continua obrigatória em todas elas. Gramas ausentes também exigem preenchimento.

### Arroz cozido: TBCA

Primeira resposta: arroz, base arroz, preparo cozido, aproximadamente 150 g.
O SQL retorna variantes preparadas, sem confundir farinha ou receita que apenas
contém arroz. Na segunda chamada o Gemini escolhe, por exemplo, um arroz branco
cozido adequado entre os IDs permitidos:

```json
{
  "candidatoAdequado": true,
  "identidadeSuficiente": true,
  "composicaoSuficienteParaEstimar": true,
  "codigoMotivo": "CANDIDATO_ADEQUADO",
  "alimentoId": 123,
  "confianca": 0.9
}
```

O ID é ilustrativo; use o ID real retornado. O backend publica `decisao=TBCA`,
`fonteDados=TBCA`, o principal e `motivoEstimativa=NAO_NECESSARIA`. Confirmar envia
`{ "alimentoId": 123, "gramas": 150 }`. A composição vem da TBCA e é multiplicada
por 1,5 no servidor, sem aceitar nutrientes do cliente para esse item.

### Torrada com tomate e queijo: estimativa

Primeira resposta: nome torrada com tomate e queijo, base pão, forma torrada,
preparo tostado e os dois ingredientes visíveis. Não encontrar equivalente completo
é diferente de não identificar a composição. Pão simples e torta com pão são
descartados. A segunda resposta informa:

```json
{
  "candidatoAdequado": false,
  "identidadeSuficiente": true,
  "composicaoSuficienteParaEstimar": true,
  "codigoMotivo": "SEM_EQUIVALENTE_ADEQUADO",
  "alimentoId": null,
  "confianca": 0.75
}
```

O servidor deriva `EstimarIA` e inclui só esse item no lote da terceira chamada.
A composição aproximada é rotulada `IAEstimada`, com modelo, hipóteses, data e
prompt `nutricao21-estimativa-r1` na proveniência. Para 60 g, o payload final usa
`{ "analiseItemId": "UUID-REAL-DO-ITEM", "gramas": 60 }`; os nutrientes não saem
do navegador. Se a flag estiver desligada, `motivoEstimativa=DESABILITADA` explica
por que não houve terceira chamada. Timeout/valores inválidos têm motivos distintos.

### Mistura visualmente indefinida: revisão

Uma massa com ingredientes indistinguíveis pode ter identidade insuficiente ou
composição insuficiente. O motivo será `IDENTIDADE_INSUFICIENTE` ou
`COMPOSICAO_INSUFICIENTE`. Não basta faltar receita exata para bloquear uma
preparação reconhecível; a insuficiência deve impedir uma estimativa razoável.
O item fica pendente para informar o alimento, buscar no catálogo, cadastrar
manualmente ou remover. Os demais itens do prato continuam preenchidos.

## Contrato aditivo e diagnóstico

As rotas, envelopes e `versaoFluxo=2` permanecem compatíveis. Novos resultados têm
`versaoImplementacao="2.1"` e `etapasExecutadas`. Registros V2 antigos são lidos
como `2.0`; Legado como `1.0`, sem reescrever análises anteriores. A marca completa
da implementação é gravada na reserva e preservada mesmo na falha; análises
antigas/sem marcador continuam inferidas como 2.0 ou 1.0, sem evidências inventadas.

Por alimento, os campos novos são `alimentoBase`, `forma`, `ingredientesVisiveis`,
`candidatoAdequado`, `identidadeSuficiente`, `composicaoSuficienteParaEstimar`,
`codigoMotivo`, `estimativaSolicitada`, `estimativaConcluida` e `motivoEstimativa`.
Os motivos da estimativa incluem `NAO_NECESSARIA`, `DESABILITADA`, `CONCLUIDA`,
`NUTRIENTES_INSUFICIENTES`, `FALHA_PROVEDOR` e os códigos de insuficiência. O
playground traduz esses estados; não apresenta falha técnica como alimento ausente.

Prompts da V2.1: `nutricao21-identificacao-r1`, `nutricao21-correlacao-r1` e
`nutricao21-estimativa-r1`. A string histórica `nutricao-v2.1` usada na antiga V2
não identifica estes prompts novos.

## Testar o ciclo completo com um prato misto

Use o playground `/dev/nutricao/` ou os mesmos endpoints autenticados do Postman.
Comece com **novo UUID de upload**: resultados persistidos da V2 não são recalculados
automaticamente após atualizar código ou importar alimentos.

1. Envie `POST /api/v1/me/registros/refeicoes/analises`, multipart `Imagem` e
   `IdRequisicao`. Guarde `payload.id`; o retorno 202 não é uma refeição confirmada.
2. Consulte `GET /api/v1/me/registros/refeicoes/analises/{id}` até o estado 4.
   Confira `versaoImplementacao=2.1`, `etapasExecutadas` e os motivos por item.
   O endpoint `/analises/requisicoes/{uuid}` recupera a mesma análise caso a
   resposta do upload tenha sido perdida; ele não inicia outra identificação.
3. Suponha arroz TBCA e torrada estimada. Ambos chegam preenchidos. Conferir os
   gramas basta para avançar; **Trocar alimento** carrega alternativas persistidas
   daquele item, sem outra chamada Gemini. Um terceiro item indefinido exige busca,
   descrição manual ou remoção explícita; não deve ser omitido silenciosamente.
4. `POST /api/v1/me/registros/refeicoes/previa` calcula sem gravar. Exemplo com
   **IDs ilustrativos**, a substituir pelos retornados na sua análise:

```json
{
  "analiseId": 321,
  "dataHoraRegistro": "2026-10-17T12:00:00",
  "descricao": "Arroz e torrada com cobertura",
  "categoria": "Almoço",
  "itens": [
    { "alimentoId": 123, "gramas": 150 },
    { "analiseItemId": "8b7d605a-69ea-49f1-9f7a-4c7159a871a1", "gramas": 60 }
  ]
}
```

O primeiro item usa a base TBCA do servidor. O segundo referencia a estimativa
validada da análise desse usuário; o cliente não envia nutrientes IA. O retorno
contém quantidades consumidas, totais, completude e `possuiEstimativas=true`.

5. Confirme com `POST /api/v1/me/registros/refeicoes`, usando o mesmo conteúdo e
   acrescentando um **novo `idRequisicao` de confirmação**. A operação responde
   201 com a refeição. Repetir o UUID com o mesmo conteúdo recupera essa refeição;
   mudar o conteúdo com a mesma chave retorna 409. Só aqui ela entra no histórico.
6. Confira `GET /api/v1/me/registros/refeicoes/{id}`, histórico e
   `/resumo-diario?data=2026-10-17`. `GET /{id}/foto` assina uma URL temporária.
   Edite com PUT enviando versão e IDs dos itens: alterar 150 para 200 g recalcula
   a base histórica; selecionar outro alimento usa nova base. DELETE exclui a
   refeição e o worker limpa a foto. A consulta por `/requisicoes/{uuid}` serve à
   recuperação de uma confirmação cuja resposta foi perdida.

Data de refeição é civil de Brasília, sem `Z`. Na interface ideal, o caminho comum
é foto → espera → conferir porções → confirmar. Prévia, candidatos e diagnóstico
continuam disponíveis para inspeção, sem obrigar o usuário a selecionar cinco opções.

## Consultas e performance

O relatório reproduzível e os planos estão em
[performance/alimentacao-v2.1](performance/alimentacao-v2.1/README.md).
**Três SELECTs** referem-se à prévia de itens TBCA sem referências de análise:
usuário, metadados dos IDs distintos e bases nutricionais completas desses IDs.
Confirmação, fila, autorização, histórico e limpeza têm outras consultas legítimas;
o fluxo inteiro não foi reduzido a três consultas. Gravações continuam proporcionais
aos itens/snapshots e não foram omitidas da auditoria.

Resultados locais medidos não garantem latência ou precisão de foto em produção.
A avaliação pequena com fotos registra itens prontos sem edição e motivos de
intervenção; não mede acurácia nutricional nem peso real do prato.
