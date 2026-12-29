using AssetFlow.Application.Identity.Ports;

namespace AssetFlow.Application.Identity.UseCases;

/// <summary>Ferme la session. L'opération est idempotente : un jeton inconnu ne provoque pas d'erreur.</summary>
public sealed class SignOutUseCase(ISessionRepository sessions, ISessionTokenService tokens)
{
    public async Task ExecuteAsync(string? sessionToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(sessionToken))
        {
            return;
        }

        await sessions.DeleteByTokenHashAsync(tokens.Hash(sessionToken), cancellationToken);
    }
}
