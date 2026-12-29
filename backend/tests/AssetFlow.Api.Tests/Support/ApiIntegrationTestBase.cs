using System.Net.Http.Json;
using AssetFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssetFlow.Api.Tests.Support;

/// <summary>
/// Base des tests d'intégration : une base PostgreSQL migrée par classe de test, et des helpers pour créer
/// un espace de travail complet (administrateur, gestionnaire, collaborateur) via l'API elle-même.
/// </summary>
[Collection(PostgresCollection.Name)]
public abstract class ApiIntegrationTestBase(PostgresFixture postgres) : IAsyncLifetime
{
    protected const string Password = "mot-de-passe-de-test-2026";

    private string _databaseName = string.Empty;

    protected AssetFlowApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var database = await postgres.CreateDatabaseAsync();
        _databaseName = database.DatabaseName;
        Factory = new AssetFlowApiFactory(database.ConnectionString);

        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        Factory.Dispose();
        await postgres.DropDatabaseAsync(_databaseName);
    }

    protected TestApi NewClient() => new(Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        HandleCookies = false,
        AllowAutoRedirect = false,
    }));

    /// <summary>Crée un espace : l'administrateur s'inscrit, puis crée un gestionnaire et un collaborateur.</summary>
    protected async Task<Workspace> CreateWorkspaceAsync(string workspaceName = "Atelier de test")
    {
        var admin = NewClient();
        var registration = await admin.PostAsync("/api/v1/auth/register", new
        {
            workspaceName,
            displayName = "Admin Test",
            email = UniqueEmail("admin"),
            password = Password,
        });
        registration.EnsureSuccessStatusCode();

        var profile = (await registration.Content.ReadFromJsonAsync<ProfileResponse>())!;
        var (managerId, manager) = await CreateMemberAsync(admin, "MANAGER", "Manager Test");
        var (memberId, member) = await CreateMemberAsync(admin, "MEMBER", "Member Test");

        return new Workspace(profile.OrganizationId, admin, managerId, manager, memberId, member);
    }

    protected async Task<(Guid UserId, TestApi Client)> CreateMemberAsync(TestApi admin, string role, string displayName)
    {
        var email = UniqueEmail(role.ToLowerInvariant());
        var created = await admin.PostAsync("/api/v1/members", new { email, displayName, password = Password, role });
        created.EnsureSuccessStatusCode();
        var member = (await created.Content.ReadFromJsonAsync<MemberResponse>())!;

        var client = NewClient();
        var login = await client.PostAsync("/api/v1/auth/login", new { email, password = Password });
        login.EnsureSuccessStatusCode();

        return (member.UserId, client);
    }

    protected static string UniqueEmail(string label) => $"{label}-{Guid.NewGuid():N}@test.local";

    protected async Task<AssetResponse> CreateAssetAsync(TestApi manager, string inventoryCode, string name = "Ordinateur")
    {
        var response = await manager.PostAsync("/api/v1/assets", new
        {
            inventoryCode,
            name,
            category = "Informatique",
            serialNumber = (string?)null,
        });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<AssetResponse>())!;
    }

    protected async Task<AssetResponse> GetAssetAsync(TestApi client, Guid assetId)
    {
        var response = await client.GetAsync($"/api/v1/assets/{assetId}");
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<AssetResponse>())!;
    }

    protected static async Task<ErrorBody> ReadErrorAsync(HttpResponseMessage response)
    {
        var envelope = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        return envelope!.Error;
    }
}

/// <summary>Un espace de test et les clients HTTP authentifiés de ses membres.</summary>
public sealed record Workspace(
    Guid OrganizationId,
    TestApi Admin,
    Guid ManagerId,
    TestApi Manager,
    Guid MemberId,
    TestApi Member);
