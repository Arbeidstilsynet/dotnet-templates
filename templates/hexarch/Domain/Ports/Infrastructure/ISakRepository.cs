using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;

public interface ISakRepository
{
    /// <summary>
    /// Stages creation of a Sak, or an update of one previously loaded through this repository instance.
    /// Changes are persisted by <see cref="IUnitOfWork.SaveChanges"/>.
    /// </summary>
    public Task<Sak> CreateOrUpdateSak(Sak sak);
    public Task<Sak?> GetSak(Guid? id);
    public Task<IEnumerable<Sak>> GetSaker();
}
