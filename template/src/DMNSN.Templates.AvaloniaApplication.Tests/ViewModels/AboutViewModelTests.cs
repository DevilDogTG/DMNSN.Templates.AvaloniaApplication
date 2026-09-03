using DMNSN.Templates.AvaloniaApplication.Core.Services;
using DMNSN.Templates.AvaloniaApplication.ViewModels;
using NSubstitute;

namespace DMNSN.Templates.AvaloniaApplication.Tests.ViewModels;

public sealed class AboutViewModelTests
{
    [Fact]
    public void Reports_a_version()
    {
        var sut = new AboutViewModel(Substitute.For<IUpdateService>());

        Assert.False(string.IsNullOrWhiteSpace(sut.Version));
        Assert.DoesNotContain("+", sut.Version);
    }

    [Fact]
    public void Reflects_update_configuration_state()
    {
        var updates = Substitute.For<IUpdateService>();
        updates.IsConfigured.Returns(true);

        Assert.Contains("enabled", new AboutViewModel(updates).UpdateStatus);

        updates.IsConfigured.Returns(false);
        Assert.Contains("not configured", new AboutViewModel(updates).UpdateStatus);
    }
}
