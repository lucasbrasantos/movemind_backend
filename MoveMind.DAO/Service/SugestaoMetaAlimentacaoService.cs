using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.Util.Responses;

namespace MoveMind.DAO.Service;

public sealed class SugestaoMetaAlimentacaoService(ApplicationDbContext context) : ISugestaoMetaAlimentacaoService
{
    public async Task<ServiceResult<SugestaoMetaAlimentacaoResponseDTO>> SugerirAsync(int usuarioId,
        SugestaoMetaAlimentacaoRequestDTO request, CancellationToken cancellationToken = default)
    {
        if (!await context.Usuarios.AsNoTracking().AnyAsync(x => x.Id == usuarioId && x.Ativo, cancellationToken))
            return ServiceResult<SugestaoMetaAlimentacaoResponseDTO>.NotFound("Usuário não encontrado.");

        if (request is null) return Invalid("Informe os dados para a estimativa.");
        if (request.IdadeAnos < 18)
            return Invalid("Esta estimativa é para adultos. Você pode configurar as metas manualmente.", "nutrition_suggestion_not_applicable");
        if (request.IdadeAnos > 120) return Invalid("Confira a idade informada.");
        if (request.PesoKg is <= 0 or > 700 || request.AlturaCm is <= 0 or > 300)
            return Invalid("Confira o peso e a altura utilizados na estimativa.");

        var sexo = request.ParametroSexo?.Trim().ToLowerInvariant();
        if (sexo is not ("masculino" or "feminino"))
            return Invalid("Escolha o parâmetro da fórmula ou configure manualmente.");
        var pal = request.NivelAtividade?.Trim().ToLowerInvariant() switch
        {
            "pouco_ativa" => 1.4m,
            "moderadamente_ativa" => 1.6m,
            "ativa" => 1.8m,
            "muito_ativa" => 2m,
            _ => 0m
        };
        if (pal == 0) return Invalid("Escolha o nível de atividade da sua rotina.");

        // Henry (2005), tabela 15, equações peso+altura em MJ/dia.
        // https://doi.org/10.1079/PHN2005801 ; H em metros, W em kg.
        var (peso, altura, constante) = (sexo, request.IdadeAnos) switch
        {
            ("masculino", < 30) => (0.0600m, 1.31m, 0.473m),
            ("masculino", < 60) => (0.0476m, 2.26m, -0.574m),
            ("masculino", _) => (0.0478m, 2.26m, -1.07m),
            ("feminino", < 30) => (0.0433m, 2.57m, -1.18m),
            ("feminino", < 60) => (0.0342m, 2.10m, -0.0486m),
            _ => (0.0356m, 1.76m, 0.0448m)
        };
        var mj = peso * request.PesoKg + altura * (request.AlturaCm / 100m) + constante;
        var kcal = Math.Round(mj / 0.004184m * pal / 50m, 0, MidpointRounding.AwayFromZero) * 50m;
        if (kcal <= 0) return Invalid("Não foi possível estimar com esses dados. Confira os valores ou configure manualmente.");

        // Modelo editável do produto. Deriva alvos; não calcula consumo registrado.
        return ServiceResult<SugestaoMetaAlimentacaoResponseDTO>.Ok(new()
        {
            CaloriasKcal = kcal,
            ProteinasG = Math.Round(kcal * 0.20m / 4m, 0, MidpointRounding.AwayFromZero),
            CarboidratosDisponiveisG = Math.Round(kcal * 0.50m / 4m, 0, MidpointRounding.AwayFromZero),
            GordurasG = Math.Round(kcal * 0.30m / 9m, 0, MidpointRounding.AwayFromZero)
        });
    }

    private static ServiceResult<SugestaoMetaAlimentacaoResponseDTO> Invalid(string message,
        string code = "nutrition_suggestion_validation") => new()
        { Success = false, Type = ServiceResultType.ValidationError, Message = message, Code = code };
}
