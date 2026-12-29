using Microsoft.Extensions.Options;

namespace AssetFlow.Infrastructure.Security;

/// <summary>Paramètres de session, liés à la section <c>Session</c> de la configuration.</summary>
public sealed class AuthSessionOptions
{
    public const string SectionName = "Session";

    /// <summary>Secret HMAC des jetons. Fourni par <c>SESSION_SECRET</c>, jamais versionné.</summary>
    public string Secret { get; set; } = string.Empty;

    public TimeSpan Lifetime { get; set; } = TimeSpan.FromHours(12);

    /// <summary>Le cookie n'est transmis qu'en HTTPS. Désactivé uniquement en développement local.</summary>
    public bool SecureCookie { get; set; } = true;
}

internal sealed class AuthSessionOptionsValidator : IValidateOptions<AuthSessionOptions>
{
    private const int MinSecretLength = 32;

    public ValidateOptionsResult Validate(string? name, AuthSessionOptions options)
    {
        var failures = new List<string>();

        if (options.Secret.Length < MinSecretLength)
        {
            failures.Add($"Session:Secret (SESSION_SECRET) doit contenir au moins {MinSecretLength} caractères.");
        }

        if (options.Lifetime < TimeSpan.FromMinutes(5) || options.Lifetime > TimeSpan.FromDays(7))
        {
            failures.Add("Session:Lifetime doit être compris entre 5 minutes et 7 jours.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
