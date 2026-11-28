# Push no Android

O MoveMind usa Firebase Cloud Messaging (FCM) para enviar avisos às instalações Android vinculadas à conta. A migration `InstalacoesPush` cria a tabela no startup da API. Para validar localmente, configure a execução em `Development` com conexão ao banco `movemind_temp1`.

O envio usa a configuração `FirebaseAdmin` existente. A conta de serviço deve pertencer ao projeto Firebase do aplicativo e ter permissão para enviar pelo FCM. Mantenha a chave no servidor segundo o [guia de autenticação](AUTH.md).

## Testar pelo Swagger ou Postman

1. Entre no app Android. No sino da Home, ligue **Receber notificações**, conceda a permissão e espere **Aparelho pronto para receber avisos**.
2. Obtenha um JWT MoveMind da mesma conta. No Swagger local (`http://localhost:5013/swagger`), use **Authorize**. No Postman, use **Authorization → Bearer Token**.
3. Envie `POST /api/v1/me/push/teste` com o corpo vazio. Em `Development`, a API envia **Este é um teste de notificação.** para a instalação ativa atualizada mais recentemente na conta. A resposta `200` tem `payload.aceitos` e `payload.falhas`. `aceitos` indica aceitação pelo FCM. Confira a chegada no aparelho.
4. Com o app aberto, confira o banner no topo, o contador no sino e a lista **Recebidas**. Em segundo plano, confira a notificação do Android. Se a conta tiver um único aparelho ativo, pausar o interruptor deve fazer a chamada seguinte retornar `404` com `push_no_installation`.

Se a API retornar `503`, confira o registro do aparelho, a configuração `FirebaseAdmin` e a permissão de envio da conta de serviço. Fora de `Development`, a rota de teste responde `404`.

## Contrato

| Rota | Autorização | Corpo | Sucesso |
| --- | --- | --- | --- |
| `POST /api/v1/me/push/registrar` | JWT MoveMind | `instalacaoId` (UUID), `fid` (texto) | `204` |
| `POST /api/v1/me/push/remover` | JWT MoveMind | `instalacaoId` (UUID) | `204` |
| `POST /api/v1/me/push/teste` | JWT MoveMind, em `Development` | Vazio | `200` |
| `POST /api/v1/admin/push/send` | JWT MoveMind com papel `Admin` | `usuarioId` (inteiro), `tipo` (`water_reminder` ou `sleep_reminder`) | `200` |

O app gera o UUID da instalação e mantém a chave no armazenamento seguro. Registrar novamente atualiza a instalação. Remover desativa somente a instalação da conta autenticada. O envio administrativo usa mensagens prontas para todas as instalações ativas do usuário escolhido. Quando o FCM retorna `UNREGISTERED`, o serviço desativa a instalação correspondente. A agenda de lembretes pode reutilizar o `PushService`.

## Central de notificações

A migration `CentralNotificacoesPush` amplia a tabela `Notificacao`. Cada disparo cria um registro da conta e inclui o mesmo `notificacaoId` no payload de todos os aparelhos. Avisos aceitos pelo FCM entram na caixa. `LidaEm` e `ArquivadaEm` registram as ações da pessoa.

| Rota | Uso |
| --- | --- |
| `GET /api/v1/me/push/notificacoes?antesDe={id}` | Retorna até 30 itens, `naoLidas` e `proximoCursor`. Omita `antesDe` para a primeira página. |
| `POST /api/v1/me/push/notificacoes/{id}/lida` | Marca um aviso da conta como lido. |
| `POST /api/v1/me/push/notificacoes/ler-todas` | Corpo `{ "ateId": 123 }`. Marca como lidos os avisos até o ID mais recente exibido. |
| `POST /api/v1/me/push/notificacoes/limpar-lidas` | Mesmo corpo. Arquiva somente os avisos lidos até o ID informado. |

## Agenda de lembretes

O contrato autenticado usa `/api/v1/me/lembretes`. A migration `AgendaLembretes` acrescenta os horários adicionais, a próxima ocorrência, a data de ocorrência única e a pausa por conta. O backend calcula os horários em Brasília e grava as ocorrências em UTC.

| Rota | Uso |
| --- | --- |
| `GET /api/v1/me/lembretes` | Retorna a agenda, o estado `pausados` e a data `hoje` em Brasília. |
| `POST /api/v1/me/lembretes` | Cria um lembrete. O app envia um UUID opcional `chaveCadastro` para que uma nova tentativa do mesmo cadastro não duplique o item. |
| `PUT /api/v1/me/lembretes/{id}` | Edita tipo, nome, mensagem, horários e repetição. |
| `PUT /api/v1/me/lembretes/{id}/estado` | Corpo `{ "ativo": false }` para pausar um lembrete. |
| `PUT /api/v1/me/lembretes/pausa` | Corpo `{ "pausados": true }` para pausar a agenda da conta. Envie `false` para retomar. |
| `DELETE /api/v1/me/lembretes/{id}` | Retira o lembrete da agenda e preserva os avisos da central. |

Este cadastro repete nos dias úteis.

```json
{
  "tipo": "personalizado",
  "titulo": "Levar as chaves",
  "mensagem": "As chaves estão na mesa.",
  "horarios": ["09:00", "13:00"],
  "diasSemana": [1, 2, 3, 4, 5],
  "dataUnica": null
}
```

Os tipos são `agua`, `sono`, `alimentacao` e `personalizado`. Os dias vão de 1 (segunda) a 7 (domingo). Para **Uma vez**, envie a data em `dataUnica` e `diasSemana: []`.

O worker da API consulta as ocorrências a cada 15 segundos. A atualização condicional da agenda reserva cada ocorrência para um único worker. Após uma interrupção, horários atrasados mais de cinco minutos são descartados. O Firebase entrega aos aparelhos ativos e o aviso entra no histórico quando o Firebase aceita o envio.

## Medicamentos

O contrato autenticado usa `GET` e `POST /api/v1/me/medicamentos` e `PUT` e `DELETE /api/v1/me/medicamentos/{id}`. O cadastro recebe `nome`, dose padrão em `dose`, `descricao` opcional, `diasSemana` de 1 a 7, `horarios` com objetos `{ "hora": "09:00", "dose": null }` e `lembretesAtivos`. `dose: null` usa a dose padrão naquele horário. A agenda usa o horário de Brasília e mantém um único lembrete vinculado por medicamento. Desligar os lembretes preserva a rotina. Arquivar retira o item dos ativos e desativa os envios.

A migration `RotinaMedicamentos` preserva registros que usam o campo anterior `horario`. O backend registra `criadoEm` para novos cadastros, enquanto os antigos sem essa informação retornam `null`. A pausa por conta também vale para medicamentos. O push carrega `medication_reminder` com texto genérico.

Use `GET /api/v1/me/medicamentos?incluirArquivados=true` para consultar também os arquivados. `proximoHorario` descreve a rotina cadastrada. `proximo` descreve o próximo envio agendado e fica vazio durante a pausa.
