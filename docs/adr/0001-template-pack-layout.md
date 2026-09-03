# ADR 0001: Template pack layout and load-bearing packaging properties

## Status

Accepted - 2026-09-03.

## Context

This repo is a `dotnet new` template pack (`dmnsn-avalonia`), the sibling of `dmnsn-lib`
(`DMNSN.Templates.NugetLibrary`). It scaffolds a cross-platform Avalonia desktop application.
The goal is to make it installable while keeping agent-instruction files (`CLAUDE.md`, `GEMINI.md`,
`.codexrules`, `.github/copilot-instructions.md`) out of scaffolded output.

## Decisions

### 1. Body under `template/`; repo root is the packaging project

`.template.config/` sits at `template/.template.config/`. The root holds only
`DMNSN.Templates.AvaloniaApplication.Template.csproj` (`PackageType=Template`, compiles nothing),
`cicd/`, `docs/adr/` and the agent files.

The decisive reason is **exclusion by layout**. The alternative - body at the repo root plus an
`exclude` list in `template.json` - makes correctness depend on a list that must be updated every
time a new AI provider entry point is added. A file outside `template/` cannot leak. Identical to
`dmnsn-lib` ADR 0001.

### 2. Four packaging properties are load-bearing, enforced by a build target

`NoDefaultExcludes=true`, `EnableDefaultItems=false`, `IncludeBuildOutput=false` +
`NoWarn=$(NoWarn);NU5128`, and the explicit `<Content Include="template\**\*">` glob with
`.vs`/`.git`/`bin`/`obj`/`*.user` excluded. Omitting any one still produces a `.nupkg` that
installs while scaffolding a broken project.

`VerifyTemplateContent` (`AfterTargets="Pack"`) unzips the produced `.nupkg` and errors if
`.template.config/template.json`, `ide.host.json`, `template/.gitignore`, `template/version.json`
or any `.axaml` is missing, or if local working state leaked in. An MSBuild target, not a CI stage:
it makes a broken pack impossible to produce anywhere, because it is the project that fails.

### 3. Only folder-level `exclude` conditionals - no code-level `#if`

`--platforms` and `--skipCicd` drive `sources.modifiers` excludes of `packaging/<os>/**`,
`docs/apt-repo-setup.md` and `cicd/**`. The scaffolded Jenkinsfile self-distinguishes its cases via
a `PLATFORMS` env var it carries; `dotnet new` only seeds that default (via a `replaces` token).
There is no `//#if` inside `.cs` / `.axaml` / `.groovy`, so a scaffold cannot produce
half-processed source.

### 4. CLI flags are not kebab-cased

`--platforms`, `--skipCicd` - `dotnet new` takes option names verbatim from `template.json` symbol
names. Renaming `skipCicd` to `skip-cicd` would also break the `(skipCicd)` condition, where
`skip-cicd` parses as subtraction.

## Consequences

- Adding a second template to this repo needs restructuring; the convention is one repo per template.
- `logo.png` / `logo.ico` live at the repo root (package icon), separate from the scaffolded app's
  `Assets/app-icon.*`.
