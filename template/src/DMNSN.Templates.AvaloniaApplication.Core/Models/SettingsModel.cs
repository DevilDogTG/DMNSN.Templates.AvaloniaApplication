namespace DMNSN.Templates.AvaloniaApplication.Core.Models;

/// <summary>
/// Persisted application settings. Serialised to a JSON file in the user's app-data folder by
/// <see cref="Services.SettingsService"/>. Add your own properties here.
/// </summary>
public sealed class SettingsModel
{
    /// <summary>UI theme: <c>System</c>, <c>Light</c> or <c>Dark</c>.</summary>
    public string Theme { get; set; } = "System";

    /// <summary>Example user-editable value shown on the Home page. Replace with your own.</summary>
    public string DisplayName { get; set; } = "there";
}
