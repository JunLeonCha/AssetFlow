using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Common.Security;

/// <summary>
/// Identité de l'appelant, établie par la session côté API. Toutes les requêtes sont filtrées sur son espace.
/// </summary>
public sealed record CurrentUser(Guid UserId, Guid OrganizationId, Role Role);
