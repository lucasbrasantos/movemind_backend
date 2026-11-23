namespace MoveMind.DAO.Models.API;

public sealed record HorarioMedicamentoDTO(string Hora, string? Dose);
public sealed record SalvarMedicamentoDTO(string Nome, string Dose, string? Horario = null,
    string? Descricao = null, HorarioMedicamentoDTO[]? Horarios = null,
    int[]? DiasSemana = null, bool? LembretesAtivos = null);
public sealed record MedicamentoDTO(int Id, string Nome, string Dose, string? Horario, DateTime? Proximo,
    string? Descricao, DateTime? CriadoEm, bool Ativo, bool LembretesAtivos,
    HorarioMedicamentoDTO[] Horarios, int[] DiasSemana, DateTime? ProximoHorario);
public sealed record AgendaMedicamentosDTO(bool Pausados, IReadOnlyList<MedicamentoDTO> Itens);
