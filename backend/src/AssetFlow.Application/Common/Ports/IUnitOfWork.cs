namespace AssetFlow.Application.Common.Ports;

/// <summary>
/// Exécute un travail dans une transaction. Les modifications suivies sont enregistrées puis validées,
/// ou annulées si le travail lève une exception.
/// </summary>
public interface IUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken);

    Task ExecuteAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken);
}
