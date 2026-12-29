using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Settings;
using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Identity.Dtos;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.UseCases;

public sealed class SignInUseCase(
    IUserRepository users,
    IOrganizationRepository organizations,
    ISessionRepository sessions,
    IPasswordHasher passwordHasher,
    ISessionTokenService tokens,
    IUnitOfWork unitOfWork,
    IClock clock,
    SessionSettings settings)
{
    public sealed record Command(string Email, string Password);

    public async Task<SignInResult> ExecuteAsync(Command command, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(Email.Normalize(command.Email), cancellationToken);
        if (user is null)
        {
            passwordHasher.VerifyAgainstDummy(command.Password);
            throw InvalidCredentials();
        }

        if (!passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            throw InvalidCredentials();
        }

        var organization = await organizations.FindByUserIdAsync(user.Id, cancellationToken)
            ?? throw InvalidCredentials();
        var membership = organization.FindMembership(user.Id) ?? throw InvalidCredentials();

        var now = clock.UtcNow;
        var token = tokens.CreateToken();
        var session = new Session(Guid.CreateVersion7(), user.Id, tokens.Hash(token), now, now + settings.Lifetime);

        await unitOfWork.ExecuteAsync(async ct =>
        {
            await sessions.DeleteExpiredAsync(now, ct);
            await sessions.AddAsync(session, ct);
        }, cancellationToken);

        var profile = new UserProfile(
            user.Id,
            user.Email.Value,
            user.DisplayName.Value,
            membership.Role,
            organization.Id,
            organization.Name.Value);

        return new SignInResult(token, profile);
    }

    private static UnauthorizedException InvalidCredentials() =>
        new("INVALID_CREDENTIALS", "E-mail ou mot de passe incorrect.");
}
