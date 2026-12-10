using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;

public interface ISakRepository
{
    public Task<Sak> CreateOrUpdateSak(Sak sak);
    public Task<Sak?> GetSak(Guid? id);
    public Task<IEnumerable<Sak>> GetSaker();
}
