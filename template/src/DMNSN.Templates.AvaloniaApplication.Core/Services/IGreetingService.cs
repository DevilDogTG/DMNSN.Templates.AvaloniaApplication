namespace DMNSN.Templates.AvaloniaApplication.Core.Services;

/// <summary>
/// Trivial example service. Registered with <c>TryAddSingleton</c> in
/// <see cref="CoreServiceCollectionExtensions.AddCoreServices"/>, so a host - or a future
/// platform-specific project - can replace it with a plain <c>AddSingleton</c>. Delete this and
/// its implementation once you have real domain services.
/// </summary>
public interface IGreetingService
{
    /// <summary>Returns a greeting for <paramref name="name"/>.</summary>
    string Greet(string name);
}
