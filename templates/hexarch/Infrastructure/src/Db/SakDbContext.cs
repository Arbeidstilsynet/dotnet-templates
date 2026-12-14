using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Db.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Db;

internal class SakDbContext(DbContextOptions<SakDbContext> dbContextOption)
    : DbContext(dbContextOption),
        IUnitOfWork
{
    public DbSet<SakEntity> Saker { get; init; }

    async Task IUnitOfWork.SaveChanges(CancellationToken cancellationToken)
    {
        using var activity = Tracer.Source.StartActivity();
        await SaveChangesAsync(cancellationToken);
    }

    async Task<IUnitOfWorkTransaction> IUnitOfWork.BeginTransaction(
        CancellationToken cancellationToken
    )
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        return new UnitOfWorkTransaction(transaction);
    }

    private sealed class UnitOfWorkTransaction(IDbContextTransaction transaction)
        : IUnitOfWorkTransaction
    {
        public Task Commit(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
