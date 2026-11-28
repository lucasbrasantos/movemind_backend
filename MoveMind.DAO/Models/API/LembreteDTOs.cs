namespace MoveMind.DAO.Models.API;

public sealed record SalvarLembreteDTO(
    string Tipo, string Titulo, string? Mensagem, string[] Horarios, int[] DiasSemana, DateOnly? DataUnica,
    Guid? ChaveCadastro = null);

public sealed record LembreteDTO(
    int Id, string Tipo, string Titulo, string? Mensagem, string[] Horarios, int[] DiasSemana,
    DateOnly? DataUnica, bool Ativo, DateTime? ProximoEnvioEmBrasilia);

public sealed record AgendaLembretesDTO(bool Pausados, DateOnly Hoje, IReadOnlyList<LembreteDTO> Lembretes);
public sealed record EstadoLembreteDTO(bool Ativo);
public sealed record EstadoAgendaLembretesDTO(bool Pausados);
