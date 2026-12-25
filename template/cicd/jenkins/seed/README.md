# One-time Jenkins bootstrap for this application

Nothing under `cicd/` runs until you do this once, per repo. After that, editing
`cicd/jenkins/jobs/*.groovy` and pushing is enough - the seed job re-applies them.

## Steps

1. **Fill in the TODOs** in `cicd/jenkins/jobs/app_release.groovy` and `app_develop.groovy`:
   the repository owner/name/URL and the Jenkins folder this app sits under. The two files must
   agree on the folder.

2. **Create the seed job** in Jenkins:
   - New Item -> Pipeline, name it e.g. `DMNSN/Apps/<AppName>/seed`.
   - Pipeline -> *Pipeline script from SCM*, Git, this repo, branch `main`,
     Script Path `cicd/jenkins/seed/Jenkinsfile`.
   - Save.

3. **Authorize the seed job to run Job DSL in the sandbox**: install the `authorize-project`
   plugin (controller config) and, on the seed job, set *Configure -> Authorization ->
   "Run as a specific user"* (a user with permission to create jobs). Without this the build
   fails immediately with "script not yet approved" / "must configure to run as a specific user".

4. **Run the seed job.** It creates `DMNSN/Apps/<AppName>/{release,develop}` multibranch jobs.
   Each then scans the repo and runs `cicd/jenkins/Jenkinsfile`.

## Credentials the pipeline expects

| ID | Type | Used for |
|---|---|---|
| `github-pat` | Username/password (a PAT) | branch/tag discovery and HTTPS checkout; with `UPDATE_SOURCE = 'github'` also creating the GitHub Release |
| `harbor-pull-credentials` | dockerconfigjson (namespace secret, not a Jenkins credential) | pulling the `dotnet10-sdk` build image |
| `signing-cert-base64` / `signing-cert-password` | Secret text (only with `SIGN_WINDOWS = 'true'`) | Authenticode-signing the Windows program files and `Setup.exe`: the `.pfx` as base64, and its password |

With `UPDATE_SOURCE = 'folder'` the pipeline needs no credential to publish: the `Publish to folder`
stage writes to an NFS export named in its own pod. Fill in the two `TODO` lines there (server and
export path) before the first release tag - see `../../README.md`.

## Filename rule

Job DSL derives a Groovy class name from each `.groovy` filename, so filenames take **lowercase
and underscores only** - no dots, no hyphens. Keep them `app_release.groovy` / `app_develop.groovy`.
