using System.Security.Claims;
using AssetFlow.Api.Auth;
using AssetFlow.Api.Contracts;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Notifications.UseCases;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AssetFlow.Api.Endpoints;

/// <summary>Notifications de l'utilisateur connecté. Aucun endpoint ne permet de lire celles d'un autre.</summary>
internal static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/me/notifications").WithTags("Notifications");

        group.MapGet("", async (
            bool? unread,
            int? page,
            int? pageSize,
            ClaimsPrincipal principal,
            ListNotificationsUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var result = await useCase.ExecuteAsync(
                principal.GetCurrentUser(),
                unread ?? false,
                PageQuery.Create(page, pageSize),
                cancellationToken);

            return Results.Ok(result);
        })
        .WithName("ListNotifications");

        group.MapGet("/unread-count", async (
            ClaimsPrincipal principal,
            CountUnreadNotificationsUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var count = await useCase.ExecuteAsync(principal.GetCurrentUser(), cancellationToken);
            return Results.Ok(new UnreadCountResponse(count));
        })
        .WithName("CountUnreadNotifications");

        group.MapPost("/{notificationId:guid}/read", async (
            Guid notificationId,
            ClaimsPrincipal principal,
            MarkNotificationReadUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            await useCase.ExecuteAsync(principal.GetCurrentUser(), notificationId, cancellationToken);
            return Results.NoContent();
        })
        .WithName("MarkNotificationRead");

        group.MapPost("/read-all", async (
            ClaimsPrincipal principal,
            MarkAllNotificationsReadUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            await useCase.ExecuteAsync(principal.GetCurrentUser(), cancellationToken);
            return Results.NoContent();
        })
        .WithName("MarkAllNotificationsRead");
    }
}
