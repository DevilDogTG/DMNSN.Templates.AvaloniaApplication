# ADR 0004: Jenkins CI, GitHub Releases, and the Windows executor requirement

## Status

Accepted - 2026-09-03. Amended by ADR 0005 (2026-12-25): GitHub Releases is now one of two places a
scaffolded app can publish to; the Windows stage is no longer dormant by design, uses the agent's
pinned `vpk`, and signs only on request; the feed file is `releases.<channel>.json`.

## Context

`dmnsn-lib` publishes its pack to nuget.org via Jenkins. This template follows the same house CI
(Jenkins, not GitHub Actions), but a scaffolded *application* is not a NuGet package - it needs
installers and a release channel.

## Decisions

### 1. Template pack -> nuget.org; scaffolded app -> GitHub Release, both driven by Jenkins

- Repo-root `cicd/jenkins/Jenkinsfile`: pack -> verify -> smoke (scaffold matrix, build, test) ->
  `dotnet nuget push` to nuget.org. Linux pod only.
- Scaffolded `template/cicd/jenkins/Jenkinsfile`: on a `vX.Y.Z` tag, package the installer(s) and
  call the **GitHub Releases REST API** (`github-pat`, Contents: write) to create-or-get the
  release and upload assets. Not GitHub Actions - Jenkins drives it.

### 2. Velopack feed = the app repo's GitHub Releases

`Core/UpdateService` uses Velopack `GithubSource` (repo URL from `appsettings.json`). No separate
feed host. The release upload therefore must include `Setup.exe` **and** `<id>-<version>-full.nupkg`
**and** `RELEASES` - `GithubSource` reads `RELEASES` from the latest release, so uploading only
`Setup.exe` means auto-update silently finds nothing. Linux auto-update is via apt / the `.deb`,
not Velopack.

### 3. The Windows installer needs a Windows executor

Velopack's `vpk pack` builds a Windows `Setup.exe` only on Windows - it assembles a native Win32
setup stub. `dotnet publish -r win-x64 --self-contained` cross-compiles the payload on Linux, but
not the installer. There is no supported cross-build, and the official `dotnet/sdk` Windows images
still need a Windows container host.

Resolution: the Windows `Package` sub-stage targets `agent { label 'dotnet10-sdk-windows &&
velopack' }` and is **dormant** - `PLATFORMS` defaults to `linux`, and the label matches nothing
until a Windows Jenkins agent is provisioned (tracked in the `windows-jenkins-builder-node` and
`wire-windows-installer-into-avalonia-template` plans). Meanwhile `packaging/windows/build-installer.ps1`
builds `Setup.exe` on a dev box.

### 4. Cross-agent handoff via `stash` / `unstash`; fail-fast if the agent is offline

The Windows stage stashes `artifacts/windows/**`; the Linux `Release` stage unstashes both OS
outputs and does the upload. If the Windows agent is offline at tag time the build fails rather
than shipping a half-complete tag - a re-run is safe because the release create-or-get and
delete-then-upload make it idempotent.

### 5. The pack's own Smoke stage stays Linux-only

It scaffolds `--platforms windows` / `both` and only `dotnet build -warnaserror` (no `vpk`), so the
template keeps shipping without a Windows executor. Real installer end-to-end is a scaffolded-repo
manual test.

## Consequences

- The scaffolded pipeline needs `github-pat` (Contents: write) and `curl` in the build image
  (already present) - no `gh` CLI, keeping "no infra change to scaffold".
- Turning Windows CI on later is one edit (`PLATFORMS = 'both'`) plus standing up the agent.
