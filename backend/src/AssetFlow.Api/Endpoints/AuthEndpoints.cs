using System.Security.Claims;
using AssetFlow.Api.Auth;
using AssetFlow.Api.Contracts;
using AssetFlow.Api.Http;
using AssetFlow.Application.Common.Settings;
using AssetFlow.Application.Identity.UseCases;
using AssetFlow.Infrastructure.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace AssetFlow.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/auth").WithTags("Authentification");

        group.MapPost("/register", async (
            RegisterRequest request,
            RegisterWorkspaceUseCase useCase,
            SessionSettings settings,
            IOptions<AuthSessionOptions> sessionOptions,
            HttpContext http,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(
                new RegisterWorkspaceUseCase.Command(request.WorkspaceName, request.DisplayName, request.Email, request.Password),
                cancellationToken);

            SessionCookie.Issue(http, result.SessionToken, DateTimeOffset.UtcNow + settings.Lifetime, sessionOptions.Value.SecureCookie);
            return Results.Created("/api/v1/auth/me", result.Profile);
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth)
        .WithName("Register");

        group.MapPost("/login", async (
            SignInRequest request,
            SignInUseCase useCase,
            SessionSettings settings,
            IOptions<AuthSessionOptions> sessionOptions,
            HttpContext http,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(new SignInUseCase.Command(request.Email, request.Password), cancellationToken);

            SessionCookie.Issue(http, result.SessionToken, DateTimeOffset.UtcNow + settings.Lifetime, sessionOptions.Value.SecureCookie);
            return Results.Ok(result.Profile);
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitPolicies.Auth)
        .WithName("SignIn");

        group.MapPost("/logout", async (
            SignOutUseCase useCase,
            IOptions<AuthSessionOptions> sessionOptions,
            HttpContext http,
            CancellationToken cancellationToken) =>
        {
            await useCase.ExecuteAsync(http.Request.Cookies[SessionCookie.Name], cancellationToken);

            SessionCookie.Clear(http, sessionOptions.Value.SecureCookie);
            return Results.NoContent();
        })
        .AllowAnonymous()
        .WithName("SignOut");

        group.MapGet("/me", async (
            ClaimsPrincipal principal,
            GetProfileUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var profile = await useCase.ExecuteAsync(principal.GetCurrentUser(), cancellationToken);
            return Results.Ok(profile);
        })
        .WithName("GetCurrentProfile");
    }
}
