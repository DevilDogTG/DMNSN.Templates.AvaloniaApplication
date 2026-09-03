using System.Text.Json;
using DMNSN.Templates.AvaloniaApplication.Core.Models;
using Microsoft.Extensions.Logging;

namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <inheritdoc />
public sealed class SettingsService : ISettingsService
{
    private const string FileName = "settings.json";
    private const string FolderName = "DMNSN.Templates.AvaloniaApplication";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _filePath;
    private readonly ILogger<SettingsService> _logger;

    /// <summary>Production constructor - resolves the standard per-user config path.</summary>
    /// <param name="logger">Logger.</param>
    public SettingsService(ILogger<SettingsService> logger)
        : this(logger, DefaultFilePath())
    {
    }

    /// <summary>Test constructor - takes an explicit file path so tests stay off the real profile.</summary>
    /// <param name="logger">Logger.</param>
    /// <param name="filePath">Full path to the settings file.</param>
    internal SettingsService(ILogger<SettingsService> logger, string filePath)
    {
        _logger = logger;
        _filePath = filePath;
        Settings = Load();
    }

    /// <inheritdoc />
    public SettingsModel Settings { get; private set; }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(Settings, JsonOptions));
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings to {Path}", _filePath);
        }
    }

    private SettingsModel Load()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var model = JsonSerializer.Deserialize<SettingsModel>(File.ReadAllText(_filePath));
                if (model is not null)
                    return model;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load settings from {Path}; using defaults", _filePath);
        }

        return new SettingsModel();
    }

    private static string DefaultFilePath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            FolderName,
            FileName);
}
