using System.Net;
using AssetFlow.Api.Tests.Support;
using AssetFlow.Domain.Lending;
using AssetFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AssetFlow.Api.Tests;

[Collection(PostgresCollection.Name)]
public class AuthAndTenancyIntegrationTests(PostgresFixture postgres) : ApiIntegrationTestBase(postgres)
{
    [Fact]
    public async Task Register_opens_a_session_for_the_new_administrator()
    {
        var client = NewClient();

        var response = await client.PostAsync("/api/v1/auth/register", new
        {
            workspaceName = "Atelier Lumière",
            displayName = "Camille",
            email = UniqueEmail("camille"),
            password = Password,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var profile = (await response.Content.ReadFromJsonAsync<ProfileResponse>())!;
        Assert.Equal("ADMIN", profile.Role);
        Assert.Equal("Atelier Lumière", profile.OrganizationName);
        Assert.NotNull(client.Cookie);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Requests_without_a_session_are_unauthorized_with_the_error_envelope()
    {
        var response = await NewClient().GetAsync("/api/v1/assets");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var error = await ReadErrorAsync(response);
        Assert.Equal("UNAUTHENTICATED", error.Code);
        Assert.False(string.IsNullOrEmpty(error.RequestId));
    }

    [Fact]
    public async Task A_wrong_password_and_an_unknown_email_get_the_same_neutral_message()
    {
        var email = UniqueEmail("alice");
        (await NewClient().PostAsync("/api/v1/auth/register", new
        {
            workspaceName = "Atelier",
            displayName = "Alice",
            email,
            password = Password,
        })).EnsureSuccessStatusCode();

        var wrongPassword = await NewClient().PostAsync("/api/v1/auth/login", new { email, password = "mauvais-mot-de-passe" });
        var wrongPasswordError = await ReadErrorAsync(wrongPassword);
        var unknownEmail = await NewClient().PostAsync("/api/v1/auth/login", new { email = UniqueEmail("nobody"), password = Password });
        var unknownEmailError = await ReadErrorAsync(unknownEmail);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal("INVALID_CREDENTIALS", wrongPasswordError.Code);
        Assert.Equal(wrongPasswordError.Message, unknownEmailError.Message);
    }

    [Fact]
    public async Task Logout_ends_the_session_even_if_the_old_cookie_is_replayed()
    {
        var client = NewClient();
        (await client.PostAsync("/api/v1/auth/register", new
        {
            workspaceName = "Atelier",
            displayName = "Alice",
            email = UniqueEmail("alice"),
            password = Password,
        })).EnsureSuccessStatusCode();
        var staleCookie = client.Cookie!;

        var logout = await client.PostAsync("/api/v1/auth/logout");
        using var replay = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        replay.Headers.Add("Cookie", staleCookie);
        var replayed = await Factory.CreateClient().SendAsync(replay);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Null(client.Cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, replayed.StatusCode);
    }

    [Fact]
    public async Task Unsafe_requests_without_the_csrf_header_are_forbidden()
    {
        var response = await NewClient().SendAsync(
            HttpMethod.Post,
            "/api/v1/auth/login",
            new { email = "x@y.test", password = Password },
            withCsrfHeader: false);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("CSRF_HEADER_MISSING", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task Responses_carry_security_headers_and_a_request_id()
    {
        var response = await NewClient().GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(response.Headers.Contains("X-Request-Id"));
    }

    [Fact]
    public async Task The_readiness_probe_reports_the_database_as_reachable()
    {
        var response = await NewClient().GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Assets_of_another_workspace_are_not_found()  // 404 hors tenant, pas de fuite
    {
        var mine = await CreateWorkspaceAsync("Mon atelier");
        var theirs = await CreateWorkspaceAsync("Autre atelier");
        var foreign = await CreateAssetAsync(theirs.Manager, "PC-9999");

        var read = await mine.Manager.GetAsync($"/api/v1/assets/{foreign.Id}");
        var lend = await mine.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = foreign.Id,
            borrowerId = mine.MemberId,
            dueAt = (DateTimeOffset?)null,
        });

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal("NOT_FOUND", (await ReadErrorAsync(read)).Code);
        Assert.Equal(HttpStatusCode.NotFound, lend.StatusCode);
    }

    [Fact]
    public async Task Loans_of_another_workspace_never_appear_in_the_list()  // CA-04
    {
        var mine = await CreateWorkspaceAsync("Mon atelier");
        var theirs = await CreateWorkspaceAsync("Autre atelier");
        var foreign = await CreateAssetAsync(theirs.Manager, "PC-9999");
        await theirs.Manager.PostAsync("/api/v1/loans", new
        {
            assetId = foreign.Id,
            borrowerId = theirs.MemberId,
            dueAt = (DateTimeOffset?)null,
        });

        var list = await mine.Manager.GetAsync("/api/v1/loans");

        Assert.Equal(0, (await list.Content.ReadFromJsonAsync<PageResponse<LoanResponse>>())!.Total);
    }

    [Fact]
    public async Task Only_an_admin_creates_accounts_and_an_email_can_only_be_used_once()
    {
        var workspace = await CreateWorkspaceAsync();
        var email = UniqueEmail("nouveau");
        var body = new { email, displayName = "Nouveau", password = Password, role = "MEMBER" };

        var forbidden = await workspace.Manager.PostAsync("/api/v1/members", body);
        var created = await workspace.Admin.PostAsync("/api/v1/members", body);
        var duplicate = await workspace.Admin.PostAsync("/api/v1/members", body);

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("EMAIL_ALREADY_USED", (await ReadErrorAsync(duplicate)).Code);
    }

    [Fact]
    public async Task Members_are_listed_with_their_names_and_roles_and_a_role_can_be_changed()
    {
        var workspace = await CreateWorkspaceAsync();

        var list = await workspace.Manager.GetAsync("/api/v1/members?page=1&pageSize=2");
        var page = (await list.Content.ReadFromJsonAsync<PageResponse<MemberResponse>>())!;
        var promoted = await workspace.Admin.PatchAsync($"/api/v1/members/{workspace.MemberId}", new { role = "MANAGER" });
        var refreshed = (await promoted.Content.ReadFromJsonAsync<MemberResponse>())!;

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.Total);
        Assert.All(page.Items, member => Assert.False(string.IsNullOrEmpty(member.DisplayName)));
        Assert.Equal(HttpStatusCode.OK, promoted.StatusCode);
        Assert.Equal("MANAGER", refreshed.Role);
        Assert.Equal("Member Test", refreshed.DisplayName);
    }

    [Fact]
    public async Task Collaborators_cannot_list_members()
    {
        var workspace = await CreateWorkspaceAsync();

        var response = await workspace.Member.GetAsync("/api/v1/members");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task The_last_administrator_cannot_be_demoted()  // LAST_ADMIN_REQUIRED
    {
        var workspace = await CreateWorkspaceAsync();
        var me = (await (await workspace.Admin.GetAsync("/api/v1/auth/me")).Content.ReadFromJsonAsync<ProfileResponse>())!;

        var response = await workspace.Admin.PatchAsync($"/api/v1/members/{me.Id}", new { role = "MANAGER" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("LAST_ADMIN_REQUIRED", (await ReadErrorAsync(response)).Code);
    }

    [Fact]
    public async Task A_database_check_refuses_a_loan_for_a_borrower_of_another_workspace()  // clé composite
    {
        var mine = await CreateWorkspaceAsync("Mon atelier");
        var theirs = await CreateWorkspaceAsync("Autre atelier");
        var asset = await CreateAssetAsync(mine.Manager, "PC-0001");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Loans.Add(Loan.Start(
            Guid.NewGuid(),
            mine.OrganizationId,
            asset.Id,
            theirs.MemberId,
            mine.ManagerId,
            dueAt: null,
            DateTimeOffset.UtcNow));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal("23503", Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }
}
