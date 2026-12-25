# Targeting Windows only

The default scaffold is cross-platform (`net10.0`, runs on Windows and Linux). If your app is
Windows-only - it uses Win32 APIs, a tray icon, jump lists, the registry, elevation - do the
following.

## 1. Pin the app to Windows

In `src/<App>/<App>.csproj`:

```xml
<TargetFramework>net10.0-windows</TargetFramework>
<RuntimeIdentifier>win-x64</RuntimeIdentifier>
```

Leave `<App>.Core` and the test projects on plain `net10.0` - keep Windows types out of the domain
layer.

## 2. Drop the Linux packaging

- `dotnet new dmnsn-avalonia --platforms windows` at scaffold time, **or** delete
  `packaging/linux/` and `docs/apt-repo-setup.md` and set `PLATFORMS = 'windows'` at the top of
  `cicd/jenkins/Jenkinsfile`.

## 3. Put native code in its own project

Add `src/<App>.Platform.Windows/<App>.Platform.Windows.csproj` (`net10.0-windows`,
`<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`, `ProjectReference` to `<App>.Core`). Give it an
extension method that overrides the Core defaults:

```csharp
public static class WindowsServiceCollectionExtensions
{
    public static IServiceCollection AddWindowsServices(this IServiceCollection services)
    {
        // Core registers its defaults with TryAdd, so a plain Add here wins.
        services.AddSingleton<IGreetingService, WindowsGreetingService>();
        return services;
    }
}
```

Then in `App.axaml.cs`, after `AddCoreServices(...)`:

```csharp
services.AddCoreServices(new UpdateSettings { /* as scaffolded */ });
services.AddWindowsServices();
```

This is the same `Core` (interface + `TryAdd` default) / platform (`Add` override) / `App`
(compose) seam the sample `IGreetingService` already shows - the platform project just makes it
real.

## 4. Re-add the manifest details you need

`app.manifest` already ships (`asInvoker`, Windows 10/11 `supportedOS`). Add
`<requestedExecutionLevel level="requireAdministrator" ... />` only if the whole app must be
elevated; prefer elevating a helper process on demand.

## 5. Tray icon / single instance

Neither is in the default shell. Avalonia's `TrayIcon` works cross-platform with caveats; a
Windows-only app can use it freely. For single-instance, guard `Main` with a named `Mutex` before
`BuildAvaloniaApp()`.
