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
- Selecione AnaliseRefeicao__Fluxo=Novo e Gemini__Model=gemini-3.5-flash-lite.
  O fluxo Novo executa a V2.1 (versaoFluxo=2, versaoImplementacao=2.1).
  A análise usa duas chamadas em lote e uma terceira opcional para estimativas.
  Configure AnaliseRefeicao__NovoFluxo__EstimativaIAHabilitada conforme o teste.
- O backend inclui Data/TBCA/alimentos_tbca.jsonl.gz fora de wwwroot. Em uma
  base cloud de teste sem catálogo, habilite SeedNutricional__Enabled=true.
  O NutricaoSeeder roda após migrations/Identity, sem Python nem scraping.
  Reconhece fonte + hash da carga já concluída e não a duplica; retoma checkpoints
  de cargas interrompidas. Depois da carga, pode desativar o toggle. Este seed
  completo inicial ainda precisa ser conferido nesse ambiente; não foi feito deploy.
  Novas fontes com outro formato precisam de adapter específico.
  O índice de termos é preenchido em lotes após migrations, mesmo com o seed
  desativado; um reinício retoma o preenchimento interrompido.
  Guia: docs/ALIMENTACAO-CORRELACAO-V2.1.md.

Na pasta da solução, restaure e compile o projeto MoveMind.API. Execute-o com
dotnet run --project MoveMind.API/MoveMind.API.csproj --no-launch-profile
--urls http://0.0.0.0:PORTA, ou o comando equivalente do deploy já existente.
Use as variáveis do ambiente, sem copiar as chaves locais do appsettings.json.

Para acessar: abrir /dev/nutricao/ e conectar email/senha de uma conta MoveMind
da base desse ambiente ou JWT obtido pelo login. O playground chama os endpoints
atuais autenticados: foto → fila SQL → Gemini → TBCA em lote → correlação com a foto → revisão →
prévia → confirmação → histórico → edição/exclusão e resumo diário.
O usuário sempre confirma; a interface não grava uma refeição automaticamente.

Ao terminar, informe URL/porta, ambiente e base utilizados, estado da API/banco,
disponibilidade de Gemini/Supabase/TBCA e o que foi realmente validado.
Não dizer que o ciclo de IA passou quando só o registro manual foi testado.
Não fazer commit/push ou rodar o aplicativo inteiro como efeito dessa execução.
