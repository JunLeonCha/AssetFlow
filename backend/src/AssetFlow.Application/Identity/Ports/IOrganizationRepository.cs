using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.Ports;

public interface IOrganizationRepository
{
    /// <summary>Charge l'espace avec ses appartenances, suivi pour enregistrer les modifications.</summary>
    Task<Organization?> FindByIdAsync(Guid organizationId, CancellationToken cancellationToken);

    /// <summary>Charge l'espace auquel appartient l'utilisateur, avec ses appartenances.</summary>
    Task<Organization?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Charge l'espace avec un verrou de ligne (SELECT ... FOR UPDATE). Doit être appelé dans une transaction.
    /// </summary>
    Task<Organization?> GetForUpdateAsync(Guid organizationId, CancellationToken cancellationToken);

    Task AddAsync(Organization organization, CancellationToken cancellationToken);
}
