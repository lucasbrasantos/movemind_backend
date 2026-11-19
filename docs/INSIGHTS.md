# Insights — contrato da API V1

As rotas são autenticadas com JWT e consultam somente os dados do usuário da sessão. Todas devolvem o envelope padrão da API, com o resultado em `payload`.

| GET | Conteúdo |
| --- | --- |
| `/api/v1/me/insights/resumo` | Média e cobertura de Água, Sono e Alimentação. A métrica de Alimentação é energia. |
| `/api/v1/me/insights/agua` | Volume diário, cobertura, metas diárias e acumulados das semanas com meta semanal. |
| `/api/v1/me/insights/sono` | Minutos por dia, intervalos de início e fim, avaliações e cobertura. |
| `/api/v1/me/insights/alimentacao` | Série diária de um nutriente, alvo por dia, cobertura, qualidade dos dados e principais alimentos. |

## Parâmetros e datas

- `periodo` aceita `hoje`, `7d` e `30d`. O padrão é `7d`.
- O dia é civil de Brasília (`America/Sao_Paulo`). `hoje` inclui o dia em andamento. As janelas de 7 e 30 dias são inclusivas e terminam ontem.
- `payload.periodo` contém `periodo`, `dataReferencia` (hoje em Brasília), `inicio` e `fim`, com datas no formato `YYYY-MM-DD`. As séries trazem uma entrada por dia em ordem cronológica.
- `nutriente`, em Alimentação, aceita `ENERGIA_KCAL` (padrão), `PROTEINAS_G`, `CARBOIDRATO_DISPONIVEL_G`, `GORDURAS_G`, `FIBRAS_G`, `SODIO_MG` e `ACUCARES_G`. Valores inválidos de período ou nutriente retornam 400.

```http
GET /api/v1/me/insights/resumo?periodo=7d
GET /api/v1/me/insights/agua?periodo=30d
GET /api/v1/me/insights/sono?periodo=hoje
GET /api/v1/me/insights/alimentacao?periodo=7d&nutriente=PROTEINAS_G
```

## O que significam os números

**Cobertura.** `diasComRegistros` conta dias com registro do hábito. `diasComValor` conta dias com um valor conhecido para a métrica consultada. A média divide pelo segundo contador e fica `null` sem valores conhecidos. Um zero informado conta como valor conhecido. `parcial` e `possuiEstimativas` descrevem a métrica nutricional selecionada, e não a completude do diário alimentar.

**Água.** A unidade é `mL`. `volumeMl: null` indica dia sem registros. `metaDiaria.alvo` usa a mesma unidade. `padraoAplicado` distingue a referência do app de uma meta configurada. `diasComMetaDiariaAlcancada` considera somente metas diárias configuradas. Uma meta semanal não vira linha diária. Em `periodosComMetaSemanal`, o realizado soma desde o início da semana civil (domingo), mesmo antes do início da janela, até o fim daquela semana ou da janela, o que vier primeiro. O alvo segue as regras existentes de vigência do período. Uma mudança de periodicidade dentro da semana pode resultar em `periodicidade: "mista"`.

**Sono.** A unidade é `min`. Cada sessão pertence ao dia de início, mesmo quando termina em outro dia. `duracaoMinutos` soma sessões desse dia, ou fica `null` quando não houve registro. Início e fim são horários civis, sem sufixo UTC. `contagemPorQualidade` tem cinco posições, correspondentes às avaliações 1 a 5. `sessoesSemAvaliacao` é separado. A meta diária, quando presente, é em minutos.

**Alimentação.** A série usa os nutrientes consumidos salvos nos itens de refeições confirmadas. Refeições excluídas ficam fora. `valor: null` com `quantidadeRefeicoes: 0` indica ausência de refeições. Com refeições e sem valor, indica que nenhum item tinha valor conhecido para o nutriente. Cada dia informa `itensComValor`, `totalItens`, `parcial` e `possuiEstimativas`. `metaDiaria` é o alvo vigente naquela data, quando configurado para o nutriente. `principaisFontes` traz até dez contribuições positivas conhecidas, agrupadas pelo ID de catálogo. Para itens sem ID, agrupa por descrição sem espaços nas pontas e sem distinção entre maiúsculas e minúsculas, separado do catálogo. Valores são arredondados para exibição, e a lista não representa a soma de todos os alimentos.

## Abrir um dia

O detalhe reutiliza os endpoints de histórico. Os parâmetros de data devem vir do ponto selecionado, não da data do aparelho. Ler todas as páginas necessárias para compor o detalhe.

```http
GET /api/v1/me/registros/agua?data=2026-11-13&ordenarPor=dataHoraRegistro&direcao=asc
GET /api/v1/me/registros/sono?inicio=2026-11-13&fim=2026-11-13
GET /api/v1/me/registros/refeicoes?data=2026-11-13&direcao=asc
```

Água usa os registros ordenados por horário e ID para desenhar o acumulado em degraus. Sono usa o dia de início para abrir a sessão e apresentar a observação. Refeições já incluem os snapshots por alimento, usados para detalhar quanto cada item contribuiu para a métrica do gráfico.

As consultas leem as tabelas atuais com filtros por usuário e intervalo, sem uma chamada por dia. A etapa não altera o schema e não depende de IA.
