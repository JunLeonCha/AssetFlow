namespace AssetFlow.Application.Identity.Dtos;

/// <summary>Résultat d'une ouverture de session. Le jeton part dans le cookie, jamais dans le corps JSON.</summary>
public sealed record SignInResult(string SessionToken, UserProfile Profile);
