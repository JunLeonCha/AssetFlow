using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Identity.Dtos;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.UseCases;

public sealed class ChangeMemberRoleUseCase(
    IOrganizationRepository organizations,
    IMemberQueries members,
    IUnitOfWork unitOfWork)
{
    public async Task<MemberDto> ExecuteAsync(
        CurrentUser currentUser,
        Guid userId,
        Role newRole,
        CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Admin);

        await unitOfWork.ExecuteAsync(async ct =>
        {
            // Le verrou sérialise les changements de rôle : deux rétrogradations simultanées
            // ne peuvent pas supprimer ensemble le dernier administrateur.
            var organization = await organizations.GetForUpdateAsync(currentUser.OrganizationId, ct)
                ?? throw new NotFoundException("Espace introuvable.");

            if (organization.FindMembership(userId) is null)
            {
                throw new NotFoundException("Collaborateur introuvable.");
            }

            organization.ChangeMemberRole(userId, newRole);
        }, cancellationToken);

        return await members.FindAsync(currentUser.OrganizationId, userId, cancellationToken)
            ?? throw new NotFoundException("Collaborateur introuvable.");
    }
}
