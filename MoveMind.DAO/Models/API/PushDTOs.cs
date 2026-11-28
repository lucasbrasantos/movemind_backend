namespace MoveMind.DAO.Models.API;

public sealed record RegistrarInstalacaoPushDTO(Guid InstalacaoId, string Fid);
public sealed record RemoverInstalacaoPushDTO(Guid InstalacaoId);
public sealed record EnviarPushDTO(int UsuarioId, string Tipo);
public sealed record ResultadoEnvioPushDTO(int Aceitos, int Falhas);
public sealed record NotificacaoPushDTO(
    int Id, string? Tipo, string Titulo, string Mensagem, DateTime EnviadaEm, DateTime? LidaEm);
public sealed record CaixaPushDTO(
    IReadOnlyList<NotificacaoPushDTO> Itens, int NaoLidas, int? ProximoCursor);
public sealed record AtualizarCaixaPushDTO(int AteId);

public enum TipoAvisoPush { Teste, LembreteAgua, LembreteSono }
