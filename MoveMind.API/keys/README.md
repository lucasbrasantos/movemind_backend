# Chave local do Firebase Admin

Baixe a chave JSON no projeto `movemind-520a8`, em Configurações do projeto →
Contas de serviço → Gerar nova chave privada. Salve aqui como `firebase-admin.json`.

O `appsettings.json` aponta `FirebaseAdmin:ServiceAccountJsonPath` para
`keys/firebase-admin.json`. A API resolve esse caminho a partir da pasta do
projeto (`ContentRootPath`) e lê o JSON diretamente pelo SDK, sem conversão manual
para Base64. Reinicie a API ao adicionar ou substituir a chave.

O arquivo deve ter `type: service_account` e `project_id: movemind-520a8`.
O `google-services.json` do Android configura o cliente; a chave desta pasta é
a credencial privada do servidor. Não envie seu conteúdo pelo chat.

Os demais arquivos desta pasta são ignorados pelo Git e não são copiados para
build/publicação. Ao implantar, disponibilize a chave separadamente no servidor
e ajuste o caminho se necessário. Nunca coloque a chave em `wwwroot` ou no app.

`ServiceAccountJsonBase64` continua disponível como alternativa para hospedagem.
Se preenchido, tem prioridade sobre `ServiceAccountJsonPath`.

Guia completo: [docs/AUTH.md](../../docs/AUTH.md).
