# Alimentação: contratos, configuração e operação

Home V2 (23/10/2026): o resumo diário acrescenta metas/progresso opcionais para
o dia consultado. Metas manuais diárias, vigência, concorrência e implantação em
[METAS-ALIMENTARES.md](METAS-ALIMENTARES.md); contratos antigos preservados.

Ausências para recuperação agora têm códigos específicos por consulta; 404 de
rota não comprova ausência de uma refeição/análise. Ver o
[contrato de erros e diagnóstico](ERROS-E-DIAGNOSTICO.md).

Implementado em 07–08/10/2026: foto privada → identificação Gemini → sugestões TBCA → revisão → confirmação → histórico nutricional. Esse é o fluxo Legado. Em 09/10/2026, o fluxo Novo acrescentou correlação Gemini com a foto e candidatos TBCA em lote, um principal pré-selecionado e estimativa opcional identificada como IAEstimada. Consulte [Alimentação V2 e seeder](ALIMENTACAO-CORRELACAO-V2.md) para configuração e novos campos. Open Food Facts, medidas domésticas e telas mobile ficam para outra etapa.

Em 17–18/10/2026, `Novo` evoluiu para a [V2.1](ALIMENTACAO-CORRELACAO-V2.1.md):
índice SQL de termos, leitura dos alimentos em lote, decisão explícita de
adequação/identidade/composição e diagnóstico da estimativa por item.
O [relatório de performance](performance/alimentacao-v2.1/README.md) contém a
comparação com V2, os SQLs, planos reais/compilados e limitações observadas.

## Configuração

O fluxo também pode ser testado no [Developer Playground](PLAYGROUND.md),
em /dev/nutricao/, servido pela própria API quando habilitado. Ele usa
exatamente estes contratos, com confirmação humana e inspetor HTTP.

As seções abaixo pertencem ao `MoveMind.API/appsettings.json` ou aos provedores de configuração do ASP.NET Core. As credenciais locais existentes foram preservadas. Valores omitidos usam os defaults das classes em `MoveMind.DAO/Models/API/AlimentacaoOptions.cs`.

```json
{
  "Gemini": {
    "ApiKey": "CHAVE_DO_SERVIDOR",
    "Model": "gemini-3.5-flash-lite",
    "TimeoutSegundos": 180,
    "ThinkingLevel": "low",
    "MaxOutputTokens": 4096,
    "EsperaLimiteSegundos": 60,
    "EsperaIndisponibilidadeSegundos": 15
  },
  "Supabase": {
    "Url": "https://SEU_PROJETO.supabase.co",
    "SecretKey": "CHAVE_SECRETA_DO_SERVIDOR",
    "Bucket": "movemind-refeicoes",
    "TimeoutSegundos": 30,
    "UrlValidadeSegundos": 300
  },
  "AnaliseRefeicao": {
    "Fluxo": "Novo",
    "NovoFluxo": { "EstimativaIAHabilitada": true, "MaxCandidatosInternos": 15, "MaxPreCandidatosPorItem": 50, "ProcessamentoLimiteSegundos": 240 },
    "IntervaloFilaSegundos": 2,
    "ProcessamentoLimiteSegundos": 120,
    "ExpiracaoHoras": 24,
    "ImagemMaxBytes": 5242880,
    "ImagemMaxPixels": 32000000
  }
}
```

Também podem ser usados `Gemini__ApiKey`, `Gemini__Model`, `Supabase__Url`, `Supabase__SecretKey` e `Supabase__Bucket` como variáveis de ambiente. O arquivo versionado contém apenas campos vazios para as credenciais Gemini/Supabase; os valores reais da configuração local não integram os commits. No cloud, configurar esses valores e `ConnectionStrings__Development` no ambiente do servidor. LocalDB depende do Windows; outros ambientes precisam de uma instância SQL Server acessível. A Secret Key fica exclusivamente no backend; o mobile recebe URLs temporárias após autorização MoveMind. A chave atual `sb_secret_` usa o header `apikey`; a chave legada JWT usa também `Authorization: Bearer`.

`Gemini:TimeoutSegundos` aceita de 1 a 300 segundos, com default de 180 quando omitido. Um valor explícito no ambiente/appsettings prevalece. A recuperação de processamento usa o maior prazo entre `AnaliseRefeicao:ProcessamentoLimiteSegundos` (mínimo 120) e a soma dos timeouts Gemini + Supabase + 30 segundos; com 180 e 30, espera ao menos 240 segundos. Esse cálculo atende ao Legado. No Novo, o prazo cobre até três chamadas Gemini, storage e margem; consulte o guia V2. Isso evita recuperar uma análise cujo processamento ainda está dentro do timeout permitido. A configuração local e suas credenciais não são sobrescritas ao alterar esses defaults.

Criar o bucket **privado** `movemind-refeicoes`. O service verifica sua privacidade antes de upload, leitura e assinatura, recusando buckets públicos. A API permite JPEG (`.jpg`/`.jpeg`), PNG e WebP de até 5 MiB, verifica assinatura/estrutura do arquivo e limita dimensões a 32 milhões de pixels por padrão, com até 10000 pixels por lado. `AnaliseRefeicao:ImagemMaxPixels` configura o limite total (entre 1 e 100 milhões). Upload e worker usam o mesmo limite; resolução excedida, conteúdo inválido e MIME divergente retornam mensagens distintas. JPEG deve usar `image/jpeg` no campo multipart. PNG tem validação de CRC dos chunks. Imagens animadas WebP não são aceitas. A validação estrutural não substitui a decodificação feita pelo provedor.

Em 08/10/2026, foi identificado que o asset mobile `healthy-food-2.jpg` é um JPEG válido de 4000 × 6000 (24 megapixels) e 2364267 bytes. O limite anterior de 20 megapixels o rejeitava com uma mensagem genérica de formato. O default foi ajustado para 32 megapixels e as mensagens foram separadas; o asset não foi alterado.

**Evolução proposta, ainda não implementada:** normalizar fotos de celular antes de armazenamento/inferência, com orientação EXIF aplicada, proporção preservada, lado maior inicialmente em 2048 pixels e JPEG com qualidade 85. Não recortar nem ampliar imagens menores; remover metadados desnecessários, incluindo localização. A política de limites de entrada, separada dos limites da imagem processada, e o decoder precisarão ser definidos para fotos de resolução maior, sem simplesmente decodificar imagens gigantes em paralelo. O mobile deverá reduzir antes do upload, e o servidor normalizar de forma consistente para outros clientes. Compressão reduz bytes de rede/storage; custo de inferência também depende da [política de resolução/tokens do Gemini](https://ai.google.dev/gemini-api/docs/media-resolution). As APIs atuais apenas validam/armazenam a imagem recebida.

O Gemini usa REST `POST /v1beta/interactions`, JSON Schema, configuração de raciocínio compatível com o modelo e `store=false`. No fluxo Novo, o histórico e a imagem são reenviados nas etapas; definições das funções acompanham cada request. Base64 existe somente no corpo transitório da chamada; nenhum conteúdo binário/base64 é salvo no SQL Server. Referências: [Interactions API](https://ai.google.dev/gemini-api/docs/interactions-overview), [JSON estruturado](https://ai.google.dev/gemini-api/docs/structured-output), [modelos](https://ai.google.dev/gemini-api/docs/models), [chaves Supabase](https://supabase.com/docs/guides/getting-started/api-keys).

Ausência de credenciais não impede a inicialização nem a prévia/confirmação manual. Novo upload retorna 503 quando as integrações não estão configuradas.

## Banco e migration

A migration adicional `20261010000404_CorrelacaoRefeicoesV2` acrescenta metadados de
processamento V2 e proveniência de estimativas. Gerada pelo CLI EF oficial e
aplicada somente em `movemind_temp1`; detalhes no [guia V2](ALIMENTACAO-CORRELACAO-V2.md).

`20261008023003_CicloAnaliseRefeicoes` foi **gerada pelo CLI oficial do EF Core 8.0.6**, conforme autorização posterior ao plano. O código gerado foi revisado para preencher dados legados antes dos índices, checks e FKs. Foi aplicada somente no `movemind_temp1`.

O preenchimento atribui o proprietário das análises antigas pela refeição e o estado `Confirmada`, preservando URL, confiança e resultado legados. Os detalhes nutricionais ganham nomes/códigos/fonte históricos; a base em gramas é reconstruída do valor consumido registrado, sem consultar os valores atuais do catálogo. Itens legados em outras unidades precisam ser substituídos explicitamente para receber gramas. Não há conversão doméstica implícita. URLs legadas permanecem no banco; o endpoint de foto privada atende novas referências Supabase.

Para aplicar a migration existente, a partir da pasta da solução e conferindo a connection string do ambiente:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update -p MoveMind.DAO -s MoveMind.API -c ApplicationDbContext
```

O `Program` atual também aplica migrations ao iniciar a API. Em produção, conferir a conexão antes de iniciar. O downgrade bloqueia quando houver registros do novo fluxo que o schema antigo não consegue representar.

Para futuras migrations, gerar pelo tooling oficial do EF Core, usando CLI ou PMC. Não criar o arquivo de migration à mão:

```powershell
dotnet ef migrations add NomeDaMigration -p MoveMind.DAO -s MoveMind.API -c ApplicationDbContext
# Equivalente no Package Manager Console:
Add-Migration NomeDaMigration -Project MoveMind.DAO -StartupProject MoveMind.API -Context ApplicationDbContext
```

## Catálogo e importação TBCA

Também existe o seeder .NET `NutricaoSeeder`, desligado por padrão. Ele lê o JSONL
compactado incluído no backend, reconhece o hash da carga Python e retoma lotes
interrompidos. Configuração em [Alimentação V2 e seeder](ALIMENTACAO-CORRELACAO-V2.md).

O importador fica no repositório privado [movemind-tbca](https://github.com/lucasbrasantos/movemind-tbca/tree/lucas), com checkout local em `C:\tcc\tests\web-scraping-tbca`. `import_tbca_sqlserver.py` usa equivalências explícitas de componente **e unidade**. Lipídios, gordura de adição, açúcar total/adicionado, carboidratos total/disponível e energia kcal/kJ não colidem. Nomes, valores brutos, unidades, traços, fonte e lote continuam nas tabelas de origem.

Reimportar reconcilia os vínculos TBCA do alimento processado; relações canônicas antigas não presentes são desativadas, preservando snapshots e outras fontes. A fonte de açúcar adicionado pode ser vinculada ao nutriente correto sem renomear o nutriente histórico de açúcar total. Relações brutas obsoletas do alimento reimportado são removidas; o payload completo da origem permanece. Erros de um alimento revertem seu savepoint e contadores; o `--dry-run` reverte também fonte/lote e não confirma nenhuma etapa.

Em uma base nova, conferir primeiro `--input alimentos_tbca_top1.jsonl` e a conexão desejada; o input default é o arquivo completo. Em **08/10/2026**, após autorização do usuário, `alimentos_tbca.jsonl` foi importado integralmente **somente no `movemind_temp1`**: 5.869 alimentos, 240.582 relações distintas e 41 componentes/unidades. Foram criados 5.868 alimentos e atualizado o abacate já existente; o lote 2 terminou com status 3 e zero erros. Foi feito backup com checksum antes da carga, seguido de `RESTORE VERIFYONLY`. O banco `movemind` não recebeu a carga.

As 240.855 entradas de componentes no arquivo incluem 273 repetições dentro de oito alimentos; 105 têm valores divergentes. O importador atual consolida a última ocorrência de cada componente/unidade, mantendo todas no `AlimentoFonte.PayloadBruto`. Essa qualidade de entrada precisa de revisão posterior, sem sobrescrever o JSONL ou executar novo scraping nesta entrega. A [auditoria da carga](VALIDACAO-TBCA-2026-10-08.md) registra os códigos afetados e os resultados.

Sugestões são persistidas junto do resultado da análise. Importar mais alimentos não atualiza resultados anteriores: para comparar com o catálogo completo, fazer **novo upload com novo `IdRequisicao`**. GET por ID e GET por requisição recuperam a mesma análise; não executam IA nem refazem a busca. O reprocessamento explícito atende falhas recuperáveis, não análises em `AguardandoConfirmacao`.

Catálogo retorna somente alimentos, fontes e relações ativos da TBCA. Relações cuja referência de origem aponta para outro nutriente canônico são excluídas do resultado, evitando exibir açúcar adicionado como açúcar total durante a reconciliação. Sugestões consideram igualdade normalizada, prefixo e sobreposição dos termos de alimento/preparo, com desempate por nome/ID e até cinco alimentos distintos. Correspondência exata única é uma sugestão, sempre sujeita à revisão.

O ranking automático continua comparando esses termos com **`Alimento.Nome`**. Variações de preparo/corte frequentemente estão na descrição da TBCA, e vários IDs compartilham um nome curto. Os 29 cenários executados com o catálogo completo confirmaram candidatos distintos por ID, mas expuseram ambiguidades: arroz cozido pode sugerir farinha, e peito de frango pode sugerir papas. Uma sugestão continua exigindo revisão; não foi adicionada correlação por IA nem Open Food Facts.

A listagem e as novas sugestões também retornam `descricao` e `codigoTBCA`, sem remover campos anteriores. A busca manual (`GET /api/v1/alimentos?Busca=...`) considera nome **e descrição**, com acentos normalizados, e aceita `c/`/`s/` como `com`/`sem`. O playground consulta os detalhes nutricionais por ID, inclusive para sugestões antigas, e exibe o preparo completo e comparação por 100 g. A escolha ocorre diretamente na lista; pré-preencher preserva as escolhas anteriores e ainda exige confirmação final. Isso melhora a revisão sem alterar o ranking nem recalcular resultados antigos.

## Envelope, autenticação e rotas

Rotas usam JWT e o envelope `ResponseObject`: `isRequestSuccessful`, `message`, `errorMessage`, `showSuccessMessage` e `payload`. Identificadores pessoais são filtrados pelo usuário do JWT; IDs de outra conta retornam 404. Caminhos internos, hashes e resultado bruto do provedor não são expostos.

| Método / rota | Contrato |
|---|---|
| GET `/api/v1/alimentos` | `Pagina`, `TamanhoPagina`, `Busca`, `OrdenarPor=nome`, `Direcao`; catálogo paginado |
| GET `/api/v1/alimentos/{id}` | Composição por 100 g, fonte e traços |
| POST `/api/v1/me/registros/refeicoes/analises` | Multipart: `Imagem` + UUID `IdRequisicao`; 202 |
| GET `/analises/{id}/alimentos/{itemId}/alternativas` | Até cinco alternativas V2, sob demanda, sem inferência |
| GET `/analises/{id}` | Estado, datas UTC, alimentos detectados, porções, confiança, candidatos e avisos |
| GET `/analises/requisicoes/{idRequisicao}` | Recuperar upload após resposta perdida |
| POST `/analises/{id}/reprocessar` | JSON `{ "idRequisicao": "NOVO_UUID" }`; 202 |
| DELETE `/analises/{id}` | Cancelar análise não confirmada; 204 |
| GET `/analises/{id}/foto` | URL temporária + `expiraEmUtc` |
| POST `/previa` | Validar e calcular sem gravar |
| POST `/{id}/previa` | Prévia de edição com versão, proprietário e base histórica; sem gravação |
| POST na base | Confirmar refeição manual ou associada a análise; 201, repetição 200 |
| GET na base | Histórico paginado: `Data` ou intervalo inclusivo `Inicio`/`Fim`, busca/ordenação por data |
| GET `/{id}` | Detalhes, itens, nutrientes consumidos, totais e `versao` |
| GET `/requisicoes/{idRequisicao}` | Recuperar confirmação após resposta perdida |
| PUT `/{id}` | Snapshot completo do formulário, itens existentes com IDs e `versao` |
| DELETE `/{id}` | Excluir do histórico/resumos e agendar limpeza; 204 |
| GET `/{id}/foto` | URL temporária para refeição existente |
| GET `/resumo-diario?data=YYYY-MM-DD` | Quantidade de refeições e totais consumidos no dia |

Os complementos da tabela usam a base **`/api/v1/me/registros/refeicoes`**. Sem filtros de datas, o histórico usa hoje em Brasília. Paginação começa em 1 e aceita até 100 itens; o resultado informa contagens antes de paginar.

O DTO de formulário multipart está em `MoveMind.API/Models/API`, pois `IFormFile` pertence ao transporte HTTP. Os demais DTOs e Options ficam em `MoveMind.DAO/Models/API`. Controllers, services e interfaces seguem a composição atual; o worker fica na API, e os cálculos puros/enums no Util.

## Revisão, prévia e confirmação

Exemplo de confirmação (na prévia, omitir `idRequisicao`; manter `analiseId` quando houver estimativa vinculada à análise):

```json
{
  "idRequisicao": "2c5fb76a-9d2b-43d8-b728-b8a0783fb8b8",
  "analiseId": 7,
  "dataHoraRegistro": "2026-10-07T12:00:00",
  "descricao": "Almoço",
  "categoria": "Almoço",
  "observacoes": null,
  "itens": [
    { "alimentoId": 1, "gramas": 150 },
    {
      "descricao": "Preparação caseira",
      "gramas": 100,
      "nutrientesManuaisPor100g": [
        { "codigo": "ENERGIA_KCAL", "quantidadePor100g": 120 },
        { "codigo": "PROTEINAS_G", "quantidadePor100g": 4.5 },
        { "codigo": "SODIO_MG", "possuiTrace": true }
      ]
    }
  ]
}
```

`AlimentoId` do exemplo é ilustrativo: buscar o ID real no catálogo. Nutrientes manuais são aceitos apenas sem `AlimentoId`; a descrição é obrigatória nesse caso. O alimento manual não é criado no catálogo global. Sem a lista de nutrientes, a refeição ainda pode ser registrada, com totais incompletos.

| Código manual | Unidade por 100 g |
|---|---|
| `ENERGIA_KCAL` | kcal |
| `CARBOIDRATO_DISPONIVEL_G` | g |
| `PROTEINAS_G` | g |
| `GORDURAS_G` | g |
| `FIBRAS_G` | g |
| `SODIO_MG` | mg |
| `ACUCARES_G` | g, açúcar total opcional |

Gramas devem ser positivos, até 100000, com até três casas decimais. Nutrientes manuais devem ser não negativos, até 1000000, com até seis casas; código duplicado/desconhecido é inválido. Um traço deve ter `quantidadePor100g` nula. Descrição/categoria têm até 255 caracteres, observações até 512 e cada refeição aceita entre 1 e 30 itens. Confiança de identificação é nullable entre 0 e 1; gramas estimados também podem ser nulos.

Refeições usam data civil de Brasília, serializada sem `Z`; omissão na criação usa agora e omissão na edição preserva a data anterior. Datas técnicas da análise/assinatura usam UTC com `Z`. O backend normaliza instantes enviados com offset para Brasília e rejeita refeição mais de cinco minutos no futuro.

Confirmar exige análise `AguardandoConfirmacao` ainda não expirada, caso `analiseId` seja informado. O servidor calcula `valor por 100 g × gramas ÷ 100`, grava refeição/itens/snapshots e confirma a análise em um único `SaveChanges` transacional. A origem é `IA` quando vinculada à análise, enquanto a fonte dos nutrientes pode ser `TBCA` ou `Manual`; confiança de importação TBCA não é confiança visual. A classificação permanece `NaoClassificada`.

Detalhes conservam seis casas decimais. Resumos usam duas e `AwayFromZero`. Traços e valores desconhecidos permanecem nulos. Cada total informa `completo`, `possuiTrace`, `itensComInformacao` e `totalItens`; quando somente parte dos itens tem informação, a quantidade é a soma conhecida e `completo=false`. `totaisCompletos` considera os seis nutrientes básicos; açúcar total é opcional. Não somar valores já arredondados do resumo para recomputar o dia.

## Edição e idempotência

Na edição, enviar o formulário completo, `versao` retornada no GET e os IDs dos itens que serão preservados. Item omitido é removido; item novo não tem ID. A versão evita sobrescrever uma edição/exclusão concorrente (409).

Antes do PUT, `POST /api/v1/me/registros/refeicoes/{id}/previa` aceita o mesmo
`RegistroRefeicaoEdicaoRequestDTO`, incluindo `versao`. Retorna
`RefeicaoPreviaResponseDTO`, sem modificar a refeição, os snapshots ou a versão.
Proprietário incorreto retorna 404; versão divergente retorna 409; IDs de itens
de outra refeição são rejeitados. A preparação é a mesma do PUT: porção alterada
usa a base histórica, troca de alimento consulta uma nova base e nutrientes
manuais omitidos preservam os valores; uma lista vazia os limpa. A prévia de
criação `/previa` permanece independente. Não houve migration para esse endpoint.

O aplicativo Flutter passou a consumir este contrato na Etapa 2 de alimentação.
O teste HTTP opt-in no mobile percorre upload, análise real, confirmação
idempotente, histórico, prévia sem gravação, PUT e exclusão no `movemind_temp1`.

Mesmo alimento e nutrientes manuais omitidos mantêm a base histórica. Alteração dos gramas usa essa base; mudança de alimento carrega uma nova composição TBCA. Item preservado sem alteração dos gramas conserva exatamente suas quantidades, inclusive em registros legados. Para trocar a composição manual, enviar explicitamente `nutrientesManuaisPor100g`; lista vazia remove os nutrientes informados.

Gerar e persistir o UUID da operação no cliente **antes** de enviar. Repetir upload/confirmar com a mesma chave e mesmo conteúdo recupera a operação; outra foto/conteúdo com a chave já usada gera 409. A hash considera a data informada e os itens, incluindo sua ordem. Consultas por requisição resolvem resposta perdida sem exigir novo envio. Confirmar uma análise com outra chave após sua confirmação também gera 409.

Refeições excluídas mantêm um tombstone no banco, fora de detalhes/histórico/resumos, para impedir recriação pela mesma chave. A foto é removida em segundo plano; a referência permanece até o Supabase confirmar a exclusão. Repetir DELETE é idempotente. A consulta de foto de refeição excluída retorna 404 imediatamente, mesmo durante falha do storage.

## Estados, fila e falhas

| Valor | Estado | Comportamento |
|---|---|---|
| 1 | `RecebendoImagem` | Análise persistida, upload em andamento; worker não infere |
| 2 | `Pendente` | Upload confirmado; disponível para reserva |
| 3 | `Processando` | Reservada com token de concorrência; conta tentativa |
| 4 | `AguardandoConfirmacao` | Resultado validado e candidatos disponíveis |
| 5 | `Confirmada` | Associada à refeição; foto permanece até excluir a refeição |
| 6 | `Falhou` | Código seguro de falha e indicação `podeReprocessar` |
| 7 | `Cancelada` | Resultado atrasado é descartado; limpeza agendada |
| 8 | `Expirada` | Após 24 horas sem confirmação; limpeza agendada |

Um `BackgroundService` processa uma análise por vez por instância da API, com novos escopos e fila persistida no SQL Server. Um GUID de versão participa do UPDATE de reserva; duas instâncias não processam o mesmo registro. Depois de reiniciar, pendentes continuam; processamento interrompido além do prazo efetivo descrito na configuração vira falha recuperável. Upload interrompido vira falha sem reprocessamento e agenda remoção do objeto potencialmente recebido.

Falhas Gemini não têm retry automático. Para nova tentativa, usar `POST /reprocessar` com novo UUID e a mesma imagem disponível. Repetir esse UUID não cria nova tentativa. Cancelamento, expiração e versão da reserva são verificados antes da IA e antes de salvar seu resultado. Imagem sem alimento pode resultar em lista vazia para revisão/registro manual.

O GET da análise agora inclui `modeloIA` e `falha`, com mensagem, ação recomendada,
status HTTP/código seguro do provedor, recuperabilidade e `tentarNovamenteEmUtc`.
HTTP 503 vira `GEMINI_INDISPONIVEL`; 429 distingue limitação temporária, cota diária
e cota indisponível quando a resposta permite identificar. Também são tratados
credenciais, saldo/faturamento, modelo/parâmetros, rede, timeout, bloqueio e resposta
inválida/incompleta. `Retry-After` e `google.rpc.RetryInfo` são respeitados; enquanto
o prazo não chega, `podeReprocessar=false` e um POST antecipado retorna 429 com
`Retry-After` e diagnóstico no envelope. O UUID recusado não é consumido.

Diagnósticos são persistidos no `ResultadoJson` existente, sem migration. Corpos
brutos do provedor não são publicados nem registrados em log. Análises antigas
ganham mensagens pelo código preservado; não é possível recuperar o status ou
prazo que foi descartado antes desta alteração. O registro manual continua
disponível. Configuração, modelos e pesquisa de monitoramento administrativo em
[Gemini: diagnóstico e cotas](GEMINI-DIAGNOSTICO-E-COTAS.md).

Limpeza é idempotente e retoma após reinício/falha; tentativas de remoção são espaçadas por 120 segundos. Cancelamento/expiração aguardam 120 segundos para evitar corrida com upload em voo; exclusão da refeição agenda limpeza imediata. Logs registram ID, estado, tentativa e código de diagnóstico, sem imagem, chave ou URL assinada.

## Validação da entrega

Executar a partir da solução. Release permite conferir a entrega sem interromper uma instância Debug em uso:

```powershell
dotnet build MoveMind.sln -c Release --no-restore
$env:MOVEMIND_SQL_TESTS = "true"
dotnet test MoveMind.Tests/MoveMind.Tests.csproj -c Release --no-build --no-restore
```

Os testes SQL são opt-in e verificam exclusivamente `movemind_temp1`; sem a variável são reportados como ignorados. Exigem migrations aplicadas e o abacate TBCA importado. Criam fixtures próprias nesse banco. Os testes de provedores usam handlers HTTP falsos. O teste real V2, documentado no [guia da correlação](ALIMENTACAO-CORRELACAO-V2.md), é opt-in separado e consome cota quando habilitado.

Importador:

```powershell
Set-Location C:\tcc\tests\web-scraping-tbca
py -3 -B -m unittest test_import_tbca_sqlserver -v
```

Validações realizadas: build sem erros/avisos, 55 testes xUnit com SQL habilitado, quatro testes Python, importação top1/dry-run/reimportação no temp1, compatibilidade de registros legados, Swagger e ciclo HTTP real com Gemini/Supabase. Uma imagem pública de [abacate Hass, Ivar Leidus, CC BY-SA 4.0](https://commons.wikimedia.org/wiki/File:Avocado_Hass_-_single_and_halved.jpg) foi usada como fixture externa, sem adicioná-la aos repositórios. O worker removeu essa foto e foi auditado no SQL e no bucket privado.

Na correção de validação de resolução de 08/10/2026, build Release sem erros/avisos e 60 testes xUnit passaram com SQL habilitado, incluindo cinco novos testes de limites, mensagens de erro e consistência entre upload e worker. O arquivo real `healthy-food-2.jpg` foi validado com o assembly Release: aceito com 32 milhões de pixels e rejeitado por resolução com 20 milhões. A leitura completa do JPEG por um decoder independente também foi conferida; o hash do asset permaneceu igual. Não houve nova chamada Gemini/Supabase nesta correção, nem implementação de redimensionamento/compactação.

Na repetição final, o Gemini respondeu 503 em duas tentativas. A análise manteve a foto e não houve retry automático; uma nova tentativa explícita concluiu o ciclo com sucesso. Também foram conferidos erros HTTP 400 no envelope `ResponseObject` e os schemas de resposta publicados no Swagger. A API usada nesses testes foi encerrada após a auditoria da limpeza.

No fechamento de 08/10/2026, build Release sem erros/avisos, 60 testes xUnit com SQL habilitado e quatro testes Python passaram novamente. A carga completa foi auditada contra o JSONL em todas as relações de origem/canônicas, com unidades, valores, traços, payload e histórico preservados. Foram executadas 29 consultas com os services reais contra o SQL Server, sem nova chamada Gemini/Supabase; o abacate em 150 g manteve 9,315 g de lipídios e quatro traços.

O tooling EF Core também confirmou ausência de alterações de modelo pendentes após a migration. Essa verificação emitiu os avisos existentes de default/sentinel de enums; eles não são erros de build nem exigem uma migration nesta entrega.

Em 09/10/2026, a correlação V2 e o seeder .NET foram validados: 147 testes xUnit passaram com SQL habilitado (um teste real opt-in ignorado), 32 testes Node passaram e o ciclo real completo foi exercitado com Gemini/Supabase, incluindo confirmação pelo playground e limpeza após exclusão. Build/publicação Release e ausência de alterações de modelo pendentes também foram conferidos. Detalhes e limites no [guia V2](ALIMENTACAO-CORRELACAO-V2.md).

Os testes comprovam o fluxo e os contratos. Precisão da estimativa visual de porção e da correlação exige avaliação com fotos reais variadas; a interface pede revisão. O fluxo mobile real foi integrado na Etapa 2; câmera/permissões e HEIC/iPhone têm validação própria no guia mobile docs/MEALS.md. Não foi executado scraping. A [coleção Postman e seu guia](../postman/README.md) também são versionados neste repositório para uso em outros ambientes.
