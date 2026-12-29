using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;

namespace AssetFlow.Application.Tests.Support;

/// <summary>État partagé des fakes : une mémoire simple, sans transaction réelle.</summary>
public sealed class FakeStore
{
    public Dictionary<Guid, User> Users { get; } = new();

    public Dictionary<Guid, Organization> Organizations { get; } = new();

    public List<Session> Sessions { get; } = [];

    public Dictionary<Guid, Asset> Assets { get; } = new();

    public Dictionary<Guid, Loan> Loans { get; } = new();

    public Dictionary<Guid, AssetFlow.Domain.Reservations.Reservation> Reservations { get; } = new();

    public List<AssetFlow.Domain.Notifications.Notification> Notifications { get; } = [];

    public Organization? OrganizationOfUser(Guid userId) =>
        Organizations.Values.FirstOrDefault(organization => organization.FindMembership(userId) is not null);
}

public sealed class FakeClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = now;
}

/// <summary>Exécute le travail sans annulation : les use cases valident toujours avant d'écrire.</summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    public Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken) =>
        work(cancellationToken);

    public Task ExecuteAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken) =>
        work(cancellationToken);
}

public sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hash:{password}";

    public bool Verify(string password, string passwordHash) => passwordHash == Hash(password);

    public void VerifyAgainstDummy(string password)
    {
    }
}

public sealed class FakeSessionTokens : ISessionTokenService
{
    private int _counter;

    public string CreateToken() => $"token-{Interlocked.Increment(ref _counter)}";

    public string Hash(string token) => $"sha:{token}";
}
