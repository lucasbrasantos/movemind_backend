using Microsoft.Extensions.Options;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;

namespace MoveMind.API.Util
{
    public static class NutricaoSeeder
    {
        public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            await using var scope = services.CreateAsyncScope();
            var options = scope.ServiceProvider.GetRequiredService<IOptions<SeedNutricionalOptions>>().Value;
            if (!options.Enabled) return;
            var ambiente = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
            var importer = scope.ServiceProvider.GetRequiredService<NutricaoImportacaoService>();
            foreach (var arquivo in options.Arquivos)
                await importer.ImportarAsync(new ArquivoSeedNutricionalOptions { Fonte = arquivo.Fonte, Perfil = arquivo.Perfil,
                    Caminho = Path.GetFullPath(arquivo.Caminho, ambiente.ContentRootPath) }, options.TamanhoLote, cancellationToken);
        }
    }
}
