# Validação do Developer Playground — 08/10/2026

Validações locais no backend realizadas antes do commit/publicação, sem
alterações no mobile, sem migration nova e preservando as credenciais locais.

## Verificações automatizadas

- Build Release: zero erros e zero avisos de compilação.
- xUnit: **63 aprovados**, incluindo três casos novos de hospedagem e os quatro
  casos SQL existentes habilitados exclusivamente no movemind_temp1.
- JavaScript/Node: **19 aprovados**. Importação de todas as views, DTOs,
  preservação de snapshots/datas/versão, seleção obrigatória de candidatos
  ambíguos, ausência/zero/traço, prévia desatualizada, limite do histórico,
  separação de recibos por proprietário, multipart, 204, conflitos, timeout,
  respostas tardias, encerramento por 401 e reenvio explícito da mesma confirmação.
- A flag ausente/false entrega 404 também para assets. A flag true serve
  documento e scripts, mantém rotas normais da API e aplica CSP/no-store/nosniff.
- Não foram adicionadas dependências frontend ou pacotes NuGet.

## Teste real na interface

API Release na porta temporária 5217, Development, movemind_temp1.
Conta isolada de QA criada para este teste, sem acessar contas pessoais.

1. Login real e consulta de sessão; catálogo com 5.869 alimentos e resumo diário.
2. Refeição manual: 150 g, energia de 120 kcal/100 g e sódio em traço.
   Prévia/confirmacão retornaram 180 kcal; os demais nutrientes permaneceram
   desconhecidos e os totais, parciais.
3. Edição apenas de gramas: 200 g e 240 kcal, com mesma data e base histórica,
   nova versão e IDs preservados.
4. Upload do asset healthy-food-2.jpg, JPEG de 24 megapixels e aproximadamente
   2,36 MB. Upload privado e retorno assíncrono funcionaram.
5. A primeira chamada Gemini terminou com GEMINI_FALHOU. Foi exercitado o
   reprocessamento explícito; a segunda chamada retornou sete alimentos,
   porções, confiança, avisos e candidatos TBCA, chegando à revisão.
6. Abacate escolhido na TBCA; demais itens mantidos manualmente sem composição
   para verificar totais parciais. Prévia, confirmação, estado Confirmada,
   histórico e foto privada vinculada funcionaram.
7. Reload exigiu novo login, sem persistir JWT. Recibos permaneceram na aba;
   recuperação da confirmação pelo UUID funcionou. JSON permaneceu selecionado
   após atualizar. Fotos de análise/refeição carregaram com largura natural
   de 4000 pixels, sem exposição da URL assinada no inspetor.
8. Os dois registros de QA foram excluídos pela interface. Histórico da conta
   voltou a zero. SQL confirmou imagem indisponível, exclusão não pendente e
   referência do objeto removida para a análise desse teste.

O erro inicial do provedor não foi tratado como sucesso nem ocultado por retry
automático. O diagnóstico adicional dessa falha não faz parte desta alteração
de interface. O código dos provedores/regras nutricionais foi preservado.

## Revisão da interface

ui-ux-pro-max e frontend-design orientaram a composição. Impeccable foi aplicado
depois do fluxo funcional, em revisão técnica e polish com uma rodada de
inspeção e uma de confirmação.

O detector apontou uma classe de pulso sem uso e bordas de destaque espessas.
A classe/animação foi removida e as bordas substituídas. Também foram ajustados
loading real, preservação de foco, preferência Formatado/JSON e seções sem
cartões aninhados. Não foi iniciado um redesign ou uma instalação adicional.

Viewports verificadas: 1440 × 900 e 390 × 844, sem overflow horizontal da página.
Documentos medidos em 1425/375 px respectivamente (scrollbar descontada).
Os campos verificados tinham rótulo ou aria-label. Foco, feedback textual,
diálogos nativos e contraste semântico foram revisados em código/browser.
Isso não certifica WCAG, leitores de tela, gesto físico de touchscreen ou
compatibilidade em todos os navegadores; dispositivo móvel físico não foi testado.

Capturas locais ficam na pasta de artefatos de QA do Codex; não são assets do app.
O servidor temporário de QA foi encerrado após as verificações. Reiniciar a API
normal para testar em /dev/nutricao/.

O contexto sintético PRODUCT.md foi aceito para essa revisão, mas o Impeccable
sugeriu o comando init para ampliá-lo no formato de contexto de produto da skill.
Essa expansão é opcional e não foi feita como efeito colateral da implementação.

## Atualização: revisão guiada e painel fixo

A seção Foto e refeição agora abre no modo simples. Candidatos mostram o preparo
completo e comparação por 100 g; escolher preenche a revisão sem duplicar itens.
Pré-preenchimento preserva as escolhas e porções anteriores. Busca/substituição,
remoção reversível e entrada manual ficam na mesma revisão. O modo técnico usa
o mesmo rascunho. A gravação continua exigindo Confirmar refeição.

O painel fixo acompanha requisições pendentes/concluídas e erros HTTP. Expandir,
recolher, fechar, reabrir e dispensar aviso foram conferidos, incluindo erro 404
e navegação com escolhas já realizadas. Foi corrigido o botão de busca que
permanecia desabilitado depois da primeira consulta.

Validação desta atualização:

- Build Release: zero erros e zero avisos.
- xUnit sem os testes SQL: **114 aprovados**.
- Um teste SQL de catálogo, **aprovado**, somente leitura no movemind_temp1:
  descrições/códigos distintos, busca por preparo, equivalência `c/`/`s/` e `com`/`sem`,
  distinção entre com sal e sem sal, composição e ausência de mudança no modelo.
  Os outros testes SQL, que criam fixtures e exercitam a fila, não foram repetidos
  enquanto a API do usuário estava em uso.
- JavaScript/Node: **30 aprovados**, incluindo escolha sem POST antecipado,
  ausência de duplicação, preservação de escolha/gramas/UUID durante polling,
  reprocessamento explícito, descarte de detalhes de outra sessão, preenchimento,
  conclusão/falha da busca e estados do painel de requisições.
- Navegador em desktop e viewport 390 × 844, sem overflow horizontal.
  Escolha, pré-preenchimento, alteração de gramas, busca repetida/substituição,
  alternância de modos, preservação durante navegação e confirmação foram
  exercitados. Logs da interface sem erros/avisos nessa validação.

O teste de interface usou um servidor local temporário com respostas simuladas,
descrições e composição reais de oito alimentos lidos do SQL, conta fictícia e
gravação apenas em memória. Alimentos detectados/porções eram fixtures, não uma
inferência da foto exibida. Não houve novas chamadas Gemini/Supabase, gravação
de refeições no SQL nem interrupção da API/aba do usuário. O servidor e a aba de
QA foram encerrados, e o viewport do navegador foi restaurado.

A configuração Gemini aceita timeout de 1 a 300 segundos e usa 180 se omitido.
A recuperação da fila aguarda também os timeouts dos provedores mais a margem
de 30 segundos; o caso Gemini 180 foi coberto em teste. O appsettings local
permaneceu idêntico, conferido por hash; um timeout explicitamente configurado
continua prevalecendo. Não foi criada migration nem alterado o ranking automático.

Captura local desta revisão:
`C:\Users\lucas\.codex\visualizations\2026\10\08\movemind-revisao\revisao-desktop.jpg`.
O ciclo real com provedores permanece para a conferência do usuário nesta revisão.

## Pendente

- Publicação manual pelo usuário e conferência do ciclo real da revisão guiada.
- Execução/deploy no cloud com suas variáveis e SQL Server. A mensagem de contexto
  foi preparada; nenhum ambiente cloud foi criado ou testado nesta entrega.
- Melhorias de correspondência, Open Food Facts, compressão e telas mobile,
  que permanecem fora desta implementação.
