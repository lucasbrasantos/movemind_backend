# Dataset TBCA do MoveMind

`alimentos_tbca.jsonl.gz` é a compactação sem alteração do JSONL já utilizado pelo
importador Python, com 5.869 alimentos. Não foi feita uma nova coleta.

Fonte dos dados: [Tabela Brasileira de Composição de Alimentos](https://www.tbca.net.br/).
Importador/dataset MoveMind: [movemind-tbca](https://github.com/lucasbrasantos/movemind-tbca).
Projeto de origem: [raul-rznd/web-scraping-tbca](https://github.com/raul-rznd/web-scraping-tbca),
com autoria e histórico preservados no repositório do importador.
Não atribuímos uma licença nova ao código/dataset de terceiros.

SHA-256 dos bytes JSONL descompactados:
`0281d4b9f190406216d531ae4728a5e55355d533e5aa4937b2c877c927235a2a`.

Arquivo privado do backend, fora de `wwwroot`; não contém fotos ou credenciais.
O build/publish copia o gzip. Uso, idempotência e configuração em
[ALIMENTACAO-CORRELACAO-V2.md](../../../docs/ALIMENTACAO-CORRELACAO-V2.md).
