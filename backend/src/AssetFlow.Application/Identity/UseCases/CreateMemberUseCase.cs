using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Ports;
using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Identity.Dtos;
using AssetFlow.Application.Identity.Ports;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Identity.UseCases;

/// <summary>Crée un compte collaborateur dans l'espace de l'administrateur, avec un mot de passe initial.</summary>
public sealed class CreateMemberUseCase(
    IUserRepository users,
    IOrganizationRepository organizations,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public sealed record Command(string Email, string DisplayName, string Password, Role Role);

    public async Task<MemberDto> ExecuteAsync(CurrentUser currentUser, Command command, CancellationToken cancellationToken)
    {
        currentUser.RequireRole(Role.Admin);

        var email = Email.Create(command.Email);
        var displayName = DisplayName.Create(command.DisplayName);
        PasswordPolicy.Ensure(command.Password);

        if (await users.FindByEmailAsync(email.Value, cancellationToken) is not null)
        {
            throw new ConflictException("EMAIL_ALREADY_USED", "Cette adresse e-mail est déjà utilisée.");
        }

        var organization = await organizations.FindByIdAsync(currentUser.OrganizationId, cancellationToken)
            ?? throw new NotFoundException("Espace introuvable.");

        var now = clock.UtcNow;
        var userId = Guid.CreateVersion7();
        var user = new User(userId, email, displayName, passwordHasher.Hash(command.Password), now);
        organization.AddMember(userId, command.Role, now);

        await unitOfWork.ExecuteAsync(async ct => await users.AddAsync(user, ct), cancellationToken);

        return new MemberDto(userId, email.Value, displayName.Value, command.Role, now);
    }
}
