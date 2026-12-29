using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Settings;
using AssetFlow.Application.Identity.Dtos;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.UseCases;

/// <summary>Crée un espace de travail avec son premier administrateur, puis ouvre sa session.</summary>
public sealed class RegisterWorkspaceUseCase(
    IUserRepository users,
    IOrganizationRepository organizations,
    ISessionRepository sessions,
    IPasswordHasher passwordHasher,
    ISessionTokenService tokens,
    IUnitOfWork unitOfWork,
    IClock clock,
    SessionSettings settings)
{
    public sealed record Command(string WorkspaceName, string DisplayName, string Email, string Password);

    public async Task<SignInResult> ExecuteAsync(Command command, CancellationToken cancellationToken)
    {
        var workspaceName = WorkspaceName.Create(command.WorkspaceName);
        var displayName = DisplayName.Create(command.DisplayName);
        var email = Email.Create(command.Email);
        PasswordPolicy.Ensure(command.Password);

        if (await users.FindByEmailAsync(email.Value, cancellationToken) is not null)
        {
            throw new ConflictException("EMAIL_ALREADY_USED", "Cette adresse e-mail est déjà utilisée.");
        }

        var now = clock.UtcNow;
        var organizationId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();

        var organization = new Organization(organizationId, workspaceName, now);
        organization.AddMember(userId, Role.Admin, now);
        var user = new User(userId, email, displayName, passwordHasher.Hash(command.Password), now);

        var token = tokens.CreateToken();
        var session = new Session(Guid.CreateVersion7(), userId, tokens.Hash(token), now, now + settings.Lifetime);

        await unitOfWork.ExecuteAsync(async ct =>
        {
            await users.AddAsync(user, ct);
            await organizations.AddAsync(organization, ct);
            await sessions.AddAsync(session, ct);
        }, cancellationToken);

        var profile = new UserProfile(
            userId,
            email.Value,
            displayName.Value,
            Role.Admin,
            organizationId,
            workspaceName.Value);

        return new SignInResult(token, profile);
    }
}
