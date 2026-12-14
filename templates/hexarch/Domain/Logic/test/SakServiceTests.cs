using Arbeidstilsynet.Common.TestExtensions.Snapshots;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Logic.DependencyInjection;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.App;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.App.Requests;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.Infrastructure;
using Bogus;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Logic.Test;

public class SakServiceTests
{
    private readonly SakService _sut; // System Under Test
    private readonly ISakRepository _sakRepositoryMock = Substitute.For<ISakRepository>();
    private readonly IUnitOfWork _unitOfWorkMock = Substitute.For<IUnitOfWork>();

    private const string SampleOrgNr = "123456789";

    private readonly DomainConfiguration _domainConfiguration = new() { SakDeadlineDays = 30 };

    private readonly SnapshotSettings _snapshotSettings = new SnapshotSettings().UseDirectory(
        "Snapshots"
    );

    public SakServiceTests()
    {
        _sut = new SakService(
            _sakRepositoryMock,
            _unitOfWorkMock,
            Options.Create(_domainConfiguration)
        );
    }

    [Fact]
    public async Task CreateNewSak_WhenCalledWithCreateSakDto_ReturnsCreatedSak()
    {
        //arrange
        _sakRepositoryMock
            .CreateOrUpdateSak(default!)
            .ReturnsForAnyArgs(callInfo => callInfo.Arg<Sak>());
        //act
        var result = await _sut.CreateNewSak(
            new CreateSakDto { Organisasjonsnummer = SampleOrgNr }
        );
        //assert
        await Snapshot.Verify(result, _snapshotSettings);
        await _unitOfWorkMock.Received(1).SaveChanges(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAllSaker_WhenCalled_ReturnsAllMockedSaker()
    {
        //arrange
        var mockedSakerResponse = new Faker<Sak>().Generate(10);
        _sakRepositoryMock.GetSaker().Returns(mockedSakerResponse);
        //act
        var result = await _sut.GetAllSaker();
        //assert
        result.ShouldBeEquivalentTo(mockedSakerResponse);
    }

    [Fact]
    public async Task GetSakById_WhenCalledWithExistingId_ReturnsMockedSak()
    {
        //arrange
        var testId = Guid.NewGuid();
        var mockedSakResponse = new Faker<Sak>().Generate() with { Id = testId };
        _sakRepositoryMock.GetSak(testId).Returns(mockedSakResponse);
        //act
        var result = await _sut.GetSakById(testId);
        //assert
        result.ShouldBeEquivalentTo(mockedSakResponse);
    }

    [Fact]
    public async Task GetSakById_WhenCalledWithNonExistingId_ThrowsAsync()
    {
        //arrange
        var testId = Guid.NewGuid();
        Sak? mockedSakResponse = null;
        _sakRepositoryMock.GetSak(testId).Returns(mockedSakResponse);
        //act
        var act = () => _sut.GetSakById(testId);
        //assert
        await act.ShouldThrowAsync<SakNotFoundException>();
    }

    [Fact]
    public async Task StartSak_WhenCalledWithExistingId_UpdatesSakAndReturnsMockedSak()
    {
        //arrange
        var testId = Guid.NewGuid();
        var mockedSakResponse = new Faker<Sak>().Generate() with
        {
            Id = testId,
            Status = SakStatus.New,
            LastUpdated = DateTime.UnixEpoch,
        };
        _sakRepositoryMock.GetSak(testId).Returns(mockedSakResponse);
        _sakRepositoryMock
            .CreateOrUpdateSak(default!)
            .ReturnsForAnyArgs(callInfo => callInfo.Arg<Sak>());
        //act
        var result = await _sut.StartSak(testId);
        //assert
        result.ShouldBeEquivalentTo(
            mockedSakResponse with
            {
                Status = SakStatus.InProgress,
                LastUpdated = result.LastUpdated,
            }
        );
        result.LastUpdated.ShouldBeGreaterThan(mockedSakResponse.LastUpdated);
        await _unitOfWorkMock.Received(1).SaveChanges(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartSak_WhenCalledWithNonExistingId_ThrowsAsync()
    {
        //arrange
        var testId = Guid.NewGuid();
        _sakRepositoryMock.GetSak(testId).Returns(default(Sak?));
        //act
        var act = () => _sut.StartSak(testId);
        //assert
        await act.ShouldThrowAsync<SakNotFoundException>();
    }

    [Theory]
    [InlineData(SakStatus.InProgress)]
    [InlineData(SakStatus.Archived)]
    [InlineData(SakStatus.Done)]
    public async Task StartSak_WhenCalledWithInvalidStatus_ThrowsAsync(SakStatus status)
    {
        //arrange
        var mockedSakResponse = new Faker<Sak>().Generate() with
        {
            Status = status,
        };
        var testId = Guid.NewGuid();
        _sakRepositoryMock.GetSak(testId).Returns(mockedSakResponse);
        //act
        var act = () => _sut.StartSak(testId);
        //assert
        await act.ShouldThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task EndSak_WhenCalledWithExistingId_UpdatesSakAndReturnsMockedSak()
    {
        //arrange
        var testId = Guid.NewGuid();
        var mockedSakResponse = new Faker<Sak>().Generate() with
        {
            Id = testId,
            Status = SakStatus.InProgress,
            LastUpdated = DateTime.UnixEpoch,
        };
        _sakRepositoryMock.GetSak(testId).Returns(mockedSakResponse);
        _sakRepositoryMock
            .CreateOrUpdateSak(default!)
            .ReturnsForAnyArgs(callInfo => callInfo.Arg<Sak>());
        //act
        var result = await _sut.EndSak(testId);
        //assert
        result.ShouldBeEquivalentTo(
            mockedSakResponse with
            {
                Status = SakStatus.Done,
                LastUpdated = result.LastUpdated,
            }
        );
        result.LastUpdated.ShouldBeGreaterThan(mockedSakResponse.LastUpdated);
    }

    [Fact]
    public async Task EndSak_WhenCalledWithNonExistingId_ThrowsAsync()
    {
        //arrange
        var testId = Guid.NewGuid();
        _sakRepositoryMock.GetSak(testId).Returns(default(Sak?));
        //act
        var act = () => _sut.EndSak(testId);
        //assert
        await act.ShouldThrowAsync<SakNotFoundException>();
    }

    [Theory]
    [InlineData(SakStatus.New)]
    [InlineData(SakStatus.Done)]
    [InlineData(SakStatus.Archived)]
    public async Task EndSak_WhenCalledWithInvalidStatus_ThrowsAsync(SakStatus status)
    {
        //arrange
        var mockedSakResponse = new Faker<Sak>().Generate() with
        {
            Status = status,
        };
        var testId = Guid.NewGuid();
        _sakRepositoryMock.GetSak(testId).Returns(mockedSakResponse);
        //act
        var act = () => _sut.EndSak(testId);
        //assert
        await act.ShouldThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task ArchiveSak_WhenCalledWithExistingId_UpdatesSakAndReturnsMockedSak()
    {
        //arrange
        var testId = Guid.NewGuid();
        var mockedSakResponse = new Faker<Sak>().Generate() with
        {
            Id = testId,
            Status = SakStatus.Done,
            LastUpdated = DateTime.UnixEpoch,
        };
        _sakRepositoryMock.GetSak(testId).Returns(mockedSakResponse);
        _sakRepositoryMock
            .CreateOrUpdateSak(default!)
            .ReturnsForAnyArgs(callInfo => callInfo.Arg<Sak>());
        //act
        var result = await _sut.ArchiveSak(testId);
        //assert
        result.ShouldBeEquivalentTo(
            mockedSakResponse with
            {
                Status = SakStatus.Archived,
                LastUpdated = result.LastUpdated,
            }
        );
        result.LastUpdated.ShouldBeGreaterThan(mockedSakResponse.LastUpdated);
    }

    [Fact]
    public async Task ArchiveSak_WhenCalledWithNonExistingId_ThrowsAsync()
    {
        //arrange
        var testId = Guid.NewGuid();
        _sakRepositoryMock.GetSak(testId).Returns(default(Sak?));
        //act
        var act = () => _sut.ArchiveSak(testId);
        //assert
        await act.ShouldThrowAsync<SakNotFoundException>();
    }

    [Theory]
    [InlineData(SakStatus.New)]
    [InlineData(SakStatus.InProgress)]
    [InlineData(SakStatus.Archived)]
    public async Task ArchiveSak_WhenCalledWithInvalidStatus_ThrowsAsync(SakStatus status)
    {
        //arrange
        var mockedSakResponse = new Faker<Sak>().Generate() with
        {
            Status = status,
        };
        var testId = Guid.NewGuid();
        _sakRepositoryMock.GetSak(testId).Returns(mockedSakResponse);
        //act
        var act = () => _sut.ArchiveSak(testId);
        //assert
        await act.ShouldThrowAsync<InvalidOperationException>();
    }
}
