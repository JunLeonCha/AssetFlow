using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Identity.Dtos;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.UseCases;

/// <summary>Liste les collaborateurs de l'espace. Les gestionnaires en ont besoin pour choisir un emprunteur.</summary>
public sealed class ListMembersUseCase(IMemberQueries members)
{
    public async Task<PagedResult<MemberDto>> ExecuteAsync(
        CurrentUser currentUser,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Manager);

        return await members.ListAsync(currentUser.OrganizationId, page, cancellationToken);
    }
}
