# ADR 0003: Cross-platform by default; the `platforms` symbol

## Status

Accepted - 2026-09-03. The Windows Jenkins agent this ADR waits for exists since 2026-12-25 and the
Windows stage is wired to it (ADR 0005); the default of `platforms` is still `linux`.

## Context

The template should scaffold an app that builds and runs on Windows and Linux out of the box, while
still supporting Windows-only apps and letting a team pick which OS installers CI produces.

## Decision

### Cross-platform is the default

`net10.0` (see ADR 0002). Windows-only is a documented opt-in (`docs/windows-only.md` +
`dotnet new --platforms windows`), not a fork of the template.

### One `platforms` choice symbol: `both | windows | linux`, default `linux`

It does two things:

1. **Excludes packaging trees** via `sources.modifiers`: `(platforms != 'linux')` drops
   `packaging/linux/**`, `(platforms != 'windows')` drops `packaging/windows/**`,
   `(platforms == 'windows')` drops `docs/apt-repo-setup.md`.
2. **Seeds the pipeline default**: a `replaces` token puts the chosen value into
   `PLATFORMS = '...'` at the top of `cicd/jenkins/Jenkinsfile`. The Jenkinsfile's two `Package`
   sub-stages gate on that env var (`beforeAgent true` so an unused Windows agent is never
   allocated).

### Default is `linux`, not `both`

Because the Windows installer stage needs a Windows Jenkins agent that does not exist yet (ADR
0004). `linux` gives a scaffold whose pipeline is green immediately. A team with the agent scaffolds
`--platforms both` or flips `PLATFORMS` after the fact - one edit, no template change.

## Consequences

- A dpkg-legal lowercase package id is needed for `packaging/linux/`. A `pkgid` derived symbol
  (`lowerCase` of `name`) supplies it; `Acme.Cockpit` -> `acme.cockpit` (periods are dpkg-legal).
- `--platforms windows` scaffolds a still-cross-platform `net10.0` app (only the packaging is
  Windows-only); switching the TFM to `net10.0-windows` is the separate step in `docs/windows-only.md`.
