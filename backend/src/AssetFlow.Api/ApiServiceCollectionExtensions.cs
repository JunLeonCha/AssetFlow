using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AssetFlow.Api.Auth;
using AssetFlow.Api.Health;
using AssetFlow.Api.Http;
using AssetFlow.Application.Identity.UseCases;
using AssetFlow.Application.Inventory.UseCases;
using AssetFlow.Api.Background;
using AssetFlow.Application.Common.Settings;
using AssetFlow.Application.Lending.UseCases;
using AssetFlow.Application.Notifications.UseCases;
using AssetFlow.Application.Reservations.UseCases;
using AssetFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Api;

public static class ApiServiceCollectionExtensions
{
    /// <summary>Taille maximale d'un corps de requête : les payloads de l'API restent petits (64 Ko).</summary>
    public const long MaxRequestBodyBytes = 64 * 1024;

    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication(SessionAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, _ => { });

        // Sécurisé par défaut : tout endpoint exige une session, sauf ceux marqués AllowAnonymous.
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        });

        services.ConfigureHttpJsonOptions(options =>
        {
            // Enums en MAJUSCULES dans le JSON (MANAGER, LOANED, OVERDUE), conformément au contrat d'API.
            options.SerializerOptions.Converters.Add(
                new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, allowIntegerValues: false));
        });

        AddRateLimiting(services, configuration);
        AddCorsPolicy(services, configuration);
        AddForwardedHeaders(services, configuration);

        services.AddOpenApi();
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

        services.AddSingleton(new AppSettings(configuration["APP_ORIGIN"] ?? "http://localhost:5173"));
        services.AddHostedService<NotificationGenerationService>();

        AddUseCases(services);

        return services;
    }

    private static void AddRateLimiting(IServiceCollection services, IConfiguration configuration)
    {
        var globalPerMinute = configuration.GetValue("RateLimiting:GlobalPerMinute", 300);
        var authPerMinute = configuration.GetValue("RateLimiting:AuthPerMinute", 10);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                await ApiErrorWriter.WriteAsync(
                    context.HttpContext,
                    StatusCodes.Status429TooManyRequests,
                    "RATE_LIMITED",
                    "Trop de requêtes. Réessayez dans une minute.");
            };

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = globalPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));

            options.AddPolicy<string>(RateLimitPolicies.Auth, context =>
                RateLimitPartition.GetFixedWindowLimiter(ClientKey(context), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = authPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
        });
    }

    private static void AddCorsPolicy(IServiceCollection services, IConfiguration configuration)
    {
        var appOrigin = configuration["APP_ORIGIN"];

        services.AddCors(options => options.AddDefaultPolicy(policy =>
        {
            if (!string.IsNullOrWhiteSpace(appOrigin))
            {
                policy.WithOrigins(appOrigin)
                    .AllowCredentials()
                    .WithHeaders("content-type", CsrfProtectionMiddleware.HeaderName)
                    .WithMethods("GET", "POST", "PATCH", "DELETE", "OPTIONS");
            }
        }));
    }

    /// <summary>
    /// Derrière un reverse proxy, le client réel est dans X-Forwarded-For. Activé seulement par configuration
    /// (Proxy:TrustForwardedHeaders), car un client direct pourrait sinon usurper son adresse.
    /// </summary>
    private static void AddForwardedHeaders(IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue("Proxy:TrustForwardedHeaders", false))
        {
            return;
        }

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    private static void AddUseCases(IServiceCollection services)
    {
        services.AddScoped<RegisterWorkspaceUseCase>();
        services.AddScoped<SignInUseCase>();
        services.AddScoped<SignOutUseCase>();
        services.AddScoped<ResolveSessionUseCase>();
        services.AddScoped<GetProfileUseCase>();
        services.AddScoped<ListMembersUseCase>();
        services.AddScoped<CreateMemberUseCase>();
        services.AddScoped<ChangeMemberRoleUseCase>();

        services.AddScoped<CreateAssetUseCase>();
        services.AddScoped<UpdateAssetUseCase>();
        services.AddScoped<ArchiveAssetUseCase>();
        services.AddScoped<GetAssetUseCase>();
        services.AddScoped<ListAssetsUseCase>();

        services.AddScoped<LendAssetUseCase>();
        services.AddScoped<ReturnLoanUseCase>();
        services.AddScoped<ListLoansUseCase>();
        services.AddScoped<ListMyLoansUseCase>();

        services.AddScoped<CreateReservationUseCase>();
        services.AddScoped<CancelReservationUseCase>();
        services.AddScoped<ListReservationsUseCase>();
        services.AddScoped<ListMyReservationsUseCase>();

        services.AddScoped<ListNotificationsUseCase>();
        services.AddScoped<CountUnreadNotificationsUseCase>();
        services.AddScoped<MarkNotificationReadUseCase>();
        services.AddScoped<MarkAllNotificationsReadUseCase>();
        services.AddScoped<GenerateDueNotificationsUseCase>();

        services.AddScoped<GetAssetQrUseCase>();
    }

    private static string ClientKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
