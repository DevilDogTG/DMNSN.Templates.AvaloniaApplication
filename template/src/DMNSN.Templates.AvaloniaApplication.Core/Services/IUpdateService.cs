using Velopack;

namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <summary>
/// Checks for and applies application updates via Velopack against GitHub Releases. Windows only -
/// on Linux, updates are delivered through the <c>.deb</c> / apt repository, not this service.
/// </summary>
public interface IUpdateService
{
    /// <summary>The running app's version, or <c>0.0.0</c> when not installed via Velopack.</summary>
    string CurrentVersion { get; }

    /// <summary>
    /// True when a GitHub repository URL is configured (<c>Update:GitHubRepoUrl</c> in
    /// <c>appsettings.json</c>). When false, the check methods no-op.
    /// </summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Queries GitHub Releases for a newer version. Returns <c>null</c> when up to date, not
    /// configured, or the check failed (failures are logged, not thrown).
    /// </summary>
    Task<UpdateInfo?> CheckForUpdatesAsync();

    /// <summary>Downloads the pending update and restarts the app into it.</summary>
    /// <param name="update">The result of a prior <see cref="CheckForUpdatesAsync"/>.</param>
    Task DownloadAndApplyAsync(UpdateInfo update);
}
