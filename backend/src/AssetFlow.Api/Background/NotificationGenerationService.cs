using AssetFlow.Application.Notifications.UseCases;

namespace AssetFlow.Api.Background;

/// <summary>
/// Génère les rappels (prêts en retard, réservations qui démarrent) à intervalle régulier. Le traitement est idempotent :
/// le relancer ou faire tourner plusieurs instances ne duplique aucune notification.
/// </summary>
internal sealed class NotificationGenerationService(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    ILogger<NotificationGenerationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Notifications:Enabled", true))
        {
            return;
        }

        var interval = TimeSpan.FromMinutes(configuration.GetValue("Notifications:IntervalMinutes", 15));
        using var timer = new PeriodicTimer(interval);

        do
        {
            await GenerateAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task GenerateAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var created = await scope.ServiceProvider
                .GetRequiredService<GenerateDueNotificationsUseCase>()
                .ExecuteAsync(cancellationToken);

            if (created > 0)
            {
                logger.LogInformation("{Created} rappel(s) généré(s).", created);
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Échec de la génération des rappels ; nouvelle tentative au prochain cycle.");
        }
    }
}
