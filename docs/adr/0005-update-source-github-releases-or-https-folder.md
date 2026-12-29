# ADR 0005: Update source - GitHub Releases or a plain HTTPS folder

## Status

Accepted - 2026-12-25. Decided by the maintainer (the folder source, its channels, full packages,
the publish step) and worked out in this repo (how the template carries both). Amends ADR 0002
decision 6 and ADR 0004 decisions 1 to 4.

## Context

ADR 0004 gave a scaffolded app one release path: Jenkins creates a GitHub Release, and the app
updates from it with Velopack's `GithubSource`. That source reads the repository without a token,
so it only works for a public repository. An app in a private repository, or one whose maintainer
wants installers on a host of their own, had no path.

Four more things were open or wrong in the template as it stood:

- Nothing in the scaffolded app called `IUpdateService`: an installed copy never checked for an
  update.
- The Windows stage ran `dotnet tool update --global vpk`. The Windows agent runs builds as a
  non-admin service account and pins one `vpk` on the machine PATH.
- The signing block ran on every build and failed the build when no signing credential existed.
- The pipeline builds develop versions as `X.Y.Z-dev.N`, and `Directory.Build.props` gave that
  string to `AssemblyVersion`, which the compiler refuses (CS7034). No develop build could pass.

## Options considered

### Where the two sources live

- **A. Replace GitHub Releases with the folder.** One path to maintain. Rejected: the GitHub path
  is the right one for an open-source app and was chosen for this template on 2026-09-03; the new
  need does not cancel it.
- **B. Two scaffolds of the app code, picked with template conditionals.** A folder app would carry
  no GitHub code. Rejected: ADR 0001 decision 3 keeps `#if` out of scaffolded source, and two
  copies of `UpdateService` or of the Jenkinsfile drift apart.
- **C. One app code that picks the source from its settings, one Jenkinsfile that gates its release
  stage on a seeded variable.** Chosen. Cost: a folder app carries the few lines of the GitHub path
  and a dormant `Release` stage.

### How the folder is filled

- **`vpk upload local` into an NFS export**, from a Linux pod. Chosen: it is Velopack's own tool,
  it merges the feed file and prunes old releases, and it needs no new service.
- An S3-compatible store with `vpk upload s3`. Rejected for now: a stateful service to run and back
  up.
- Release files baked into the web server's image. Rejected: the image grows with every release.

## Decisions

### 1. A template choice `--updateSource github|folder`, default `github`

It seeds two things through `replaces` tokens, the mechanism `--platforms` already uses:
`UPDATE_SOURCE` in the scaffolded Jenkinsfile, and the tag filter of `jobs/app_release.groovy`
(a `switch` generator). A scaffold made without the option publishes as it did before.

### 2. The app picks its source at run time

`UpdateSettings` (the `Update` section of `appsettings.json`) has `FeedUrl`, `Channel` and
`GitHubRepoUrl`. `FeedUrl` set: Velopack's `SimpleWebSource` on that folder. Else `GitHubRepoUrl`
set: `GithubSource`, as before. Both empty: the updater is off.

`FeedUrl` may contain `{channel}`. A host that serves one folder per channel is then reached with
one setting. The placeholder is filled in by `ChannelFeedSource`, a small `IUpdateSource` around
`SimpleWebSource`: the update manager's effective channel is not public, but it is passed to the
source on every check.

`Channel` empty leaves `ExplicitChannel` null, which is what Velopack recommends: a copy follows
the channel it was packed for. A value sets `ExplicitChannel` and `AllowVersionDowngrade`, so a
copy can move from `beta` to `win` even when `win` is behind. After the move the copy stays there
by itself, because the package it installed was packed for that channel.

No member of `IUpdateService` throws. The update manager is built on first use inside a `try`; a
copy that Velopack did not install skips the check; a failed check or download is logged.
`DownloadAndApplyAsync` returns `false` instead of throwing.

### 3. The About page is the caller

`AboutViewModel` gets a check command and an install-and-restart command. Nothing is downloaded
before the user clicks.

Changed 2026-12-29: the app also runs the check command once at startup. Its result is only the
status on the About page. Before, a check at startup was left to each app.

### 4. Channels follow the version; full packages only

`X.Y.Z` is packed for the channel `win` (Velopack's default on Windows, the stable one),
`X.Y.Z-dev.N` for `beta`, in both modes. Tags: `vX.Y.Z` always; `vX.Y.Z-dev.N` only with the folder
source, where the tag's `X.Y.Z` has to equal `version.json`. With GitHub Releases nothing is
published on `beta`.

`vpk pack --delta None`: every update replaces the whole version, and a clean workspace can pack a
release without the previous one on disk.

### 5. The Windows stage uses what the agent provides

Labels `dotnet10-sdk-windows && velopack`. The stage does not install or update `vpk`; it fails
when `vpk` is not on PATH. Because the agent keeps its workspace, the stage empties its output
folders first and deletes the workspace afterwards. A 60 minute timeout that includes the wait for
the agent is what makes "the agent is off" a failed build (ADR 0004 decision 4 assumed that without
providing it). The packed files are stashed for the release stage.

Signing is behind `SIGN_WINDOWS` (default `false`) and goes through `vpk pack --signParams`, which
signs the program files before packing and `Setup.exe` after. The stage is self-contained: it uses
nothing under `packaging/windows/`, so `PLATFORMS` can still be switched on a Linux-only scaffold
with one edit (ADR 0003).

### 6. `Publish to folder`: a pod of its own with the NFS export

The stage runs in a second pod whose YAML mounts the export. It runs
`vpk upload local --outputDir <packed files> --channel <channel> --path
<mount>/<RELEASE_SUBDIR>/<channel> --keepMaxReleases <RELEASE_KEEP>`, and copies a `.deb` to
`<RELEASE_SUBDIR>/linux/`. The NFS server and export path are literal, marked values in that pod's
YAML: a pod is created before the `environment` block is read. The sub-folder, the number of
releases kept and the pinned `vpk` version are `environment` settings. `vpk` is taken from the
build image when it has one; else the stage installs the pinned version for that build.

`vpk upload local` runs under `flock` on a lock file in the release sub-folder. Each tag is a job of
its own, so `disableConcurrentBuilds()` does not keep two tags apart, and `vpk` reads, merges and
rewrites the channel's feed file: two publishers at once could lose a release from it. The lock is
on the share and not in Jenkins (the `lock` step) because it then needs no plugin and also holds
for a publisher that is not this pipeline. It needs an export with file locking.

### 7. Installer id and program file name are set apart from the project name

`--packId` and `--exeName`, each defaulting to the project name (`coalesce` generator). The app
project states `<AssemblyName>`; the Jenkinsfile (`PACK_ID`, `EXE_NAME`), the local installer
script and the `.deb` script read the same seeded names, and each checks that the published file
exists before packing.

### 8. A pre-release version builds

`Directory.Build.props` gives `AssemblyVersion` and `FileVersion` the numeric part of the version
and `InformationalVersion` the whole of it.

## Consequences

**Easier:** an app in a private repository can ship and update itself; one app can have a stable
and a beta audience; an app can change its update source without re-scaffolding (two pipeline edits
and its settings).

**Harder:** two release stages to keep working. Stable and beta are separate folders: a copy on
`beta` sees a stable version only if it is also published there, or after switching channel. The
`.deb` copies in `linux/` are never pruned.

**Public surface.** Template parameters: three added, defaults unchanged. Scaffolded C#:
`AddCoreServices` takes `UpdateSettings` instead of a string, `UpdateService`'s constructor
likewise, and `IUpdateService.DownloadAndApplyAsync` returns `Task<bool>` instead of `Task`. That
breaks nothing in the field: scaffolded code is copied, not referenced, and no version of this pack
was published before this change.

**Checked, and not.** On a Windows workstation with `vpk` 1.2.0: every scaffold case builds with
`-warnaserror` and passes its tests; the Windows stage's PowerShell, taken from the scaffolded
Jenkinsfile and run as Jenkins runs it, packs a stable and a pre-release version; a copy installed
from the portable zip updated on `beta`, moved to `win` by a settings edit, and kept running with
an unreachable and with a malformed feed URL; `vpk upload local` pruned at `--keepMaxReleases` and
took the same release twice. Not run anywhere yet: either Jenkinsfile on Jenkins, the publish pod
with a real NFS export, the Windows agent, a signed build, the GitHub `Release` stage.

**Follow-up:** the first scaffolded app's first tag is the real test of the pipeline. `platforms`
can default to `both` once the Windows agent is permanent.
