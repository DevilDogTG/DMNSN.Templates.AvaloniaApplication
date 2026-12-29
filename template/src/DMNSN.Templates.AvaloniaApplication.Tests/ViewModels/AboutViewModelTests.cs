using DMNSN.Templates.AvaloniaApplication.Core.Services;
using DMNSN.Templates.AvaloniaApplication.ViewModels;
using NSubstitute;
using Velopack;

namespace DMNSN.Templates.AvaloniaApplication.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="AboutViewModel"/>: the version it shows, and the update check and install
/// commands against a substituted <see cref="IUpdateService"/>.
/// </summary>
public sealed class AboutViewModelTests
{
    /// <summary>Builds an update service substitute that is switched on or off.</summary>
    /// <param name="isConfigured">Whether an update source is configured.</param>
    /// <returns>The substitute.</returns>
    private static IUpdateService CreateUpdateService(bool isConfigured)
    {
        var updates = Substitute.For<IUpdateService>();
        updates.IsConfigured.Returns(isConfigured);
        return updates;
    }

    /// <summary>Builds the update a check would return for one version.</summary>
    /// <param name="version">The version on offer.</param>
    /// <returns>The update.</returns>
    private static UpdateInfo CreateUpdate(string version) =>
        new(new VelopackAsset { Version = SemanticVersion.Parse(version) }, false);

    /// <summary>The page shows a version without build metadata.</summary>
    [Fact]
    public void Reports_a_version()
    {
        var sut = new AboutViewModel(Substitute.For<IUpdateService>());

        Assert.False(string.IsNullOrWhiteSpace(sut.Version));
        Assert.DoesNotContain("+", sut.Version);
    }

    /// <summary>The first status line says whether an update source is configured.</summary>
    /// <param name="isConfigured">Whether an update source is configured.</param>
    /// <param name="expected">Text the status has to contain.</param>
    [Theory]
    [InlineData(true, "enabled")]
    [InlineData(false, "not configured")]
    public void Reflects_update_configuration_state(bool isConfigured, string expected)
    {
        var sut = new AboutViewModel(CreateUpdateService(isConfigured));

        Assert.Contains(expected, sut.UpdateStatus);
    }

    /// <summary>Without an update source there is nothing to check, so the command is disabled.</summary>
    [Fact]
    public void CheckForUpdatesCommand_NotConfigured_CannotExecute()
    {
        var sut = new AboutViewModel(CreateUpdateService(isConfigured: false));

        Assert.False(sut.CheckForUpdatesCommand.CanExecute(null));
    }

    /// <summary>A found update is named in the status and switches the install command on.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task CheckForUpdatesCommand_UpdateFound_ReportsVersionAndEnablesInstall()
    {
        var updates = CreateUpdateService(isConfigured: true);
        updates.CheckForUpdatesAsync().Returns(CreateUpdate("1.2.3"));
        var sut = new AboutViewModel(updates);

        await sut.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Contains("1.2.3", sut.UpdateStatus);
        Assert.True(sut.IsUpdateAvailable);
        Assert.True(sut.InstallUpdateCommand.CanExecute(null));
    }

    /// <summary>A check that finds nothing says so and leaves the install command off.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task CheckForUpdatesCommand_NoUpdate_ReportsNoneAndKeepsInstallDisabled()
    {
        var updates = CreateUpdateService(isConfigured: true);
        updates.CheckForUpdatesAsync().Returns((UpdateInfo?)null);
        var sut = new AboutViewModel(updates);

        await sut.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Contains("No update", sut.UpdateStatus);
        Assert.False(sut.IsUpdateAvailable);
        Assert.False(sut.InstallUpdateCommand.CanExecute(null));
    }

    /// <summary>The check at startup reports a found version and downloads nothing.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task CheckForUpdatesAtStartupAsync_UpdateFound_ReportsVersionWithoutInstalling()
    {
        var updates = CreateUpdateService(isConfigured: true);
        updates.CheckForUpdatesAsync().Returns(CreateUpdate("1.2.3"));
        var sut = new AboutViewModel(updates);

        await sut.CheckForUpdatesAtStartupAsync();

        Assert.Contains("1.2.3", sut.UpdateStatus);
        Assert.True(sut.InstallUpdateCommand.CanExecute(null));
        await updates.Received(1).CheckForUpdatesAsync();
        await updates.DidNotReceive().DownloadAndApplyAsync(Arg.Any<UpdateInfo>());
    }

    /// <summary>
    /// A check at startup that finds nothing, or fails, keeps the first status: it must not claim
    /// that there is no update.
    /// </summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task CheckForUpdatesAtStartupAsync_NoUpdate_KeepsTheStatus()
    {
        var updates = CreateUpdateService(isConfigured: true);
        updates.CheckForUpdatesAsync().Returns((UpdateInfo?)null);
        var sut = new AboutViewModel(updates);
        var before = sut.UpdateStatus;

        await sut.CheckForUpdatesAtStartupAsync();

        Assert.Equal(before, sut.UpdateStatus);
        Assert.True(sut.CheckForUpdatesCommand.CanExecute(null));
        await updates.Received(1).CheckForUpdatesAsync();
    }

    /// <summary>Without an update source the check at startup asks nobody and keeps the status.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task CheckForUpdatesAtStartupAsync_NotConfigured_DoesNothing()
    {
        var updates = CreateUpdateService(isConfigured: false);
        var sut = new AboutViewModel(updates);

        await sut.CheckForUpdatesAtStartupAsync();

        Assert.Contains("not configured", sut.UpdateStatus);
        await updates.DidNotReceive().CheckForUpdatesAsync();
    }

    /// <summary>Installing hands the update the check found to the service.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task InstallUpdateCommand_AfterCheck_PassesTheFoundUpdateToTheService()
    {
        var update = CreateUpdate("1.2.3");
        var updates = CreateUpdateService(isConfigured: true);
        updates.CheckForUpdatesAsync().Returns(update);
        updates.DownloadAndApplyAsync(update).Returns(true);
        var sut = new AboutViewModel(updates);
        await sut.CheckForUpdatesCommand.ExecuteAsync(null);

        await sut.InstallUpdateCommand.ExecuteAsync(null);

        await updates.Received(1).DownloadAndApplyAsync(update);
    }

    /// <summary>
    /// While an install is downloading, neither command can start: a second check must not clear
    /// the update that is being installed. Both come back once the install has ended.
    /// </summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task CheckForUpdatesCommand_WhileInstallIsRunning_CannotExecuteUntilItEnds()
    {
        var update = CreateUpdate("1.2.3");
        var download = new TaskCompletionSource<bool>();
        var updates = CreateUpdateService(isConfigured: true);
        updates.CheckForUpdatesAsync().Returns(update);
        updates.DownloadAndApplyAsync(update).Returns(download.Task);
        var sut = new AboutViewModel(updates);
        await sut.CheckForUpdatesCommand.ExecuteAsync(null);

        var install = sut.InstallUpdateCommand.ExecuteAsync(null);
        var checkWhileInstalling = sut.CheckForUpdatesCommand.CanExecute(null);
        var installWhileInstalling = sut.InstallUpdateCommand.CanExecute(null);
        var statusWhileInstalling = sut.UpdateStatus;
        download.SetResult(false);
        await install;

        Assert.False(checkWhileInstalling);
        Assert.False(installWhileInstalling);
        Assert.Contains("Downloading", statusWhileInstalling);
        Assert.True(sut.CheckForUpdatesCommand.CanExecute(null));
        Assert.True(sut.InstallUpdateCommand.CanExecute(null));
    }

    /// <summary>
    /// While a check is running, an install of the version an earlier check found cannot start.
    /// </summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task InstallUpdateCommand_WhileCheckIsRunning_CannotExecuteUntilItEnds()
    {
        var update = CreateUpdate("1.2.3");
        var secondCheck = new TaskCompletionSource<UpdateInfo?>();
        var updates = CreateUpdateService(isConfigured: true);
        updates.CheckForUpdatesAsync().Returns(Task.FromResult<UpdateInfo?>(update), secondCheck.Task);
        var sut = new AboutViewModel(updates);
        await sut.CheckForUpdatesCommand.ExecuteAsync(null);

        var check = sut.CheckForUpdatesCommand.ExecuteAsync(null);
        var installWhileChecking = sut.InstallUpdateCommand.CanExecute(null);
        var checkWhileChecking = sut.CheckForUpdatesCommand.CanExecute(null);
        secondCheck.SetResult(update);
        await check;

        Assert.False(installWhileChecking);
        Assert.False(checkWhileChecking);
        Assert.True(sut.InstallUpdateCommand.CanExecute(null));
        Assert.True(sut.CheckForUpdatesCommand.CanExecute(null));
    }

    /// <summary>An update that could not be applied is reported, and the app carries on.</summary>
    /// <returns>A task for the test runner.</returns>
    [Fact]
    public async Task InstallUpdateCommand_DownloadFails_ReportsFailure()
    {
        var update = CreateUpdate("1.2.3");
        var updates = CreateUpdateService(isConfigured: true);
        updates.CheckForUpdatesAsync().Returns(update);
        updates.DownloadAndApplyAsync(update).Returns(false);
        var sut = new AboutViewModel(updates);
        await sut.CheckForUpdatesCommand.ExecuteAsync(null);

        await sut.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Contains("could not be installed", sut.UpdateStatus);
    }
}
