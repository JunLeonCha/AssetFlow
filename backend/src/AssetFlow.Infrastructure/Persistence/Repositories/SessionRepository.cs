using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Repositories;

internal sealed class SessionRepository(AppDbContext db) : ISessionRepository
{
    public Task<Session?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.Sessions.FirstOrDefaultAsync(session => session.TokenHash == tokenHash, cancellationToken);

    public async Task AddAsync(Session session, CancellationToken cancellationToken)
    {
        await db.Sessions.AddAsync(session, cancellationToken);
    }

    public async Task DeleteByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        await db.Sessions
            .Where(session => session.TokenHash == tokenHash)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await db.Sessions
            .Where(session => session.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
