# Metas alimentares diárias

Configuração diária e opcional por campo, disponível no Perfil e no onboarding.
O assistente fornece uma prévia de manutenção, sem gravação: somente a confirmação
explícita salva os alvos. Não cria metas padrão nem altera `MetaHabito`.

## Contratos autenticados

`GET /api/v1/me/metas/alimentacao?data=2026-10-23` retorna o envelope habitual,
com este `payload` (data omitida usa hoje civil de Brasília):

```json
{
  "dataReferencia": "2026-10-23",
  "versao": 0,
  "aplicavel": null,
  "vigente": null,
  "agendada": null
}
```

`aplicavel` corresponde à data consultada; `vigente` a hoje; `agendada` ao único
início futuro. Cada configuração tem `inicio`, `fim` inclusivo/anulável e os quatro
alvos. `GET /api/v1/me/metas` acrescenta o bloco `alimentacao` com esse mesmo
formato; a lista legada `agendadas` continua exclusiva de Água/Sono.

`PUT /api/v1/me/metas/alimentacao` exige **todas as seis propriedades**:

```json
{
  "dataInicio": "2026-10-23",
  "versao": 0,
  "caloriasKcal": 2000,
  "proteinasG": 120,
  "carboidratosDisponiveisG": null,
  "gordurasG": null
}
```

Os valores devem ser positivos, com até duas casas decimais e até 16 algarismos
inteiros, conforme a precisão SQL. `null` remove o alvo; omitir a propriedade é
erro de validação. Quatro `null` removem todos os alvos a partir da vigência,
persistindo um marcador vazio: configurações antigas não reaparecem.

O PUT retorna o mesmo payload do GET referenciado em hoje. O cliente deve manter
a versão recebida no último GET/PUT. `409` com `nutrition_goals_conflict` exige
nova leitura e revisão explícita; nunca repetir automaticamente a gravação.

## Vigência e concorrência

- Datas são civis de Brasília, armazenadas como `date`, sem conversão pelo fuso
  do dispositivo. Não é permitido início anterior a hoje.
- Salvar hoje encerra a configuração anterior ontem, preservando a agendada; a
  configuração de hoje termina na véspera da futura, quando existir.
- Salvar uma data futura substitui a única agendada e ajusta o fim da vigente.
- A versão pertence ao agregado inteiro, abrangendo vigências, agendamento e
  estado inicial sem configuração (`0`). GET não cria linhas nem alvos.
- A versão é um token de concorrência EF. Um único SaveChanges transacional
  persiste versão e períodos. A PK por usuário também converte duas primeiras
  gravações concorrentes em um sucesso e um conflito, sem períodos sobrepostos.
- A gravação usa a mesma transação curta `Serializable` desde a leitura da versão
  e dos períodos até o SaveChanges/commit, evitando misturar uma nova versão com
  uma coleção antiga sob READ COMMITTED. Conflitos otimistas, duplicidade inicial
  e deadlock SQL 1205 retornam `409`, sem repetição automática do PUT. Uma transação
  externa de gravação, se introduzida, também deve ser `Serializable`.
- Consultas do agregado usam uma transação curta `Serializable` e um único
  SELECT com os períodos: versão, configuração vigente/agendada e aplicável
  pertencem à mesma leitura mesmo sem RCSI no SQL Server. O mapeamento ocorre
  antes do commit. Se houver transação externa, ela deve usar `Serializable` ou
  `Snapshot`; os fluxos atuais não envolvem essa consulta em outra transação.
- O resumo diário lê a configuração uma vez e usa esse mesmo objeto para expor
  `metasAlimentares` e calcular `progressoAlimentar`, sem consultas de versões
  diferentes entre ambos. A transação não abrange fotos, provedores ou as outras
  consultas do resumo.
- O proprietário vem exclusivamente do JWT. Contas inativas não podem consultar
  ou alterar sua configuração.

## Resumo alimentar

O resumo diário existente acrescenta `metasAlimentares` (configuração aplicável ao
dia exato consultado, ou `null`) e `progressoAlimentar`:

```json
{
  "calorias": {"consumo": 1500, "alvo": 2000, "percentual": 75, "parcial": false, "possuiEstimativas": false},
  "proteinas": {"consumo": 40, "alvo": 120, "percentual": 33.33, "parcial": true, "possuiEstimativas": true},
  "carboidratosDisponiveis": {"consumo": null, "alvo": null, "percentual": null, "parcial": true, "possuiEstimativas": true},
  "gorduras": {"consumo": 30, "alvo": null, "percentual": null, "parcial": false, "possuiEstimativas": true}
}
```

O servidor usa os totais existentes `ENERGIA_KCAL`, `PROTEINAS_G`,
`CARBOIDRATO_DISPONIVEL_G` e `GORDURAS_G`, sem recalcular kcal pelos macros.
Percentuais não são limitados a 100; o cliente limita somente o desenho.
Consumo desconhecido e percentual sem alvo permanecem `null`. Em resumo parcial,
o percentual representa somente o consumo conhecido. `possuiEstimativas` informa
que o resumo inclui item estimado; não declara que todo nutriente foi estimado.
Os campos antigos e snapshots das refeições permanecem inalterados.

## Migration e implantação

Migration oficial `20261023212815_MetasAlimentaresDiarias`, gerada pelo tooling EF
Core, cria somente `ConfiguracaoMetaAlimentacao` e `MetaAlimentacao` (índice único
por usuário/início, FKs e checks). Não preenche metas de usuários existentes.

`ApplicationDbContextFactory` permite tooling sem inicializar API, SMTP, Firebase,
seeder ou bootstrap. Usa `MOVEMIND_SQL_CONNECTION` explicitamente quando fornecida;
o padrão de desenvolvimento é LocalDB com `movemind_temp1`. Não lê nem altera o
`appsettings.json` local. A API continua com sua configuração runtime habitual.
Conferir a conexão antes de iniciar a API: o startup aplica migrations.
`MOVEMIND_SQL_CONNECTION` é usado pelo tooling/testes; não substitui a seleção
de `ConnectionStrings` do runtime. Validar o LocalDB de teste não comprova o
destino configurado da API nem migra automaticamente outros ambientes. Para
implantar, confira separadamente a conexão efetiva da API e aplique a migration
no destino autorizado; não assumir que o padrão da factory é esse destino.

Nesta entrega, a aplicação da migration foi validada **somente** em
`(localdb)\mssqllocaldb` / `movemind_temp1`, com autenticação integrada. Publicar API
e migration antes do mobile. Clientes antigos ignoram os campos aditivos; o novo
mobile preserva consumo sem inventar metas quando o servidor não as oferece.

## Verificações

Testes em `MoveMind.Tests/Saude/MetasAlimentacaoTests.cs` cobrem campos, remoção,
histórico/agendamento, versões, isolamento, JSON com propriedades obrigatórias,
dados parciais, energia direta, carboidrato disponível e percentuais acima de 100.
`MetasAlimentacaoSqlTests` habilita a corrida real SQL somente com
`MOVEMIND_METAS_SQL_TESTS=true`, conferindo o banco `movemind_temp1` antes de criar
dados próprios e removendo apenas a identidade da fixture ao terminar.

Resultados em 23/10/2026:

- Build da solução Release: zero avisos e erros.
- Suíte Release sem opt-ins: 235 aprovados, 19 ignorados (SQL/provedor real).
- Rodada focada anterior: 14 aprovados, incluindo os dois testes SQL reais de
  concorrência inicial e de alteração da linha do tempo; os 12 unitários se
  sobrepõem à suíte completa. O teste adicional de resumo diário está entre os
  235 aprovados. Não somar rodadas sobrepostas.
- Migration aplicada somente no `movemind_temp1` confirmado; modelo corresponde
  ao snapshot, verificado na suíte.
- A repetição ampliada da suíte SQL não foi executada: a revisão automática
  de permissão recusou o retry por registrar uma execução anterior interrompida
  sem nova autorização explícita para testes que criam/removem dados. Não houve
  tentativa de contornar a recusa. A validação SQL focada já concluída cobre as
  alterações desta entrega; os demais testes SQL não foram repetidos.
- Postman: JSON validado, 73 requisições e 49 exemplos; execução interativa HTTP
  com a conta real fica para o smoke test conjunto.
- Revisão posterior fortaleceu o isolamento da leitura do agregado. A rodada
  SQL anterior valida as corridas de gravação; não foi criada uma alegação de
  teste concorrente real do GET. A checagem desse interleaving SQL permanece
  separada dos testes unitários e do build executados após o ajuste. A rodada
  focal posterior passou 14 testes sem SQL (13 de metas e 1 de modelo/snapshot),
  compilando os projetos em Release sem avisos/erros.
- A revisão da gravação também protegeu sua leitura inicial na transação
  `Serializable`. Após esse ajuste, os mesmos dois testes SQL focados foram
  executados novamente e passaram no `movemind_temp1`: um vencedor e um 409,
  tanto no agregado inicial vazio quanto na linha do tempo existente. O filtro
  reconhece 1205 mesmo quando o EF o envolve como falha transitória; nenhum PUT
  é repetido automaticamente. Os 14 testes sem SQL também passaram novamente.
  A suíte SQL ampliada recusada não foi reexecutada.

Logs locais ignorados: `home-v2-build-final.log`, `home-v2-migrate-temp1.log`,
`home-v2-tests-goals.log`, `home-v2-tests-release-nosql.log` e
`home-v2-read-snapshot.log`, `home-v2-write-snapshot-unit.log` e
`home-v2-write-snapshot-sql.log`. Não registrar credenciais,
fotos, tokens ou requisições de usuário nesses arquivos.


## Estimativa guiada de manutenção (26/10/2026)

`POST /api/v1/me/metas/alimentacao/sugestao` exige Bearer MoveMind e usuário ativo.
Não chama IA, não cria configuração/versão e não altera o Perfil de Saúde.

```json
{
  "idadeAnos": 25,
  "pesoKg": 70,
  "alturaCm": 175,
  "parametroSexo": "masculino",
  "nivelAtividade": "pouco_ativa"
}
```

As cinco propriedades são obrigatórias. `parametroSexo`: `masculino`/`feminino`,
parâmetros da equação, sem inferência pelo nome. `nivelAtividade`: `pouco_ativa`,
`moderadamente_ativa`, `ativa`, `muito_ativa` (PAL 1,4/1,6/1,8/2,0).
Idade 18–120; medidas positivas com os limites técnicos do Perfil (700 kg/300 cm).
Menores recebem `nutrition_suggestion_not_applicable`; demais entradas inválidas,
`nutrition_suggestion_validation`. Gestação/amamentação/necessidades específicas
seguem configuração manual na interface. Estes limites técnicos não representam
uma validação clínica da aplicabilidade individual.

O envelope de sucesso retorna somente a prévia:

```json
{
  "metodo": "henry_2005_peso_altura_v1",
  "finalidade": "manutencao",
  "caloriasKcal": 2350,
  "proteinasG": 118,
  "carboidratosDisponiveisG": 294,
  "gordurasG": 78
}
```

Método determinístico: Henry (2005), tabela 15, peso+altura em MJ/dia.
W em kg, H em metros; faixas sem sobreposição: 18–29, 30–59, 60+.

| Parâmetro | 18–29 | 30–59 | 60+ |
| --- | --- | --- | --- |
| Masculino | 0,0600W + 1,31H + 0,473 | 0,0476W + 2,26H − 0,574 | 0,0478W + 2,26H − 1,07 |
| Feminino | 0,0433W + 2,57H − 1,18 | 0,0342W + 2,10H − 0,0486 | 0,0356W + 1,76H + 0,0448 |

Energia de manutenção = MJ / 0,004184 × PAL, arredondada aos 50 kcal mais próximos
(empates para cima). Modelo editável do produto: 20% proteínas / 50% carboidratos /
30% gorduras; gramas inteiras derivadas do alvo energético arredondado por 4/4/9.
Essa conversão deriva sugestões de alvos e não recalcula nutrientes consumidos.
A prévia não interpreta o objetivo livre como déficit/superávit. O PUT continua
recebendo os quatro campos explícitos e a versão atual; a sugestão não os salva.

Fontes primárias: [Henry 2005](https://doi.org/10.1079/PHN2005801),
[EFSA — energia/PAL](https://efsa.onlinelibrary.wiley.com/doi/10.2903/j.efsa.2013.3005),
[Health Canada — faixas de distribuição de macros](https://www.canada.ca/en/health-canada/services/food-nutrition/healthy-eating/dietary-reference-intakes/tables/reference-values-macronutrients.html).
A distribuição 20/50/30 é uma escolha inicial do produto, não uma prescrição universal.

Entradas auxiliares são transitórias e não são registradas em logs. Persistem
somente os alvos aceitos. Os percentuais consumidos continuam sendo calculados
pelos totais de nutrientes e pela configuração aplicável ao dia consultado.

## Prioridades e implantação

GET/PUT `/api/v1/me/prioridades` passam a aceitar `agua`, `sono`, `alimentacao`.
O PUT substitui o conjunto informado; selecionar um domínio não cria metas e não
oculta os demais cards da Home. A migration oficial
`20261026235128_PrioridadeAlimentacao` amplia a restrição para os valores 1/2/3,
sem renumerar enum ou apagar registros. Aplicada e testada somente em
`(localdb)\mssqllocaldb/movemind_temp1`, com conexão explícita.

Publicar API/migration antes do mobile e coordenar a atualização dos clientes:
as versões anteriores do app não reconhecem a prioridade alimentar. Indisponibilidade
da rota de sugestão mantém a configuração manual; nenhum preset é persistido
sem confirmação. Downgrade da restrição exige resolver explicitamente as prioridades
alimentares existentes; a migration não as exclui automaticamente.
