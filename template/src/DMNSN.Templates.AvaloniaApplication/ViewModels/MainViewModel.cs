using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DMNSN.Templates.AvaloniaApplication.ViewModels;

/// <summary>Shell view model: owns the left-nav list and the currently displayed page.</summary>
public sealed partial class MainViewModel : ViewModelBase
{
    private readonly IReadOnlyDictionary<string, ViewModelBase> _pages;

    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private string _selectedPage;

    public MainViewModel(HomeViewModel home, SettingsViewModel settings, AboutViewModel about)
    {
        _pages = new Dictionary<string, ViewModelBase>
        {
            ["Home"] = home,
            ["Settings"] = settings,
            ["About"] = about,
        };

        Pages = [.. _pages.Keys];
        _currentPage = home;
        _selectedPage = "Home";
    }

    /// <summary>Nav entries shown in the sidebar.</summary>
    public IReadOnlyList<string> Pages { get; }

    partial void OnSelectedPageChanged(string value)
    {
        if (_pages.TryGetValue(value, out var page))
            CurrentPage = page;
    }
}
