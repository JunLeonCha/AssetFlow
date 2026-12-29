using System.Security.Claims;
using AssetFlow.Api.Auth;
using AssetFlow.Api.Contracts;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Reservations.Dtos;
using AssetFlow.Application.Reservations.UseCases;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AssetFlow.Api.Endpoints;

internal static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/reservations").WithTags("Réservations");

        group.MapGet("", async (
            string? status,
            Guid? assetId,
            Guid? borrowerId,
            int? page,
            int? pageSize,
            ClaimsPrincipal principal,
            ListReservationsUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var filter = new ReservationFilter(
                QueryParsing.ParseOptionalEnum<ReservationStatusFilter>(status, "status") ?? ReservationStatusFilter.All,
                assetId,
                borrowerId);

            var result = await useCase.ExecuteAsync(principal.GetCurrentUser(), filter, PageQuery.Create(page, pageSize), cancellationToken);
            return Results.Ok(result);
        })
        .WithName("ListReservations");

        group.MapPost("", async (
            CreateReservationRequest request,
            ClaimsPrincipal principal,
            CreateReservationUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var reservation = await useCase.ExecuteAsync(
                principal.GetCurrentUser(),
                new CreateReservationUseCase.Command(request.AssetId, request.BorrowerId, request.StartsOn, request.EndsOn),
                cancellationToken);

            return Results.Created($"/api/v1/reservations/{reservation.Id}", reservation);
        })
        .WithName("CreateReservation");

        group.MapPost("/{reservationId:guid}/cancel", async (
            Guid reservationId,
            ClaimsPrincipal principal,
            CancelReservationUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var reservation = await useCase.ExecuteAsync(principal.GetCurrentUser(), reservationId, cancellationToken);
            return Results.Ok(reservation);
        })
        .WithName("CancelReservation");

        api.MapGet("/me/reservations", async (
            string? status,
            int? page,
            int? pageSize,
            ClaimsPrincipal principal,
            ListMyReservationsUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var filter = QueryParsing.ParseOptionalEnum<ReservationStatusFilter>(status, "status") ?? ReservationStatusFilter.All;
            var result = await useCase.ExecuteAsync(principal.GetCurrentUser(), filter, PageQuery.Create(page, pageSize), cancellationToken);
            return Results.Ok(result);
        })
        .WithTags("Réservations")
        .WithName("ListMyReservations");
    }
}
