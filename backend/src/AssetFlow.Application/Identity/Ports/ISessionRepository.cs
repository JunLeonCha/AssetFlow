using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.Ports;

public interface ISessionRepository
{
    Task<Session?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task AddAsync(Session session, CancellationToken cancellationToken);

    Task DeleteByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
