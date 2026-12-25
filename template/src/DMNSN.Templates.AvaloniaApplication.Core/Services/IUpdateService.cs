using Velopack;

namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <summary>
/// Checks for and applies application updates via Velopack, from a plain HTTPS folder or from
/// GitHub Releases (see <see cref="Models.UpdateSettings"/>). Windows only - on Linux, updates are
/// delivered through the <c>.deb</c> / apt repository, not this service. No member throws: a
/// failed check or download is logged and the app keeps running.
/// </summary>
public interface IUpdateService
{
    /// <summary>The running app's version, or <c>0.0.0</c> when not installed via Velopack.</summary>
    string CurrentVersion { get; }

    /// <summary>
    /// True when an update source is configured (<c>Update:FeedUrl</c> or
    /// <c>Update:GitHubRepoUrl</c> in <c>appsettings.json</c>). When false, the check methods no-op.
    /// </summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Asks the update source for a newer version on the channel in effect. Returns <c>null</c>
    /// when up to date, not configured, not an installed copy, or the check failed (failures are
    /// logged, not thrown).
    /// </summary>
    /// <returns>The update that is available, or <c>null</c>.</returns>
    Task<UpdateInfo?> CheckForUpdatesAsync();

    /// <summary>
    /// Downloads the pending update and restarts the app into it. On success the process exits
    /// inside this call, so it only comes back when nothing was applied.
    /// </summary>
    /// <param name="update">The result of a prior <see cref="CheckForUpdatesAsync"/>.</param>
    /// <returns>
    /// <c>false</c> when the update was not applied: not configured, or the download failed
    /// (logged, not thrown).
    /// </returns>
    Task<bool> DownloadAndApplyAsync(UpdateInfo update);
}
