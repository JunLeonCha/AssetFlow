namespace AssetFlow.Domain.Common;

/// <summary>Erreur levée lorsqu'une règle du domaine n'est pas respectée.</summary>
public abstract class DomainException(string code, string message) : Exception(message)
{
    /// <summary>Code stable exposé par l'API, par exemple <c>ASSET_ARCHIVED</c>.</summary>
    public string Code { get; } = code;
}

/// <summary>Valeur saisie invalide : erreur de validation rattachée à un champ (HTTP 400).</summary>
public sealed class InvalidValueException(string field, string message)
    : DomainException("VALIDATION_ERROR", message)
{
    /// <summary>Nom du champ, en camelCase comme dans le JSON de l'API.</summary>
    public string Field { get; } = field;
}

/// <summary>Règle métier violée par l'état courant des données (HTTP 409).</summary>
public sealed class BusinessRuleViolationException(string code, string message)
    : DomainException(code, message);
