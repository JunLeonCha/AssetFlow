using AssetFlow.Infrastructure.Persistence;
using AssetFlow.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AssetFlow.Api.Operations;

/// <summary>
/// Commandes d'exploitation exécutées avant les services applicatifs (service <c>migrate</c> de Compose) :
/// <c>--migrate</c> applique les migrations, <c>--seed-demo</c> insère le jeu de données synthétique.
/// </summary>
internal static class DatabaseCommands
{
    public const string MigrateArgument = "--migrate";
    public const string SeedDemoArgument = "--seed-demo";

    public static bool IsRequested(string[] args) =>
        args.Contains(MigrateArgument, StringComparer.Ordinal) || args.Contains(SeedDemoArgument, StringComparer.Ordinal);

    public static async Task RunAsync(IServiceProvider services, string[] args, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AssetFlow.Operations");
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync(cancellationToken);
        logger.LogInformation("Migrations appliquées.");

        // Le jeu de démonstration se demande par argument ou par Demo:Seed (variable DEMO_SEED dans Compose).
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        if (args.Contains(SeedDemoArgument, StringComparer.Ordinal) || configuration.GetValue("Demo:Seed", false))
        {
            var seeded = await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(cancellationToken);
            logger.LogInformation(seeded
                ? "Jeu de données de démonstration inséré."
                : "Jeu de données de démonstration déjà présent : rien à faire.");
        }
    }
}
