# DMNSN.Templates.AvaloniaApplication

A `dotnet new` template for a **cross-platform (Windows + Linux) Avalonia desktop application**.

```bash
dotnet new install DMNSN.Templates.AvaloniaApplication
dotnet new dmnsn-avalonia -n Acme.Cockpit
```

The scaffolded app builds, tests and runs on Windows and Linux with no hand-editing beyond
`version.json` and one update-feed URL in `appsettings.json`.

## What it scaffolds

```text
Acme.Cockpit/
├── .gitignore · .gitattributes · .editorconfig · nuget.config
├── README.md
├── version.json                        single source of truth for the version
├── global.json                         pins the .NET SDK to 10.0.x
├── Directory.Build.props               version.json -> <Version>
├── Directory.Packages.props            central package versions
├── Acme.Cockpit.slnx
├── src/
│   ├── Acme.Cockpit/                    the Avalonia app (net10.0, CommunityToolkit.Mvvm, Serilog)
│   └── Acme.Cockpit.Core/              domain + services (settings, Velopack update) + DMNSN.Core
├── src/Acme.Cockpit.Core.Tests/       xUnit v2
├── src/Acme.Cockpit.Tests/           xUnit v2
├── packaging/
│   ├── windows/build-installer.ps1     local Velopack build
│   └── linux/build-deb.sh              .deb build
└── cicd/jenkins/                       build -> test -> package (per platform) -> release
```

## Parameters

| Parameter | Default | Effect |
|---|---|---|
| `-n`, `--name` | `DMNSN.AvaloniaApp1` | Renames the folder, projects, namespaces and solution |
| `--platforms` | `linux` | `both` \| `windows` \| `linux` — which OS packaging is scaffolded and which Jenkins stages run |
| `--updateSource` | `github` | `github` \| `folder` — where Jenkins publishes a release and where the installed app looks for updates |
| `--packId` | the project name | The installer's id (Velopack pack id): install folder and prefix of the release files |
| `--exeName` | the project name | The program file's name without extension (the app project's `AssemblyName`) |
| `-s`, `--skipCicd` | `false` | Omits `cicd/` entirely |

```bash
dotnet new dmnsn-avalonia -n Acme.Cockpit --platforms both
```

`--platforms` defaults to `linux` because the Windows installer (Velopack `vpk pack`) needs a
**Windows Jenkins agent** labelled `dotnet10-sdk-windows && velopack` — see `cicd/README.md` in the
scaffolded output. With that agent, scaffold with `--platforms both` or `--platforms windows` (or
edit `PLATFORMS` at the top of `cicd/jenkins/Jenkinsfile`).

The flags are `--platforms` / `--updateSource` / `--packId` / `--exeName` / `--skipCicd`, not
`--skip-cicd`: `dotnet new` derives CLI option names verbatim from the symbol names in
`template.json` and does not kebab-case them.

### Where releases go: `--updateSource`

| | `github` (default) | `folder` |
|---|---|---|
| Jenkins publishes | a GitHub Release on the tag | Velopack's files into a folder on an NFS export, which a web server serves over HTTPS |
| The app updates from | `Update:GitHubRepoUrl` (the repository has to be public) | `Update:FeedUrl`, e.g. `https://example.com/releases/{channel}` |
| Tags that release | `vX.Y.Z` | `vX.Y.Z` (channel `win`, the stable one) and `vX.Y.Z-dev.N` (channel `beta`) |
| Fits | an open-source app | a private repository, or a host of your own |

The app code is the same for both: the scaffold only seeds the pipeline (`UPDATE_SOURCE` in the
Jenkinsfile and the release job's tag filter). An app can move from one to the other later with
those two edits and its `appsettings.json`. A Windows-only app with its own installer id and
program file name, publishing to a folder:

```bash
dotnet new dmnsn-avalonia -n Acme.Cockpit --platforms windows --updateSource folder \
    --packId Acme.Cockpit --exeName Cockpit
```

That scaffolds `src/Acme.Cockpit/` building `Cockpit.exe`, packed as `Acme.Cockpit-win-Setup.exe`.
Why it is built this way: [ADR 0005](docs/adr/0005-update-source-github-releases-or-https-folder.md).

## What the scaffolded app is

- **Avalonia 12** on `net10.0` (cross-platform; `OutputType=WinExe` only suppresses the console
  window on Windows). `app.manifest` is kept — it is Windows-only-consumed.
- **CommunityToolkit.Mvvm** (`ObservableObject` / `[ObservableProperty]` / `[RelayCommand]`).
  Swap for ReactiveUI if you prefer — the README in the scaffold notes where.
- **`Microsoft.Extensions.DependencyInjection`** wired in `App.axaml.cs`; **Serilog** configured
  from `appsettings.json`.
- **Velopack** for install + in-app auto-update (`Setup.exe` on Windows, `.deb` on Linux), from
  GitHub Releases or from a plain HTTPS folder, with update channels (`win`, `beta`). The About
  page checks for an update and installs it.
- **Central Package Management** — all versions in `Directory.Packages.props`, with `DMNSN.Core`
  as the shared baseline dependency.
- **`net10.0-windows` + a platform project** is a documented recipe in the scaffold's
  `docs/windows-only.md`, not the default.

## Repository layout

This repo is the template *pack*, not an application:

```text
/
├── DMNSN.Templates.AvaloniaApplication.Template.csproj   packages template/ - compiles nothing
├── cicd/jenkins/Jenkinsfile                              publishes THIS pack to nuget.org
├── docs/adr/                                             why it is built this way
├── CLAUDE.md · GEMINI.md · .codexrules · .github/        agent instructions - repo root only
└── template/                                             ← exactly what `dotnet new` emits
    └── .template.config/
```

Agent-instruction files live at the repo root and the template body lives under `template/`, so
they are excluded from scaffolded output **by layout** rather than by an exclusion list.

### Working on the template

```bash
dotnet pack DMNSN.Templates.AvaloniaApplication.Template.csproj -c Release

dotnet new install ./bin/Release/DMNSN.Templates.AvaloniaApplication.1.0.0.nupkg
dotnet new dmnsn-avalonia -n Acme.Cockpit -o .scaffold-test/acme

cd .scaffold-test/acme              # dotnet reads global.json from the current directory up
dotnet build -warnaserror
dotnet test
cd ../..

dotnet new uninstall DMNSN.Templates.AvaloniaApplication
```

`dotnet pack` self-verifies: a `VerifyTemplateContent` target inspects the produced `.nupkg` and
fails the build if `.template.config/`, `template/.gitignore`, `template/version.json`,
`template/global.json`, or any `.axaml` is missing, or if local working state (`.vs`, `bin`, `obj`) leaked in.
