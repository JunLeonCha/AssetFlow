using System.Security.Cryptography;
using System.Text;
using AssetFlow.Application.Identity.Ports;
using Microsoft.Extensions.Options;

namespace AssetFlow.Infrastructure.Security;

/// <summary>
/// Jetons de session opaques de 256 bits. Seul leur HMAC-SHA256, calculé avec <c>SESSION_SECRET</c>, est stocké :
/// une fuite de la base ne suffit pas à rejouer une session.
/// </summary>
internal sealed class SessionTokenService(IOptions<AuthSessionOptions> options) : ISessionTokenService
{
    private const int TokenSizeInBytes = 32;

    private readonly byte[] _key = Encoding.UTF8.GetBytes(options.Value.Secret);

    public string CreateToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenSizeInBytes)).ToLowerInvariant();

    public string Hash(string token)
    {
        using var hmac = new HMACSHA256(_key);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}
