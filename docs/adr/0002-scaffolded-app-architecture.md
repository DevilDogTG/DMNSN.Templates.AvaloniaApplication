# ADR 0002: Scaffolded application architecture

## Status

Accepted - 2026-09-03.

## Context

The scaffolded app is modelled on `KubeTools4Dev` - a live, genuinely cross-platform Avalonia
application - rather than `JoystickGremlinSharp`, which is Windows-centric and domain-heavy.

## Decisions

### 1. Two projects: App + Core. No interop/platform project by default.

`src/<App>` (Avalonia UI) and `src/<App>.Core` (domain, `net10.0`, no Avalonia). Cross-platform
apps need no native code. The `Core` -> platform -> `App` DI seam is still shown *within* `Core`
(`IGreetingService` + `TryAddSingleton` default). Adding a `net10.0-windows` platform project is a
documented recipe (`docs/windows-only.md`), not scaffolded - a stub interop project teaches
cargo-culting.

### 2. `net10.0` (not `-windows`), `OutputType=WinExe`, `app.manifest` kept

`WinExe` only suppresses the console window on Windows; harmless on Linux. The manifest is
Windows-only-consumed and Avalonia's docs say keep it (window transparency / embedded controls).

### 3. CommunityToolkit.Mvvm, not ReactiveUI

`ObservableObject` / `[ObservableProperty]` / `[RelayCommand]`. MIT, lighter, and avoids the
Avalonia-12 / `Avalonia.ReactiveUI`-11 version skew that ships (unused) in KubeTools4Dev. ReactiveUI
is a documented swap.

### 4. Plain `ServiceCollection` in `App.axaml.cs`, disposed on `desktop.Exit`

A generic `Host` fights the Avalonia desktop lifetime for little gain. Matches KubeTools4Dev.

### 5. Serilog from `appsettings.json`; dependency-free `crash.log` fallback

`ReadFrom.Configuration`. `Program.Main` installs `AppDomain.UnhandledException` /
`TaskScheduler.UnobservedTaskException` handlers that also append to a plain text file under
`LocalApplicationData`, because Serilog may be the thing that failed.

### 6. Velopack for install + auto-update

`Setup.exe` + `Portable.zip` on Windows (`vpk pack`), `.deb` on Linux (`packaging/linux/`).
`VelopackApp.Build().Run()` is the first line of `Main`. `Core/UpdateService` builds its
`UpdateManager` **lazily** (not in the constructor) - it requires `VelopackApp.Run()` to have
executed, which is not the case in tests or the designer - and is inert when no repo URL is set.

### 7. Central Package Management + `version.json` as the single version source

`Directory.Packages.props` holds every version (fixes KubeTools4Dev's Avalonia-12/DataGrid-12.0.0
style skew). `Directory.Build.props` derives `<Version>` from `version.json`; CI reads `version.json`
and never edits a csproj.

### 8. `DMNSN.Core` is an unconditional dependency of `<App>.Core`

The shared DMNSN baseline library, on nuget.org (produced by `dmnsn-lib`). `nuget.config` pins
nuget.org so restore is deterministic.

### 9. xUnit v2 + NSubstitute; no FluentAssertions, no Moq

Matches KubeTools4Dev. FluentAssertions v8 is commercially licensed; Moq shipped SponsorLink. Two
test projects: `<App>.Core.Tests` -> Core, `<App>.Tests` -> App.

### 10. `template/Directory.Build.targets` carries `RemoveDuplicateRoslynAnalyzers`

The CommunityToolkit.Mvvm generator otherwise runs 2-3x on SDK 10.x (NuGet fails open when its
Roslyn is newer than every analyzer folder the package ships) and every generated member collides
with CS0102 / CS0111. Same workaround as `dmnsn-lib` ADR 0002. Delete when the toolchain is fixed.

### 11. `template/global.json` pins the SDK to 10.0.x

`10.0.100` with `rollForward: latestFeature`: any 10.0.x SDK, never the next major version. Without it
`dotnet` takes the newest SDK on the machine, so the Windows agent built with 11 and the Linux pod
with 10, for the same commit. Raise it together with the target framework.

## Consequences

- `Avalonia.Diagnostics` is pinned to `11.3.x` (no 12.x exists); it is Debug-only so the skew is
  harmless.
- Log path defaults to a relative `logs/app-.log`; production apps should point it at a per-user
  directory (noted in the scaffold README).
