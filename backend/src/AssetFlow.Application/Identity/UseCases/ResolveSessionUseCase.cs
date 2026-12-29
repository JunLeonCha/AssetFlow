using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Identity.Ports;

namespace AssetFlow.Application.Identity.UseCases;

/// <summary>Traduit un jeton de session en identité, ou renvoie null si la session est absente ou expirée.</summary>
public sealed class ResolveSessionUseCase(
    ISessionRepository sessions,
    IOrganizationRepository organizations,
    ISessionTokenService tokens,
    IClock clock)
{
    public async Task<CurrentUser?> ExecuteAsync(string sessionToken, CancellationToken cancellationToken)
    {
        var session = await sessions.FindByTokenHashAsync(tokens.Hash(sessionToken), cancellationToken);
        if (session is null || !session.IsActiveAt(clock.UtcNow))
        {
            return null;
        }

        var organization = await organizations.FindByUserIdAsync(session.UserId, cancellationToken);
        var membership = organization?.FindMembership(session.UserId);
        if (organization is null || membership is null)
        {
            return null;
        }

        return new CurrentUser(session.UserId, organization.Id, membership.Role);
    }
}
