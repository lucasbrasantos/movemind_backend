namespace MoveMind.Util.Responses
{
    /// <summary>
    /// Classifica o resultado de uma operacao de service para que a API traduza a intencao
    /// em uma resposta HTTP padronizada sem espalhar numeros de status pelo dominio.
    /// </summary>
    public enum ServiceResultType
    {
        /// <summary>
        /// Operacao concluida com sucesso e, normalmente, com payload de resposta.
        /// Use em consultas, logins bem-sucedidos e operacoes que retornam dados.
        /// HTTP padrao: 200 OK.
        /// </summary>
        Success = 1,

        /// <summary>
        /// Operacao concluiu criando um novo recurso.
        /// Use em cadastros e criacoes efetivas.
        /// HTTP padrao: 201 Created.
        /// </summary>
        Created = 2,

        /// <summary>
        /// Operacao concluiu com sucesso sem payload relevante.
        /// Use em delecoes, desativacoes ou comandos sem corpo de retorno.
        /// HTTP padrao: 204 No Content.
        /// </summary>
        NoContent = 3,

        /// <summary>
        /// Requisicao possui dados invalidos ou incompletos.
        /// Use para validacoes de entrada e regras simples de consistencia.
        /// HTTP padrao: 400 Bad Request.
        /// </summary>
        ValidationError = 4,

        /// <summary>
        /// Usuario nao esta autenticado ou as credenciais informadas sao invalidas.
        /// Use em falhas de login, token ausente ou sessao invalida.
        /// HTTP padrao: 401 Unauthorized.
        /// </summary>
        Unauthorized = 5,

        /// <summary>
        /// Usuario autenticado nao possui permissao para executar a operacao.
        /// Use para bloqueios por role, policy ou propriedade do recurso.
        /// HTTP padrao: 403 Forbidden.
        /// </summary>
        Forbidden = 6,

        /// <summary>
        /// Recurso solicitado nao foi encontrado.
        /// Use em consultas por id, perfil vinculado ausente ou referencias inexistentes.
        /// HTTP padrao: 404 Not Found.
        /// </summary>
        NotFound = 7,

        /// <summary>
        /// Operacao conflita com o estado atual do sistema.
        /// Use para duplicidade, concorrencia, recurso ja existente ou transicao invalida.
        /// HTTP padrao: 409 Conflict.
        /// </summary>
        Conflict = 8,

        /// <summary>
        /// Operacao concluiu, mas existe um alerta que o cliente deve apresentar ou considerar.
        /// Use quando nao for erro bloqueante e ainda houver envelope de resposta.
        /// HTTP padrao: 200 OK.
        /// </summary>
        Warning = 9,

        /// <summary>
        /// Erro inesperado ou falha tecnica controlada pelo service.
        /// Prefira o middleware global para excecoes nao tratadas.
        /// HTTP padrao: 500 Internal Server Error.
        /// </summary>
        Error = 10
    }
}
