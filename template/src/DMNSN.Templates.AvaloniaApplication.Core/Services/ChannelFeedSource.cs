using DMNSN.Templates.AvaloniaApplication.Core.Models;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <summary>
/// A Velopack update source for a plain HTTPS folder whose URL may name the update channel, e.g.
/// <c>https://example.com/releases/{channel}</c>. Velopack's own <see cref="SimpleWebSource"/>
/// takes one fixed URL; this wraps it and fills the channel in when a check starts, because only
/// the update manager knows which channel is in effect (the one this copy was packed for, unless
/// the settings name another).
/// </summary>
internal sealed class ChannelFeedSource : IUpdateSource
{
    private readonly string _feedUrl;
    private SimpleWebSource? _resolved;

    /// <summary>Creates the source. Nothing is contacted until a check starts.</summary>
    /// <param name="feedUrl">
    /// The folder URL, with or without <see cref="UpdateSettings.ChannelPlaceholder"/>.
    /// </param>
    public ChannelFeedSource(string feedUrl) => _feedUrl = feedUrl;

    /// <summary>
    /// Velopack's default channel on this operating system: the channel of a package that was
    /// packed without <c>--channel</c>.
    /// </summary>
    internal static string DefaultChannel =>
        OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";

    /// <summary>Builds the folder URL for one channel.</summary>
    /// <param name="feedUrl">
    /// The folder URL, with or without <see cref="UpdateSettings.ChannelPlaceholder"/>.
    /// </param>
    /// <param name="channel">
    /// The channel being checked. Null or blank means <see cref="DefaultChannel"/>.
    /// </param>
    /// <returns>
    /// <paramref name="feedUrl"/> with the placeholder replaced and no trailing slash. A URL
    /// without the placeholder comes back unchanged apart from the slash.
    /// </returns>
    internal static string ResolveUrl(string feedUrl, string? channel)
    {
        var effective = string.IsNullOrWhiteSpace(channel) ? DefaultChannel : channel.Trim();

        return feedUrl
            .Replace(
                UpdateSettings.ChannelPlaceholder,
                effective,
                StringComparison.OrdinalIgnoreCase)
            .TrimEnd('/');
    }

    /// <summary>Reads the feed file of <paramref name="channel"/> from that channel's folder.</summary>
    /// <param name="logger">Velopack's logger.</param>
    /// <param name="appId">The installed app's pack id.</param>
    /// <param name="channel">The channel the update manager is checking.</param>
    /// <param name="stagingId">Velopack's staged-rollout id of this user, if any.</param>
    /// <param name="latestLocalRelease">The newest package on disk, if any.</param>
    /// <returns>The releases the folder offers on that channel.</returns>
    public Task<VelopackAssetFeed> GetReleaseFeed(
        IVelopackLogger logger,
        string? appId,
        string channel,
        Guid? stagingId = null,
        VelopackAsset? latestLocalRelease = null)
    {
        var source = new SimpleWebSource(ResolveUrl(_feedUrl, channel));
        _resolved = source;

        return source.GetReleaseFeed(
            logger,
            appId,
            channel,
            stagingId,
            latestLocalRelease);
    }

    /// <summary>
    /// Downloads one package from the folder the last <see cref="GetReleaseFeed"/> call read.
    /// </summary>
    /// <param name="logger">Velopack's logger.</param>
    /// <param name="releaseEntry">The package to download.</param>
    /// <param name="localFile">Where to write it.</param>
    /// <param name="progress">Called with 0 to 100 while the download runs.</param>
    /// <param name="cancelToken">Cancels the download.</param>
    /// <returns>A task that ends when the file is on disk.</returns>
    /// <exception cref="InvalidOperationException">No feed was read yet, so no folder is known.</exception>
    public Task DownloadReleaseEntry(
        IVelopackLogger logger,
        VelopackAsset releaseEntry,
        string localFile,
        Action<int> progress,
        CancellationToken cancelToken = default)
    {
        var source = _resolved
            ?? throw new InvalidOperationException("Check for updates before downloading one: the channel folder is not known yet.");

        return source.DownloadReleaseEntry(
            logger,
            releaseEntry,
            localFile,
            progress,
            cancelToken);
    }
}
