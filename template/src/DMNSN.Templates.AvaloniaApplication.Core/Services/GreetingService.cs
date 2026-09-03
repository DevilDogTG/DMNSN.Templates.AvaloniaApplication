namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <inheritdoc />
public sealed class GreetingService : IGreetingService
{
    /// <inheritdoc />
    public string Greet(string name)
    {
        var who = string.IsNullOrWhiteSpace(name) ? "there" : name.Trim();
        return $"Hello {who}, from DMNSN.Templates.AvaloniaApplication.Core!";
    }
}
