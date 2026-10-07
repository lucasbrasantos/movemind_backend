# MoveMind Backend

API .NET 8 do MoveMind. `master` é a base; desenvolvimento na `lucas`.

## Registros de Água/Sono

- Água: GET/POST `/api/v1/me/registros/agua`, PUT/DELETE `/{id}` e
  GET `/resumo-diario?data=`.
- Água mantém `Data` e o padrão hoje em Brasília. O intervalo inclusivo exige
  `Inicio` e `Fim`, início <= fim, e rejeita combinação com `Data`.
- Sono: GET/POST `/api/v1/me/registros/sono`, PUT/DELETE `/{id}` e
  GET `/resumo?inicio=&fim=`. Listagem filtra pela data de início; duração vem
  do servidor. Edição desconsidera o próprio ID na proteção de sobreposição.
- Endpoints autenticados isolam usuário; ID ausente/de outra conta retorna 404.
  Paginação/ordenação existentes têm desempate por ID. Edição de Água sem data
  preserva a anterior e sem origem preserva a origem. Observações usam o
  snapshot enviado, com limite de 512 caracteres. Volume é positivo.
- Resumos retornam períodos reais de meta, inclusive vigência/semana. Clientes
  devem reler resumos após criação/edição/exclusão, mesmo em registros antigos.
- Nenhuma alteração de schema/migration foi necessária nesta entrega.

A coleção completa v2.1, sem credenciais, fica fora dos repositórios no ambiente
Cloud: `/workspace/movemind/postman/MoveMind-v1-Registros-2026-10-07.postman_collection.json`.
Ela cobre todas as 26 operações atuais (33 requisições/exemplos); importar e
configurar a URL/token localmente. Não executar escritas/exclusões em uma conta
pessoal sem conferir os dados.

## Validação

```bash
dotnet build MoveMind.sln --no-restore
dotnet test MoveMind.Tests/MoveMind.Tests.csproj --no-restore
```

Em 07/10/2026, build sem warnings/erros e 17 testes passaram. Os testes de
serviço usam EF InMemory, cobrindo isolamento, filtros/paginação, validações,
edição/exclusão, meia-noite, sobreposição e resumos ao mudar data/semana.
Execução HTTP contra SQL Server e importação no aplicativo Postman não foram
realizadas nesta etapa.
