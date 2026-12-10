using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Db.Model;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Extensions;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Db;

internal class SakRepository(SakDbContext dbContext, IMapper mapper, ILogger<SakRepository> logger)
    : Domain.Ports.Infrastructure.ISakRepository
{
    public async Task<Sak> CreateOrUpdateSak(Sak sak)
    {
        using var activity = Tracer.Source.StartActivity();
        var sakEntity = mapper.Map<SakEntity>(sak);
        var trackedEntity = dbContext
            .ChangeTracker.Entries<SakEntity>()
            .FirstOrDefault(entry => entry.Entity.Id == sak.Id);
        var updatedEntity = trackedEntity ?? await dbContext.Saker.AddAsync(sakEntity);

        if (trackedEntity is not null)
        {
            updatedEntity.CurrentValues.SetValues(sakEntity);
            updatedEntity.State = EntityState.Modified;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            updatedEntity.State = EntityState.Detached;
            throw new SakConcurrencyConflictException(sak.Id, exception);
        }
        await updatedEntity.ReloadAsync();
        await transaction.CommitAsync();

        return mapper.Map<Sak>(updatedEntity.Entity);
    }

    public async Task<Sak?> GetSak(Guid? id)
    {
        var entity = await dbContext.Saker.FindAsync(id);
        if (entity != null)
        {
            return mapper.Map<Sak>(entity);
        }

        logger.LogSakNotFound(id);
        return null;
    }

    public async Task<IEnumerable<Sak>> GetSaker()
    {
        return await dbContext.Saker.Select(b => mapper.Map<Sak>(b)).ToListAsync();
    }
}
