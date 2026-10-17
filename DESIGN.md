# Direção visual: Developer Playground

Esta direção se aplica somente a MoveMind.API/wwwroot/dev/.
Modo da superfície: **Operate**. O sucesso é concluir um teste e entender
o request, a resposta e as próximas ações sem perder os dados do rascunho.

Uma bancada de API em português: navegação discreta à esquerda, área principal
de trabalho ao centro e inspetor HTTP independente, inicialmente oculto. Em telas
menores, o inspetor desce. Sem hero, gradientes, vidro ou números fictícios.

Foto e refeição privilegia a revisão humana: envio compacto, descrição completa
de cada candidato, comparação nutricional na mesma base e resumo ao lado.
O fluxo Novo mostra o principal preenchido; alternativas são carregadas sob
Trocar alimento. Fonte estimada tem aviso próprio e composição por 100 g.
Selecionar recolhe a lista, preservando rascunho e porções durante polling. A escolha
destacada mantém seu preparo por extenso, com o ID apenas nos detalhes técnicos.
Em telas estreitas, o resumo vem após a lista. Status e avisos ficam fixos no
canto inferior, com expansão, dispensa de aviso e fechamento; o fim da página
reserva espaço para manter as ações acessíveis.

Tema escuro em azul acinzentado, acento verde suave e estados semânticos.
Fonte local Be Vietnam Pro (licença OFL) e fonte de sistema monoespaçada para IDs,
rotas e JSON. Tokens em shared/css/tokens.css; estilos em playground.css.
Hierarquia compacta: títulos curtos, bordas para separar seções, densidade nas
tabelas e espaço suficiente para preencher formulários.

Controles têm pelo menos 44 px, foco visível e rótulos associados. Diálogos nativos,
feedback por texto além da cor, traço/ausência diferentes de zero e animação
respeitando redução de movimento. Sem dados privados no armazenamento permanente.
Os estados, UUIDs e fontes são informações úteis nesta ferramenta para desenvolvedores.

Preservar conteúdo factual e organização por módulos. Novas áreas reutilizam
sessão, HTTP, histórico, componentes e tokens; regras de negócio continuam na API.
