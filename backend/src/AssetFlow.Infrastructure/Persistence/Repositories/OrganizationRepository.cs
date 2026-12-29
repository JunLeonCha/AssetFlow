using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence.Repositories;

internal sealed class OrganizationRepository(AppDbContext db) : IOrganizationRepository
{
    public Task<Organization?> FindByIdAsync(Guid organizationId, CancellationToken cancellationToken) =>
        db.Organizations
            .Include(organization => organization.Memberships)
            .FirstOrDefaultAsync(organization => organization.Id == organizationId, cancellationToken);

    public Task<Organization?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        db.Organizations
            .Include(organization => organization.Memberships)
            .FirstOrDefaultAsync(
                organization => organization.Memberships.Any(membership => membership.UserId == userId),
                cancellationToken);

    public async Task<Organization?> GetForUpdateAsync(Guid organizationId, CancellationToken cancellationToken)
    {
        var organization = await db.Organizations
            .FromSqlInterpolated($"SELECT * FROM organizations WHERE id = {organizationId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

        if (organization is not null)
        {
            // Charge les appartenances dans le même contexte : EF complète la collection de l'espace.
            await db.Memberships
                .Where(membership => membership.OrganizationId == organizationId)
                .LoadAsync(cancellationToken);
        }

        return organization;
    }

    public async Task AddAsync(Organization organization, CancellationToken cancellationToken)
    {
        await db.Organizations.AddAsync(organization, cancellationToken);
    }
}
