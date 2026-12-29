using System.Security.Claims;
using System.Text.Encodings.Web;
using AssetFlow.Api.Http;
using AssetFlow.Application.Identity.UseCases;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AssetFlow.Api.Auth;

/// <summary>Authentification par cookie de session serveur. Le cookie seul ne donne aucun droit : la session est résolue en base.</summary>
public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    ResolveSessionUseCase resolveSession)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    public const string SchemeName = "Session";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(SessionCookie.Name, out var token) || string.IsNullOrEmpty(token))
        {
            return AuthenticateResult.NoResult();
        }

        var currentUser = await resolveSession.ExecuteAsync(token, Context.RequestAborted);
        if (currentUser is null)
        {
            return AuthenticateResult.Fail("Session absente, expirée ou invalide.");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, currentUser.UserId.ToString()),
                new Claim(SessionClaims.OrganizationId, currentUser.OrganizationId.ToString()),
                new Claim(ClaimTypes.Role, currentUser.Role.ToString()),
            ],
            SchemeName);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ApiErrorWriter.WriteAsync(Context, StatusCodes.Status401Unauthorized, "UNAUTHENTICATED", "Authentification requise.");

    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        ApiErrorWriter.WriteAsync(Context, StatusCodes.Status403Forbidden, "FORBIDDEN", "Accès refusé.");
}
