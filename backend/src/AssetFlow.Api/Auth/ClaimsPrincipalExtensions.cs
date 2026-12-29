using System.Security.Claims;
using AssetFlow.Application.Common.Security;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Api.Auth;

public static class SessionClaims
{
    public const string OrganizationId = "assetflow:organization_id";
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>Reconstitue l'identité d'appel à partir des claims posés par <see cref="SessionAuthenticationHandler"/>.</summary>
    public static CurrentUser GetCurrentUser(this ClaimsPrincipal principal)
    {
        var userId = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var organizationId = Guid.Parse(principal.FindFirstValue(SessionClaims.OrganizationId)!);
        var role = Enum.Parse<Role>(principal.FindFirstValue(ClaimTypes.Role)!);

        return new CurrentUser(userId, organizationId, role);
    }
}
