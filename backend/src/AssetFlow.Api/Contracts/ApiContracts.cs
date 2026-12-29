using AssetFlow.Domain.Identity;

namespace AssetFlow.Api.Contracts;

// Corps des requêtes HTTP. Ce sont des contrats publics, distincts des commandes de l'application.
// Les champs nullables de rôle sont vérifiés par les endpoints pour renvoyer une erreur de validation claire.

public sealed record RegisterRequest(string WorkspaceName, string DisplayName, string Email, string Password);

public sealed record SignInRequest(string Email, string Password);

public sealed record CreateAssetRequest(string InventoryCode, string Name, string? Category, string? SerialNumber);

/// <summary>Mise à jour partielle : un champ absent reste inchangé ; une chaîne vide efface la catégorie ou le numéro de série.</summary>
public sealed record UpdateAssetRequest(string? InventoryCode, string? Name, string? Category, string? SerialNumber);

/// <summary>Prêt d'un actif. <c>ReservationId</c> désigne la réservation honorée par ce prêt, le cas échéant.</summary>
public sealed record LendAssetRequest(Guid AssetId, Guid BorrowerId, DateTimeOffset? DueAt, Guid? ReservationId = null);

public sealed record CreateMemberRequest(string Email, string DisplayName, string Password, Role? Role);

public sealed record ChangeMemberRoleRequest(Role? Role);
