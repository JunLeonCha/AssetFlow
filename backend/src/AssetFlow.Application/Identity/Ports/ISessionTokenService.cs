namespace AssetFlow.Application.Identity.Ports;

public interface ISessionTokenService
{
    /// <summary>Crée un jeton opaque aléatoire, remis au navigateur dans le cookie de session.</summary>
    string CreateToken();

    /// <summary>Empreinte stockée en base. Le jeton clair n'est jamais persisté.</summary>
    string Hash(string token);
}
