#if V21
using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using System.Text.Json;

public static class CatalogReplay
{
    // Usa as identificacoes reais ja registradas, sem imagem, chave ou nova chamada Gemini.
    public static async Task RunAsync(string connection, string output)
    {
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(output, "live-2.1-worker.json")));
        var results = new List<object>(); var losses = 0;
        foreach (var row in doc.RootElement.EnumerateArray())
        {
            var previous = row.GetProperty("analysis").Deserialize<AnaliseRefeicaoResponseDTO>()!;
            var inputs = previous.Alimentos.Select(a => new AlimentoImagem2
            {
                ItemId = a.ItemId!.Value, Nome = a.Nome, AlimentoBase = a.AlimentoBase, Forma = a.Forma,
                Preparo = a.Preparo, IngredientesVisiveis = a.IngredientesVisiveis, DescricaoVisual = a.DescricaoVisual,
                Incertezas = a.Incertezas, GramasEstimados = a.GramasEstimados, Confianca = a.Confianca
            }).ToArray();
            await using var ctx = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
            var current = await new AlimentoService(ctx).SugerirEmLoteAsync2(inputs, 15);
            var items = previous.Alimentos.Select(a => new
            {
                a.Nome, fonteAnterior = a.FonteDados, escolhidoAnterior = a.AlimentoSugeridoId,
                candidatoMantido = a.AlimentoSugeridoId is not int id || current[a.ItemId!.Value].Any(c => c.Id == id),
                candidatosAtuais = current[a.ItemId!.Value].Select(c => c.Id).ToArray()
            }).ToArray();
            losses += items.Count(i => !i.candidatoMantido);
            results.Add(new { image = row.GetProperty("image").GetString(), previous.Id, calls = 0, items });
        }
        await File.WriteAllTextAsync(Path.Combine(output, "catalog-replay.json"), JsonSerializer.Serialize(new
            { purpose = "Reexecucao do catalogo final sobre identificacoes reais anteriores; nao reexecuta a decisao Gemini nem mede acuracia.", losses, results },
            new JsonSerializerOptions { WriteIndented = true }));
        if (losses > 0) throw new InvalidOperationException($"Revisar {losses} escolhas anteriores ausentes nos candidatos atuais.");
        Console.WriteLine("Replay de catalogo: escolhas TBCA anteriores preservadas, zero chamadas externas.");
    }
}
#endif
