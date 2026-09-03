# DMNSN.Templates.AvaloniaApplication

<!--
  Scaffolded from the `dmnsn-avalonia` template. Replace this file with your app's own README;
  keep the "Building", "Running" and "Releasing" sections useful.
-->

A cross-platform (Windows + Linux) Avalonia desktop application.

## Building

```bash
dotnet build DMNSN.Templates.AvaloniaApplication.slnx -warnaserror
dotnet test  DMNSN.Templates.AvaloniaApplication.slnx
```

## Running

```bash
dotnet run --project src/DMNSN.Templates.AvaloniaApplication
```

Runs on Windows and Linux (X11 / Wayland; WSLg works). `OutputType=WinExe` only suppresses the
console window on Windows.

## Project layout

```text
├── version.json                        single source of truth for the version
├── Directory.Build.props               version.json -> <Version>/<AssemblyVersion>/...
├── Directory.Packages.props            central package versions (edit here to bump)
├── src/
│   ├── DMNSN.Templates.AvaloniaApplication/         the Avalonia app (UI, ViewModels, Views, DI, Serilog)
│   ├── DMNSN.Templates.AvaloniaApplication.Core/    domain + services (settings, Velopack update) + DMNSN.Core
│   ├── DMNSN.Templates.AvaloniaApplication.Core.Tests/   xUnit v2 + NSubstitute -> Core
│   └── DMNSN.Templates.AvaloniaApplication.Tests/        xUnit v2 + NSubstitute -> App
├── packaging/
│   ├── windows/build-installer.ps1     local Velopack build (Setup.exe + Portable.zip)
│   └── linux/build-deb.sh              .deb build
├── docs/
│   ├── windows-only.md                 how to target net10.0-windows + add a platform project
│   └── apt-repo-setup.md               optional self-hosted apt repository
└── cicd/jenkins/                       build -> test -> package (per platform) -> GitHub Release
```

## Configuration & logging

`src/DMNSN.Templates.AvaloniaApplication/appsettings.json` holds the Serilog config and an
`App` settings section. User overrides are written to
`%APPDATA%/DMNSN.Templates.AvaloniaApplication/settings.json` (Windows) /
`~/.config/DMNSN.Templates.AvaloniaApplication/settings.json` (Linux) by `SettingsService`.

## Auto-update

`Core/UpdateService` uses Velopack against **GitHub Releases**. Set the repo in
`appsettings.json`:

```json
"Update": { "GitHubRepoUrl": "https://github.com/<owner>/<repo>" }
```

Leave it empty and the updater is a no-op. Linux updates are delivered via the `.deb` / apt, not
Velopack.

## Releasing

The version lives only in `version.json`. Bump it by hand per [SemVer](https://semver.org/):

| Trigger | Result |
|---|---|
| Push to `feature/*` or `bugfix/*` | Jenkins builds + archives `<version>-dev.<BUILD_NUMBER>` artifacts |
| Push of tag `vX.Y.Z` | Jenkins packages the installer(s) and creates a GitHub Release; the tag **must** equal `version.json` |

The Windows installer stage needs a Windows Jenkins agent labelled
`dotnet10-sdk-windows && velopack`. Until one exists, scaffold with `--platforms linux` (the
default) and build `Setup.exe` locally with `packaging/windows/build-installer.ps1`. See
`cicd/README.md`.

## Swaps

- **MVVM:** CommunityToolkit.Mvvm by default. To use ReactiveUI instead, add `Avalonia.ReactiveUI`,
  make `ViewModelBase : ReactiveObject`, and `.UseReactiveUI()` in `Program.cs`.
- **Theme:** built-in `FluentTheme`. `Material.Avalonia` / `Semi.Avalonia` are drop-in style
  packages if you want a richer look.
- **Windows-only app:** see `docs/windows-only.md`.
