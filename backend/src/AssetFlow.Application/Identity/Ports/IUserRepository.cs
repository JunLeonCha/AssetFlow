using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.Ports;

public interface IUserRepository
{
    Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <param name="normalizedEmail">Adresse déjà normalisée par <see cref="Email.Normalize"/>.</param>
    Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task AddAsync(User user, CancellationToken cancellationToken);
}
