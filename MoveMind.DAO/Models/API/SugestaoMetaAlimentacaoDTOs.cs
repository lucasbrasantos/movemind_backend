using System.Text.Json.Serialization;

namespace MoveMind.DAO.Models.API;

// Apenas entradas transitórias: não pertencem ao cadastro nem ao histórico de metas.
public class SugestaoMetaAlimentacaoRequestDTO
{
    [JsonRequired] public int IdadeAnos { get; set; }
    [JsonRequired] public decimal PesoKg { get; set; }
    [JsonRequired] public decimal AlturaCm { get; set; }
    [JsonRequired] public string ParametroSexo { get; set; } = string.Empty;
    [JsonRequired] public string NivelAtividade { get; set; } = string.Empty;
}

public class SugestaoMetaAlimentacaoResponseDTO
{
    public string Metodo { get; set; } = "henry_2005_peso_altura_v1";
    public string Finalidade { get; set; } = "manutencao";
    public decimal CaloriasKcal { get; set; }
    public decimal ProteinasG { get; set; }
    public decimal CarboidratosDisponiveisG { get; set; }
    public decimal GordurasG { get; set; }
}
