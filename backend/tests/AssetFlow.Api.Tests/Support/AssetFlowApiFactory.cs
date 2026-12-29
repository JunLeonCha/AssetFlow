using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace AssetFlow.Api.Tests.Support;

/// <summary>Héberge l'API en mémoire, branchée sur une base PostgreSQL dédiée au test.</summary>
public sealed class AssetFlowApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = connectionString,
                ["Session:Secret"] = "integration-test-secret-with-more-than-32-characters",
                ["Session:SecureCookie"] = "false",
                ["RateLimiting:AuthPerMinute"] = "100000",
                ["RateLimiting:GlobalPerMinute"] = "100000",
                // Le job de rappels est désactivé : les tests le déclenchent explicitement, ce qui reste déterministe.
                ["Notifications:Enabled"] = "false",
            }));
    }
}
