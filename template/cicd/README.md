# CI/CD

Jenkins builds this application, packages an installer per platform, and - on a release tag -
publishes the release: as a GitHub Release, or into a folder that a web server serves.

```text
cicd/jenkins/
├── Jenkinsfile          Checkout -> Prepare -> Build & Test -> Package (parallel) -> Release | Publish to folder
├── jobs/
│   ├── app_develop.groovy    feature/* , bugfix/*  -> build + archive <version>-dev.<N>
│   └── app_release.groovy    release tags          -> package + publish the release
└── seed/                one-time bootstrap - see seed/README.md
```

## Three layers

| Layer | Answers | Where |
|---|---|---|
| Seed | which job definitions get applied | `seed/Jenkinsfile` (+ a Pipeline job you create once) |
| Jobs | which jobs exist and what triggers them | `jobs/*.groovy` |
| Pipeline | what a build actually does | `jenkins/Jenkinsfile` |

A change to a lower layer has no effect until the layer above runs. **Editing `jobs/*.groovy` does
nothing until the seed job runs again.**

## Version model

`version.json` is the single source of truth. Bump it by hand per SemVer. The pipeline never writes
to the repo:

| Trigger | Result |
|---|---|
| Push to `feature/*` / `bugfix/*` | `dotnet build -warnaserror` + `dotnet test`; artifacts archived as `<version>-dev.<BUILD_NUMBER>` |
| Push of tag `vX.Y.Z` | the tag **must** equal `version.json`; packages the installer(s) and publishes the release on the channel `win` |
| Push of tag `vX.Y.Z-dev.N` | folder update source only; `X.Y.Z` **must** equal `version.json`; the same, on the channel `beta` |

The update channel follows the version: `X.Y.Z` is `win` (Velopack's default channel on Windows,
the stable one), a pre-release `X.Y.Z-dev.N` is `beta`. An installed copy follows the channel it
was packed for, so each channel has its own `Setup.exe`. A copy on `beta` sees a stable version only
if that version is also published on `beta`, or once the copy switches channel (`Update:Channel` in
`appsettings.json`).

## Platforms

`PLATFORMS` at the top of `jenkins/Jenkinsfile` (seeded from `dotnet new --platforms`) is `both`,
`windows` or `linux`. It gates the two `Package` sub-stages.

- **Linux `.deb`** runs on the standard `dotnet10-sdk` Linux pod.
- **Windows `Setup.exe`** runs on a Jenkins agent labelled **`dotnet10-sdk-windows && velopack`**.
  Velopack's `vpk pack` only builds a Windows installer on Windows - a Linux node cannot
  cross-build it. What the label promises, and what the stage relies on:
  - the .NET 10 SDK and Git. Newer SDKs may be installed next to it: `global.json` keeps the build
    on 10.0.x, and the build fails when no 10.0.x SDK is there;
  - **`vpk` on the machine PATH, pinned** to the version of the `Velopack` package in
    `Directory.Packages.props` (1.2.0). The stage never installs or updates `vpk`: the build
    account is not an administrator. It fails with a clear message when `vpk` is missing.

  The agent keeps its workspace between builds, so the stage empties its output folders first and
  deletes the workspace when it ends. It gives up after 60 minutes, and that clock already runs
  while the stage waits for the agent: an agent that is switched off fails the build instead of
  leaving it queued. Run the build again once the agent is back; publishing the same version
  twice is safe.

  Without such an agent, keep `PLATFORMS = 'linux'` and build `Setup.exe` locally on a dev box with
  `packaging/windows/build-installer.ps1`. The stage itself uses nothing under `packaging/windows/`,
  so a scaffold made with `--platforms linux` gets Windows packaging by setting `PLATFORMS` alone.

The package is built with `vpk pack --delta None --channel <channel>`: full packages only, so every
update replaces the whole version and no earlier release has to be on disk to pack a new one.
`PACK_ID` is the installer's id and `EXE_NAME` the program file (`<AssemblyName>` of the app
project); both are at the top of the Jenkinsfile.

### Signing (optional)

`SIGN_WINDOWS = 'true'` in the Jenkinsfile signs the program files and `Setup.exe` through
`vpk pack --signParams`. It needs the two credentials in `seed/README.md`. Neither the password nor
the job's workspace path may contain a space or a double quote. Unsigned installers work, but Windows
SmartScreen warns the user.

## Where a release goes: `UPDATE_SOURCE`

`UPDATE_SOURCE` at the top of `jenkins/Jenkinsfile` (seeded from `dotnet new --updateSource`) is
`github` or `folder`. It gates the two release stages. To switch later, change it there **and** the
tag filter in `jobs/app_release.groovy` (both forms are written in that file), then run the seed
job again.

### `github`: a GitHub Release

The `Release` stage creates or updates the GitHub Release `vX.Y.Z` and uploads everything the
`Package` stages made: `<id>-win-Setup.exe`, `<id>-win-Portable.zip`, `<id>-<version>-full.nupkg`,
the feed file `releases.win.json` and `*_amd64.deb`. It needs a `github-pat` credential
(username/PAT) with **Contents: write** on the target repo. Set `GITHUB_REPO` at the top of the
Jenkinsfile to `owner/repo`. The app reads these releases without a token, so the repository has to
be public.

### `folder`: a folder that a web server serves

The `Publish to folder` stage runs in a pod of its own that mounts an NFS export, and copies the
files there with `vpk upload local`:

```text
<NFS export>/<RELEASE_SUBDIR>/
├── .publish.lock   empty; the pipeline's lock, see below
├── win/      <id>-win-Setup.exe, <id>-win-Portable.zip, <id>-<version>-full.nupkg, releases.win.json
├── beta/     <id>-beta-Setup.exe, <id>-beta-Portable.zip, <id>-<version>-beta-full.nupkg, releases.beta.json
└── linux/    *_amd64.deb   (only with a Linux platform; never deleted by the pipeline)
```

`vpk upload local` merges the new release into the channel's feed file and deletes the packages of
releases beyond the newest `RELEASE_KEEP`. `Setup.exe` and `Portable.zip` carry no version in their
names, so a download link stays the same from release to release.

Every tag builds in a job of its own, so two tags can reach this stage at the same moment. `vpk`
reads the feed file, merges and writes it back, and two publishers side by side could lose one of
the two releases from the feed. The stage therefore runs `vpk upload local` under `flock` on
`<RELEASE_SUBDIR>/.publish.lock`: one publisher at a time, for every pod that mounts the export.
A publisher waits up to 10 minutes for the lock and then fails the build. The export has to
support file locks (NFSv4, or NFSv3 with its lock service; not a mount with `nolock`).

Settings, all in `jenkins/Jenkinsfile`:

| Setting | Where | Meaning |
|---|---|---|
| NFS `server` and `path` | the pod YAML of the `Publish to folder` stage (marked `TODO`) | the export that holds the release files; it must be writable for the user the build container runs as |
| `RELEASE_SUBDIR` | `environment` | sub-folder of the export; the channels are folders inside it |
| `RELEASE_KEEP` | `environment` | releases kept per channel |
| `VPK_VERSION` | `environment` | `vpk` version the stage installs for the build when the image has none; keep it equal to the `Velopack` package and to the Windows agent's `vpk` |

Any web server that serves the sub-folder over HTTPS will do; the app only reads files. Do not let
it cache the feed files, `Setup.exe` or `Portable.zip`: they change in place. The versioned
`.nupkg` files never change and can be cached for long. The app asks for the feed file with a query
string (`?arch=...&os=...`), which a static server ignores.

## Auto-update

`Core/UpdateService` reads the `Update` section of `src/<App>/appsettings.json`:

```json
"Update": {
  "FeedUrl": "https://example.com/releases/{channel}",
  "Channel": "",
  "GitHubRepoUrl": ""
}
```

- `folder`: set `FeedUrl` to the public URL of `<RELEASE_SUBDIR>`, with `{channel}` where the
  channel's folder goes.
- `github`: set `GitHubRepoUrl` to `https://github.com/<owner>/<repo>` and leave `FeedUrl` empty.
- `Channel` empty follows the channel the copy was packed for. A value (`beta`, `win`) switches
  the installed copy to that channel on its next update.

Both empty switches the updater off. Linux updates are delivered through the `.deb` / an apt
repository (see `docs/apt-repo-setup.md`), not Velopack.
