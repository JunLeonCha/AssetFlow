using AssetFlow.Api;
using AssetFlow.Api.Endpoints;
using AssetFlow.Api.Http;
using AssetFlow.Api.Operations;
using AssetFlow.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// SESSION_SECRET est la variable d'environnement documentée ; elle alimente Session:Secret.
var sessionSecret = builder.Configuration["SESSION_SECRET"];
if (!string.IsNullOrEmpty(sessionSecret))
{
    builder.Configuration["Session:Secret"] = sessionSecret;
}

if (builder.Environment.IsProduction()
    && (builder.Configuration["Session:Secret"] ?? string.Empty).Contains("change-me", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "SESSION_SECRET contient la valeur d'exemple « change-me ». Définissez un secret réel avant de démarrer en production.");
}

builder.Logging.AddJsonConsole();
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = ApiServiceCollectionExtensions.MaxRequestBodyBytes);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi(builder.Configuration);

var app = builder.Build();

// Commandes d'exploitation : migrations et démonstration, puis arrêt sans lancer le serveur HTTP.
if (DatabaseCommands.IsRequested(args))
{
    await DatabaseCommands.RunAsync(app.Services, args, CancellationToken.None);
    return;
}

if (builder.Configuration.GetValue("Proxy:TrustForwardedHeaders", false))
{
    app.UseForwardedHeaders();
}

app.UseMiddleware<RequestContextMiddleware>();
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors();
app.UseRateLimiter();
app.UseMiddleware<CsrfProtectionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

// /health/live : le processus répond. /health/ready : la base répond aussi.
// Sondes publiques : elles doivent répondre sans session, d'où AllowAnonymous (politique par défaut sinon).
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") })
    .AllowAnonymous();

// La documentation OpenAPI n'est exposée qu'en développement ou si on l'active explicitement.
if (app.Environment.IsDevelopment() || builder.Configuration.GetValue("Documentation:Enabled", false))
{
    app.MapOpenApi().AllowAnonymous();
}

var api = app.MapGroup("/api/v1");
api.MapAuthEndpoints();
api.MapAssetEndpoints();
api.MapLoanEndpoints();
api.MapMemberEndpoints();
api.MapReservationEndpoints();
api.MapNotificationEndpoints();

app.Run();

// Expose le point d'entrée aux tests d'intégration (WebApplicationFactory<Program>).
public partial class Program;
