# Fechamento da implementação V2.1

Concluída em **18/10/2026**. O fechamento abaixo foi registrado antes dos commits
de organização; este arquivo substitui o checkpoint de 85% salvo antes da pausa.
Em 20/10, evidências brutas foram empacotadas fora do Git, com validação integral
dos hashes antes da remoção das cópias locais em `results/`. Ver [EVIDENCIAS.json](EVIDENCIAS.json).

- Implementação, migrations, consultas em lote, índice versionado, decisões por evidências e diagnóstico do playground concluídos.
- Build Release: zero avisos/erros. xUnit: **177 aprovados, um real opt-in ignorado**. JavaScript: **33 aprovados**. Modelo EF sem mudanças pendentes.
- Métodos originais IdentificarAsync, ProcessarProximaAsync e SugerirAsync comparados com 6880026 e preservados.
- Migrations geradas oficialmente e aplicadas no movemind_temp1; 5.869 alimentos indexados. Banco movemind preservado.
- Matriz final de performance: bases 5.869/100.000, concorrência 1/5, cache quente e quatro amostras frias por base/versão. Baseline repetido no fechamento para conferir a variação dos tempos.
- Sugestão de seis itens: 852,93 → 97,07 ms na TBCA real; 9.961,42 → 1.607,55 ms com 100 mil. Leituras na base grande: 737.860 → 20.894.
- Prévia TBCA: três SELECTs para 1/6/30 itens, sem N+1 de leitura do catálogo. Os demais comandos do ciclo estão inventariados.
- Teste real anterior: três fotos, sete chamadas V2.1 e 21 verificações HTTP. Depois dos ajustes SQL, replay local manteve as 14 escolhas TBCA; zero novas inferências. Nenhuma foto QA ficou referenciada/pendente e nenhuma refeição QA permanece visível.
- Limitações documentadas: calibração de equivalentes plausíveis, spills de sort e limites estatísticos dos benchmarks. Não há promessa de acurácia ou latência de produção.

## Documentos de entrega

- [Guia, diagrama e exemplo completo](../../ALIMENTACAO-CORRELACAO-V2.1.md)
- [Relatório, metodologia e planos](README.md)
- [Tabelas antes/depois](RESULTADOS.md)
- [Validação e fingerprints do código](evidence/validation-2026-10-18.json)
- [Índice dos exemplos de SQL e planos mantidos no Git](samples/INDEX.csv)

Para testar: reiniciar o backend com Fluxo=Novo e enviar uma nova foto/UUID pelo playground. Análises antigas não são recalculadas automaticamente.

Os bancos dedicados de benchmark permanecem com 100 mil alimentos, para inspeção. O servidor HTTP de testes está encerrado. Credenciais locais foram preservadas; não versionar o appsettings com segredos.
