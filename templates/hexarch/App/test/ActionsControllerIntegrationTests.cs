using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arbeidstilsynet.Common.TestExtensions.Snapshots;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.App.Test.Fixture;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Data;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.App;
using Arbeidstilsynet.HexagonalArchitectureTemplateDocker.Domain.Ports.App.Requests;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Arbeidstilsynet.HexagonalArchitectureTemplateDocker.App.Test;

[Collection("Application Fixture Collection")]
public class ActionsControllerIntegrationTests(ApplicationFixture fixture)
{
    private readonly HttpClient _client = fixture.CreateClient();

    private readonly SnapshotSettings _snapshotSettings = new SnapshotSettings().UseDirectory(
        "Snapshots"
    );

    private readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    [Fact]
    public async Task ActionsStartSak_Post_UpdatesStatus()
    {
        // Arrange
        var sak = await CreateSak(SakStatus.New);

        // Act
        var response = await _client.PostAsync(
            $"/actions/start-sak?sakId={sak.Id}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<Sak>(
            _options,
            TestContext.Current.CancellationToken
        );
        await Snapshot.Verify(result, _snapshotSettings);
    }

    [Fact]
    public async Task ActionsStartSak_PostWithNotExistingId_Returns404()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await _client.PostAsync(
            $"/actions/start-sak?sakId={nonExistentId}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-guid")]
    [InlineData("12345")]
    [InlineData("00000000-0000-0000-0000-00000000000G")] // Invalid character 'G'
    public async Task ActionsStartSak_PostWithInvalidId_Returns400(string invalidId)
    {
        // Act
        var response = await _client.PostAsync(
            $"/actions/start-sak?sakId={invalidId}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ActionsEndSak_Post_UpdatesStatus()
    {
        // Arrange
        var sak = await CreateSak(SakStatus.InProgress);

        // Act
        var response = await _client.PostAsync(
            $"/actions/end-sak?sakId={sak.Id}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<Sak>(
            _options,
            TestContext.Current.CancellationToken
        );
        await Snapshot.Verify(result, _snapshotSettings);
    }

    [Fact]
    public async Task ActionsEndSak_PostWithNotExistingId_Returns404()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await _client.PostAsync(
            $"/actions/end-sak?sakId={nonExistentId}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-guid")]
    [InlineData("12345")]
    [InlineData("00000000-0000-0000-0000-00000000000G")] // Invalid character 'G'
    public async Task ActionsEndSak_PostWithInvalidId_Returns400(string invalidId)
    {
        // Act
        var response = await _client.PostAsync(
            $"/actions/end-sak?sakId={invalidId}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ActionsArchiveSak_Post_UpdatesStatus()
    {
        // Arrange
        var sak = await CreateSak(SakStatus.Done);

        // Act
        var response = await _client.PostAsync(
            $"/actions/archive-sak?sakId={sak.Id}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<Sak>(
            _options,
            TestContext.Current.CancellationToken
        );
        await Snapshot.Verify(result, _snapshotSettings);
    }

    [Fact]
    public async Task ActionsArchiveSak_PostWithNotExistingId_Returns404()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await _client.PostAsync(
            $"/actions/archive-sak?sakId={nonExistentId}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-guid")]
    [InlineData("12345")]
    [InlineData("00000000-0000-0000-0000-00000000000G")] // Invalid character 'G'
    public async Task ActionsArchiveSak_PostWithInvalidId_Returns400(string invalidId)
    {
        // Act
        var response = await _client.PostAsync(
            $"/actions/archive-sak?sakId={invalidId}",
            null,
            TestContext.Current.CancellationToken
        );

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private async Task<Sak> CreateSak(SakStatus status)
    {
        if (status is not (SakStatus.New or SakStatus.InProgress or SakStatus.Done))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        using var scope = fixture.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISakService>();
        var sak = await service.CreateNewSak(
            new CreateSakDto { Organisasjonsnummer = "123456789" }
        );

        if (status is SakStatus.InProgress or SakStatus.Done)
        {
            sak = await service.StartSak(sak.Id);
        }

        if (status is SakStatus.Done)
        {
            sak = await service.EndSak(sak.Id);
        }

        return sak;
    }
}
