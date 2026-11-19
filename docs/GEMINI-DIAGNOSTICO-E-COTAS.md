# Gemini: diagnóstico de falhas, modelos e pesquisa de cotas

Atualização em 08/10/2026. Tratamento no backend implementado; monitoramento
administrativo descrito abaixo é uma proposta, sem integração Cloud configurada.

## O que foi confirmado

Uma chamada curta com a configuração local ao `gemini-3.6-flash` retornou HTTP
429, código `too_many_requests` e `Retry-After: 30`. Não informou cota diária,
cota zero ou detalhamento de uma métrica. Isso confirma limitação naquele momento;
não permite concluir qual dimensão RPM/TPM/RPD ou condição do projeto a provocou.

O 503 relatado no `gemini-3.8-flash` era reduzido a `GEMINI_FALHOU`. O código
anterior descartava o corpo/status do erro, portanto não é possível reconstruir
aquele diagnóstico. O Google documenta 503 como indisponibilidade/sobrecarga,
429 como limite/cota e 402 como saldo pré-pago esgotado.
[Erros oficiais](https://ai.google.dev/gemini-api/docs/api-errors).

O `gemini-3.5-flash-lite` respondeu 200 no teste curto e no teste real da
integração alterada com `healthy-food-2.jpg`: sete alimentos, sete porções e um
aviso, em aproximadamente 30 segundos. A lista de modelos respondeu usando a
chave existente. Listar um modelo não comprova cota disponível nem precisão
nutricional; o contrato continua exigindo revisão humana.

## Configurar e trocar modelos

Preservar a chave atual e alterar os campos abaixo em `Gemini` no
`MoveMind.API/appsettings.json`, ou sobrescrever pelas variáveis do servidor.
Reiniciar a API após alterar opções: a implementação usa `IOptions<GeminiOptions>`.

```json
{
  "Gemini": {
    "Model": "gemini-3.5-flash-lite",
    "ThinkingLevel": "low",
    "MaxOutputTokens": 4096,
    "TimeoutSegundos": 180,
    "EsperaLimiteSegundos": 60,
    "EsperaIndisponibilidadeSegundos": 15
  }
}
```

`Gemini__Model`, `Gemini__ThinkingLevel` e demais variáveis com `__` seguem o
padrão ASP.NET Core. Não copiar este fragmento por cima do arquivo inteiro.
O arquivo local com credenciais foi preservado; não houve troca automática de modelo.

O endpoint continua `POST /v1beta/interactions`, com `store=false`, chave no
header e o mesmo JSON de alimentos, preparo, gramas/confiança nullable e avisos.
Modelos Gemini 3 de texto/imagem e 2.5 compartilham esse contrato. Nomes com
prefixo `models/` são normalizados. Modelos Live, TTS, geração de imagens e agentes
especializados são recusados antes do envio. O provedor confirma disponibilidade
real e retorna falha específica para modelo inexistente.
[Compatibilidade oficial](https://ai.google.dev/gemini-api/docs/interactions-overview#supported-models--agents).

`low` funciona nos modelos validados pelo contrato. `ThinkingLevel=null`/vazio
omite a opção e usa o padrão do provedor. Níveis incompatíveis conhecidos são
recusados; a API não muda silenciosamente o nível ou faz fallback de modelo.
MaxOutputTokens aceita 256–16384, timeout 1–300 segundos; padrão de código 180 s.
A reserva do fluxo Legado usa o maior entre ProcessamentoLimiteSegundos e
timeout Gemini + timeout Supabase + 30 s para catálogo/gravação. Com 180 s e
30 s, a manutenção só recupera um trabalho após 240 s; não interrompe uma chamada
válida aos 120 s. Configurações explícitas prevalecem sobre o padrão.
No fluxo Novo, o prazo cobre até três chamadas: maior entre a configuração V2
e **3 × timeout Gemini + timeout Supabase + 30 s**. A etapa e o prazo ficam
persistidos na análise. Falhas posteriores à identificação podem preservar um
resultado parcial; consultar `resultadoParcial` e `falhasEtapas`, além de `falha`.
Detalhes no [guia V2](ALIMENTACAO-CORRELACAO-V2.md).
Limite de saída inclui
tokens de raciocínio, então reduzir demais pode impedir a resposta completa.
[Thinking](https://ai.google.dev/gemini-api/docs/thinking).

Recomendação para os próximos testes: `gemini-3.5-flash-lite`, que aceita imagens
e saída estruturada, já validado no fluxo de identificação. Comparação de preço
Standard por milhão de tokens, em USD, consultada em 08/10/2026:

| Modelo | Entrada de texto/imagem | Saída, incluindo raciocínio | Validação local nesta alteração |
|---|---|---|---|
| gemini-3.5-flash-lite | 0,30 | 2,50 | Texto e foto reais |
| gemini-3.1-flash-lite | 0,25 | 1,50 | Listagem e contrato com HTTP simulado |
| gemini-3.8-flash | 0,75 até 31/12/2026 | 3,75 até 31/12/2026 | Contrato com HTTP simulado |

O 3.1 Lite é uma alternativa ainda mais barata para comparar precisão com nossas
fotos. Não foi testado com inferência real nesta alteração. O catálogo de preços
lista Free Tier para esses modelos, mas a cota efetiva depende do projeto.
[Capacidades Flash-Lite](https://ai.google.dev/gemini-api/docs/models/gemini-3.5-flash-lite),
[preços](https://ai.google.dev/gemini-api/docs/pricing).

## Tratamento implementado

O GET da análise continua respondendo HTTP 200 com `ResponseObject`: ele consultou
o recurso corretamente, mesmo se o processamento em segundo plano falhou.
O erro do Gemini aparece em `payload.falha`; não é o status da requisição GET.

```json
{
  "estado": 6,
  "estadoNome": "Falhou",
  "codigoFalha": "GEMINI_INDISPONIVEL",
  "modeloIA": "gemini-3.8-flash",
  "podeReprocessar": false,
  "falha": {
    "codigo": "GEMINI_INDISPONIVEL",
    "mensagem": "O serviço Gemini está temporariamente indisponível ou sobrecarregado.",
    "acaoRecomendada": "Aguarde e solicite uma nova tentativa.",
    "statusHttpProvedor": 503,
    "codigoProvedor": "service_unavailable",
    "modelo": "gemini-3.8-flash",
    "recuperavel": true,
    "tentarNovamenteEmUtc": "2026-10-08T22:30:15Z"
  }
}
```

O trecho é ilustrativo; mensagens completas e prazo vêm da resposta real.
Recuperável significa que uma nova tentativa pode funcionar; `podeReprocessar`
considera também foto disponível, estado, expiração e prazo de espera.

| Situação | Código MoveMind | Tratativa |
|---|---|---|
| 429 temporário | GEMINI_LIMITE | Respeitar Retry-After/RetryInfo; fallback local de 60 s sem prazo do provedor |
| 429 diário explícito | GEMINI_COTA_DIARIA | Explicar renovação da cota; não inventar prazo curto |
| 429 com cota zero | GEMINI_COTA_INDISPONIVEL | Corrigir plano/modelo; não habilitar repetição imediata |
| 502/503 | GEMINI_INDISPONIVEL | Explicar indisponibilidade; esperar prazo indicado ou 15 s locais |
| 500 | GEMINI_ERRO_INTERNO | Espera e reprocessamento explícito |
| 408/504/timeout local | GEMINI_TIMEOUT | Permitir tentativa explícita; não repetir chamada incerta |
| DNS/conexão/leitura | GEMINI_REDE | Orientar verificação da comunicação do servidor |
| 401/403 ou chave inválida em 400 | GEMINI_CREDENCIAIS | Corrigir credenciais/permissões; nova análise após correção |
| 402 | GEMINI_SALDO_ESGOTADO | Corrigir faturamento; esperar não repõe saldo |
| Pré-condição | GEMINI_PRECONDICAO | Conferir projeto, região e faturamento |
| 404/410 | GEMINI_MODELO_NAO_ENCONTRADO | Conferir identificador/disponibilidade |
| 400/416/422 | GEMINI_REQUISICAO_INVALIDA | Corrigir parâmetros/contrato |
| 413/415 | GEMINI_IMAGEM_GRANDE / GEMINI_FORMATO_IMAGEM | Nova imagem adequada |
| 409/499 | GEMINI_CONFLITO / GEMINI_CANCELADO | Nova tentativa explícita |
| Bloqueio | GEMINI_CONTEUDO_BLOQUEADO | Outra foto ou registro manual |
| Resposta vazia/incompleta, JSON ou valores inválidos | GEMINI_RESPOSTA_INCOMPLETA / GEMINI_JSON_INVALIDO / GEMINI_VALORES_INVALIDOS | Falhar sem inventar alimentos |

O maior prazo informado por Retry-After e RetryInfo é respeitado. Nenhuma falha
dispara retry ou troca de modelo automática. Um POST `/analises/{id}/reprocessar`
antes do prazo retorna 429, header Retry-After e payload da análise no envelope.
Esse UUID não é registrado como tentativa. Depois do prazo, a operação volta a
ser avaliada; o mesmo UUID de uma tentativa já aceita mantém idempotência.

Detalhes seguros são persistidos no `ResultadoJson` existente e sobrevivem a
reinício. Não houve mudança de entidade/schema. Falhas legadas recebem mensagens
pelo código antigo; HTTP/modelo/prazo descartados antes não são reconstruídos.
Corpo bruto, chave, imagem e mensagens privadas do provedor não entram em logs
ou respostas. O playground mostra o diagnóstico na aba Formatado e consulta a
espera por GET a cada 15 s, sem chamar o Gemini novamente.

Na validação da saída da correlação V2, o código público `GEMINI_JSON_INVALIDO`
continua compatível com o app. Novos resultados também podem trazer
`etapa: "Correlacao"` e `motivoValidacao` em `falha` e `falhasEtapas`. Esses
valores fixos distinguem JSON ou estrutura inválida, lote incompleto, IDs
divergentes, candidato incompatível e evidências ausentes ou contraditórias.
O corpo da resposta continua fora do armazenamento. Diagnósticos anteriores à
mudança não têm como recuperar esse motivo.

## É possível consultar cotas por API?

Sim, pela infraestrutura de monitoramento do Google Cloud. A chave de geração
Gemini permite listar modelos e fazer inferência; estas APIs de observabilidade
exigem OAuth/identidade com permissões IAM de leitura no projeto.

| Necessidade | API oficial |
|---|---|
| Limites efetivos e configurações de cotas | Service Usage, consumerQuotaMetrics; Cloud Quotas, quotaInfos |
| Uso/limite por modelo e período | Cloud Monitoring, projects.timeSeries.list |
| Descobrir métricas/labels presentes no projeto | Cloud Monitoring, projects.metricDescriptors.list |

O catálogo de métricas Gemini inclui séries `/limit`, `/usage` e `/exceeded`,
com labels `model` e `limit_name`, para requisições e tokens em planos free/paid.
Exemplos: `generativelanguage.googleapis.com/quota/generate_content_free_tier_requests/limit`
e a correspondente `/usage`. Amostragem e publicação têm atraso, que pode chegar
a 150 segundos nesses exemplos. Métrica inexistente/sem pontos não significa zero.
[Métricas oficiais](https://docs.cloud.google.com/monitoring/api/metrics_gcp_d_h#generativelanguage).

Rotas de referência, sem chaves ou IDs reais:

```text
GET https://serviceusage.googleapis.com/v1beta1/projects/PROJECT_NUMBER/services/generativelanguage.googleapis.com/consumerQuotaMetrics?view=FULL
GET https://monitoring.googleapis.com/v3/projects/PROJECT_ID/metricDescriptors
GET https://monitoring.googleapis.com/v3/projects/PROJECT_ID/timeSeries
```

TimeSeries exige filtro de métrica, intervalo e view; a rota sozinha não é uma
consulta completa. Service Usage exige `serviceusage.quotas.get` e OAuth. A leitura
Monitoring usa OAuth de monitoramento e permissões de leitura. Cloud Quotas é
uma alternativa para metadados, não um contador instantâneo de chamadas restantes.
[Service Usage](https://docs.cloud.google.com/service-usage/docs/reference/rest/v1beta1/services.consumerQuotaMetrics/list),
[Cloud Quotas](https://docs.cloud.google.com/docs/quotas/reference/rest/v1/projects.locations.services.quotaInfos/list),
[TimeSeries](https://docs.cloud.google.com/monitoring/api/ref_v3/rest/v3/projects.timeSeries/list),
[MetricDescriptors](https://docs.cloud.google.com/monitoring/api/ref_v3/rest/v3/projects.metricDescriptors/list).

O “restante” seria uma estimativa calculada com limite e uso da mesma dimensão
e janela. RPM, TPM e RPD precisam de cálculos separados; não há um único saldo
de chamadas. As cotas são por projeto/modelo, compartilhadas pelas chaves.
O dia RPD renova à meia-noite do Pacífico, com atenção ao horário de verão.
[Rate limits](https://ai.google.dev/gemini-api/docs/rate-limits).

## Proposta para a tela administrativa posterior

Criar um service de monitoramento separado da identificação e endpoints com
`[Authorize(Roles = "Admin")]`. A interface pode reutilizar core/shared do
playground, mas autorização de dados administrativos precisa ocorrer na API.

A tela poderia mostrar modelo ativo, limites de requisições/minuto, tokens/minuto
e requisições/dia, consumo na janela, restante estimado, última atualização,
origem do dado e último erro/prazo de espera. Ausência de permissão, métrica ou
pontos deve ter estado explicativo. Consultas podem usar cache curto; não gerar
inferências de “teste” a cada atualização.

Contadores MoveMind de chamadas/tokens podem complementar o painel com informações
imediatas do nosso backend, rotuladas como consumo local: outros consumidores
do projeto não aparecerão ali. Alteração de modelo e controles administrativos
precisam de contrato/auditoria próprios. Limites do Google não devem ser tratados
como editáveis no app sem suporte e autorização de escrita específicos.

Próximo passo recomendado: configurar acesso IAM somente leitura e fazer um
protótipo que descubra os descriptors/quota metrics disponíveis no projeto real,
inclusive o comportamento das chamadas Interactions. Depois fechar DTOs e tela.
Essa consulta autenticada não foi executada; não foram criadas credenciais,
permissões, endpoint administrativo ou tela de cotas nesta alteração.

## Validação desta alteração

- Build Release aprovado sem erros/avisos; 109 testes xUnit sem SQL e 20 testes
  JavaScript aprovados, além do teste SQL dedicado abaixo.
- Teste SQL dedicado no movemind_temp1 confirma persistência/consulta do diagnóstico
  e ausência de diferenças entre modelo EF e snapshot, sem colocar trabalho na fila.
- Os quatro testes SQL anteriores que reservam fila global não foram executados
  nesta alteração, para preservar os testes de imagem do usuário em andamento.
- Chave/appsettings locais preservados; nenhum commit, push ou migration nova.
- Testes reais de Gemini foram limitados às chamadas descritas, sem retry automático.
- A exibição do diagnóstico tem importação/contratos validados; não houve nova
  verificação visual em navegador desta pequena atualização.
