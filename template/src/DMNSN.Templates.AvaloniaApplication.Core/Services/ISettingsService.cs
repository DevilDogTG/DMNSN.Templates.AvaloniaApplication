using DMNSN.Templates.AvaloniaApplication.Core.Models;

namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <summary>
/// Loads and persists <see cref="SettingsModel"/> as JSON in the user's per-user app-data folder
/// (<c>%APPDATA%</c> on Windows, <c>~/.config</c> on Linux).
/// </summary>
public interface ISettingsService
{
    /// <summary>The current settings. Mutated in place; call <see cref="Save"/> to persist.</summary>
    SettingsModel Settings { get; }

    /// <summary>Raised after <see cref="Save"/> writes successfully.</summary>
    event EventHandler? Changed;

    /// <summary>Writes the current settings to disk. Failures are logged, not thrown.</summary>
    void Save();
}
