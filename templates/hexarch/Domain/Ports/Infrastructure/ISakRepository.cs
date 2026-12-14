using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;

public interface ISakRepository
{
    /// <summary>
    /// Creates a Sak or updates one previously loaded through this repository instance.
    /// </summary>
    public Task<Sak> CreateOrUpdateSak(Sak sak);
    public Task<Sak?> GetSak(Guid? id);
    public Task<IEnumerable<Sak>> GetSaker();
}
