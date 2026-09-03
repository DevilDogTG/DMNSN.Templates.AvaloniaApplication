using Microsoft.Extensions.Logging;
using Velopack;
using Velopack.Sources;

namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <inheritdoc />
public sealed class UpdateService : IUpdateService
{
    private readonly ILogger<UpdateService> _logger;
    private readonly string? _repoUrl;
    private UpdateManager? _manager;

    /// <param name="logger">Logger.</param>
    /// <param name="gitHubRepoUrl">
    /// The app's GitHub repository URL, e.g. <c>https://github.com/owner/repo</c>. Null or empty
    /// leaves the service inert: <see cref="IsConfigured"/> is false and the check methods no-op.
    /// </param>
    public UpdateService(ILogger<UpdateService> logger, string? gitHubRepoUrl)
    {
        _logger = logger;
        _repoUrl = string.IsNullOrWhiteSpace(gitHubRepoUrl) ? null : gitHubRepoUrl.Trim();

        if (_repoUrl is null)
            _logger.LogInformation("Update:GitHubRepoUrl is not set - in-app updates are disabled.");
    }

    /// <inheritdoc />
    public bool IsConfigured => _repoUrl is not null;

    /// <inheritdoc />
    public string CurrentVersion => Manager?.CurrentVersion?.ToString() ?? "0.0.0";

    // Built on first use, not in the constructor: Velopack's UpdateManager requires
    // VelopackApp.Build().Run() to have executed, which is not the case in tests or the designer.
    private UpdateManager? Manager =>
        _repoUrl is null
            ? null
            : _manager ??= new UpdateManager(new GithubSource(_repoUrl, null, false));

    /// <inheritdoc />
    public async Task<UpdateInfo?> CheckForUpdatesAsync()
    {
        if (Manager is not { } manager)
            return null;

        try
        {
            return await manager.CheckForUpdatesAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Update check failed.");
            return null;
        }
    }

    /// <inheritdoc />
    public async Task DownloadAndApplyAsync(UpdateInfo update)
    {
        if (Manager is not { } manager)
            return;

        await manager.DownloadUpdatesAsync(update).ConfigureAwait(false);
        manager.ApplyUpdatesAndRestart(update);
    }
}
