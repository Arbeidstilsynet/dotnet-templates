namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;

/// <summary>
/// Coordinates persistence of changes staged through repositories within the current scope.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persists all changes staged through repositories.
    /// </summary>
    public Task SaveChanges(CancellationToken cancellationToken = default);

    /// <summary>
    /// Begins a transaction. It is rolled back when disposed without being committed.
    /// </summary>
    public Task<IUnitOfWorkTransaction> BeginTransaction(
        CancellationToken cancellationToken = default
    );
}

/// <summary>
/// A transaction started by <see cref="IUnitOfWork.BeginTransaction"/>.
/// </summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    public Task Commit(CancellationToken cancellationToken = default);
}
