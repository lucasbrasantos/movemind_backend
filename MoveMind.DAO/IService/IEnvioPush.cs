using MoveMind.DAO.Models.API;

namespace MoveMind.DAO.IService;

public enum StatusEnvioPush { Aceito, InstalacaoInvalida, Falhou }

public interface IEnvioPush
{
    Task<StatusEnvioPush> EnviarAsync(
        string fid, int usuarioId, NotificacaoPushDTO aviso, CancellationToken cancellationToken);
}
