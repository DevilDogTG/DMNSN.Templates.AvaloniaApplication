using DMNSN.Templates.AvaloniaApplication.Core.Services;

namespace DMNSN.Templates.AvaloniaApplication.Core.Tests.Services;

public sealed class GreetingServiceTests
{
    private readonly GreetingService _service = new();

    [Fact]
    public void Greets_the_given_name()
    {
        Assert.Contains("Ada", _service.Greet("Ada"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Falls_back_when_name_is_blank(string name)
    {
        Assert.Contains("there", _service.Greet(name));
    }

    [Fact]
    public void Trims_the_name()
    {
        Assert.Contains("Hello Ada,", _service.Greet("  Ada  "));
    }
}
