# Auditoria de performance — alimentação V2.1

Baseline: commit `6880026` (V2). Implementação: código V2.1 desta entrega. As medições
isolam SQL/EF/cálculo do tempo variável do Gemini e do Supabase. O ciclo com provedores
reais foi validado separadamente; não está misturado aos percentuais de banco.

Os números completos estão em [RESULTADOS.md](RESULTADOS.md). Para comparar qualquer
cenário, inclusive regressões observadas, use [comparison.csv](comparison.csv).
Não existe um percentual único que represente o aplicativo inteiro.

## Organização das evidências em 20/10/2026

O Git conserva o executor reproduzível (`harness/`, `run-benchmark.ps1` e
`summarize.py`), metodologia, tabelas, quatro CSVs, validação compacta e exemplos
de SQL/planos. Os **2.040 arquivos originais**, incluindo todos os
resultados brutos/intermediários, foram preservadas em um ZIP externo de cerca de
3,7 MiB. Nenhum número foi recalculado para esta organização.

- Pacote: `movemind-alimentacao-v2.1-benchmark-evidencias-2026-10-20.zip`.
- Local no workspace: `artifacts/evidencias/`, fora do repositório do backend.
- [EVIDENCIAS.json](EVIDENCIAS.json): nome, SHA-256 e contagem do pacote; o ZIP
  contém `MANIFEST.json` com hash de cada arquivo e fingerprints da implementação.
- [samples/INDEX.csv](samples/INDEX.csv): comandos e planos selecionados de
  sugestões-6, prévia-6, histórico e resumo, V2/V2.1, com 100 mil alimentos.
- [Validação do fechamento](evidence/validation-2026-10-18.json) e
  [replay do catálogo](evidence/catalog-replay-2026-10-18.json): evidência compacta.

O pacote está preparado para anexar a uma release; **não foi publicada uma release**.
`results/` e ZIPs locais estão ignorados pelo Git. Os caminhos `results/...` dos
inventários abaixo referem-se ao conteúdo do pacote ou a uma reprodução local;
consulte `samples/INDEX.csv` para arquivos disponíveis diretamente no checkout.

Na rodada final, sugestão de seis itens: **852,93 → 97,07 ms** na TBCA real
(-88,62%) e **9.961,42 → 1.607,55 ms** na base de 100 mil (-83,86%). Nesta última,
leituras lógicas caíram de **737.860 para 20.894** (-97,17%); linhas retornadas pelos
dois comandos caíram de **100.558 para 806**. Esses são tempos instrumentados do
service, não o tempo completo da foto/Gemini.

## Artefatos e como ler

| Arquivo | Conteúdo |
|---|---|
| `summary.csv` | Medianas, p95 quando aplicável, leituras, CPU, memória, linhas e bytes por cenário |
| `comparison.csv` | Antes/depois e redução percentual por métrica, base e concorrência |
| `queries.csv` | Cada comando de uma execução representativa e seu arquivo SQL/planos |
| `plan-operators.csv` | Operadores dos planos reais: estimativa, linhas reais/lidas, execuções, IO e spills |
| `results/2.0-5869`, `2.1-5869` | TBCA real com 5.869 alimentos e 50 refeições sintéticas públicas |
| `results/2.0-100000`, `2.1-100000` | Mesma TBCA mais 94.131 alimentos sintéticos determinísticos |
| `results/functional-*` | Inventário do fluxo completo com provedores substituídos por fixtures |
| `results/intermediario` | Primeiras medições do baseline e V2.1 antes do fechamento; não entram na comparação final |
| `results/live-*`, `http-e2e.json` | Evidência separada de testes reais Gemini/Supabase e HTTP |

Dentro de cada cenário, `queries/*.sql` mostra SQL e parâmetros de fixture. Os arquivos
`*.actual.sqlplan` são planos **reais**, abertos pelo SSMS, capturados usando os mesmos
`SqlParameter` tipados do EF, sem trocar a consulta por uma com variáveis locais.
Os DECLAREs nos arquivos SQL facilitam leitura; o plano salvo foi obtido pela chamada
parametrizada original. Alterar o modo de parametrização pode mudar o plano.
Na captura funcional, SELECTs são reproduzidos após o ciclo completo: o estado da
análise/refeição pode ter mudado. Nesses casos o plano real descreve essa reprodução,
não o instante anterior à gravação. IO e contagem registrados em `measurements.json`
pertencem à chamada original. Os cenários de leitura estáveis usam os mesmos dados.

`compiled-query-store/*.compiled.sqlplan` são planos **compilados**, particularmente
úteis para INSERT/UPDATE/DELETE. Escritas persistidas não foram repetidas para produzir
planos reais. Os scripts de escrita servem à auditoria, não devem ser reexecutados como
se fossem consultas de leitura. As temporárias da busca são locais à sessão e podem
ser recriadas na captura de seu plano real.

O CSV de operadores repete o total de CPU/memória da instrução nas linhas dos seus
operadores: não some essas cópias. IO de um operador e IO total do comando também
representam níveis diferentes de agregação.

## Método e limites da comparação

- Windows, .NET 8/EF Core 8, SQL Server LocalDB 17.0.4025.3, Ryzen 5 5600G (6 núcleos,
  12 threads). Instância exclusiva `MoveMindBench21`; nenhum DBCC no banco do app.
- Os únicos bancos de benchmark são `movemind_bench_v2` e `movemind_bench_v21`.
  Ambos foram construídos do mesmo conteúdo público. O código baseline é extraído
  separadamente; suas consultas e schema não foram substituídos pelos novos.
- 5.869 alimentos: cinco aquecimentos e 30 rodadas por cenário/concorrência.
  100 mil: um aquecimento e cinco rodadas. Concorrência 1 e 5, cada requisição com
  seu `DbContext`. Não rodar versões em paralelo nem outras suítes durante as medidas.
- Mediana de latência por requisição. p95 usa nearest rank e só é publicado com ao
  menos 30 rodadas; cinco rodadas na base grande não sustentam um p95 confiável.
- `LogicalReads` vem de `STATISTICS IO`, incluindo LOBs e trabalho em temporárias.
  CPU SQL vem de `STATISTICS TIME` e pode incluir compilação; o reader é drenado até
  o fim para receber as mensagens finais do SQL Server.
- A sonda soma o tamanho UTF-8 dos **valores SQL lidos**, não mede tráfego TDS, TLS ou
  cabeçalhos. `ResponseBytes` é a serialização do resultado do service. O overhead
  da própria sonda participa do tempo medido e penaliza respostas volumosas.
- O cronômetro do service começa após abrir a conexão/ativar estatísticas e para
  antes de serializar o resultado. Não inclui pipeline HTTP/JWT, conexão inicial,
  Gemini, armazenamento ou renderização. CPU/alocação do lote incluem a preparação
  dos contexts e a serialização; têm um perímetro maior que esse cronômetro.
- `ProcessCpuMsBatch` e `AllocatedBytesBatch` pertencem ao processo .NET por **lote**;
  numa concorrência de cinco não são cinco medições independentes de CPU/memória.
  Não incluem a memória do SQL Server nem são alocação exclusiva de cada request.
- Há uma amostra SQL fria para sugestões-6, prévia-6, histórico e resumo, usando
  CHECKPOINT/DROPCLEANBUFFERS exclusivamente na instância de benchmark. O cache de
  planos não foi deliberadamente limpo. São evidências pontuais, sem percentil/SLA.
- Redução = `(antes - depois) / antes × 100`. Denominador zero fica vazio/N/A.
  Valores negativos são regressões medidas; variações pequenas de milissegundos
  em consultas curtas não provam uma regressão estável.
- A expansão para 100 mil testa volume, não diversidade linguística real: dez
  famílias determinísticas, nomes/descrições públicos e sete nutrientes nos novos
  itens. A TBCA original mantém seus componentes e valores. Não há garantia para
  distribuição de produção, mais usuários, hardware remoto ou dez milhões de itens.

## O que mudou nas consultas

### Sugestões: dois comandos por prato

`AlimentoService.SugerirEmLoteAsync2` chama `BuscarCandidatosIndexadosAsync` e depois
carrega sete nutrientes apenas dos IDs finais distintos. Não consulta os nutrientes
de cada alimento em um foreach.

Dois comandos significam duas idas ao banco. O primeiro é um batch com várias
instruções internas de validação, temporárias e seleção; não são apenas dois
SELECTs isolados. As leituras dessas instruções participam das medidas.

O primeiro comando:

1. Verifica a versão do índice e a existência da fonte/catálogo TBCA ativo.
2. Lê o JSON parametrizado uma vez, materializando os poucos termos/itens em
   temporárias da sessão. Resolve o ID da fonte uma vez.
3. Busca identidades no índice `(Termo, Tipo, AlimentoId)`, exigindo nome (`Tipo=1`).
   Receita que só menciona pão na descrição não ganha identidade de torrada.
4. Agrega score, forma, preparo e oposição com/sem sal/óleo/açúcar em conjunto.
   Evita um conjunto de seeks para cada palavra de forma em cada candidato.
5. Filtra inativos, fonte, formas e preparos incompatíveis **antes** do corte.
   `ROW_NUMBER() OVER(PARTITION BY ItemId ...)` retorna no máximo 50 por item por
   padrão, sem TOP global que pudesse eliminar todos os candidatos de outro item.
6. O C# verifica partes do ovo, ingredientes e identidade; ordena deterministicamente
   e conserva até 15 candidatos por item. Só eles recebem os nutrientes do resumo.

As temporárias são removidas ao fim. `OPTION(RECOMPILE)` permite considerar seu
volume atual: uma palavra rara e arroz em uma base com muitas variantes não têm a
mesma seletividade. A compilação e as escritas em tempdb participam do custo medido.
Não foi necessário criar outra migration para esse ajuste do SQL.

Para termos comuns, o plano pode escolher **scan do índice de termos** e hash joins.
Isso não significa transferir o catálogo para C#: a leitura ocorre no SQL, com uma
projeção estreita e saída limitada. Um seek repetido centenas de milhares de vezes
pode custar mais que esse scan. O CSV/planos permitem verificar esse custo em cada
distribuição; não há hint para obrigar seeks independentemente da seletividade.

### Prévia: três SELECTs por refeição TBCA

`RegistroRefeicaoService.PrepararItensAsync` coleta IDs distintos antes do loop e usa
`AlimentoService.ObterEmLoteAsync`. Os três SELECTs são:

1. Usuário e validação do proprietário.
2. Metadados dos alimentos válidos escolhidos, até 30 IDs distintos.
3. Bases nutricionais completas desses IDs, incluindo precisão, unidades e traços.

Na V2 eram `1 + 3N`; na V2.1 são três comandos para 1, 6 ou 30 itens TBCA.
Uma prévia manual ou com referências de análise tem necessidades diferentes.
Confirmar adiciona idempotência, estado/concorrência e escritas transacionais; **o
fluxo inteiro não faz apenas três consultas**.

### Busca manual, histórico, detalhes e resumo

- Busca manual usa prefixos normalizados no índice, interseção dos termos e filtros
  exatos de preparo/qualificadores. `sem sal` já implica sal e evita uma interseção
  redundante. ID da fonte é subconsulta não correlacionada; relações continuam ativas.
- Detalhes carregam metadados e bases em dois comandos; para um ID usam igualdade,
  evitando estimativas genéricas do OPENJSON para uma lista de tamanho um.
- Histórico/detalhes projetam campos públicos e snapshots, sem JSONs históricos
  internos repetidos a cada nutriente. Resumo diário lê apenas os campos necessários.
- Edição de gramas mantém a base histórica e a proveniência. Troca de alimento
  carrega a base atual em lote. Não há atualização silenciosa pelo catálogo.
- Índices existentes de AlimentoFonte e AlimentoNutriente receberam INCLUDEs em
  `CoberturaLeiturasNutricaoV21`, reduzindo lookups sem duplicar índices equivalentes.

Falhas SQL na busca de candidatos ou dos nutrientes são identificadas como
`CATALOGO_CONSULTA_FALHOU`. O worker conserva os alimentos já identificados e permite
reprocessar; não interpreta indisponibilidade como motivo para estimar valores.

## Inventário das operações além dos três SELECTs

As rotas e envelopes permanecem os existentes. O arquivo `queries.csv` relaciona
**todos os comandos capturados** nos cenários abaixo, na ordem de cada chamada,
com os hashes que apontam para o SQL e seus planos.

| Operação | Métodos e finalidade das consultas |
|---|---|
| Upload e repetição | `AnaliseRefeicaoService.CriarAsync`: proprietário, UUID/hash, criação e disponibilização após upload |
| Reserva e processamento | `ProcessarProximaAsync2`, `Etapa2Async`, `ResultadoAindaValidoAsync`: fila, concorrência, prazo e publicação |
| Estado/recuperação/foto | `ObterAsync`, `ObterPorRequisicaoAsync`, `FotoAsync`: recurso do usuário e disponibilidade |
| Trocar | `AlternativasAsync`: análise do usuário e candidatos persistidos, sem nova chamada Gemini |
| Prévia mista/manual | `PreviaAsync`, `PrepararItensAsync`: usuário, análise permitida, bases novas em lote |
| Confirmação e repetição | `CriarAsync`: UUID/hash, transação, análise, refeição, itens e snapshots |
| Recuperação de confirmação | `ObterPorRequisicaoAsync`: refeição do usuário pelo UUID |
| Histórico/detalhe/resumo | `ListarAsync`, `ObterAsync`, `ResumoDiarioAsync`: projeções históricas e paginação |
| Edição | `AtualizarAsync`: proprietário, versão, bases históricas/novos IDs, snapshots e gravação |
| Exclusão e repetição | `ExcluirAsync`: exclusão lógica e referência para limpeza da foto |
| Cancelamento/reprocessamento | `CancelarAsync`, `ReprocessarAsync`: estado, prazo, idempotência e nova reserva |
| Manutenção | `ManutencaoAsync`: expiração, processamento interrompido e limpeza de fotos pendentes |
| Isolamento | Obtenção por outro proprietário deve resultar em ausência, sem dados do registro |

São 29 grupos funcionais, com providers determinísticos, por versão/tamanho.
Eles cobrem também os três desfechos (TBCA/estimativa/revisão) no mesmo prato.
O custo das escritas é proporcional aos itens e nutrientes; não é N+1 de leitura
do catálogo. Não foram retiradas validações de autorização/concorrência para reduzir
artificialmente o número de comandos.

As contagens cobrem os comandos EF interceptados nos services, não os pacotes de
controle da transação nem eventuais consultas de middleware/logging do host HTTP.

Bootstrap/importador ficam fora da latência de uma refeição. Seus SELECTs de lotes,
atualização de termos e checkpoints estão em `AlimentoIndiceBuscaService` e
`NutricaoImportacaoService`; o teste SQL verifica interrupção após 250 alimentos e
retomada do 251º, sem duplicar termos. Os snapshots antigos não são recalculados.

## Leitura dos planos e custo do índice

O plano anterior de sugestões na base grande executava 100 mil buscas do código
TBCA, com cerca de 300 mil leituras no lookup de AlimentoFonte, outras 200 mil no
seu índice e 200 mil em Fonte. Era um comando, mas havia muito trabalho repetido
dentro do SQL, seguido de normalização/ranking de todo o catálogo no .NET.

No plano novo de seis itens, os maiores acessos do ranking são scans de
AlimentoTermoBusca (5.313 leituras), Alimento (2.927) e AlimentoFonte (887), além
de buscas para os poucos selecionados. O segundo comando resolve seus nutrientes.
Os números são por operador naquela captura; o total de todos os statements e
dos dois comandos é 20.894. Não confundir execuções de um operador com idas ao banco.

Há **spills de sort observados na base grande**, registrados no CSV/XML: dois no
plano anterior da busca manual; no novo fluxo, dois operadores na sugestão de um
item e um na inserção dos candidatos de seis itens. A captura funcional tem outro
exemplar desse sort. As estimativas de 483/1.101 linhas ficaram abaixo das
7.987/47.631 reais, com grants de aproximadamente 4,6/1 MiB. O ganho medido inclui
esse custo; não se afirma ausência de spills nem escalabilidade ilimitada.
Uma próxima otimização pode reduzir a largura do ranking e melhorar essas
estimativas/grants, medindo também memória com concorrência, sem impor um grant
mínimo global que prejudique outras consultas.

Indexar tem custo: os ensaios observaram aproximadamente **4,9–7,8 s** para os
5.869 alimentos e **58–89 s** para uma construção/expansão até 100 mil. O índice de
termos ocupa cerca de **6,7 MiB / 83,4 MiB**, incluindo sua PK e índice de consulta.
São custos de bootstrap/atualização, fora da refeição; repetir sem pendências
não reconstrói tudo. O campo `allocatedBytes` do setup é alocação .NET acumulada,
não pico de RAM. Os INCLUDEs também aumentam o espaço/custo de escrita dos índices
existentes. Os arquivos `setup-*.json` mantêm a evidência, inclusive rechecks baratos
que não devem ser confundidos com uma construção completa.

## Reproduzir

Precisa de .NET SDK, SQL Server LocalDB, Python 3 para consolidar e dataset gzip já
versionado. Não é necessário executar scraping, Python importador, Gemini ou Supabase.

Para apenas recalcular os CSVs a partir das evidências, confira o SHA-256 em
`EVIDENCIAS.json`, extraia o ZIP para uma pasta externa e execute:

```powershell
python summarize.py --results C:/caminho/pacote-extraido/results
```

Isso não consulta banco/provedores. A saída permanece nesta pasta; caminhos dos
inventários continuam relativos à raiz do pacote. As medições originais do ZIP
não são alteradas. Para gerar novas medidas, use os comandos a seguir e um
`-Output` separado; o diretório local padrão `results/` é ignorado pelo Git.

Extraia o baseline `6880026` para uma pasta nova com `git archive`/`Expand-Archive`.
O script exige essa pasta para V2 e não altera o checkout atual. Em uma instância
nova, execute **em sequência**:

```powershell
./run-benchmark.ps1 -Version 20 -Mode init -BaselineSource C:/caminho/baseline
./run-benchmark.ps1 -Version 21 -Mode init
./run-benchmark.ps1 -Version 20 -Mode measure -BaselineSource C:/caminho/baseline
./run-benchmark.ps1 -Version 21 -Mode measure
./run-benchmark.ps1 -Version 20 -Mode functional -BaselineSource C:/caminho/baseline
./run-benchmark.ps1 -Version 21 -Mode functional
./run-benchmark.ps1 -Version 20 -Mode grow -BaselineSource C:/caminho/baseline
./run-benchmark.ps1 -Version 21 -Mode grow
./run-benchmark.ps1 -Version 20 -Mode measure -BaselineSource C:/caminho/baseline
./run-benchmark.ps1 -Version 21 -Mode measure
./run-benchmark.ps1 -Version 20 -Mode functional -BaselineSource C:/caminho/baseline
./run-benchmark.ps1 -Version 21 -Mode functional
python summarize.py
```

O harness verifica servidor/banco antes de operar. `grow` é transacional e idempotente.
Os diretórios usam a contagem real de alimentos. Se o banco já tiver 100 mil itens,
`init` não o reduz: para repetir a fase pequena, use bancos de benchmark novos ou
restaure um backup dessa fase somente nos bancos isolados. Não há reset destrutivo
automático no script.

`-Mode plans` recaptura SQL/planos sem repetir a suíte de medições; `-Scenarios
sugestoes-6` restringe uma investigação. Use `-Output` separado nos ensaios para
preservar o resultado final. Os scripts não leem suas credenciais do appsettings.

## Teste real e precisão

O ensaio real bem-sucedido da V2.1 usou três fotos e sete chamadas Gemini, com
`gemini-3.5-flash-lite`: 16 itens, 14 TBCA e dois estimados, todos com porção e sem
pendência de preenchimento. A confirmação humana continua necessária.

Isso **não mede acurácia**: faltam pesos reais e rótulos independentes. Abacate
temperado e tomate cortado foram estimados embora existissem equivalentes plausíveis
na TBCA; a exigência do modelo por preparo/cobertura pode ser conservadora demais.
Esse comportamento está registrado, sem ser apresentado como correspondência perfeita.

Antes do ensaio bem-sucedido, o Gemini rejeitou o schema com HTTP 400 genérico.
Simplificar limites `maxItems` do schema externo resolveu nos testes; os limites
de tamanho, IDs e nutrientes continuam validados no servidor. O retorno genérico
não permite afirmar uma causa interna específica no provedor.

O teste HTTP separado tem 21 verificações, incluindo idempotência/conflito,
URL privada, histórico, resumo, edição e exclusão. Imagens, chaves, tokens e URLs
assinadas não integram os artefatos. A visualização desktop/mobile do playground foi
conferida, mas telas de alimentação do Flutter continuam fora desta entrega.

O ensaio com Gemini ocorreu antes dos últimos ajustes SQL. Depois deles, um replay
local das três identificações reais preservou as **14 escolhas TBCA** entre os
candidatos atuais: `results/catalog-replay.json`. Isso não reexecuta a decisão da
LLM, não mede acurácia e não faz chamadas externas. Assim o teste real e a verificação
do catálogo final têm escopos explícitos, sem repetir inferências.

Fechamento técnico: build Release com zero avisos/erros, **177 testes xUnit
aprovados**, um teste real opt-in ignorado na suíte e **33 testes JavaScript
aprovados**. A verificação EF não encontrou alterações de modelo pendentes.
