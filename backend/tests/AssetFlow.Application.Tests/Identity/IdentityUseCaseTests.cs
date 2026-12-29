using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Identity.UseCases;
using AssetFlow.Application.Tests.Support;
using AssetFlow.Domain.Identity;

namespace AssetFlow.Application.Tests.Identity;

public class IdentityUseCaseTests
{
    private const string Password = "mot-de-passe-long-2026";

    [Fact]
    public async Task Register_creates_a_workspace_with_an_admin_and_opens_a_session()
    {
        var world = new TestWorld();

        var result = await world.Register.ExecuteAsync(
            new RegisterWorkspaceUseCase.Command("Atelier Lumière", "Camille", "Camille@Atelier.test", Password),
            default);

        Assert.Equal("token-1", result.SessionToken);
        Assert.Equal("camille@atelier.test", result.Profile.Email);
        Assert.Equal(Role.Admin, result.Profile.Role);
        Assert.Equal("Atelier Lumière", result.Profile.OrganizationName);

        var current = await world.ResolveSession.ExecuteAsync(result.SessionToken, default);
        Assert.NotNull(current);
        Assert.Equal(result.Profile.OrganizationId, current.OrganizationId);
        Assert.Equal(Role.Admin, current.Role);
    }

    [Fact]
    public async Task Register_refuses_an_email_that_is_already_used()
    {
        var world = new TestWorld();
        await world.Register.ExecuteAsync(new("Atelier", "Camille", "camille@atelier.test", Password), default);

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            world.Register.ExecuteAsync(new("Autre", "Camille", "CAMILLE@atelier.test", Password), default));

        Assert.Equal("EMAIL_ALREADY_USED", exception.Code);
    }

    [Fact]
    public async Task Register_rejects_a_short_password_before_touching_the_store()
    {
        var world = new TestWorld();

        var exception = await Assert.ThrowsAsync<AssetFlow.Domain.Common.InvalidValueException>(() =>
            world.Register.ExecuteAsync(new("Atelier", "Camille", "camille@atelier.test", "court"), default));

        Assert.Equal("password", exception.Field);
        Assert.Empty(world.Store.Users);
    }

    [Fact]
    public async Task Sign_in_with_a_wrong_password_is_unauthorized()
    {
        var world = new TestWorld();
        await world.Register.ExecuteAsync(new("Atelier", "Camille", "camille@atelier.test", Password), default);

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            world.SignIn.ExecuteAsync(new("camille@atelier.test", "mauvais-mot-de-passe"), default));

        Assert.Equal("INVALID_CREDENTIALS", exception.Code);
    }

    [Fact]
    public async Task Unknown_email_gives_the_same_error_as_a_wrong_password()
    {
        var world = new TestWorld();

        var exception = await Assert.ThrowsAsync<UnauthorizedException>(() =>
            world.SignIn.ExecuteAsync(new("personne@nulle.part", Password), default));

        Assert.Equal("INVALID_CREDENTIALS", exception.Code);
    }

    [Fact]
    public async Task Sign_in_with_valid_credentials_returns_the_profile_and_a_new_session()
    {
        var world = new TestWorld();
        await world.Register.ExecuteAsync(new("Atelier", "Camille", "camille@atelier.test", Password), default);

        var result = await world.SignIn.ExecuteAsync(new("CAMILLE@atelier.test", Password), default);

        Assert.Equal(Role.Admin, result.Profile.Role);
        Assert.Equal(2, world.Store.Sessions.Count);
    }

    [Fact]
    public async Task An_expired_session_does_not_resolve()
    {
        var world = new TestWorld();
        var result = await world.Register.ExecuteAsync(new("Atelier", "Camille", "camille@atelier.test", Password), default);

        world.Clock.UtcNow = TestWorld.Start.AddHours(13);
        var current = await world.ResolveSession.ExecuteAsync(result.SessionToken, default);

        Assert.Null(current);
    }

    [Fact]
    public async Task Sign_out_ends_the_session_and_is_idempotent()
    {
        var world = new TestWorld();
        var result = await world.Register.ExecuteAsync(new("Atelier", "Camille", "camille@atelier.test", Password), default);

        await world.SignOut.ExecuteAsync(result.SessionToken, default);
        await world.SignOut.ExecuteAsync(result.SessionToken, default);

        Assert.Null(await world.ResolveSession.ExecuteAsync(result.SessionToken, default));
    }
}
