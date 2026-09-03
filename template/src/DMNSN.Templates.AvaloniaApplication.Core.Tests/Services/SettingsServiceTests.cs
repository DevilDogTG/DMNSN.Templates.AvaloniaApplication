using DMNSN.Templates.AvaloniaApplication.Core.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace DMNSN.Templates.AvaloniaApplication.Core.Tests.Services;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _path = Path.Combine(
        Path.GetTempPath(), $"dmnsn-avalonia-tests-{Guid.NewGuid():N}", "settings.json");

    [Fact]
    public void Defaults_when_no_file_exists()
    {
        var service = new SettingsService(NullLogger<SettingsService>.Instance, _path);

        Assert.Equal("System", service.Settings.Theme);
        Assert.Equal("there", service.Settings.DisplayName);
    }

    [Fact]
    public void Save_then_reload_round_trips()
    {
        var first = new SettingsService(NullLogger<SettingsService>.Instance, _path);
        first.Settings.DisplayName = "Ada";
        first.Settings.Theme = "Dark";
        first.Save();

        var second = new SettingsService(NullLogger<SettingsService>.Instance, _path);

        Assert.Equal("Ada", second.Settings.DisplayName);
        Assert.Equal("Dark", second.Settings.Theme);
    }

    [Fact]
    public void Save_raises_Changed()
    {
        var service = new SettingsService(NullLogger<SettingsService>.Instance, _path);
        var raised = false;
        service.Changed += (_, _) => raised = true;

        service.Save();

        Assert.True(raised);
    }

    public void Dispose()
    {
        var dir = Path.GetDirectoryName(_path);
        if (dir is not null && Directory.Exists(dir))
            Directory.Delete(dir, recursive: true);
    }
}
