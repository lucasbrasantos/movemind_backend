using System.Text.Json.Serialization;

namespace MoveMind.DAO.Models.API;

public class MetaAlimentacaoRequestDTO
{
    [JsonRequired] public DateOnly DataInicio { get; set; }
    [JsonRequired] public long Versao { get; set; }
    [JsonRequired] public decimal? CaloriasKcal { get; set; }
    [JsonRequired] public decimal? ProteinasG { get; set; }
    [JsonRequired] public decimal? CarboidratosDisponiveisG { get; set; }
    [JsonRequired] public decimal? GordurasG { get; set; }
}

public class MetaAlimentacaoResponseDTO
{
    public DateOnly Inicio { get; set; }
    public DateOnly? Fim { get; set; }
    public decimal? CaloriasKcal { get; set; }
    public decimal? ProteinasG { get; set; }
    public decimal? CarboidratosDisponiveisG { get; set; }
    public decimal? GordurasG { get; set; }
}

public class MetasAlimentacaoResponseDTO
{
    public DateOnly DataReferencia { get; set; }
    public long Versao { get; set; }
    public MetaAlimentacaoResponseDTO? Aplicavel { get; set; }
    public MetaAlimentacaoResponseDTO? Vigente { get; set; }
    public MetaAlimentacaoResponseDTO? Agendada { get; set; }
}

public class ProgressoNutrienteDTO
{
    public decimal? Consumo { get; set; }
    public decimal? Alvo { get; set; }
    public decimal? Percentual { get; set; }
    public bool Parcial { get; set; }
    public bool PossuiEstimativas { get; set; }
}

public class ProgressoAlimentarDTO
{
    public ProgressoNutrienteDTO Calorias { get; set; } = new();
    public ProgressoNutrienteDTO Proteinas { get; set; } = new();
    public ProgressoNutrienteDTO CarboidratosDisponiveis { get; set; } = new();
    public ProgressoNutrienteDTO Gorduras { get; set; } = new();
}
