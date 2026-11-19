using Microsoft.Extensions.Options;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;

namespace MoveMind.API.Workers
{
    public class AnaliseRefeicaoWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AnaliseRefeicaoWorker> _logger;
        private readonly AnaliseRefeicaoOptions _options;

        public AnaliseRefeicaoWorker(IServiceScopeFactory scopeFactory, IOptions<AnaliseRefeicaoOptions> options, ILogger<AnaliseRefeicaoWorker> logger)
        {
            _scopeFactory = scopeFactory; _options = options.Value; _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using (var scope = _scopeFactory.CreateAsyncScope())
                        await scope.ServiceProvider.GetRequiredService<IAnaliseRefeicaoService>().ManutencaoAsync(stoppingToken);
                    await using (var scope = _scopeFactory.CreateAsyncScope())
                    {
                        var service = scope.ServiceProvider.GetRequiredService<IAnaliseRefeicaoService>();
                        if (_options.Fluxo.Equals("Novo", StringComparison.OrdinalIgnoreCase))
                            await service.ProcessarProximaAsync2(stoppingToken);
                        else if (_options.Fluxo.Equals("Legado", StringComparison.OrdinalIgnoreCase))
                            await service.ProcessarProximaAsync(stoppingToken);
                        else throw new InvalidOperationException("AnaliseRefeicao:Fluxo deve ser Legado ou Novo.");
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    // Somente tipo de falha; respostas/URLs/chaves dos provedores nao entram no log.
                    _logger.LogError("Falha no ciclo da fila de analises. Tipo {TipoFalha}", ex.GetType().Name);
                }
                try { await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(_options.IntervaloFilaSegundos, 1, 60)), stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            }
        }
    }
}
