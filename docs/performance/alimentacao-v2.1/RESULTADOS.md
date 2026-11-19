# Resultados gerados

Execute `python summarize.py` para regenerar. Metodologia e limites estão no README.

Percentual positivo significa redução; valores negativos são regressões observadas.

## 5.869 alimentos — cache aquecida, uma requisição

| Cenário | V2 ms | V2.1 ms | Redução | Leituras V2 → V2.1 | Comandos V2 → V2.1 |
|---|---:|---:|---:|---:|---:|
| sugestoes-1 | 201.17 | 76.50 | 61.97% | 40529 → 1999 | 2 → 2 |
| sugestoes-6 | 852.93 | 97.07 | 88.62% | 62775 → 6135 | 2 → 2 |
| busca-comum | 46.66 | 6.78 | 85.48% | 1017 → 1012 | 3 → 3 |
| busca-rara | 43.70 | 2.62 | 94.01% | 731 → 49 | 3 → 3 |
| busca-ausente | 43.79 | 1.96 | 95.52% | 709 → 9 | 3 → 3 |
| detalhe | 2.28 | 2.22 | 2.63% | 553 → 429 | 3 → 2 |
| historico | 800.65 | 154.62 | 80.69% | 22543 → 5070 | 3 → 3 |
| resumo | 1818.26 | 99.33 | 94.54% | 44006 → 254 | 1 → 1 |
| refeicao-detalhe | 41.90 | 9.95 | 76.26% | 1131 → 253 | 1 → 1 |
| previa-1 | 2.68 | 2.70 | -0.67% | 555 → 431 | 4 → 3 |
| previa-6 | 14.39 | 5.39 | 62.53% | 3317 → 1586 | 19 → 3 |
| previa-30 | 73.60 | 14.46 | 80.35% | 16583 → 7903 | 91 → 3 |

## 100.000 alimentos — cache aquecida, uma requisição

| Cenário | V2 ms | V2.1 ms | Redução | Leituras V2 → V2.1 | Comandos V2 → V2.1 |
|---|---:|---:|---:|---:|---:|
| sugestoes-1 | 2227.14 | 484.13 | 78.26% | 711264 → 48997 | 2 → 2 |
| sugestoes-6 | 9961.42 | 1607.55 | 83.86% | 737860 → 20894 | 2 → 2 |
| busca-comum | 574.22 | 157.10 | 72.64% | 162100 → 56694 | 3 → 3 |
| busca-rara | 454.50 | 2.76 | 99.39% | 4823 → 56 | 3 → 3 |
| busca-ausente | 463.96 | 2.25 | 99.52% | 4796 → 9 | 3 → 3 |
| detalhe | 2.63 | 2.09 | 20.77% | 597 → 473 | 3 → 2 |
| historico | 793.14 | 172.77 | 78.22% | 22543 → 5070 | 3 → 3 |
| resumo | 1825.33 | 103.82 | 94.31% | 44006 → 254 | 1 → 1 |
| refeicao-detalhe | 41.94 | 9.21 | 78.03% | 1131 → 253 | 1 → 1 |
| previa-1 | 2.83 | 2.91 | -2.54% | 598 → 475 | 4 → 3 |
| previa-6 | 15.34 | 5.53 | 63.93% | 3581 → 2829 | 19 → 3 |
| previa-30 | 85.44 | 14.64 | 82.86% | 17903 → 14138 | 91 → 3 |

## Concorrência: cinco requisições simultâneas

Medianas por requisição. CPU e memória por lote estão no CSV.

| Alimentos | Cenário | V2 ms | V2.1 ms | Redução |
|---:|---|---:|---:|---:|
| 100000 | sugestoes-1 | 5627.66 | 607.23 | 89.21% |
| 100000 | sugestoes-6 | 22455.71 | 2055.56 | 90.85% |
| 100000 | busca-comum | 1347.08 | 186.22 | 86.18% |
| 100000 | busca-rara | 1235.42 | 2.26 | 99.82% |
| 100000 | busca-ausente | 1200.00 | 2.13 | 99.82% |
| 100000 | detalhe | 2.38 | 2.12 | 10.73% |
| 100000 | historico | 1375.94 | 325.88 | 76.32% |
| 100000 | resumo | 2960.21 | 233.40 | 92.12% |
| 100000 | refeicao-detalhe | 69.74 | 12.44 | 82.16% |
| 100000 | previa-1 | 3.04 | 2.53 | 16.62% |
| 100000 | previa-6 | 22.10 | 6.73 | 69.53% |
| 100000 | previa-30 | 103.88 | 31.76 | 69.43% |
| 5869 | sugestoes-1 | 417.58 | 92.69 | 77.80% |
| 5869 | sugestoes-6 | 2057.05 | 144.56 | 92.97% |
| 5869 | busca-comum | 106.12 | 7.72 | 92.73% |
| 5869 | busca-rara | 104.08 | 2.44 | 97.66% |
| 5869 | busca-ausente | 107.47 | 1.80 | 98.33% |
| 5869 | detalhe | 2.39 | 2.15 | 9.68% |
| 5869 | historico | 1289.22 | 247.60 | 80.79% |
| 5869 | resumo | 3115.30 | 244.47 | 92.15% |
| 5869 | refeicao-detalhe | 72.72 | 15.59 | 78.57% |
| 5869 | previa-1 | 3.56 | 2.92 | 18.07% |
| 5869 | previa-6 | 18.94 | 6.67 | 64.80% |
| 5869 | previa-30 | 94.26 | 28.83 | 69.41% |

## Captura funcional de consultas

Uma execução determinística por versão/base; serve como inventário, sem inferência estatística de latência.

| Versão/base | Operação | Comandos | Linhas SQL lidas | Leituras lógicas |
|---|---|---:|---:|---:|
| 2.0 / 100000 | upload | 4 | 3 | 22 |
| 2.0 / 100000 | upload-idempotente | 1 | 1 | 2 |
| 2.0 / 100000 | worker | 13 | 100285 | 727061 |
| 2.0 / 100000 | analise-estado | 1 | 1 | 56 |
| 2.0 / 100000 | analise-requisicao | 2 | 2 | 58 |
| 2.0 / 100000 | analise-foto | 1 | 1 | 56 |
| 2.0 / 100000 | alternativas | 1 | 1 | 56 |
| 2.0 / 100000 | previa-mista | 5 | 45 | 663 |
| 2.0 / 100000 | confirmacao | 11 | 93 | 1411 |
| 2.0 / 100000 | confirmacao-idempotente | 1 | 43 | 395 |
| 2.0 / 100000 | confirmacao-requisicao | 1 | 43 | 401 |
| 2.0 / 100000 | detalhe | 1 | 43 | 399 |
| 2.0 / 100000 | historico | 3 | 45 | 413 |
| 2.0 / 100000 | resumo | 1 | 43 | 401 |
| 2.0 / 100000 | foto | 1 | 1 | 2 |
| 2.0 / 100000 | edicao-gramas | 3 | 118 | 862 |
| 2.0 / 100000 | edicao-troca-alimento | 6 | 164 | 1479 |
| 2.0 / 100000 | exclusao | 3 | 4 | 67 |
| 2.0 / 100000 | exclusao-idempotente | 1 | 1 | 2 |
| 2.0 / 100000 | isolamento-usuario | 1 | 0 | 2 |
| 2.0 / 100000 | upload-cancelamento | 4 | 3 | 22 |
| 2.0 / 100000 | cancelamento | 2 | 2 | 12 |
| 2.0 / 100000 | upload-reprocessamento | 4 | 3 | 22 |
| 2.0 / 100000 | worker-falha | 5 | 5 | 20 |
| 2.0 / 100000 | reprocessamento | 2 | 2 | 8 |
| 2.0 / 100000 | reprocessamento-idempotente | 1 | 1 | 2 |
| 2.0 / 100000 | cancelamento-reprocessamento | 2 | 2 | 12 |
| 2.0 / 100000 | previa-manual | 1 | 1 | 2 |
| 2.0 / 100000 | manutencao | 5 | 5 | 76 |
| 2.0 / 5869 | upload | 4 | 3 | 25 |
| 2.0 / 5869 | upload-idempotente | 1 | 1 | 2 |
| 2.0 / 5869 | worker | 13 | 6150 | 50142 |
| 2.0 / 5869 | analise-estado | 1 | 1 | 56 |
| 2.0 / 5869 | analise-requisicao | 2 | 2 | 58 |
| 2.0 / 5869 | analise-foto | 1 | 1 | 56 |
| 2.0 / 5869 | alternativas | 1 | 1 | 56 |
| 2.0 / 5869 | previa-mista | 5 | 45 | 619 |
| 2.0 / 5869 | confirmacao | 11 | 93 | 1365 |
| 2.0 / 5869 | confirmacao-idempotente | 1 | 43 | 394 |
| 2.0 / 5869 | confirmacao-requisicao | 1 | 43 | 400 |
| 2.0 / 5869 | detalhe | 1 | 43 | 398 |
| 2.0 / 5869 | historico | 3 | 45 | 408 |
| 2.0 / 5869 | resumo | 1 | 43 | 400 |
| 2.0 / 5869 | foto | 1 | 1 | 2 |
| 2.0 / 5869 | edicao-gramas | 3 | 118 | 860 |
| 2.0 / 5869 | edicao-troca-alimento | 6 | 164 | 1432 |
| 2.0 / 5869 | exclusao | 3 | 4 | 66 |
| 2.0 / 5869 | exclusao-idempotente | 1 | 1 | 2 |
| 2.0 / 5869 | isolamento-usuario | 1 | 0 | 2 |
| 2.0 / 5869 | upload-cancelamento | 4 | 3 | 22 |
| 2.0 / 5869 | cancelamento | 2 | 2 | 12 |
| 2.0 / 5869 | upload-reprocessamento | 4 | 3 | 22 |
| 2.0 / 5869 | worker-falha | 5 | 5 | 20 |
| 2.0 / 5869 | reprocessamento | 2 | 2 | 8 |
| 2.0 / 5869 | reprocessamento-idempotente | 1 | 1 | 2 |
| 2.0 / 5869 | cancelamento-reprocessamento | 2 | 2 | 12 |
| 2.0 / 5869 | previa-manual | 1 | 1 | 2 |
| 2.0 / 5869 | manutencao | 5 | 5 | 76 |
| 2.1 / 100000 | upload | 4 | 3 | 23 |
| 2.1 / 100000 | upload-idempotente | 1 | 1 | 3 |
| 2.1 / 100000 | worker | 13 | 205 | 11628 |
| 2.1 / 100000 | analise-estado | 1 | 1 | 24 |
| 2.1 / 100000 | analise-requisicao | 2 | 2 | 26 |
| 2.1 / 100000 | analise-foto | 1 | 1 | 24 |
| 2.1 / 100000 | alternativas | 1 | 1 | 24 |
| 2.1 / 100000 | previa-mista | 4 | 44 | 499 |
| 2.1 / 100000 | confirmacao | 10 | 92 | 1226 |
| 2.1 / 100000 | confirmacao-idempotente | 1 | 43 | 396 |
| 2.1 / 100000 | confirmacao-requisicao | 1 | 43 | 256 |
| 2.1 / 100000 | detalhe | 1 | 43 | 254 |
| 2.1 / 100000 | historico | 3 | 45 | 270 |
| 2.1 / 100000 | resumo | 1 | 43 | 255 |
| 2.1 / 100000 | foto | 1 | 1 | 2 |
| 2.1 / 100000 | edicao-gramas | 3 | 118 | 718 |
| 2.1 / 100000 | edicao-troca-alimento | 5 | 163 | 1212 |
| 2.1 / 100000 | exclusao | 3 | 4 | 35 |
| 2.1 / 100000 | exclusao-idempotente | 1 | 1 | 2 |
| 2.1 / 100000 | isolamento-usuario | 1 | 0 | 2 |
| 2.1 / 100000 | upload-cancelamento | 4 | 3 | 23 |
| 2.1 / 100000 | cancelamento | 2 | 2 | 12 |
| 2.1 / 100000 | upload-reprocessamento | 4 | 3 | 23 |
| 2.1 / 100000 | worker-falha | 5 | 5 | 20 |
| 2.1 / 100000 | reprocessamento | 2 | 2 | 8 |
| 2.1 / 100000 | reprocessamento-idempotente | 1 | 1 | 2 |
| 2.1 / 100000 | cancelamento-reprocessamento | 2 | 2 | 12 |
| 2.1 / 100000 | previa-manual | 1 | 1 | 2 |
| 2.1 / 100000 | manutencao | 9 | 11 | 68 |
| 2.1 / 5869 | upload | 4 | 3 | 22 |
| 2.1 / 5869 | upload-idempotente | 1 | 1 | 2 |
| 2.1 / 5869 | worker | 13 | 201 | 2298 |
| 2.1 / 5869 | analise-estado | 1 | 1 | 24 |
| 2.1 / 5869 | analise-requisicao | 2 | 2 | 26 |
| 2.1 / 5869 | analise-foto | 1 | 1 | 24 |
| 2.1 / 5869 | alternativas | 1 | 1 | 24 |
| 2.1 / 5869 | previa-mista | 4 | 44 | 455 |
| 2.1 / 5869 | confirmacao | 10 | 92 | 1178 |
| 2.1 / 5869 | confirmacao-idempotente | 1 | 43 | 395 |
| 2.1 / 5869 | confirmacao-requisicao | 1 | 43 | 255 |
| 2.1 / 5869 | detalhe | 1 | 43 | 253 |
| 2.1 / 5869 | historico | 3 | 45 | 267 |
| 2.1 / 5869 | resumo | 1 | 43 | 254 |
| 2.1 / 5869 | foto | 1 | 1 | 2 |
| 2.1 / 5869 | edicao-gramas | 3 | 118 | 716 |
| 2.1 / 5869 | edicao-troca-alimento | 5 | 163 | 1165 |
| 2.1 / 5869 | exclusao | 3 | 4 | 35 |
| 2.1 / 5869 | exclusao-idempotente | 1 | 1 | 2 |
| 2.1 / 5869 | isolamento-usuario | 1 | 0 | 2 |
| 2.1 / 5869 | upload-cancelamento | 4 | 3 | 22 |
| 2.1 / 5869 | cancelamento | 2 | 2 | 12 |
| 2.1 / 5869 | upload-reprocessamento | 4 | 3 | 22 |
| 2.1 / 5869 | worker-falha | 5 | 5 | 20 |
| 2.1 / 5869 | reprocessamento | 2 | 2 | 8 |
| 2.1 / 5869 | reprocessamento-idempotente | 1 | 1 | 2 |
| 2.1 / 5869 | cancelamento-reprocessamento | 2 | 2 | 12 |
| 2.1 / 5869 | previa-manual | 1 | 1 | 2 |
| 2.1 / 5869 | manutencao | 9 | 11 | 68 |
