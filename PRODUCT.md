# Contexto do produto: playground do backend

MoveMind é um aplicativo de hábitos e saúde. Este repositório contém sua API .NET 8.
O playground é uma ferramenta interna para desenvolvedores testarem contratos
existentes, começando pelo fluxo nutricional; não é a interface final do aplicativo.

O usuário conecta uma conta real, envia uma foto, acompanha a análise, revisa
alimentos e gramas, consulta a prévia e confirma explicitamente a refeição.
Foto e refeição abre em modo simples: no fluxo Novo, um principal por alimento
já preenche o resumo, com descrição/preparo, fonte e composição por 100 g.
Trocar alimento carrega alternativas sob demanda. No Legado, seleção e
Pré-preencher continuam disponíveis. Nenhuma dessas ações grava a refeição. Busca e entrada manual acontecem na própria
revisão; detalhes técnicos continuam disponíveis para inspecionar o contrato.
Também pode registrar manualmente, consultar/editar/excluir o próprio histórico
e inspecionar requisições e respostas. Gemini identifica e correlaciona. TBCA, entrada manual ou estimativa IA
explicitamente identificada fornecem a composição. Preservar confirmação humana. Não calcular nutrientes no navegador.

Executar no mesmo host da API em /dev/nutricao/, condicionado a
DeveloperDashboard:Enabled. HTML, CSS e módulos JavaScript nativos. Sem
framework, bundler, serviço frontend, dados demonstrativos ou métricas globais.
Tokens apenas em memória; fotos privadas e chaves de provedores ficam no backend.

Prioridades: clareza do estado real, confirmação humana, preservação histórica,
recuperação por UUID, isolamento por sessão e facilidade de evolução por domínio.
Avisos e status HTTP ficam em painel fixo, recolhível e fechável, com histórico
por sessão. O inspetor completo pode ser aberto sob demanda.
Plataforma web: desktop para operação principal e viewport móvel para consultas.
Referência funcional: docs/ALIMENTACAO-BACKEND.md; guia: docs/PLAYGROUND.md.
