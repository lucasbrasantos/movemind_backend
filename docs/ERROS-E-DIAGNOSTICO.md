# Contrato de erros e diagnóstico HTTP

Etapa 1, 22/10/2026. Mantém status, envelope e códigos atuais de autenticação.
Sem migration, mudança de banco ou nova dependência.

## Envelope e identificação

Controllers, validação de entrada e exceções não tratadas usam JSON camelCase
com `isRequestSuccessful`, `message`, `errorMessage`, `showSuccessMessage`,
`payload` e `code`. `204` continua sem corpo.

```json
{
  "isRequestSuccessful": false,
  "message": "",
  "errorMessage": "Não foi possível concluir agora. Tente novamente em instantes.",
  "showSuccessMessage": false,
  "payload": null,
  "code": "internal_error"
}
```

`X-Request-ID` aceita somente um UUID no formato GUID D; ausente, múltiplo ou
inválido é substituído. A API devolve-o no cabeçalho inclusive em erros e o
associa ao Serilog como `RequestId`. Não é credencial nem chave de idempotência:
UUIDs das operações alimentares mantêm seu próprio ciclo.

| Status | Código padrão quando não existe específico |
| --- | --- |
| 400/422 | `validation_failed` |
| 401 | `unauthorized` |
| 403 | `forbidden` |
| 404 de entidade | `resource_not_found` |
| 404 sem endpoint | `endpoint_not_found` |
| 409 | `conflict` |
| 429 | `rate_limited` |
| 5xx | `internal_error` |

Auth mantém todos os códigos específicos, desafios no payload e `Retry-After`,
incluindo `email_confirmation_required`, `email_delivery_failed`,
`recent_auth_required` e `auth_rate_limited`. Ver [AUTH.md](AUTH.md).
`isRequestSuccessful: false` é falha mesmo em 2xx, antes de interpretar o DTO.

## Recuperação alimentar

| Consulta/operação | Código 404 |
| --- | --- |
| Refeição por ID | `meal_not_found` |
| Confirmação por requisição | `meal_request_not_found` |
| Análise por ID | `meal_analysis_not_found` |
| Análise por requisição | `meal_analysis_request_not_found` |

Somente envelope reconhecido com o código da consulta comprova ausência.
HTML 404/502, rota inexistente ou erro sem código não liberam reenvio nem
descarte de operação incerta. O cliente conserva o rascunho e consulta outra vez.
Reenvio autorizado permanece explícito, com UUID e conteúdo preservados.

## Logs e infraestrutura

`RequestDiagnosticsMiddleware` usa ILogger/Serilog existente: método, template
de rota (ou `unmatched`), status, categoria, código, duração e ID. Substitui o
request logging padrão para evitar valores de caminhos arbitrários nos logs.
Exceções registram tipo e stack sem mensagem bruta da integração. Nunca registrar
corpos, query strings, Bearers, senhas, códigos, fotos ou URLs assinadas.
Falha do logger não muda a operação.

`ApiStatusErrorMiddleware` completa falhas sem corpo em `/api/v1`, sem substituir
envelopes do controller. `ExceptionHandlingMiddleware` preserva o envelope em
500. ModelState usa mensagem segura, sem repetir valores enviados. Cancelamento
do cliente permanece cancelamento.

## Validação e implantação

```powershell
dotnet build -c Release --no-restore
dotnet test MoveMind.Tests -c Release --no-restore
```

Testes de contrato usam HttpContext, logger substituível e EF InMemory. SQL
continua opt-in; esta entrega não executa banco ou migrations. Publicar API
antes do mobile. Cliente antigo ignora campos novos; cliente novo preserva
operações pendentes diante de servidor sem os códigos. Exemplos e geração
do ID estão na [coleção Postman](../postman/README.md).

Verificação em 22/10/2026: build Release sem avisos/erros, 222 testes aprovados e
17 ignorados (SQL opt-in). Coleção Postman com JSON, exemplos e 87 scripts
verificados. Sem execução contra banco real, migrations, commits ou publicação.
