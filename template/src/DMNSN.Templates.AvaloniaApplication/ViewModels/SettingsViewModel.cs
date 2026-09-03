using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMNSN.Templates.AvaloniaApplication.Core.Services;

namespace DMNSN.Templates.AvaloniaApplication.ViewModels;

/// <summary>Settings page. Edits <see cref="ISettingsService.Settings"/> and persists on Save.</summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settings;

    [ObservableProperty]
    private string _displayName;

    [ObservableProperty]
    private string _theme;

    public SettingsViewModel(ISettingsService settings)
    {
        _settings = settings;
        _displayName = settings.Settings.DisplayName;
        _theme = settings.Settings.Theme;
    }

    /// <summary>Theme choices for the combo box.</summary>
    public IReadOnlyList<string> Themes { get; } = ["System", "Light", "Dark"];

    [RelayCommand]
    private void Save()
    {
        _settings.Settings.DisplayName = DisplayName;
        _settings.Settings.Theme = Theme;
        _settings.Save();
    }
}
