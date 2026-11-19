using MoveMind.DAO.Models.API;

namespace MoveMind.DAO.IService;

public interface IVerificadorIdentidadeGoogle
{
    Task<IdentidadeGoogle?> VerificarAsync(string token, CancellationToken cancellationToken = default);
}

public interface IEmailAutenticacao
{
    Task EnviarCodigoAsync(string email, string nome, string codigo, bool recuperacao, CancellationToken cancellationToken = default);
}

public class ProvedorAutenticacaoIndisponivelException(string message = "O provedor de autenticação está indisponível.") : Exception(message);
