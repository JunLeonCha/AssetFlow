using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Common.Security;

public static class CurrentUserAuthorization
{
    /// <summary>Vérifie le rôle minimal requis. Lève <see cref="ForbiddenException"/> sinon.</summary>
    public static void RequireRole(this CurrentUser user, Role minimum)
    {
        if (!user.Role.IsAtLeast(minimum))
        {
            throw new ForbiddenException("Vous n'avez pas les droits nécessaires pour cette action.");
        }
    }
}
