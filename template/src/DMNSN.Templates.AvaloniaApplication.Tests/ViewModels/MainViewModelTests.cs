using DMNSN.Templates.AvaloniaApplication.Core.Services;
using DMNSN.Templates.AvaloniaApplication.ViewModels;
using NSubstitute;

namespace DMNSN.Templates.AvaloniaApplication.Tests.ViewModels;

public sealed class MainViewModelTests
{
    private static MainViewModel CreateSut()
    {
        var settings = Substitute.For<ISettingsService>();
        settings.Settings.Returns(new Core.Models.SettingsModel());
        var greeting = Substitute.For<IGreetingService>();
        greeting.Greet(Arg.Any<string>()).Returns("hi");
        var updates = Substitute.For<IUpdateService>();

        return new MainViewModel(
            new HomeViewModel(greeting, settings),
            new SettingsViewModel(settings),
            new AboutViewModel(updates));
    }

    [Fact]
    public void Starts_on_the_Home_page()
    {
        var sut = CreateSut();

        Assert.Equal("Home", sut.SelectedPage);
        Assert.IsType<HomeViewModel>(sut.CurrentPage);
        Assert.Equal(["Home", "Settings", "About"], sut.Pages);
    }

    [Fact]
    public void Selecting_a_page_switches_the_current_page()
    {
        var sut = CreateSut();

        sut.SelectedPage = "About";

        Assert.IsType<AboutViewModel>(sut.CurrentPage);
    }

    [Fact]
    public void Unknown_page_key_leaves_the_current_page_unchanged()
    {
        var sut = CreateSut();
        var before = sut.CurrentPage;

        sut.SelectedPage = "Nope";

        Assert.Same(before, sut.CurrentPage);
    }
}
