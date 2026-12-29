using System.Security.Claims;
using AssetFlow.Api.Auth;
using AssetFlow.Api.Contracts;
using AssetFlow.Application.Common.Paging;
using AssetFlow.Application.Inventory.Dtos;
using AssetFlow.Application.Inventory.UseCases;
using AssetFlow.Domain.Inventory;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AssetFlow.Api.Endpoints;

internal static class AssetEndpoints
{
    public static void MapAssetEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/assets").WithTags("Inventaire");

        group.MapGet("", async (
            string? search,
            string? status,
            string? category,
            int? page,
            int? pageSize,
            ClaimsPrincipal principal,
            ListAssetsUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var filter = new AssetListFilter(search, QueryParsing.ParseOptionalEnum<AssetStatus>(status, "status"), category);
            var result = await useCase.ExecuteAsync(
                principal.GetCurrentUser(),
                filter,
                PageQuery.Create(page, pageSize),
                cancellationToken);

            return Results.Ok(result);
        })
        .WithName("ListAssets");

        group.MapPost("", async (
            CreateAssetRequest request,
            ClaimsPrincipal principal,
            CreateAssetUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var asset = await useCase.ExecuteAsync(
                principal.GetCurrentUser(),
                new CreateAssetUseCase.Command(request.InventoryCode, request.Name, request.Category, request.SerialNumber),
                cancellationToken);

            return Results.Created($"/api/v1/assets/{asset.Id}", asset);
        })
        .WithName("CreateAsset");

        group.MapGet("/{assetId:guid}", async (
            Guid assetId,
            ClaimsPrincipal principal,
            GetAssetUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var asset = await useCase.ExecuteAsync(principal.GetCurrentUser(), assetId, cancellationToken);
            return Results.Ok(asset);
        })
        .WithName("GetAsset");

        group.MapPatch("/{assetId:guid}", async (
            Guid assetId,
            UpdateAssetRequest request,
            ClaimsPrincipal principal,
            UpdateAssetUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var asset = await useCase.ExecuteAsync(
                principal.GetCurrentUser(),
                assetId,
                new UpdateAssetUseCase.Command(request.InventoryCode, request.Name, request.Category, request.SerialNumber),
                cancellationToken);

            return Results.Ok(asset);
        })
        .WithName("UpdateAsset");

        group.MapPost("/{assetId:guid}/archive", async (
            Guid assetId,
            ClaimsPrincipal principal,
            ArchiveAssetUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var asset = await useCase.ExecuteAsync(principal.GetCurrentUser(), assetId, cancellationToken);
            return Results.Ok(asset);
        })
        .WithName("ArchiveAsset");

        // Image SVG du QR code pointant vers la fiche de l'actif (étiquette imprimable, V2).
        group.MapGet("/{assetId:guid}/qr.svg", async (
            Guid assetId,
            ClaimsPrincipal principal,
            GetAssetQrUseCase useCase,
            CancellationToken cancellationToken) =>
        {
            var svg = await useCase.ExecuteAsync(principal.GetCurrentUser(), assetId, cancellationToken);
            return Results.Content(svg, "image/svg+xml; charset=utf-8");
        })
        .WithName("GetAssetQrCode");
    }
}
