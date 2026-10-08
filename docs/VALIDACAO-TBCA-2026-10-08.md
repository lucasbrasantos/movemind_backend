# Carga completa TBCA — 08/10/2026

Carga autorizada do JSONL existente, sem scraping e sem alteração do banco
`movemind`. Destino: SQL Server `(localdb)\mssqllocaldb`, banco `movemind_temp1`.
Antes da carga, backup `COPY_ONLY` com checksum e `RESTORE VERIFYONLY` aprovado.

## Resultado

| Verificação | Resultado |
|---|---|
| JSONL | 5.869 linhas válidas, códigos únicos, 26.186.797 bytes |
| SHA-256 | `0281d4b9f190406216d531ae4728a5e55355d533e5aa4937b2c877c927235a2a` |
| Lote | ID 2, status 3 (`Concluido`), zero erros/ignorados |
| Alimentos ativos TBCA | 5.869: 5.868 criados, um atualizado |
| Componentes/unidades distintos | 41 |
| Entradas de componentes no arquivo | 240.855 |
| Relações de origem e canônicas ativas | 240.582 em cada camada |
| Traços nas relações distintas | 5.628 |
| Valores ausentes sem traço | 20.338, mantidos nulos |
| Histórico anterior preservado | 11 refeições, 11 itens e 335 snapshots, comparados por hash |

Foram comparadas todas as relações com o JSONL: código do alimento e componente,
unidade original/canônica, valor bruto/numérico, base por 100 g, traço e vínculos
entre fonte e canônico. O payload completo de cada alimento foi comparado com a
entrada normalizada. A relação canônica legada desativada foi preservada.
Testes posteriores podem acrescentar fixtures próprias; elas não integram a carga TBCA.

## Qualidade do arquivo existente

Há 273 componentes repetidos dentro de oito alimentos, com 105 repetições de
valores divergentes. O importador consolida a última ocorrência de cada par
componente/unidade; todas as ocorrências ficam preservadas no payload do alimento.
O contador de traços do lote (5.630) conta entradas processadas, enquanto as
relações finais distintas contêm 5.628. Isso explica a diferença de contagens.

Códigos afetados: `BRC0004A`, `BRC0237T`, `BRC0953F`, `BRC0955F`, `BRC0956F`,
`BRC0957F`, `BRC1145B` e `BRC1196B`. Revisar a extração/origem e a política de
consolidação desses alimentos em uma próxima etapa; nenhum valor foi corrigido
por inferência e o arquivo original não foi alterado.

## Busca e cálculo com o catálogo completo

Foram executadas 29 consultas usando `AlimentoService` real contra o SQL Server,
incluindo alimentos de análises anteriores. Cada resposta respeitou o limite de
cinco candidatos e IDs distintos. Nome inexistente retornou lista vazia. O
abacate manteve 41 componentes e quatro traços; 150 g produziram 9,315 g de
lipídios, arredondados para 9,32 g no resumo.

Isso verifica funcionamento e cobertura, sem medir precisão por um conjunto de
referência. Limites encontrados:

- Arroz/cozido incluiu farinha de arroz entre os primeiros candidatos.
- Peito de frango/grelhado sugeriu papas; cortes de frango cadastrados como
  `Carne` guardam a identificação mais específica na descrição.
- Brócolis/cozido incluiu variante crua; vários IDs compartilham o nome curto.
- Sugestões/listagens resumidas não expõem a descrição; o detalhe do alimento a expõe.

A comparação atual usa `Nome`, sem `Descricao`. O próximo planejamento deve
considerar preparo, variantes, apresentação dos candidatos e sinônimos antes de
avaliar nova integração de correlação por IA ou Open Food Facts. Nenhuma dessas
melhorias foi implementada nesta entrega.

## Repetir o teste com foto

Iniciar **nova análise com novo UUID de upload**, aguardar estado 4 e revisar cada
item antes de confirmar. Resultados antigos mantêm as sugestões calculadas na
época; GET por ID ou chave não refaz inferência/busca. `Reprocessar` atende somente
falhas recuperáveis. Usar o [guia Postman](../postman/README.md) para o ciclo.

Build Release: zero avisos/erros. Suíte xUnit: 60 aprovados, incluindo os quatro
testes SQL habilitados. Importador: quatro testes Python aprovados. Não houve
nova chamada Gemini/Supabase na carga/auditoria; o ciclo real já foi validado na
entrega do módulo. A API Debug do usuário não foi encerrada.
