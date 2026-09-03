using DMNSN.Templates.AvaloniaApplication.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace DMNSN.Templates.AvaloniaApplication.Core.Tests.Services;

public sealed class UpdateServiceTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Is_inert_without_a_repo_url(string? url)
    {
        var service = new UpdateService(NullLogger<UpdateService>.Instance, url);

        Assert.False(service.IsConfigured);
        Assert.Equal("0.0.0", service.CurrentVersion);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_returns_null_when_unconfigured()
    {
        var service = new UpdateService(NullLogger<UpdateService>.Instance, gitHubRepoUrl: null);

        Assert.Null(await service.CheckForUpdatesAsync());
    }

    [Fact]
    public void Is_configured_with_a_repo_url()
    {
        var service = new UpdateService(
            NullLogger<UpdateService>.Instance, "https://github.com/example/app");

        Assert.True(service.IsConfigured);
    }
}
