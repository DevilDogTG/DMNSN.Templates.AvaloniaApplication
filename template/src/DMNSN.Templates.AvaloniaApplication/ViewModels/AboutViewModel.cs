using System.Reflection;
using DMNSN.Templates.AvaloniaApplication.Core.Services;

namespace DMNSN.Templates.AvaloniaApplication.ViewModels;

/// <summary>About page. Reports the assembly version and whether in-app updates are configured.</summary>
public sealed class AboutViewModel : ViewModelBase
{
    public AboutViewModel(IUpdateService updateService)
    {
        var informational = typeof(AboutViewModel).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.0.0";
        Version = informational.Split('+')[0];

        UpdateStatus = updateService.IsConfigured
            ? "In-app updates: enabled"
            : "In-app updates: not configured (set Update:GitHubRepoUrl in appsettings.json)";
    }

    /// <summary>Informational version, minus any build-metadata suffix.</summary>
    public string Version { get; }

    /// <summary>Human-readable update configuration state.</summary>
    public string UpdateStatus { get; }
}
