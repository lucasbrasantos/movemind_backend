# Autenticação MoveMind — Android e API

Implementação de 22/10/2026. O Identity/SQL Server permanece dono da conta,
perfil, papéis e histórico. Firebase comprova a identidade Google; somente o
JWT MoveMind autoriza a API. Não há modo convidado, notificações ou integração
Apple nesta entrega.

Os status e códigos de autenticação foram preservados na padronização de
[erros e diagnóstico HTTP](ERROS-E-DIAGNOSTICO.md). Todas as chamadas recebem
`X-Request-ID`; respostas de desafio e `Retry-After` mantêm seus contratos.

## Contrato

Todas as respostas preservam `isRequestSuccessful`, `message`, `errorMessage`,
`showSuccessMessage` e `payload`. `code` é opcional e identifica decisões de
negócio; não decidir pelo texto traduzido da mensagem.

| Método e rota | Corpo | Resultado |
| --- | --- | --- |
| POST `/api/v1/auth/register` | `nomeCompleto`, `email`, `senha` | 201 com desafio; nenhum JWT |
| POST `/api/v1/auth/login` | `email`, `senha` | 200 com sessão ou 403 `email_confirmation_required` com desafio |
| POST `/api/v1/auth/email/confirm` | `desafioId`, `codigo` | Confirma e retorna sessão |
| POST `/api/v1/auth/email/resend` | `desafioId` | Novo desafio; respeita intervalo e cota |
| POST `/api/v1/auth/password/forgot` | `email` | 200 genérico, inclusive destinatário desconhecido/inativo ou falha SMTP |
| POST `/api/v1/auth/password/reset` | `desafioId`, `codigo`, `senha` | Confirma o e-mail, define/redefine senha, encerra sessões; retornar ao login |
| POST `/api/v1/auth/google` | `firebaseIdToken`, `nomeCompleto` opcional | Sessão, necessidade de vínculo ou complemento de nome |
| POST `/api/v1/auth/google/link` | `firebaseIdToken` + Bearer MoveMind | Vincula e retorna sessão |
| GET `/api/v1/auth/session` | Bearer MoveMind | Mesmo contrato de restauração anterior |
| GET `/api/v1/me/metodos-acesso` | Bearer MoveMind | `possuiSenha`, `googleVinculado` |

O cadastro mudou de contrato: não recebe saúde, nome social ou foto, nem emite
sessão imediatamente. Confirmação de senha é somente validação da interface.
Uma sessão mantém `token`, `expiresAt`, `usuario` e `roles`.

Um desafio contém somente:

```json
{
  "desafioId": "UUID",
  "emailMascarado": "p***@example.test",
  "expiraEm": "2026-10-22T12:05:00Z",
  "reenviarEm": "2026-10-22T12:01:00Z"
}
```

Datas de autenticação são instantes UTC, diferentes das datas civis dos registros
de hábitos. Em erros de envio, o desafio pode estar no `payload` de uma resposta
503: a conta já existe e permanece pendente. Não repetir automaticamente o POST
de cadastro. Retomar por login com a senha correta e/ou reenvio explícito.

## Regras de segurança

- Cadastro cria Identity, perfil e papel `Usuario` na mesma transação. E-mail
  repetido nunca substitui senha, nome ou histórico. A política mantém oito
  caracteres mínimos, maiúscula, minúscula, número e símbolo; limite de entrada
  de 128 caracteres para senha e 200 para nome completo.
- Login valida senha e bloqueio do Identity antes de solicitar confirmação.
  Cinco falhas bloqueiam por cinco minutos. Perfil inativo não recebe sessão.
- Códigos criptograficamente aleatórios de seis dígitos, cinco minutos, cinco
  tentativas, intervalo de 60 segundos e cinco envios por hora por destinatário,
  compartilhados entre finalidades. Só o hash com salt é persistido.
- `confirmacao_email` e `recuperacao_senha` não são intercambiáveis. Reenvio
  invalida o anterior da mesma finalidade; confirmação/redefinição concluídas
  invalidam todos os desafios ativos da conta. Um código não pode ser reutilizado.
- Transações serializáveis e trava `UPDLOCK/HOLDLOCK` no usuário protegem envio,
  contagem e consumo entre processos. A tabela também possui `rowversion`.
- Recuperação usa resposta genérica para não confirmar existência de cadastro.
  A interface repete `password/forgot` com o e-mail em memória para reenviar uma
  recuperação; desafios fictícios nunca autorizam redefinição.
- O controller de autenticação limita dez requisições por minuto por IP, sem
  fila. 429 do limitador usa o envelope e `Retry-After: 60`. O limite por IP é
  local ao processo; a cota de e-mail é compartilhada pelo SQL. Em proxy reverso,
  configurar somente proxies confiáveis para identificar o IP do cliente;
  cabeçalhos encaminhados não são aceitos indiscriminadamente.
- Tokens emitidos incluem `session_version`, `auth_time` e `jti`. O Bearer
  consulta usuário ativo e versão. Tokens antigos sem versão correspondem a zero
  e continuam válidos até sua expiração ou redefinição de senha. Não se exige
  confirmação retroativa em uma sessão já aberta.
- Recuperação incrementa a versão, altera a senha pelo Identity, confirma e-mail
  e também permite a primeira senha de uma conta Google. Não há JWT antecipado.

## Google e vínculo

O Admin SDK verifica assinatura, expiração, projeto/audiência/emissor e revogação
com `VerifyIdTokenAsync(..., checkRevoked: true)`. Depois são exigidos
`email_verified=true` e `firebase.sign_in_provider=google.com`. O `ProviderKey`
vem de `firebase.identities["google.com"]`: é o identificador estável Google,
não o UID do Firebase. O projeto da conta de serviço deve corresponder ao
`FirebaseAdmin:ProjectId` configurado.

`auth_time` do JWT MoveMind preserva o horário da autenticação Firebase no login
Google. Atualizar/trocar um ID token não transforma uma autenticação antiga em
prova recente. Concluir um vínculo também não renova artificialmente esse prazo.
Tokens legados sem `auth_time` precisam de nova autenticação para conectar Google.

1. Procurar `AspNetUserLogins` por `Google` + identificador antes do e-mail.
2. Vínculo existente entra na mesma conta sem sobrescrever perfil nem e-mail.
3. Identidade nova com e-mail livre cria conta sem senha, e-mail confirmado e
   papel `Usuario`. Nome ausente retorna `google_name_required`; só esse dado é
   solicitado antes de criar o perfil.
4. E-mail existente retorna `google_link_required` e o e-mail verificado. O
   cliente mantém a credencial apenas em memória e autentica na conta existente.
5. Vínculo exige Bearer válido com `auth_time` de até cinco minutos, mesma versão
   de sessão ainda sob a trava SQL e mesmo e-mail normalizado. Sem prova recente,
   retornar `recent_auth_required`. Identidade pertencente a outro usuário é
   recusada; não há fusão automática nem desvinculação.

Credencial Google inválida usa 400 `invalid_google_credential`, sem invalidar um
JWT MoveMind válido. Indisponibilidade de configuração/rede usa 503
`google_unavailable`. A API continua aceitando login por senha sem Firebase.

## Configuração

O backend aceita configuração em `MoveMind.API/appsettings.json`. Para o SMTP,
os campos já estão preparados na seção `Smtp`; preencher localmente:

```json
"Smtp": {
  "Host": "smtp.gmail.com",
  "Port": 587,
  "Username": "conta-dedicada@gmail.com",
  "Password": "SENHA_DE_APP_SEM_ESPACOS",
  "FromAddress": "conta-dedicada@gmail.com",
  "FromName": "MoveMind"
}
```

`Username` e `FromAddress` devem ser iguais. `Password` recebe a senha de app
gerada no Google. Reiniciar a API após preencher. A senha real deve permanecer
na configuração local, fora dos commits; os campos versionados ficam vazios.

Para Google, `appsettings.json` também está preparado para ler a chave local:

```json
"FirebaseAdmin": {
  "ProjectId": "movemind-520a8",
  "ServiceAccountJsonPath": "keys/firebase-admin.json"
}
```

Baixar a chave no projeto Firebase → Configurações do projeto → Contas de
serviço → Gerar nova chave privada e salvar em
`MoveMind.API/keys/firebase-admin.json`. A API lê o JSON diretamente, validando
o tipo `service_account` e o projeto. Caminhos relativos são resolvidos pelo
`ContentRootPath` da API; um caminho absoluto também é aceito. Reiniciar a API
depois de adicionar/substituir a chave. Instruções: [Firebase Admin](https://firebase.google.com/docs/admin/setup?hl=pt-br#initialize_the_sdk_in_non-google_environments)
e [pasta local](../MoveMind.API/keys/README.md).

A chave administrativa é privada e configura o servidor. O
`google-services.json` do Android configura o cliente e não contém essa chave.
`keys/` ignora os arquivos privados no Git e os exclui do build/publicação;
na implantação, provisionar o arquivo separadamente no servidor. Nunca mover
essa pasta para `wwwroot` ou para os assets do mobile.

`ServiceAccountJsonBase64` continua disponível para hospedagem; se preenchido,
tem prioridade sobre o arquivo. Ausência do arquivo/configuração e formato ou
projeto inválidos agora geram diagnósticos específicos sem incluir a chave.

Variáveis de ambiente são uma alternativa, não uma exigência. Se configuradas,
elas têm prioridade sobre os valores JSON. Os nomes equivalentes são:

| Variável de ambiente | Valor |
| --- | --- |
| `FirebaseAdmin__ProjectId` | `movemind-520a8` |
| `FirebaseAdmin__ServiceAccountJsonPath` | Caminho do JSON privado no servidor |
| `FirebaseAdmin__ServiceAccountJsonBase64` | Conta de serviço do projeto em base64 |
| `Smtp__Username` | Conta Gmail dedicada |
| `Smtp__Password` | Senha de app, sem os espaços de apresentação |
| `Smtp__FromAddress` | Exatamente a conta autenticada |
| `Smtp__FromName` | `MoveMind` |

MailKit utiliza `smtp.gmail.com:587` e STARTTLS obrigatório, timeout de vinte
segundos, sem tentativas automáticas. Não desabilitar validação de certificado.
`Smtp:Host`/`Port` têm esses defaults e a implementação exige Gmail nessa porta.
Uma falha depois do envio pode ter resultado em entrega; a UI permite esperar
e reenviar, sem recriar a conta.

A conta dedicada requer [verificação em duas etapas e senha de app](https://support.google.com/accounts/answer/185833?hl=pt-BR).
O envio respeita os [limites e políticas do Gmail](https://support.google.com/mail/answer/22839?hl=pt-BR).
Não foi adicionado um serviço pago ou domínio de e-mail.

Conversão local sem imprimir a chave no terminal:

```powershell
$env:FirebaseAdmin__ServiceAccountJsonBase64 = [Convert]::ToBase64String(
  [IO.File]::ReadAllBytes('C:\secrets\movemind\firebase-admin.json'))
```

Base64 não é criptografia. O arquivo privado e seu conteúdo ficam somente no
servidor/gerenciador de segredos; nunca no mobile, Postman exportado ou Git.
Não alterar as credenciais de Gemini/Supabase/JWT como parte desta configuração.

## Migration e implantação

Migration oficial EF Core: `20261022025003_AutenticacaoGoogleECodigos`, gerada
com o tooling 8.0.6. Acrescenta desafios, versão inicial zero e índice único de
`NormalizedEmail`. A primeira instrução interrompe a atualização se detectar
e-mails duplicados; não mescla contas nem marca e-mails em massa como confirmados.

Foi aplicada somente no `movemind_temp1`, após conferir a conexão. Staging e
Production apontam para `movemind` na configuração local e não foram alterados.
O startup continua aplicando migrations: conferir ambiente/conexão antes de
iniciar a API, inclusive no processo de publicação.

Publicar backend e mobile de forma coordenada: clientes anteriores esperavam
JWT no cadastro e não tratam o novo desafio após login de contas antigas.
Sessões existentes continuam com sua validade atual. Reverter para backend
anterior perde os controles de confirmação/revogação desta entrega; não tratar
isso como rollback seguro da autenticação.

O Playground nutricional continua aceitando conta já confirmada ou JWT obtido
pelo mobile/Postman; ele não recebeu telas de confirmação nesta entrega.

## Verificação reproduzível

```powershell
dotnet build MoveMind.sln -c Release
dotnet test MoveMind.sln -c Release
$env:MOVEMIND_AUTH_SQL_TESTS = 'true'
dotnet test MoveMind.Tests/MoveMind.Tests.csproj -c Release --filter FullyQualifiedName~MoveMind.Tests.Auth
```

Os testes SQL recusam qualquer banco diferente de `movemind_temp1`, exigem
migrations aplicadas, usam e-mails sintéticos e removem somente suas contas.
`IEmailAutenticacao`, `IVerificadorIdentidadeGoogle` e `TimeProvider` são
substituíveis. Testes não enviam e-mails nem acessam contas Google reais.

Validação desta entrega: Release compilou; 200 testes passaram e 14 testes SQL
de outros módulos permaneceram opt-in. Inclui os três testes SQL de concorrência
de autenticação, o limitador HTTP e a preservação do horário de autenticação
Google. Sete casos usam o Admin SDK real com tokens assinados localmente e HTTP
simulado para validar assinatura, expiração, revogação, projeto, provedor e
e-mail verificado. O servidor também recusa expiração dentro da tolerância de
relógio do SDK. Após acrescentar a leitura por arquivo, 18 casos de configuração
e SDK passaram, incluindo caminho relativo/absoluto, compatibilidade Base64,
arquivo ausente, JSON do cliente usado por engano e diagnóstico sem chave.
O manifesto de publicação foi conferido com um JSON sintético: zero arquivos de
`keys/` incluídos. Em 22/10/2026, o usuário confirmou o login Google real após
configurar o arquivo da conta de serviço. Essa confirmação não cobre todos os
cenários de vínculo/recuperação. A configuração SMTP local está preenchida;
o envio real e os demais cenários dependem das contas de teste indicadas pelo usuário.
