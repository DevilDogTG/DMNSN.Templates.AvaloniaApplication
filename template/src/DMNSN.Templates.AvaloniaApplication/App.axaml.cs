using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using DMNSN.Templates.AvaloniaApplication.Core;
using DMNSN.Templates.AvaloniaApplication.Core.Models;
using DMNSN.Templates.AvaloniaApplication.ViewModels;
using DMNSN.Templates.AvaloniaApplication.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace DMNSN.Templates.AvaloniaApplication;

/// <summary>
/// The Avalonia application: builds the service container and opens the main window.
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _services;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _services = ConfigureServices().BuildServiceProvider();

            desktop.MainWindow = new MainWindow
            {
                DataContext = _services.GetRequiredService<MainViewModel>(),
            };

            // Look for an update once per start. Background priority: it runs after the window is
            // shown. The result is the status on the About page; the service logs a failed check
            // and never throws. Remove this if the app should contact the update source only when
            // the user asks.
            var about = _services.GetRequiredService<AboutViewModel>();
            Dispatcher.UIThread.Post(
                async () => await about.CheckForUpdatesAtStartupAsync(),
                DispatcherPriority.Background);

            desktop.Exit += (_, _) =>
            {
                _services?.Dispose();
                Log.CloseAndFlush();
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Registers logging, the Core services and the view models, reading the update source from
    /// <c>appsettings.json</c>.
    /// </summary>
    /// <returns>The populated service collection.</returns>
    private static ServiceCollection ConfigureServices()
    {
        var services = new ServiceCollection();

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();

        // Log.Logger is configured once in Program.Main; reuse it here.
        services.AddLogging(builder => builder.AddSerilog(Log.Logger, dispose: false));

        // Core domain services: settings, Velopack update, sample greeting. The update source is
        // whichever of Update:FeedUrl (a plain HTTPS folder) or Update:GitHubRepoUrl is filled in.
        services.AddCoreServices(new UpdateSettings
        {
            FeedUrl = config["Update:FeedUrl"],
            Channel = config["Update:Channel"],
            GitHubRepoUrl = config["Update:GitHubRepoUrl"],
        });

        // View models.
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<HomeViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<AboutViewModel>();

        return services;
    }
}
