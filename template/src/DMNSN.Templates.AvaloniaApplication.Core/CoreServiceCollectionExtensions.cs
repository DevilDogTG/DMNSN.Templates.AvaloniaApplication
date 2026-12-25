using DMNSN.Templates.AvaloniaApplication.Core.Models;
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
    /// <param name="updateSettings">
    /// The update source and channel for <see cref="UpdateService"/> (the <c>Update</c> section of
    /// <c>appsettings.json</c>). With no source set, in-app updates are off.
    /// </param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddCoreServices(
        this IServiceCollection services,
        UpdateSettings updateSettings)
    {
        services.AddSingleton<ISettingsService, SettingsService>();

        services.AddSingleton<IUpdateService>(sp =>
            new UpdateService(sp.GetRequiredService<ILogger<UpdateService>>(), updateSettings));

        // TryAdd so a host - or a platform-specific project via its own AddXxxServices() - can
        // override the sample implementation with a plain AddSingleton.
        services.TryAddSingleton<IGreetingService, GreetingService>();

        return services;
    }
}
