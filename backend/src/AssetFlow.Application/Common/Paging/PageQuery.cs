using AssetFlow.Domain.Common;

namespace AssetFlow.Application.Common.Paging;

/// <summary>Pagination à décalage : page à partir de 1, taille entre 1 et 100.</summary>
public sealed record PageQuery(int Page, int PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxPage = 100_000;

    public static PageQuery Create(int? page, int? pageSize)
    {
        var resolvedPage = page ?? 1;
        var resolvedSize = pageSize ?? DefaultPageSize;

        if (resolvedPage is < 1 or > MaxPage)
        {
            throw new InvalidValueException("page", $"Le numéro de page doit être compris entre 1 et {MaxPage}.");
        }

        if (resolvedSize is < 1 or > MaxPageSize)
        {
            throw new InvalidValueException("pageSize", $"La taille de page doit être comprise entre 1 et {MaxPageSize}.");
        }

        return new PageQuery(resolvedPage, resolvedSize);
    }

    public int Skip => (Page - 1) * PageSize;
}
