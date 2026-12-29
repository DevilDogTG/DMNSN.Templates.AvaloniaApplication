# DMNSN.Templates.AvaloniaApplication

<!--
  Scaffolded from the `dmnsn-avalonia` template. Replace this file with your app's own README;
  keep the "Building", "Running" and "Releasing" sections useful.
-->

A cross-platform (Windows + Linux) Avalonia desktop application.

## Building

Needs a .NET 10 SDK. `global.json` accepts any 10.0.x and never a newer major version, so a machine
that also has .NET 11 builds with the same major version as Jenkins. `dotnet` looks for that file from
the current folder up: run the commands below in the repository.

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
├── global.json                         pins the .NET SDK to 10.0.x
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
└── cicd/jenkins/                       build -> test -> package (per platform) -> release
```

## Configuration & logging

`src/DMNSN.Templates.AvaloniaApplication/appsettings.json` holds the Serilog config and an
`App` settings section. User overrides are written to
`%APPDATA%/DMNSN.Templates.AvaloniaApplication/settings.json` (Windows) /
`~/.config/DMNSN.Templates.AvaloniaApplication/settings.json` (Linux) by `SettingsService`.

## Auto-update

`Core/UpdateService` uses Velopack and reads the `Update` section of `appsettings.json`. Fill in
one source; with both empty the updater is off.

```json
"Update": {
  "FeedUrl": "https://example.com/releases/{channel}",
  "Channel": "",
  "GitHubRepoUrl": ""
}
```

| Setting | Meaning |
|---|---|
| `FeedUrl` | A plain HTTPS folder that holds Velopack's feed file (`releases.<channel>.json`) and packages. `{channel}` is replaced with the channel being checked, for a host that serves one folder per channel. Wins over `GitHubRepoUrl`. |
| `GitHubRepoUrl` | `https://github.com/<owner>/<repo>`: the app updates from the repository's GitHub Releases. Read without a token, so the repository has to be public. |
| `Channel` | Empty: follow the channel this copy was packed for (`win` for a stable version, `beta` for a pre-release). A value switches the installed copy to that channel on its next update, even when the newest version there is lower. |

The About page has the two buttons: **Check for updates** and, once a version is found,
**Install and restart**. The app also checks once by itself each time it starts: a found version
shows only as the status on the About page, and nothing is downloaded before a click. Remove the
call of `CheckForUpdatesAtStartupAsync` in `App.axaml.cs` to check only on a click. A check that fails (offline,
feed down, wrong URL) is logged and the app keeps running.

A copy that was not installed by Velopack (`dotnet run`, a debugger) skips the check. Linux updates
are delivered via the `.deb` / apt, not Velopack.

## Releasing

The version lives only in `version.json`. Bump it by hand per [SemVer](https://semver.org/):

| Trigger | Result |
|---|---|
| Push to `feature/*` or `bugfix/*` | Jenkins builds + archives `<version>-dev.<BUILD_NUMBER>` artifacts |
| Push of tag `vX.Y.Z` | Jenkins packages the installer(s) and publishes the release on the channel `win`; the tag **must** equal `version.json` |
| Push of tag `vX.Y.Z-dev.N` | Folder update source only: the same, on the channel `beta`; `X.Y.Z` **must** equal `version.json` |

Where a release is published is `UPDATE_SOURCE` at the top of `cicd/jenkins/Jenkinsfile`: a GitHub
Release, or a folder that a web server serves. The Windows installer stage needs a Windows Jenkins
agent labelled `dotnet10-sdk-windows && velopack`. Without one, keep `PLATFORMS = 'linux'` and
build `Setup.exe` locally with `packaging/windows/build-installer.ps1`. See `cicd/README.md`.

The installer's id and the program file's name are set apart from the project name: `PACK_ID` and
`EXE_NAME` in the Jenkinsfile, `<AssemblyName>` in the app project. Do not change the installer id
once a version is in users' hands: Velopack treats another id as another application.

## Swaps

- **MVVM:** CommunityToolkit.Mvvm by default. To use ReactiveUI instead, add `Avalonia.ReactiveUI`,
  make `ViewModelBase : ReactiveObject`, and `.UseReactiveUI()` in `Program.cs`.
- **Theme:** built-in `FluentTheme`. `Material.Avalonia` / `Semi.Avalonia` are drop-in style
  packages if you want a richer look.
- **Windows-only app:** see `docs/windows-only.md`.
