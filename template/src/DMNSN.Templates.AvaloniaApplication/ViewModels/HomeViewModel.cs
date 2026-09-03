using DMNSN.Templates.AvaloniaApplication.Core.Services;

namespace DMNSN.Templates.AvaloniaApplication.ViewModels;

/// <summary>Landing page. Shows the sample greeting built from the persisted display name.</summary>
public sealed class HomeViewModel : ViewModelBase
{
    public HomeViewModel(IGreetingService greeting, ISettingsService settings)
    {
        Greeting = greeting.Greet(settings.Settings.DisplayName);
    }

    /// <summary>Greeting text.</summary>
    public string Greeting { get; }
}
