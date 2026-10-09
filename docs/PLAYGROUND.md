# Developer Playground

Interface estática de testes hospedada na API em **/dev/nutricao/**.
HTML, CSS e módulos JavaScript nativos, sem build frontend, npm ou outro servidor.
Começa por Nutrição e reutiliza um núcleo comum para futuros módulos.

## Habilitar e acessar

Em Development, o appsettings.Development.json habilita o playground. Em outros
ambientes, a configuração ausente mantém a página e todos os seus assets com 404.
Use DeveloperDashboard__Enabled=true para habilitar ou false para desabilitar.
Reinicie a API depois de mudar a configuração; o middleware é montado no startup.

Com o perfil Development atual, acesse:

- http://localhost:5013/dev/nutricao/
- https://localhost:7077/dev/nutricao/

Use a porta/URL real da API se ela estiver hospedada em outro endereço.
Conecte uma conta MoveMind existente com email/senha ou cole um JWT obtido pelo
login. O backend continua autorizando todas as operações. As credenciais
Gemini/Supabase são usadas exclusivamente pelo servidor.

As credenciais reais do appsettings.json local foram preservadas; não publique
esse arquivo com seus valores atuais. Configure os segredos no ambiente, conforme
[o guia de alimentação](ALIMENTACAO-BACKEND.md).

## Testar o ciclo

1. Conecte uma conta da base de teste. Visão geral consulta o catálogo ativo e o
   resumo pessoal do dia selecionado, sem inferir métricas globais da fila.
2. Em Foto e refeição, selecione JPEG, PNG ou WebP de até 5 MiB e clique em
   Analisar foto. O UUID é gerado automaticamente; identificação/recuperação
   continuam disponíveis nos detalhes. O retorno 202 disponibiliza o ID.
3. Acompanhe os estados reais: RecebendoImagem, Pendente, Processando,
   AguardandoConfirmacao, Confirmada, Falhou, Cancelada ou Expirada.
   Consulta a cada 2 s durante o processamento e 15 s na revisão; pausa com a aba
   oculta e em caso de falha. Atualizar retoma a leitura.
4. A revisão abre automaticamente. Cada candidato mostra descrição completa,
   categoria e energia/carboidratos/gorduras/sódio por 100 g. Abreviações como
   c/ e s/ aparecem como com e sem; traço e ausência são preservados.
   Clique na opção que corresponde ao prato: ela entra no resumo e a lista se
   recolhe. Trocar alimento reabre as alternativas, sem duplicar o item.
   Pré-preencher sugestões usa a sugestão indicada ou a primeira de cada lista,
   apenas para os itens pendentes. Confira o preparo e os gramas antes de salvar.
   Busca por nome/preparo, entrada manual e remoção de item ficam na mesma revisão.
   A busca aceita `com`/`sem` ou `c/`/`s/` e mantém expressões como com sal juntas,
   para não confundir um alimento com óleo e sem sal com outro com sal.
   Nenhuma escolha ou pré-preenchimento grava a refeição automaticamente.
5. Para um item Manual, a composição por 100 g é opcional. Se informada, escolha
   Valor, Traço ou Não informado para cada nutriente; zero é um valor explícito.
   Um item TBCA nunca recebe composição manual.
6. Ver prévia nutricional é opcional e chama a API sem gravar. A prévia fica
   marcada como desatualizada quando o rascunho muda. Confirmar refeição envia os
   itens finais e outro UUID; precisa dos itens escolhidos e porções válidas.
7. Abra o histórico para consultar detalhes, composição, foto privada, editar
   ou excluir o registro. O resumo e o histórico são relidos após as mutações.

Registrar manualmente inicia uma refeição sem foto ou provedor de IA.
Categoria e observações são opcionais, livres conforme o DTO. Gramas são a única
unidade. O playground exibe os números calculados pela API; não estima nutrientes.

Detalhes técnicos alterna para o editor completo com UUIDs, IDs e JSON, mantendo
o mesmo rascunho. O inspetor HTTP começa oculto e pode ser aberto na navegação.
Sugestões antigas recebem descrição/composição por GET do alimento, com cache
em memória e até quatro consultas simultâneas. Isso não refaz o Gemini nem muda
os IDs sugeridos. Consultas repetidas da análise não substituem escolhas/gramas.

### Painel fixo de status e avisos

Status e avisos permanece visível ao rolar. Expandir mostra requisições em
andamento e concluídas, HTTP, tempo e erro. Consultas automáticas ficam sob
opção para não ocupar o histórico principal. Clicar na operação abre o inspetor.
Dispensar aviso remove a mensagem atual; fechar o painel deixa um botão Status
para reabrir. A expansão é preservada durante as consultas. Mensagens e histórico
ficam somente na memória e são limpos ao encerrar/trocar sessão.

### Edição e recuperação

A edição envia o snapshot dos itens com seus IDs e a versão recebida. Sem
trocar o alimento/base manual, alterar gramas usa a composição histórica.
Não chamar /previa na edição: esse endpoint consulta o catálogo atual e não
representa necessariamente a composição histórica. A resposta do PUT fornece
os valores atualizados.

Se o upload ou a confirmação perder a resposta, use Consultar este UUID ou
Recuperar operação. Não há retry automático de POST/PUT. Um PUT incerto exige
consultar o registro/versão e revisar novamente. A recuperação por UUID usa o
endpoint da operação original; reprocessamento é consultado pelo ID da análise.
Reprocessar só aparece quando a API permite e cada nova tentativa usa novo UUID.

Se a consulta não recuperar um upload/POST incerto, o reenvio **explícito** mantém
a mesma foto/UUID ou o mesmo payload/UUID da confirmação. Não cria outra operação
nem altera o rascunho enviado. A API verifica idempotência e conteúdo. PUT incerto
não oferece esse reenvio: exige leitura da versão atual.

O histórico HTTP contém método, rota, corpo, status, tempo e resposta completa
ResponseObject. Consultas automáticas podem ser incluídas por opção. Ele guarda
até 100 operações manuais e 40 automáticas somente em memória, apagadas ao
desconectar. Authorization, senha, tokens e URLs assinadas ficam ocultados.

Na mesma aba, sessionStorage conserva no máximo 20 recibos por proprietário
(UUID, ID, tipo e horário), para recuperar operações após reload/login.
Não conserva token, fotos ou formulário. Desconectar limpa as informações
visíveis; conectar outra conta não mostra os recibos da primeira.

Fotos privadas são abertas sob demanda com URLs temporárias; renove o acesso se
expirar. Caminhos internos de storage não são exibidos. A imagem de prévia é um
URL blob local liberado ao trocar o arquivo ou encerrar a sessão.

Falhas de análise mostram mensagem, ação recomendada, modelo, HTTP e código do
Gemini, além do prazo para outra tentativa quando houver. Durante a espera, a
consulta automática usa GET a cada 15 segundos, sem reenvio da foto ou chamada
à IA. Ao terminar o prazo, o backend volta a avaliar `podeReprocessar`; o envio
continua explícito. Para detalhes, consulte [diagnóstico e cotas Gemini](GEMINI-DIAGNOSTICO-E-COTAS.md).

## Organização e evolução

Sob MoveMind.API/wwwroot/dev:

| Pasta/arquivo | Responsabilidade |
|---|---|
| config.js | URL da API derivada da hospedagem e intervalos/limites da interface |
| core/ | HTTP, sessão, histórico, recibos, redação de credenciais, formatação e DOM |
| shared/ | Shell, painel de atividade, inspetor, visualização de JSON, ícones, CSS/tokens e fontes locais |
| nutricao/api.js | As 17 operações reais de alimentação |
| nutricao/model.js | Rascunhos e tradução dos formulários para os DTOs |
| nutricao/module.js | Estado, leituras, mutações, polling e descarte de respostas |
| nutricao/views/ | Visão geral, análise, revisão simples, editor, catálogo, histórico e recuperação |
| nutricao/main.js | Composição da página |

Para outra área, criar um diretório de domínio e seu index/main/api/module/views;
reutilizar core/shared. O módulo fornece sections, render/reset/refresh e busy
para o shell. Seus endpoints/regras continuam no backend, seguindo os contratos.
Não adicionar regras nutricionais ao núcleo compartilhado.

UseDeveloperPlayground monta exclusivamente wwwroot/dev quando habilitado.
Não adicionar UseStaticFiles global para essa pasta: isso contornaria a flag.
O CSP permite scripts/styles/fonts locais, conexões à mesma origem e imagens
HTTPS/blob. Conteúdo externo em nomes/respostas é renderizado como texto, nunca
como HTML. Alterar a URL para outra origem exige planejar CORS e CSP no servidor.
O fluxo atual na mesma origem não precisa liberar CORS.

## Validação

Na raiz da solução:

    dotnet build MoveMind.sln -c Release --no-restore
    dotnet test MoveMind.Tests/MoveMind.Tests.csproj -c Release --no-build
    node --test MoveMind.Tests/Playground/contratos.test.mjs

Node é usado somente nos testes de contratos, não na execução/publicação.
Os testes de hospedagem iniciam um Kestrel isolado sem banco e verificam flag,
HTML/assets, headers, 404 e preservação das rotas da API. A suíte JavaScript
verifica rascunhos, snapshots, UUIDs, ausência/traço/zero, autenticação, redaction,
multipart, 204 e respostas tardias de outra sessão.

Para os testes SQL existentes, habilite MOVEMIND_SQL_TESTS=true; eles utilizam
exclusivamente movemind_temp1. Conferir a conexão antes de iniciar a API, que
aplica as migrations existentes no startup. Esta entrega não muda o schema.

## Execução no cloud

Resultados atuais e limites: [validação de 08/10/2026](VALIDACAO-PLAYGROUND-2026-10-08.md).

Use [a mensagem de contexto](CONTEXTO-CLOUD-PLAYGROUND.md) para orientar a tarefa.
O ambiente precisa apenas de .NET 8, SQL Server acessível e variáveis do backend.
Não iniciar Flutter/mobile nem um servidor frontend.

Limites desta versão: não há lista global da fila/análises nem autoatualização
das sugestões após importar mais TBCA; o teste exige novo upload/UUID.
Rascunhos são mantidos durante a navegação, mas não sobrevivem a reload.
Compressão/redimensionamento, Open Food Facts e telas mobile continuam pendentes.
