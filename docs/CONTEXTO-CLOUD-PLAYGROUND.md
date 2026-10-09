# Mensagem para a tarefa cloud

O backend do MoveMind agora contém um Developer Playground estático, começando
pelo módulo Nutrição. Quero executar **somente backend + SQL Server** para testar
esse fluxo. Não iniciar Flutter/mobile, aplicações de outras áreas, servidor
frontend, npm/Vite ou a solução inteira como aplicações separadas.

Primeiro, confira que o checkout recebido contém
MoveMind.API/wwwroot/dev/nutricao/index.html e
docs/PLAYGROUND.md. A implementação local só estará disponível no remoto depois
que eu validar e autorizar seu commit/push; não presumir que já foi publicada.
Use a versão/branch que eu indicar (desenvolvimento atual: lucas).

A API .NET 8 serve a interface em /dev/nutricao/ na mesma origem. Configure
DeveloperDashboard__Enabled=true no ambiente e exponha a porta HTTP da API
pela URL de acesso/forwarding do cloud. Informe essa URL com /dev/nutricao/.
Não é necessário publicar ou compilar um frontend independente.

Confira a infraestrutura existente antes de criar contêineres/serviços novos:

- SQL Server acessível pela API. LocalDB é exclusivo do Windows e não serve para
  o cloud Linux. Use uma base de desenvolvimento/teste, não a base de produção.
- ASPNETCORE_ENVIRONMENT=Development, se essa for a configuração acordada.
  Defina ConnectionStrings__Development para o SQL Server desse ambiente.
  O Program escolhe a connection string pelo nome do ambiente e aplica as
  migrations existentes no startup. Não criar novas migrations para o playground.
- Configure Gemini__ApiKey, Gemini__Model, Supabase__Url, Supabase__SecretKey e
  Supabase__Bucket no ambiente do servidor. O bucket é movemind-refeicoes,
  privado. Nunca colocar esses segredos no JavaScript, logs ou Git.
- A ausência dos provedores permite prévia/registro manual, mas upload/IA
  dependem das credenciais e conectividade reais.
- Confira se essa base cloud tem o catálogo TBCA. A carga validada localmente
  em movemind_temp1 não significa que o cloud já o possui. Não executar scraping;
  dados/importador ficam no repositório privado movemind-tbca. Não importar a
  base completa novamente sem uma instrução minha específica.

Na pasta da solução, restaure e compile o projeto MoveMind.API. Execute-o com
dotnet run --project MoveMind.API/MoveMind.API.csproj --no-launch-profile
--urls http://0.0.0.0:PORTA, ou o comando equivalente do deploy já existente.
Use as variáveis do ambiente, sem copiar as chaves locais do appsettings.json.

Para acessar: abrir /dev/nutricao/ e conectar email/senha de uma conta MoveMind
da base desse ambiente ou JWT obtido pelo login. O playground chama os endpoints
atuais autenticados: foto → fila SQL → Gemini → candidatos TBCA → revisão →
prévia → confirmação → histórico → edição/exclusão e resumo diário.
O usuário sempre confirma; a interface não grava uma refeição automaticamente.

Ao terminar, informe URL/porta, ambiente e base utilizados, estado da API/banco,
disponibilidade de Gemini/Supabase/TBCA e o que foi realmente validado.
Não dizer que o ciclo de IA passou quando só o registro manual foi testado.
Não fazer commit/push ou rodar o aplicativo inteiro como efeito dessa execução.
