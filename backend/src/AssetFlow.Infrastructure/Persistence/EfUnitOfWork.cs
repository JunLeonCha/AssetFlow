using AssetFlow.Application.Common.Ports;
using Microsoft.EntityFrameworkCore;

namespace AssetFlow.Infrastructure.Persistence;

/// <summary>
/// Transaction EF Core. Le travail s'exécute, les modifications suivies sont enregistrées puis la transaction est validée.
/// Toute exception annule la transaction ; les violations de contraintes sont traduites en erreurs applicatives.
/// </summary>
internal sealed class EfUnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var result = await work(cancellationToken);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    public async Task ExecuteAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken) =>
        await ExecuteAsync<bool>(async ct =>
        {
            await work(ct);
            return true;
        }, cancellationToken);

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            var translated = PersistenceErrorTranslator.Translate(exception);
            if (translated is null)
            {
                throw;
            }

            throw translated;
        }
    }
}
