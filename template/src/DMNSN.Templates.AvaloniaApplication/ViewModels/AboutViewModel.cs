using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMNSN.Templates.AvaloniaApplication.Core.Services;
using Velopack;

namespace DMNSN.Templates.AvaloniaApplication.ViewModels;

/// <summary>
/// About page. Reports the assembly version, and is where the user checks for an update and
/// installs it. The app also starts one check by itself when it starts
/// (<see cref="CheckForUpdatesAtStartupAsync"/>); nothing is downloaded until the user asks. Only
/// one of the two commands runs at a time.
/// </summary>
public sealed partial class AboutViewModel : ViewModelBase
{
    private readonly IUpdateService _updateService;
    private UpdateInfo? _pendingUpdate;

    /// <summary>Human-readable state of in-app updates: configured or not, then the last result.</summary>
    [ObservableProperty]
    private string _updateStatus;

    /// <summary>True once a check found a version that can be installed.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallUpdateCommand))]
    private bool _isUpdateAvailable;

    /// <summary>
    /// True while a check or an install is running. Both commands are off meanwhile, so a second
    /// click cannot change what the first one is still working on.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCheckForUpdates))]
    [NotifyCanExecuteChangedFor(nameof(CheckForUpdatesCommand))]
    [NotifyCanExecuteChangedFor(nameof(InstallUpdateCommand))]
    private bool _isBusy;

    /// <summary>Creates the page's view model.</summary>
    /// <param name="updateService">The update service the two commands call.</param>
    public AboutViewModel(IUpdateService updateService)
    {
        _updateService = updateService;

        var informational = typeof(AboutViewModel).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.0.0";
        Version = informational.Split('+')[0];

        _updateStatus = updateService.IsConfigured
            ? "In-app updates: enabled"
            : "In-app updates: not configured (set Update:FeedUrl or Update:GitHubRepoUrl in appsettings.json)";
    }

    /// <summary>Informational version, minus any build-metadata suffix.</summary>
    public string Version { get; }

    /// <summary>
    /// True when a check can start: an update source is configured, and no check or install is
    /// running.
    /// </summary>
    public bool CanCheckForUpdates => _updateService.IsConfigured && !IsBusy;

    /// <summary>
    /// True when an install can start: a check found a version, and no check or install is running.
    /// </summary>
    private bool CanInstallUpdate => IsUpdateAvailable && !IsBusy;

    /// <summary>
    /// Asks the update source for a newer version and reports the result in
    /// <see cref="UpdateStatus"/>. A failed check reads as "no update found": the service logs the
    /// reason and never throws.
    /// </summary>
    /// <returns>A task that ends when the check has finished.</returns>
    [RelayCommand(CanExecute = nameof(CanCheckForUpdates))]
    private async Task CheckForUpdatesAsync()
    {
        IsBusy = true;
        try
        {
            UpdateStatus = "Checking for updates...";

            _pendingUpdate = await _updateService.CheckForUpdatesAsync();

            IsUpdateAvailable = _pendingUpdate is not null;
            UpdateStatus = _pendingUpdate is { } update
                ? $"Version {update.TargetFullRelease.Version} is available."
                : "No update found.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// The quiet check when the app starts: the same as a click on the check button, so the result
    /// is only the status on this page. Does nothing when no update source is configured.
    /// </summary>
    /// <returns>A task that ends when the check has finished.</returns>
    public Task CheckForUpdatesAtStartupAsync() =>
        CanCheckForUpdates ? CheckForUpdatesCommand.ExecuteAsync(null) : Task.CompletedTask;

    /// <summary>
    /// Downloads the version the last check found and restarts the app into it. When that works
    /// the process exits inside the call; when it does not, the status says so.
    /// </summary>
    /// <returns>A task that ends only when the update was not applied.</returns>
    [RelayCommand(CanExecute = nameof(CanInstallUpdate))]
    private async Task InstallUpdateAsync()
    {
        if (_pendingUpdate is not { } update)
        {
            return;
        }

        IsBusy = true;
        try
        {
            UpdateStatus = "Downloading the update...";

            var applied = await _updateService.DownloadAndApplyAsync(update);

            if (!applied)
            {
                UpdateStatus = "The update could not be installed - see the log.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
