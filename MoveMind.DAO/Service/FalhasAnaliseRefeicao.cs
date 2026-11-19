using MoveMind.DAO.Models.API;

namespace MoveMind.DAO.Service
{
    internal static class FalhasAnaliseRefeicao
    {
        // Mensagens controladas pelo MoveMind. O texto bruto do provedor pode conter dados privados.
        public static FalhaAnaliseRefeicaoDTO Criar(string codigo, bool recuperavel)
        {
            var (mensagem, acao) = codigo switch
            {
                "INDICE_CATALOGO_INDISPONIVEL" => ("O índice de busca nutricional ainda não está disponível.", "Aguarde a inicialização do índice no servidor e solicite reprocessamento. Isso não significa que o alimento não existe na TBCA."),
                "CATALOGO_INDISPONIVEL" => ("O catálogo TBCA não está disponível.", "Confira a importação e as fontes ativas no servidor antes de reprocessar. O registro manual permanece disponível."),
                "CATALOGO_CONSULTA_FALHOU" => ("Não foi possível concluir a consulta ao catálogo nutricional.", "Confira a disponibilidade e o desempenho do banco antes de reprocessar. Os alimentos identificados foram preservados; esta falha não significa ausência na TBCA."),
                "GEMINI_LIMITE" => ("O Gemini limitou temporariamente as requisições deste projeto/modelo.", "Aguarde o prazo indicado e solicite uma nova tentativa. Confira RPM e TPM no Google AI Studio."),
                "GEMINI_COTA_DIARIA" => ("A cota diária do Gemini foi atingida.", "Confira a cota do projeto no Google AI Studio. Aguarde sua renovação ou ajuste o plano; reenviar imediatamente não resolve."),
                "GEMINI_COTA_INDISPONIVEL" => ("O projeto não possui cota disponível para este modelo.", "Confira o modelo, plano e faturamento no Google AI Studio antes de enviar uma nova análise."),
                "GEMINI_INDISPONIVEL" => ("O serviço Gemini está temporariamente indisponível ou sobrecarregado.", "Aguarde e solicite uma nova tentativa. Se persistir, confira o status do Google AI Studio ou configure outro modelo compatível."),
                "GEMINI_ERRO_INTERNO" => ("O Gemini encontrou um erro interno ao processar a imagem.", "Aguarde e solicite uma nova tentativa. Se persistir, teste outro modelo compatível e confira o status do provedor."),
                "GEMINI_TIMEOUT" => ("O Gemini não concluiu a análise dentro do prazo.", "Solicite uma nova tentativa ou configure um modelo mais rápido. A chamada anterior não será repetida automaticamente."),
                "GEMINI_REDE" => ("Não foi possível estabelecer ou manter a comunicação com o Gemini.", "Confira a conexão do servidor, DNS, proxy e acesso HTTPS ao Google antes de reprocessar."),
                "GEMINI_CREDENCIAIS" => ("O Gemini recusou as credenciais ou as permissões do projeto.", "Confira a chave de API, suas restrições e o projeto configurado no servidor. Após corrigir, envie uma nova análise."),
                "GEMINI_PRECONDICAO" => ("O projeto não atende às condições exigidas pelo Gemini.", "Confira disponibilidade regional, plano e faturamento no Google AI Studio antes de enviar uma nova análise."),
                "GEMINI_SALDO_ESGOTADO" => ("O saldo pré-pago do projeto Gemini foi esgotado.", "Confira o faturamento e adicione créditos no provedor. Depois de corrigir, envie uma nova análise; aguardar alguns segundos não resolve falta de saldo."),
                "GEMINI_CONFLITO" => ("O Gemini interrompeu a operação por um conflito interno.", "Solicite uma nova tentativa explícita. Se persistir, confira o serviço e o modelo no provedor."),
                "GEMINI_CANCELADO" => ("A operação foi cancelada pelo provedor antes de retornar os alimentos.", "Solicite uma nova tentativa explícita, se a foto ainda estiver disponível."),
                "GEMINI_NAO_CONFIGURADO" => ("A integração Gemini não está configurada.", "Configure a chave e o modelo no servidor. O registro manual permanece disponível."),
                "GEMINI_CONFIGURACAO_INVALIDA" => ("As opções de geração do Gemini são inválidas para o modelo.", "Confira ThinkingLevel, MaxOutputTokens e timeout. Use low para os modelos compatíveis ou omita ThinkingLevel para usar o padrão do provedor."),
                "GEMINI_MODELO_INCOMPATIVEL" => ("O modelo configurado não é compatível com identificação de imagens e saída textual estruturada.", "Use um modelo Gemini 3 Flash/Flash-Lite/Pro ou 2.5 de texto e imagem. Modelos Live, TTS e de geração de imagens não atendem este fluxo."),
                "GEMINI_MODELO_NAO_ENCONTRADO" => ("O Gemini não encontrou o modelo ou recurso solicitado.", "Confira o identificador em Gemini:Model e a disponibilidade desse modelo para o projeto no Google AI Studio."),
                "GEMINI_REQUISICAO_INVALIDA" => ("O Gemini recusou o formato ou os parâmetros da requisição.", "Confira o modelo e as opções de geração no servidor. Esta falha exige correção antes de uma nova análise."),
                "GEMINI_IMAGEM_GRANDE" => ("O Gemini recusou o tamanho da imagem ou da requisição.", "Envie uma imagem menor ou reduza sua resolução antes de uma nova análise."),
                "GEMINI_FORMATO_IMAGEM" => ("O Gemini recusou o formato da imagem.", "Envie uma imagem JPEG, PNG ou WebP válida em uma nova análise."),
                "GEMINI_CONTEUDO_BLOQUEADO" => ("O Gemini bloqueou o conteúdo e não retornou alimentos.", "Envie outra foto de uma refeição ou faça o registro manual. O bloqueio não será convertido em uma lista de alimentos vazia."),
                "GEMINI_RESPOSTA_INCOMPLETA" => ("O Gemini retornou uma análise incompleta.", "Solicite uma nova tentativa. Se persistir, confira o limite de tokens de saída ou escolha outro modelo compatível."),
                "GEMINI_JSON_INVALIDO" => ("O Gemini retornou uma resposta que não atende ao contrato JSON esperado.", "Solicite uma nova tentativa. Se persistir, confira o modelo e o contrato da integração no servidor."),
                "GEMINI_VALORES_INVALIDOS" => ("O Gemini retornou nomes, porções ou confianças fora dos limites aceitos.", "Solicite uma nova tentativa ou monte a refeição manualmente. Os valores inválidos não foram gravados como alimentos."),
                "GEMINI_FALHOU" => ("O Gemini não conseguiu concluir a análise.", "Confira o diagnóstico seguro e a configuração do servidor antes de solicitar uma nova tentativa."),
                "PROCESSAMENTO_INTERROMPIDO" => ("O processamento foi interrompido ou excedeu seu prazo.", "Solicite uma nova tentativa explícita usando a mesma foto disponível."),
                "IMAGEM_ARMAZENADA_INVALIDA" => ("A imagem armazenada não passou pela validação de conteúdo.", "Envie uma nova foto válida ou faça o registro manual."),
                _ => ("Não foi possível concluir a operação de análise da imagem.", "Confira a configuração e a disponibilidade do armazenamento no servidor. O registro manual permanece disponível.")
            };
            return new FalhaAnaliseRefeicaoDTO { Codigo = codigo, Mensagem = mensagem, AcaoRecomendada = acao, Recuperavel = recuperavel };
        }
    }
}
