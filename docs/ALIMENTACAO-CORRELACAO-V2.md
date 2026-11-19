# Alimentação V2: correlação com a foto e seed do catálogo

> Referência histórica da V2 (`6880026`). O fluxo `Novo` agora executa a
> [V2.1](ALIMENTACAO-CORRELACAO-V2.1.md), com busca indexada, leitura de refeições
> em lote e decisões por evidências. Os contratos anteriores continuam válidos.

Implementação de 09/10/2026. Mantém confirmação humana, fila SQL, armazenamento
privado e contratos de refeições. Open Food Facts, compressão de imagens e
telas mobile continuam para uma próxima etapa.

## Fluxo e organização do código

1. O controller recebe a foto e o UUID, persiste a análise e confirma o upload
   privado. Retorna **202**. Consultar a análise não dispara outra inferência.
2. `AnaliseRefeicaoWorker` escolhe `ProcessarProximaAsync` ou
   `ProcessarProximaAsync2` pela configuração. Reserva um registro pendente com
   concorrência otimista; a etapa e o prazo da reserva são persistidos.
3. `GeminiIdentificacaoImagemRefeicaoService.IdentificarAsync2` envia a foto
   e força uma única chamada da função `buscar_alimentos_tbca`, com **todos** os
   itens. Recebe nome, preparo observável, descrição visual, incertezas, gramas
   e confiança. O backend atribui um `itemId` estável a cada item.
4. `AlimentoService.SugerirEmLoteAsync2` recupera candidatos TBCA ativos para
   o prato inteiro. Combina nome, descrição, preparo e equivalências comuns,
   penaliza incompatibilidades e ordena deterministicamente. Até 15 candidatos
   internos por item, com composição por 100 g; não há uma consulta IA por alimento.
5. `CorrelacionarAsync2` recebe **foto + histórico original + resultado da função
   local**. A segunda chamada acontece mesmo quando o texto coincide exatamente.
   Escolhe um ID permitido para aquele item (`TBCA`), solicita estimativa
   (`EstimarIA`) ou requer intervenção (`RevisaoNecessaria`). IDs fora do lote,
   duplicados ou decisões inválidas são rejeitados.
6. Somente se houver `EstimarIA` e a opção estiver habilitada,
   `EstimarNutrientesAsync2` faz **uma terceira chamada para todos os itens sem
   correspondência adequada**. Estima seis nutrientes principais e açúcar total
   opcional por 100 g. O schema usa propriedades fixas; códigos, quantidades,
   precisão, massa total e limites são validados no backend. Informação ausente
   permanece `null`, e valores inválidos não viram nutrientes confirmáveis.
7. A análise fica `AguardandoConfirmacao`, com um alimento principal ou estimativa
   já preenchida. O usuário confere porções, pode trocar, remover ou cadastrar
   manualmente e confirma a refeição explicitamente.

Uma foto válida com alimentos usa normalmente **duas chamadas**, ou **três** se
houver estimativa. Foto sem alimentos encerra após a primeira. Não há retry ou
troca de modelo automáticos. A sessão usa `store=false`; o backend reenvia os
steps originais, incluindo assinaturas, em cada chamada. Esse contexto fica em
memória durante o trabalho, sem persistir imagem/base64 ou steps no SQL.

Os métodos originais `IdentificarAsync`, `ProcessarProximaAsync` e `SugerirAsync`
foram preservados. As implementações novas ficam nos arquivos parciais `.V2.cs`;
`SugerirAsync2` é a entrada individual da mesma busca em lote.

## Configuração

Acrescente às seções existentes, preservando as credenciais exclusivamente no servidor:

```json
{
  "Gemini": { "Model": "gemini-3.5-flash-lite" },
  "AnaliseRefeicao": {
    "Fluxo": "Novo",
    "NovoFluxo": {
      "EstimativaIAHabilitada": true,
      "MaxCandidatosInternos": 15,
      "ProcessamentoLimiteSegundos": 240
    }
  },
  "SeedNutricional": {
    "Enabled": false,
    "TamanhoLote": 100,
    "Arquivos": [
      { "Fonte": "TBCA", "Perfil": "TbcaJsonl", "Caminho": "Data/TBCA/alimentos_tbca.jsonl.gz" }
    ]
  }
}
```

`Fluxo=Legado` reativa o processamento antigo. Sem essa configuração, o default
é Legado. Reinicie a API após alterar o fluxo; análises já concluídas mantêm seu
resultado. O modelo permanece configurável pelo `Gemini:Model` existente.

O prazo efetivo V2 é o maior entre a configuração e **3 × timeout Gemini + timeout
Supabase + 30 segundos**, limitado pelas faixas das Options. A manutenção considera
o prazo persistido da reserva V2, evitando disputar um trabalho ainda em andamento.
Cancelamento, expiração ou perda da reserva impedem gravar um resultado atrasado.

Falha na identificação impede concluir a análise. Falha na correlação conserva
identificação e candidatos, com correspondência local exata única como apoio,
sempre sujeita à revisão; não dispara estimativa. Falha na terceira etapa conserva
os itens TBCA. `resultadoParcial`, `falhasEtapas` e `falha` expõem diagnóstico
seguro. Falhas recuperáveis permitem reprocessamento explícito, respeitando o
prazo informado pelo provedor, inclusive para um resultado parcial.

## Contrato e confirmação

`GET /api/v1/me/registros/refeicoes/analises/{id}` acrescenta:

- `versaoFluxo`, `etapaProcessamento`, `resultadoParcial`, `falhasEtapas`;
- por alimento: `itemId`, `alimentoPrincipal`, `decisao`, `fonteDados`,
  `descricaoVisual`, `incertezas`, `motivo`, `confiancaCorrelacao`,
  `requerRevisao`, `temAlternativas`, `nutrientesEstimadosPor100g`;
- `dataHoraSugerida`, `categoriaSugerida` e `observacoesSugeridas` opcionais/editáveis.

A categoria usa o horário civil de Brasília da criação da análise: café da manhã
05–10h, almoço 11–14h, lanche 15–17h, jantar 18–22h e ceia nos demais horários.
É apenas preenchimento inicial. Observações descrevem o prato quando disponíveis.

V2 não devolve os 15 candidatos internos na consulta principal. Para trocar:

```http
GET /api/v1/me/registros/refeicoes/analises/{id}/alimentos/{itemId}/alternativas
```

Retorna até cinco alternativas, excluindo o principal, sem outra chamada Gemini.
A busca geral do catálogo continua disponível. Todas as consultas usam o
proprietário do JWT; resultado bruto, candidatos internos e caminhos da foto
não são expostos no DTO da análise.

Prévia e confirmação aceitam `analiseId`. Um item TBCA envia `alimentoId` e gramas.
Um item estimado envia `analiseItemId`, descrição opcional e gramas; **não** envia
nutrientes calculados pelo cliente nem `alimentoId`:

```json
{
  "idRequisicao": "UUID-DA-CONFIRMACAO",
  "analiseId": 123,
  "descricao": "Refeição revisada",
  "categoria": "Almoço",
  "itens": [
    { "alimentoId": 10, "gramas": 150 },
    { "analiseItemId": "UUID-DO-ITEM-ESTIMADO", "gramas": 80 }
  ]
}
```

Use UUIDs/IDs reais. A prévia usa o mesmo corpo sem `idRequisicao`. O servidor
resolve a base validada e a proveniência da análise do proprietário. A fonte
`IAEstimada` é distinta de TBCA/Manual; `possuiEstimativas` é independente da
completude nutricional. Alterar somente gramas na edição usa o snapshot histórico.
Converter um item para manual exige `nutrientesManuaisPor100g` explícito (`[]`
para composição desconhecida), removendo a proveniência IA. A origem da refeição
continua separada da fonte dos nutrientes.

O playground abre os principais preenchidos e mantém alternativas sob **Trocar
alimento**. Confirmar refeição é a única ação que grava; prévia, seleção e polling
preservam o rascunho. Na collection, a consulta de análise prepara
`refeicaoAnaliseV2` e a pasta **8 - Correlação V2 (fluxo Novo)** permite prévia e
confirmação. Revise esse JSON antes de enviar, sobretudo itens pendentes e gramas.

## Seeder .NET e cloud

`NutricaoSeeder` roda no bootstrap, **após migrations e IdentitySeeder**, somente
com `SeedNutricional:Enabled=true`. Não executa Python nem scraping. O JSONL
existente está compactado em `MoveMind.API/Data/TBCA`, fora de `wwwroot`, e é
copiado para build/publicação. São 5.869 alimentos; gzip de 1.464.040 bytes.
SHA-256 do JSONL descompactado:
`0281d4b9f190406216d531ae4728a5e55355d533e5aa4937b2c877c927235a2a`.

`NutricaoImportacaoService` utiliza as tabelas existentes de fonte, lote, alimento,
nutriente bruto e canônico. A chave **fonte + hash do arquivo descompactado** é
compatível com o importador Python. Lote concluído sem erros é ignorado, inclusive
se importado pelo Python. Arquivo novo na mesma fonte atualiza pelo código externo
e reconcilia relações dessa fonte; não depende apenas da quantidade de alimentos.
Valores brutos, traços e snapshots de refeições são preservados.

Cada lote de até 100 alimentos confirma dados e checkpoint na mesma transação.
Interrupção retoma do último checkpoint confirmado. Um lock SQL por banco evita
dois seeders simultâneos. Arquivo inválido ou perfil não suportado interrompe o
startup com diagnóstico; não é marcado como aplicado. Atualmente o único adapter
é `TbcaJsonl`/TBCA; a lista permite adicionar arquivos, mas uma outra fonte com
outro formato precisa de seu próprio adapter/mapeamento antes de habilitá-la.

Para cloud de teste, configure `SeedNutricional__Enabled=true` no primeiro startup;
depois pode desativar. Habilitar novamente com o mesmo arquivo não duplica a carga.
Use conexão SQL Server do ambiente, `AnaliseRefeicao__Fluxo=Novo`, as chaves dos
provedores e `DeveloperDashboard__Enabled=true`. Execute somente API + SQL Server.
O seed inicial ainda depende de leitura/importação SQL; não torna a carga instantânea.

## Migration e validação

`20261010000404_CorrelacaoRefeicoesV2` foi gerada com o CLI oficial EF Core 8.0.6.
Acrescenta versão/etapa/prazo à análise e proveniência ao item, preservando registros
legados com versão 1. O check de fonte aceita `IAEstimada`. Aplicada somente em
`movemind_temp1`; a API aplica migrations existentes ao iniciar. Downgrade exige
tratar registros com fonte IA antes de restaurar o check antigo.

Validação automatizada: contratos/protocolo Gemini com contexto e assinaturas,
limite de chamadas, falhas parciais, cancelamento e prazo, autoria e confirmação,
edição histórica e conversão manual, concorrência SQL, seeder com reimportação e
retomada. Parser .NET comparado com hashes do importador Python nos **5.869 alimentos
e 240.855 componentes brutos**. Guia de execução: [Postman](../postman/README.md).

Fechamento local:

- Build e publicação Release concluídos; JSONL compactado e playground presentes
  na saída. EF confirmou que não há alterações de modelo sem migration.
- **147 testes xUnit passaram**, com SQL habilitado; um teste real opt-in foi
  ignorado na suíte normal. **32 testes Node** do playground passaram.
- Ciclo real no `movemind_temp1`, com `gemini-3.5-flash-lite`: upload Supabase,
  identificação, correlação e estimativa, prévia e confirmação pelo playground.
  Também foram conferidos repetição idempotente, histórico/resumo, edição de
  gramas preservando a base IA, foto temporária, exclusão e limpeza do objeto.
- Conferência visual em navegador desktop e viewport móvel, sem rolagem lateral
  da página; alternativas ficam sob demanda. Não houve validação no app mobile.
- Collection com 57 requisições e 41 exemplos: as **44 operações do Swagger**
  estão representadas, e a sintaxe de 71 scripts foi conferida.

O teste real automatizado é opt-in (`MOVEMIND_REAL_PROVIDERS=true` e
`MOVEMIND_REAL_IMAGE` com caminho da foto), consome cota e exige `movemind_temp1`.
Não o habilite apenas para executar a suíte de regressão. O ciclo HTTP real acima
foi validado separadamente da execução normal da suíte.

O cloud não foi implantado nesta entrega. A carga completa em um banco cloud vazio
deve ser conferida no primeiro startup; localmente foram testados o reconhecimento
da carga Python e arquivos controlados com criação, atualização e retomada.

## Pontos para o próximo planejamento

O fluxo V2 está funcional; os pontos abaixo foram identificados na auditoria de
10/10/2026 e nos testes do usuário. Ainda não foram implementados neste ciclo:

- Carregar alimentos e nutrientes por IDs distintos em lote na prévia/confirmação.
  Atualmente, cada novo item TBCA chama `ObterAsync` com três SELECTs; a prévia
  medida executou 4, 10 e 19 consultas para um, três e seis itens, respectivamente.
- Reduzir candidatos no SQL antes do ranking. Sugestão V2 e busca textual ainda
  carregam os metadados de todo o catálogo ativo TBCA para filtrar em memória.
  Revisar projeções de histórico/resumo e índices com planos e carga reais.
- Melhorar a correspondência considerando o alimento principal e o preparo:
  coincidência de ingredientes como pão, queijo ou tomate não torna uma torta
  equivalente a uma torrada. Separar ausência de equivalente no catálogo de
  composição insuficientemente identificada. A terceira chamada exige a decisão
  `EstimarIA` e a flag habilitada; `RevisaoNecessaria` não a dispara automaticamente.
