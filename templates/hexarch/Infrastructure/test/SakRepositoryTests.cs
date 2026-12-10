using Arbeidstilsynet.Common.TestExtensions.Snapshots;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Test.Fixtures;
using Shouldly;
using Xunit.Microsoft.DependencyInjection.Abstracts;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Infrastructure.Test;

public class SakRepositoryTests : TestBed<InfrastructureAdapterTestFixture>
{
    private readonly ISakRepository _sut; // System Under Test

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
    }

    [Fact]
    public async Task CreateOrUpdateSak_WhenCalled_PersistsSakEntityAsync()
    {
        // arrange
        var newSak = TestData.CreateSakFaker(1).Generate() with
        {
            Organisasjonsnummer = SampleOrgNr,
        };

        // act
        var createdSak = await _sut.CreateOrUpdateSak(newSak);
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
        // act
        var updatedSak = await _sut.CreateOrUpdateSak(
            createdSak with
            {
                Status = SakStatus.InProgress,
            }
        );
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
}
