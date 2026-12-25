using DMNSN.Templates.AvaloniaApplication.Core.Services;
using NSubstitute;
using Velopack;
using Velopack.Logging;

namespace DMNSN.Templates.AvaloniaApplication.Core.Tests.Services;

/// <summary>
/// Tests for <see cref="ChannelFeedSource"/>: how the folder URL of a channel is built, and that a
/// download cannot start before a feed was read.
/// </summary>
public sealed class ChannelFeedSourceTests
{
    /// <summary>The channel takes the placeholder's place, and a trailing slash is dropped.</summary>
    /// <param name="feedUrl">The configured folder URL.</param>
    /// <param name="channel">The channel being checked.</param>
    /// <param name="expected">The URL the feed is read from.</param>
    [Theory]
    [InlineData("https://example.com/releases/{channel}", "beta", "https://example.com/releases/beta")]
    [InlineData("https://example.com/releases/{channel}/", "win", "https://example.com/releases/win")]
    [InlineData("https://example.com/{CHANNEL}/feed", "beta", "https://example.com/beta/feed")]
    [InlineData("https://example.com/releases/{channel}", " beta ", "https://example.com/releases/beta")]
    public void ResolveUrl_PlaceholderAndChannel_ReplacesPlaceholder(
        string feedUrl,
        string channel,
        string expected)
    {
        var url = ChannelFeedSource.ResolveUrl(feedUrl, channel);

        Assert.Equal(expected, url);
    }

    /// <summary>A URL without the placeholder is one folder for every channel.</summary>
    [Fact]
    public void ResolveUrl_NoPlaceholder_ReturnsUrlUnchanged()
    {
        var url = ChannelFeedSource.ResolveUrl("https://example.com/feed", "beta");

        Assert.Equal("https://example.com/feed", url);
    }

    /// <summary>Without a channel the operating system's default channel is used.</summary>
    /// <param name="channel">A missing channel.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolveUrl_NoChannel_UsesDefaultChannel(string? channel)
    {
        var url = ChannelFeedSource.ResolveUrl("https://example.com/releases/{channel}", channel);

        Assert.Equal($"https://example.com/releases/{ChannelFeedSource.DefaultChannel}", url);
    }

    /// <summary>A download before any check has no folder to read from and says so.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task DownloadReleaseEntry_BeforeAnyFeedRequest_ThrowsInvalidOperationException()
    {
        var source = new ChannelFeedSource("https://example.com/releases/{channel}");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            source.DownloadReleaseEntry(
                Substitute.For<IVelopackLogger>(),
                new VelopackAsset(),
                "package.nupkg",
                _ => { }));

        Assert.Contains("Check for updates", exception.Message);
    }
}
