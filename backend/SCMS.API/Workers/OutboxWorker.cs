using SCMS.Application.Interfaces;

namespace SCMS.API.Workers;

public class OutboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<OutboxWorker> _logger;
    public OutboxWorker(IServiceScopeFactory scopes, ILogger<OutboxWorker> logger) { _scopes = scopes; _logger = logger; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<IOutboxService>();
                var n = await svc.ProcessPendingAsync();
                if (n > 0) _logger.LogInformation("Processed {Count} outbox messages", n);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Outbox processing failed");
            }
            try { await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); } catch (TaskCanceledException) { break; }
        }
    }
}