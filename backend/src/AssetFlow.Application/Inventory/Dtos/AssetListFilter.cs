using AssetFlow.Domain.Inventory;

namespace AssetFlow.Application.Inventory.Dtos;

/// <summary>
/// Filtres du catalogue. La recherche libre couvre le nom, la catégorie, le code d'inventaire
/// et le nom du détenteur actuel.
/// </summary>
public sealed record AssetListFilter(string? Search, AssetStatus? Status, string? Category);
