using Arbeidstilsynet.Common.TestExtensions.Snapshots;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Test.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit.Microsoft.DependencyInjection.Abstracts;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Test;

public class SakRepositoryTests : TestBed<InfrastructureAdapterTestFixture>
{
    private readonly ISakRepository _sut; // System Under Test
    private readonly IUnitOfWork _unitOfWork;

    private static readonly string SampleOrgNr = "123456789";

    private readonly SnapshotSettings _snapshotSettings = new SnapshotSettings().UseDirectory(
        "Snapshots"
    );

    public SakRepositoryTests(
        ITestOutputHelper testOutputHelper,
        InfrastructureAdapterTestFixture infrastractureAdapterTestFixture
    )
        : base(testOutputHelper, infrastractureAdapterTestFixture)
    {
        _sut = infrastractureAdapterTestFixture.GetService<ISakRepository>(testOutputHelper)!;
        _unitOfWork = infrastractureAdapterTestFixture.GetService<IUnitOfWork>(testOutputHelper)!;
    }

    [Fact]
    public async Task CreateOrUpdateSak_WhenCalled_PersistsSakEntityAsync()
    {
        // arrange
        var fakeSak = TestData.CreateSakFaker(1).Generate();
        var newSak = fakeSak with
        {
            Organisasjonsnummer = SampleOrgNr,
            LastUpdated = fakeSak.CreatedAt,
        };

        // act
        var createdSak = await _sut.CreateOrUpdateSak(newSak);
        await _unitOfWork.SaveChanges(TestContext.Current.CancellationToken);
        // assert
        var result = await _sut.GetSak(createdSak.Id);
        await Snapshot.Verify(result, _snapshotSettings);
    }

    [Fact]
    public async Task CreateOrUpdateSak_WhenCalledWithUpdatedStatus_PersistsSakEntityAsync()
    {
        // arrange
        var createdSak = TestData.CreateSakFaker(2).Generate() with
        {
            Organisasjonsnummer = SampleOrgNr,
        };
        await _sut.CreateOrUpdateSak(createdSak);
        await _unitOfWork.SaveChanges(TestContext.Current.CancellationToken);
        // act
        var updatedSak = await _sut.CreateOrUpdateSak(
            createdSak with
            {
                Status = SakStatus.InProgress,
            }
        );
        await _unitOfWork.SaveChanges(TestContext.Current.CancellationToken);
        // assert
        await Snapshot.Verify(updatedSak, _snapshotSettings);
    }

    [Fact]
    public async Task GetSaker_WhenCalled_ReturnsAllSaker()
    {
        // arrange
        var seed = _fixture.SeededEntities;
        // act
        var allSaker = await _sut.GetSaker();
        // assert
        seed.Select(sak => sak.Id).ToList().ShouldBeSubsetOf([.. allSaker.Select(sak => sak.Id)]);
    }

    [Fact]
    public async Task CreateOrUpdateSak_WhenCalled_PersistsDomainTimestampsAsync()
    {
        // arrange
        var sak = TestData.CreateSakFaker().Generate() with
        {
            Id = Guid.NewGuid(),
            Status = SakStatus.New,
            CreatedAt = DateTime.UnixEpoch,
            LastUpdated = DateTime.UnixEpoch.AddSeconds(1),
        };

        // act
        var created = await _sut.CreateOrUpdateSak(sak);
        await _unitOfWork.SaveChanges(TestContext.Current.CancellationToken);
        var updated = await _sut.CreateOrUpdateSak(
            created with
            {
                Status = SakStatus.InProgress,
                LastUpdated = DateTime.UnixEpoch.AddSeconds(2),
            }
        );
        await _unitOfWork.SaveChanges(TestContext.Current.CancellationToken);
        // assert
        created.CreatedAt.ShouldBe(sak.CreatedAt);
        created.LastUpdated.ShouldBe(sak.LastUpdated);
        updated.CreatedAt.ShouldBe(sak.CreatedAt);
        updated.LastUpdated.ShouldBe(DateTime.UnixEpoch.AddSeconds(2));
    }

    [Fact]
    public async Task SaveChanges_WhenSakWasChangedConcurrently_ThrowsDbUpdateConcurrencyExceptionAsync()
    {
        // arrange
        var sakId = _fixture.SeededEntities[0].Id;
        var serviceProvider = _fixture.GetServiceProvider(_testOutputHelper);
        using var firstScope = serviceProvider.CreateScope();
        using var secondScope = serviceProvider.CreateScope();
        var firstRepository = firstScope.ServiceProvider.GetRequiredService<ISakRepository>();
        var secondRepository = secondScope.ServiceProvider.GetRequiredService<ISakRepository>();
        var firstSak = (await firstRepository.GetSak(sakId))!;
        var secondSak = (await secondRepository.GetSak(sakId))!;
        await firstRepository.CreateOrUpdateSak(firstSak with { Status = SakStatus.Archived });
        await firstScope
            .ServiceProvider.GetRequiredService<IUnitOfWork>()
            .SaveChanges(TestContext.Current.CancellationToken);
        await secondRepository.CreateOrUpdateSak(secondSak with { Status = SakStatus.Done });
        // act
        var act = () =>
            secondScope
                .ServiceProvider.GetRequiredService<IUnitOfWork>()
                .SaveChanges(TestContext.Current.CancellationToken);
        // assert
        await act.ShouldThrowAsync<DbUpdateConcurrencyException>();
    }
}
