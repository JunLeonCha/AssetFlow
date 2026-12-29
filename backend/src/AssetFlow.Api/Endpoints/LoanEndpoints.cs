using System.Security.Claims;
using AssetFlow.Api.Auth;
using AssetFlow.Api.Contracts;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Lending.Dtos;
using AssetFlow.Application.Lending.UseCases;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AssetFlow.Api.Endpoints;

internal static class LoanEndpoints
{
    public static void MapLoanEndpoints(this RouteGroupBuilder api)
    {
        var loans = api.MapGroup("/loans").WithTags("Prêts");

        loans.MapGet("", async (
            string? status,
            Guid? assetId,
            Guid? borrowerId,
            int? page,
            int? pageSize,
            ClaimsPrincipal principal,
            ListLoansUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var filter = new LoanFilter(
                QueryParsing.ParseOptionalEnum<LoanStatusFilter>(status, "status") ?? LoanStatusFilter.All,
                assetId,
                borrowerId);

            var result = await useCase.ExecuteAsync(principal.GetCurrentUser(), filter, PageQuery.Create(page, pageSize), cancellationToken);
            return Results.Ok(result);
        })
        .WithName("ListLoans");

        loans.MapPost("", async (
            LendAssetRequest request,
            ClaimsPrincipal principal,
            LendAssetUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var loan = await useCase.ExecuteAsync(
                principal.GetCurrentUser(),
                new LendAssetUseCase.Command(request.AssetId, request.BorrowerId, request.DueAt, request.ReservationId),
                cancellationToken);

            return Results.Created($"/api/v1/loans/{loan.Id}", loan);
        })
        .WithName("LendAsset");

        loans.MapPost("/{loanId:guid}/return", async (
            Guid loanId,
            ClaimsPrincipal principal,
            ReturnLoanUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var loan = await useCase.ExecuteAsync(principal.GetCurrentUser(), loanId, cancellationToken);
            return Results.Ok(loan);
        })
        .WithName("ReturnLoan");

        api.MapGet("/me/loans", async (
            string? status,
            int? page,
            int? pageSize,
            ClaimsPrincipal principal,
            ListMyLoansUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var filter = QueryParsing.ParseOptionalEnum<LoanStatusFilter>(status, "status") ?? LoanStatusFilter.All;
            var result = await useCase.ExecuteAsync(principal.GetCurrentUser(), filter, PageQuery.Create(page, pageSize), cancellationToken);

            return Results.Ok(result);
        })
        .WithTags("Prêts")
        .WithName("ListMyLoans");
    }
}
