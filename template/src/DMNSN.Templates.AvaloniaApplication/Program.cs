using Avalonia;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace DMNSN.Templates.AvaloniaApplication;

internal static class Program
{
    /// <summary>Avalonia configuration - also used by the visual designer. Don't remove.</summary>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();

    [STAThread]
    public static void Main(string[] args)
    {
        // Velopack must run as early as possible: on an update it swaps files and exits the process.
        Velopack.VelopackApp.Build().Run();

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            WriteCrash("AppDomain.UnhandledException", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            WriteCrash("TaskScheduler.UnobservedTaskException", e.Exception);
            e.SetObserved();
        };

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(config)
            .CreateLogger();

        try
        {
            Log.Information("Starting DMNSN.Templates.AvaloniaApplication");
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
            WriteCrash("Main", ex);
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    /// <summary>
    /// Dependency-free last resort. Serilog may not be configured yet (or may be the thing that
    /// failed), so this also appends to a plain text file under the per-user local app-data folder.
    /// </summary>
    private static void WriteCrash(string source, Exception? ex)
    {
        try { Log.Fatal(ex, "{Source}", source); }
        catch { /* Serilog unavailable - fall through to the file write */ }

        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DMNSN.Templates.AvaloniaApplication",
                "logs");
            Directory.CreateDirectory(dir);
            File.AppendAllText(
                Path.Combine(dir, "crash.log"),
                $"{DateTimeOffset.Now:O} [FATAL] {source}{Environment.NewLine}{ex}{Environment.NewLine}");
        }
        catch { /* nothing more we can do */ }
    }
}
