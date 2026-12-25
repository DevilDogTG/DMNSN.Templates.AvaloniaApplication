using DMNSN.Templates.AvaloniaApplication.Core.Models;
using Microsoft.Extensions.Logging;
using Velopack;
using Velopack.Sources;

namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <inheritdoc />
public sealed class UpdateService : IUpdateService
{
    private readonly ILogger<UpdateService> _logger;
    private readonly string? _feedUrl;
    private readonly string? _repoUrl;
    private readonly string? _channel;
    private readonly Lazy<UpdateManager?> _manager;

    /// <summary>
    /// Creates the service. Nothing is contacted and Velopack is not started here; that happens
    /// on the first check.
    /// </summary>
    /// <param name="logger">Logger.</param>
    /// <param name="settings">
    /// The update source and channel. With neither <see cref="UpdateSettings.FeedUrl"/> nor
    /// <see cref="UpdateSettings.GitHubRepoUrl"/> set the service is inert:
    /// <see cref="IsConfigured"/> is false and the check methods do nothing.
    /// </param>
    public UpdateService(ILogger<UpdateService> logger, UpdateSettings settings)
    {
        _logger = logger;
        _feedUrl = NullIfBlank(settings.FeedUrl);
        _repoUrl = NullIfBlank(settings.GitHubRepoUrl);
        _channel = NullIfBlank(settings.Channel);

        // Built on first use, not here: Velopack's UpdateManager needs VelopackApp.Build().Run()
        // to have executed, which is not the case in tests or the designer.
        _manager = new Lazy<UpdateManager?>(CreateManager);

        if (!IsConfigured)
        {
            _logger.LogInformation(
                "Neither Update:FeedUrl nor Update:GitHubRepoUrl is set - in-app updates are disabled.");
        }
    }

    /// <inheritdoc />
    public bool IsConfigured => _feedUrl is not null || _repoUrl is not null;

    /// <inheritdoc />
    public string CurrentVersion => _manager.Value?.CurrentVersion?.ToString() ?? "0.0.0";

    /// <inheritdoc />
    public async Task<UpdateInfo?> CheckForUpdatesAsync()
    {
        try
        {
            if (_manager.Value is not { } manager)
            {
                return null;
            }

            if (!manager.IsInstalled)
            {
                _logger.LogInformation(
                    "This copy was not installed by Velopack (a development run?) - update check skipped.");
                return null;
            }

            return await manager.CheckForUpdatesAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Offline, a bad URL, a feed that is down: none of it may stop the app.
            _logger.LogWarning(ex, "Update check failed.");
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DownloadAndApplyAsync(UpdateInfo update)
    {
        try
        {
            if (_manager.Value is not { } manager)
            {
                return false;
            }

            await manager.DownloadUpdatesAsync(update).ConfigureAwait(false);
            manager.ApplyUpdatesAndRestart(update);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Downloading or applying the update failed - the app keeps running.");
            return false;
        }
    }

    /// <summary>Trims a setting and turns a blank one into null.</summary>
    /// <param name="value">The raw setting.</param>
    /// <returns>The trimmed value, or null when there is nothing in it.</returns>
    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Builds Velopack's update manager for the configured source. Never throws: a manager that
    /// cannot be built switches updates off for this run.
    /// </summary>
    /// <returns>The manager, or null when updates are off or Velopack could not start.</returns>
    private UpdateManager? CreateManager()
    {
        try
        {
            IUpdateSource source;
            if (_feedUrl is not null)
            {
                source = new ChannelFeedSource(_feedUrl);
            }
            else if (_repoUrl is not null)
            {
                // No token, stable releases only: the repository has to be public.
                source = new GithubSource(
                    _repoUrl,
                    null,
                    false);
            }
            else
            {
                return null;
            }

            var options = new UpdateOptions
            {
                // Null follows the channel this copy was packed for. A value is an explicit switch.
                ExplicitChannel = _channel,
                // The newest version on another channel can be lower than the installed one.
                AllowVersionDowngrade = _channel is not null,
            };

            _logger.LogInformation(
                "In-app updates: {Source}, channel {Channel}.",
                _feedUrl is not null ? "folder feed" : "GitHub Releases",
                _channel ?? "(the one this copy was packed for)");

            return new UpdateManager(source, options);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Velopack could not start - in-app updates are off for this run.");
            return null;
        }
    }
}
