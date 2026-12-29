using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Settings;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Application.Inventory.Ports;
using AssetFlow.Application.Lending.Ports;
using AssetFlow.Application.Notifications.Ports;
using AssetFlow.Application.Reservations.Ports;
using AssetFlow.Infrastructure.Qr;
using AssetFlow.Infrastructure.Persistence;
using AssetFlow.Infrastructure.Persistence.Queries;
using AssetFlow.Infrastructure.Persistence.Repositories;
using AssetFlow.Infrastructure.Persistence.Seeding;
using AssetFlow.Infrastructure.Security;
using AssetFlow.Infrastructure.Time;
using EFCore.NamingConventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AssetFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // La chaîne de connexion est lue à la création du DbContext, et non ici : à ce stade, toutes les sources
        // de configuration (y compris celles d'un hébergement de test) ne sont pas forcément encore chargées.
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider.GetRequiredService<IConfiguration>().GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("La chaîne de connexion ConnectionStrings:Default est absente.");
            }

            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();
        });

        services.AddOptions<AuthSessionOptions>()
            .Bind(configuration.GetSection(AuthSessionOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<AuthSessionOptions>, AuthSessionOptionsValidator>();
        services.AddSingleton(sp => new SessionSettings(sp.GetRequiredService<IOptions<AuthSessionOptions>>().Value.Lifetime));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ISessionTokenService, SessionTokenService>();

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IMemberQueries, MemberQueries>();
        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<IAssetQueries, AssetQueries>();
        services.AddScoped<ILoanRepository, LoanRepository>();
        services.AddScoped<ILoanQueries, LoanQueries>();
        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<IReservationQueries, ReservationQueries>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationQueries, NotificationQueries>();
        services.AddScoped<IDueNotificationSource, DueNotificationSource>();
        services.AddSingleton<IQrCodeRenderer, QrCodeSvgRenderer>();

        services.AddScoped<DemoDataSeeder>();

        return services;
    }
}
