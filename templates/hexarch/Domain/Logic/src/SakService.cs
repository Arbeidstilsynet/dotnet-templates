using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Logic.DependencyInjection;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.App;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.App.Requests;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;
using Microsoft.Extensions.Options;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Logic;

internal class SakService(
    ISakRepository sakRepository,
    IUnitOfWork unitOfWork,
    IOptions<DomainConfiguration> domainConfig
) : ISakService
{
    public async Task<Sak> CreateNewSak(CreateSakDto sakDto)
    {
        using var activity = Tracer.Source.StartActivity();

        var createdAt = DateTime.UtcNow;
        var deadline = createdAt + TimeSpan.FromDays(domainConfig.Value.SakDeadlineDays);

        var sak = new Sak
        {
            Id = Guid.NewGuid(),
            CreatedAt = createdAt,
            LastUpdated = createdAt,
            Organisasjonsnummer = sakDto.Organisasjonsnummer,
            Status = SakStatus.New,
            Deadline = deadline,
        };

        var createdSak = await sakRepository.CreateOrUpdateSak(sak);
        await unitOfWork.SaveChanges();
        return createdSak;
    }

    public async Task<IEnumerable<Sak>> GetAllSaker()
    {
        return await sakRepository.GetSaker();
    }

    private async Task<Sak> UpdateSakStatus(Guid sakId, SakStatus status)
    {
        var sak = await sakRepository.GetSak(sakId) ?? throw new SakNotFoundException(sakId);
        switch (status)
        {
            case SakStatus.InProgress when sak.Status != SakStatus.New:
                throw new InvalidOperationException(
                    $"Cannot transition Sak with ID {sakId} from status {sak.Status} to {status}"
                );
            case SakStatus.Done when sak.Status != SakStatus.InProgress:
                throw new InvalidOperationException(
                    $"Cannot transition Sak with ID {sakId} from status {sak.Status} to {status}"
                );
            case SakStatus.Archived when sak.Status != SakStatus.Done:
                throw new InvalidOperationException(
                    $"Cannot transition Sak with ID {sakId} from status {sak.Status} to {status}"
                );
            case SakStatus.New:
                throw new InvalidOperationException(
                    $"Cannot transition Sak with ID {sakId} from status {sak.Status} to {status}"
                );
        }
        var updatedSak = sak with { Status = status, LastUpdated = DateTime.UtcNow };
        var result = await sakRepository.CreateOrUpdateSak(updatedSak);
        await unitOfWork.SaveChanges();
        return result;
    }

    public async Task<Sak> ArchiveSak(Guid sakId)
    {
        return await UpdateSakStatus(sakId, SakStatus.Archived);
    }

    public async Task<Sak> EndSak(Guid sakId)
    {
        return await UpdateSakStatus(sakId, SakStatus.Done);
    }

    public async Task<Sak> StartSak(Guid sakId)
    {
        return await UpdateSakStatus(sakId, SakStatus.InProgress);
    }

    public async Task<Sak> GetSakById(Guid sakId)
    {
        return await sakRepository.GetSak(sakId) ?? throw new SakNotFoundException(sakId);
    }
}
