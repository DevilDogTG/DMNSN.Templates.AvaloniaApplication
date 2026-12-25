namespace DMNSN.Templates.AvaloniaApplication.Core.Models;

/// <summary>
/// Where the app looks for updates: the <c>Update</c> section of <c>appsettings.json</c>. Set
/// <see cref="FeedUrl"/> for a plain HTTPS folder, or <see cref="GitHubRepoUrl"/> for GitHub
/// Releases. With both empty, in-app updates are off.
/// </summary>
public sealed class UpdateSettings
{
    /// <summary>The text in <see cref="FeedUrl"/> that is replaced with the update channel.</summary>
    public const string ChannelPlaceholder = "{channel}";

    /// <summary>
    /// URL of the folder that holds Velopack's feed file (<c>releases.&lt;channel&gt;.json</c>) and
    /// its packages, e.g. <c>https://example.com/releases/{channel}</c>. A
    /// <see cref="ChannelPlaceholder"/> in it is replaced with the channel being checked, so one
    /// setting reaches a host that serves one folder per channel. Wins over
    /// <see cref="GitHubRepoUrl"/> when both are set. Null or empty: no folder feed.
    /// </summary>
    public string? FeedUrl { get; init; }

    /// <summary>
    /// The update channel to follow, e.g. <c>win</c> (stable) or <c>beta</c>. Null or empty follows
    /// the channel this copy was packed for, which is what an installed copy normally wants. A
    /// value is an explicit switch: the app moves to the newest version on that channel, even when
    /// it is lower than the installed one.
    /// </summary>
    public string? Channel { get; init; }

    /// <summary>
    /// The app's GitHub repository URL, e.g. <c>https://github.com/owner/repo</c>, read without a
    /// token, so the repository has to be public. Used only when <see cref="FeedUrl"/> is empty.
    /// Null or empty: no GitHub Releases feed.
    /// </summary>
    public string? GitHubRepoUrl { get; init; }
}
