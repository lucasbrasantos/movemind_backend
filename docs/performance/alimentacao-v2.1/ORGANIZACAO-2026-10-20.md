# Organização e verificação em 20/10/2026

Esta etapa organiza a entrega V2.1 concluída em 18/10. Não altera consultas,
prompts, decisões de correlação ou cálculos nutricionais.

## Evidências

- ZIP externo: `movemind-alimentacao-v2.1-benchmark-evidencias-2026-10-20.zip`,
  3.882.619 bytes (aproximadamente 3,7 MiB). Nome/hash em [EVIDENCIAS.json](EVIDENCIAS.json).
- Os 2.040 arquivos originais foram arquivados, incluindo os 2.023 arquivos de
  resultados/capturas brutas. Cada hash foi conferido antes da retirada de `results/`.
- Mantidos no Git: executor, metodologia, consolidados, validação compacta e
  19 exemplos SQL com 25 planos reais. [Índice](samples/INDEX.csv).
- Reextração temporária fora do checkout e execução de `summarize.py --results`
  reproduziram **byte a byte** os quatro CSVs e `RESULTADOS.md` originais.
- Os 44 arquivos SQL/planos selecionados são idênticos aos do ZIP. Os fingerprints
  dos sete arquivos de implementação registrados na evidência foram preservados.
- Não houve criação/publicação de release. O ZIP está preparado para anexação
  posterior; a pasta local de evidências fica fora do Git do backend.

## Verificações repetidas nesta organização

- `dotnet build MoveMind.sln -c Release --no-restore`: zero avisos/erros.
- xUnit sem opt-ins: 164 aprovados, 14 ignorados.
- xUnit com SQL habilitado e conexão explícita apenas ao `movemind_temp1`:
  **177 aprovados, um teste de provedores reais ignorado**.
- `node --test MoveMind.Tests/Playground/contratos.test.mjs`: **33 aprovados**.
- Nenhuma nova chamada Gemini/Supabase ou nova matriz de benchmark foi executada.
  As medidas de performance continuam sendo as do fechamento de 18/10.

Os testes SQL usam fixtures/checkpoints próprios e rotinas de limpeza; não foi
alterado o banco `movemind`. O appsettings com credenciais reais permanece local.
A melhoria de equivalentes/estimativas está somente no
[plano futuro](../../PLANO-ESTIMATIVAS-ANCORADAS.md).
