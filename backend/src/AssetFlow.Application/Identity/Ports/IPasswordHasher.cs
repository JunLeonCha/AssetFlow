namespace AssetFlow.Application.Identity.Ports;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);

    /// <summary>
    /// Effectue une vérification factice au même coût qu'une vraie vérification, pour qu'un compte absent
    /// ne se devine pas au temps de réponse.
    /// </summary>
    void VerifyAgainstDummy(string password);
}
