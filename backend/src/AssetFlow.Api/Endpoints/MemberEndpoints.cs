using System.Security.Claims;
using AssetFlow.Api.Auth;
using AssetFlow.Api.Contracts;
using AssetFlow.Application.Common.Exceptions;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Identity.UseCases;
using AssetFlow.Domain.Common;
using AssetFlow.Domain.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AssetFlow.Api.Endpoints;

internal static class MemberEndpoints
{
    public static void MapMemberEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/members").WithTags("Collaborateurs");

        group.MapGet("", async (
            int? page,
            int? pageSize,
            ClaimsPrincipal principal,
            ListMembersUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(principal.GetCurrentUser(), PageQuery.Create(page, pageSize), cancellationToken);
            return Results.Ok(result);
        })
        .WithName("ListMembers");

        group.MapPost("", async (
            CreateMemberRequest request,
            ClaimsPrincipal principal,
            CreateMemberUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var role = request.Role ?? throw new InvalidValueException("role", "Le rôle est obligatoire.");

            var member = await useCase.ExecuteAsync(
                principal.GetCurrentUser(),
                new CreateMemberUseCase.Command(request.Email, request.DisplayName, request.Password, role),
                cancellationToken);

            return Results.Json(member, statusCode: StatusCodes.Status201Created);
        })
        .WithName("CreateMember");

        group.MapPatch("/{userId:guid}", async (
            Guid userId,
            ChangeMemberRoleRequest request,
            ClaimsPrincipal principal,
            ChangeMemberRoleUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var role = request.Role ?? throw new InvalidValueException("role", "Le rôle est obligatoire.");

            var member = await useCase.ExecuteAsync(principal.GetCurrentUser(), userId, role, cancellationToken);
            return Results.Ok(member);
        })
        .WithName("ChangeMemberRole");
    }
}
