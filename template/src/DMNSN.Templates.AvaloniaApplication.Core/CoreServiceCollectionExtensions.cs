using DMNSN.Templates.AvaloniaApplication.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace DMNSN.Templates.AvaloniaApplication.Core;

/// <summary>Registers the Core domain services with the DI container.</summary>
public static class CoreServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="ISettingsService"/>, <see cref="IUpdateService"/> and the sample
    /// <see cref="IGreetingService"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="gitHubRepoUrl">
    /// Repository URL for <see cref="UpdateService"/> (from <c>Update:GitHubRepoUrl</c> in
    /// <c>appsettings.json</c>). Null or empty disables in-app updates.
    /// </param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddCoreServices(this IServiceCollection services, string? gitHubRepoUrl)
    {
        services.AddSingleton<ISettingsService, SettingsService>();

        services.AddSingleton<IUpdateService>(sp =>
            new UpdateService(sp.GetRequiredService<ILogger<UpdateService>>(), gitHubRepoUrl));

        // TryAdd so a host - or a platform-specific project via its own AddXxxServices() - can
        // override the sample implementation with a plain AddSingleton.
        services.TryAddSingleton<IGreetingService, GreetingService>();

        return services;
    }
}
