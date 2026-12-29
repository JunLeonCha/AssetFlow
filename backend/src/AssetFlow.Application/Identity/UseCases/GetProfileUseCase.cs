using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Identity.Dtos;
using AssetFlow.Application.Identity.Ports;

namespace AssetFlow.Application.Identity.UseCases;

public sealed class GetProfileUseCase(IUserRepository users, IOrganizationRepository organizations)
{
    public async Task<UserProfile> ExecuteAsync(CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new NotFoundException("Compte introuvable.");
        var organization = await organizations.FindByIdAsync(currentUser.OrganizationId, cancellationToken)
            ?? throw new NotFoundException("Espace introuvable.");

        return new UserProfile(
            user.Id,
            user.Email.Value,
            user.DisplayName.Value,
            currentUser.Role,
            organization.Id,
            organization.Name.Value);
    }
}
