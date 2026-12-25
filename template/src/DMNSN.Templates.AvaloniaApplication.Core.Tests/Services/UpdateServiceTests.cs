using DMNSN.Templates.AvaloniaApplication.Core.Models;
using DMNSN.Templates.AvaloniaApplication.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Velopack;

namespace DMNSN.Templates.AvaloniaApplication.Core.Tests.Services;

/// <summary>
/// Tests for <see cref="UpdateService"/>: which settings switch it on, and that it stays quiet
/// (no exception, no update) in a process Velopack did not install, which is what a test run is.
/// </summary>
public sealed class UpdateServiceTests
{
    /// <summary>A feed URL nothing listens on: port 9 (discard) of this machine.</summary>
    private const string UnreachableFeedUrl = "http://127.0.0.1:9/releases/{channel}";

    /// <summary>Builds the service under test with a logger that drops everything.</summary>
    /// <param name="settings">The update settings to run with.</param>
    /// <returns>The service.</returns>
    private static UpdateService CreateSut(UpdateSettings settings) =>
        new(NullLogger<UpdateService>.Instance, settings);

    /// <summary>With no source in the settings the service is off and reports version zero.</summary>
    /// <param name="url">A blank value for both source settings.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Is_inert_without_a_repo_url(string? url)
    {
        var service = CreateSut(new UpdateSettings { FeedUrl = url, GitHubRepoUrl = url });

        Assert.False(service.IsConfigured);
        Assert.Equal("0.0.0", service.CurrentVersion);
    }

    /// <summary>A check with no source finds nothing.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task CheckForUpdatesAsync_returns_null_when_unconfigured()
    {
        var service = CreateSut(new UpdateSettings());

        Assert.Null(await service.CheckForUpdatesAsync());
    }

    /// <summary>A GitHub repository URL alone switches the service on.</summary>
    [Fact]
    public void Is_configured_with_a_repo_url()
    {
        var service = CreateSut(new UpdateSettings { GitHubRepoUrl = "https://github.com/example/app" });

        Assert.True(service.IsConfigured);
    }

    /// <summary>A folder feed URL alone switches the service on.</summary>
    [Fact]
    public void IsConfigured_FeedUrlSet_ReturnsTrue()
    {
        var service = CreateSut(new UpdateSettings { FeedUrl = "https://example.com/releases/{channel}" });

        Assert.True(service.IsConfigured);
    }

    /// <summary>A channel without a source is not enough: there is nowhere to look.</summary>
    [Fact]
    public void IsConfigured_ChannelOnly_ReturnsFalse()
    {
        var service = CreateSut(new UpdateSettings { Channel = "beta" });

        Assert.False(service.IsConfigured);
    }

    /// <summary>
    /// A configured service in a process Velopack did not install skips the check: no update, no
    /// exception, whatever the source or channel.
    /// </summary>
    /// <param name="feedUrl">The folder feed URL, or null.</param>
    /// <param name="repoUrl">The GitHub repository URL, or null.</param>
    /// <param name="channel">The explicit channel, or null.</param>
    /// <returns>A task for the test runner.</returns>
    [Theory]
    [InlineData(UnreachableFeedUrl, null, null)]
    [InlineData(UnreachableFeedUrl, null, "beta")]
    [InlineData(null, "https://github.com/example/app", null)]
    public async Task CheckForUpdatesAsync_ConfiguredButNotInstalled_ReturnsNull(
        string? feedUrl,
        string? repoUrl,
        string? channel)
    {
        var service = CreateSut(new UpdateSettings
        {
            FeedUrl = feedUrl,
            GitHubRepoUrl = repoUrl,
            Channel = channel,
        });

        var update = await service.CheckForUpdatesAsync();

        Assert.Null(update);
    }

    /// <summary>A source URL that is not a URL must not take the app down either.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task CheckForUpdatesAsync_MalformedFeedUrl_ReturnsNull()
    {
        var service = CreateSut(new UpdateSettings { FeedUrl = "not a url" });

        var update = await service.CheckForUpdatesAsync();

        Assert.Null(update);
    }

    /// <summary>The version of a configured service outside an installed copy is zero, not an error.</summary>
    [Fact]
    public void CurrentVersion_ConfiguredButNotInstalled_ReturnsZeroVersion()
    {
        var service = CreateSut(new UpdateSettings { FeedUrl = UnreachableFeedUrl });

        Assert.Equal("0.0.0", service.CurrentVersion);
    }

    /// <summary>Applying an update with no source reports "not applied" instead of throwing.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task DownloadAndApplyAsync_Unconfigured_ReturnsFalse()
    {
        var service = CreateSut(new UpdateSettings());
        var update = new UpdateInfo(new VelopackAsset(), false);

        var applied = await service.DownloadAndApplyAsync(update);

        Assert.False(applied);
    }
}
