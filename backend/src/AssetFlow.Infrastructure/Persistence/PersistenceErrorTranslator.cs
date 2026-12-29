using AssetFlow.Application.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AssetFlow.Infrastructure.Persistence;

/// <summary>
/// Traduit les erreurs PostgreSQL en erreurs applicatives. L'index unique partiel et les contraintes d'unicité
/// sont le filet de sécurité final des invariants : ils renvoient HTTP 409 au lieu d'une erreur 500.
/// </summary>
internal static class PersistenceErrorTranslator
{
    /// <summary>Renvoie l'erreur applicative correspondante, ou null si l'erreur n'est pas connue.</summary>
    public static Exception? Translate(DbUpdateException exception)
    {
        if (exception.InnerException is not PostgresException postgres)
        {
            return null;
        }

        return postgres.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => TranslateUniqueViolation(postgres.ConstraintName),
            // 23P01 : contrainte d'exclusion des réservations qui se chevauchent (RES-02), filet final après le verrou.
            "23P01" => new ConflictException("RESERVATION_CONFLICT", "Cet actif est déjà réservé sur cette période."),
            PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected => new ConflictException(
                "CONCURRENT_UPDATE",
                "La ressource a été modifiée simultanément. Réessayez l'opération."),
            _ => null,
        };
    }

    private static Exception TranslateUniqueViolation(string? constraintName) => constraintName switch
    {
        "ux_assets_organization_inventory_code" => new ConflictException(
            "INVENTORY_CODE_TAKEN",
            "Ce code d'inventaire existe déjà dans l'espace."),
        "one_open_loan_per_asset" => new ConflictException("ASSET_ALREADY_LOANED", "Cet actif est déjà prêté."),
        "ux_users_email" => new ConflictException("EMAIL_ALREADY_USED", "Cette adresse e-mail est déjà utilisée."),
        _ => new ConflictException("CONFLICT", "Cette opération est en conflit avec l'état actuel des données."),
    };
}
