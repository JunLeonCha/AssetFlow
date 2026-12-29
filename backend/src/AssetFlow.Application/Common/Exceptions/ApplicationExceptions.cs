namespace AssetFlow.Application.Common.Exceptions;

/// <summary>Ressource absente ou hors de l'espace de l'appelant. Aucun détail n'est révélé (HTTP 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Rôle insuffisant pour l'action demandée (HTTP 403).</summary>
public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>Identifiants ou session invalides (HTTP 401).</summary>
public sealed class UnauthorizedException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Conflit d'unicité ou état incompatible, détecté dans l'application ou par la base (HTTP 409).</summary>
public sealed class ConflictException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
