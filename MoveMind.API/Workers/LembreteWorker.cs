using MoveMind.DAO.Service;

namespace MoveMind.API.Workers;

public sealed class LembreteWorker(IServiceScopeFactory scopes, ILogger<LembreteWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var intervalo = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<LembreteDisparador>().ProcessarAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.LogWarning("Falha ao processar a agenda de lembretes. Tipo {TipoFalha}.", ex.GetType().Name);
            }
        } while (await intervalo.WaitForNextTickAsync(stoppingToken));
    }
}
