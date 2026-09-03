# CI/CD

Jenkins builds this application, packages an installer per platform, and - on a `vX.Y.Z` tag -
creates a GitHub Release with the installers attached.

```text
cicd/jenkins/
├── Jenkinsfile          Checkout -> Prepare -> Build & Test -> Package (parallel) -> Release
├── jobs/
│   ├── app_develop.groovy    feature/* , bugfix/*  -> build + archive <version>-dev.<N>
│   └── app_release.groovy    tags vX.Y.Z           -> package + GitHub Release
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
| Push of tag `vX.Y.Z` | tag **must** equal `version.json`; packages the installer(s); creates/updates the GitHub Release `vX.Y.Z` and uploads `Setup.exe`, `<id>-<version>-full.nupkg`, `RELEASES` and `*_amd64.deb` |

## Platforms

`PLATFORMS` at the top of `jenkins/Jenkinsfile` (seeded from `dotnet new --platforms`) is `both`,
`windows` or `linux`. It gates the two `Package` sub-stages.

- **Linux `.deb`** runs on the standard `dotnet10-sdk` Linux pod.
- **Windows `Setup.exe`** runs on a Jenkins agent labelled **`dotnet10-sdk-windows && velopack`**.
  Velopack's `vpk pack` only builds a Windows installer on Windows - a Linux node cannot
  cross-build it. Until such an agent exists:
  - keep `PLATFORMS = 'linux'` (the default) so releases still ship the `.deb`, and
  - build `Setup.exe` locally on a dev box with `packaging/windows/build-installer.ps1`.

  When the agent is added, set `PLATFORMS = 'both'`. If the agent is offline during a release the
  build fails fast rather than shipping a half-complete tag - re-run it once the agent is back
  (the GitHub Release upload is idempotent).

## GitHub Release credential

The `Release` stage needs a `github-pat` credential (username/PAT) with **Contents: write** on the
target repo. Set `GITHUB_REPO` at the top of `jenkins/Jenkinsfile` to `owner/repo`.

## Auto-update

`Core/UpdateService` pulls updates from the app repo's GitHub Releases via Velopack `GithubSource`.
Set the repo in `src/<App>/appsettings.json`:

```json
"Update": { "GitHubRepoUrl": "https://github.com/<owner>/<repo>" }
```

Linux updates are delivered through the `.deb` / an apt repository (see `docs/apt-repo-setup.md`),
not Velopack.
