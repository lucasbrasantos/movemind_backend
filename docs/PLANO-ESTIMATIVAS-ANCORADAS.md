# Evolução futura: equivalentes e estimativas ancoradas no catálogo

Status em 20/10/2026: **proposta registrada, implementação adiada**. Este documento
não altera o fluxo V2.1 nem seu contrato público. A integração mobile pode usar o
backend atual enquanto esta evolução é avaliada separadamente.

## Problema observado

A V2.1 pode estimar abacate com pimenta mesmo havendo abacate na TBCA. O filtro
`AlimentoService.Compativel21` exige representação dos ingredientes visíveis no
nome/descrição do candidato; a correlação também pode ser conservadora demais com
corte e apresentação. Não encontrar uma preparação equivalente não prova que a
base deixou de conter seu ingrediente principal.

`EstimarNutrientesAsync2` recebe foto e histórico, incluindo candidatos disponíveis,
mas retorna nutrientes gerados pelo Gemini. Não existe uma obrigação de ancorar
seus números em IDs TBCA ou uma composição calculada pelo servidor. Candidatos
considerados e proveniência do modelo não demonstram qual base numérica ele usou.

## Direção proposta

1. Separar identidade principal, preparo que altera a composição, apresentação e
   adições. Cortar/fatiar um alimento não deve exigir uma receita diferente.
2. Diferenciar temperos de ingredientes estruturais, explicitando a incerteza.
   Não presumir que óleo, manteiga, molhos ou quantidades desconhecidas sejam
   desprezíveis. Evitar uma regra geral de ignorar qualquer tempero.
3. Priorizar equivalente TBCA adequado quando a diferença for apenas apresentação.
   Manter a validação que impede torta com pão de representar torrada e pão simples
   de representar automaticamente uma torrada com recheio relevante.
4. Para preparações compostas, avaliar uma resposta estruturada de componentes:
   ID permitido do catálogo, massa estimada e hipóteses por componente. Validar
   balanço de massa e calcular os nutrientes no backend, somando bases conhecidas.
5. Representar separadamente a parte desconhecida. Guardar IDs/bases históricas,
   massas, modelo, versão do prompt e completude, sem rotular toda composição como
   dado oficial apenas porque algum componente veio da TBCA.

## Casos de avaliação

- Abacate simples, fatiado e com pimenta: preservar identidade e explicitar adições.
- Tomate inteiro/cortado: não exigir equivalente específico pelo corte.
- Torrada com abacate/queijo: não omitir cobertura nem contar ingredientes duas vezes.
- Preparação com possível óleo/molho: representar a incerteza sem inventar receita.
- Mistura indeterminada: continuar com revisão necessária.

## Critérios antes de implementar

Criar conjunto de pratos com composição/pesos conhecidos e comparar relevância dos
candidatos, frequência de fallback, erros nutricionais e intervenções do usuário.
Preservar o processamento em lote, limites de candidatos, snapshots e isolamento.
Medir custo/latência e chamadas; não introduzir N+1 ou enviar o catálogo inteiro à IA.
Definir primeiro a proveniência e o contrato para composição parcial. Open Food
Facts continua uma evolução independente. Nenhuma migration ou chamada extra à IA
é autorizada automaticamente por este plano.
