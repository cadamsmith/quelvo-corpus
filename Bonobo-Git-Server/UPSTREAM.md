# Upstream

- **Source:** https://github.com/jakubgarfield/Bonobo-Git-Server (public, not archived, last push 2023-12)
- **Commit:** `6277ecfe1015b4612795bf8bb0f03ae2dd25b1ad` (2021-03-05, the head of `master`)
- **Imported:** 2026-12-09
- **Licence:** MIT, copyright Jakub Chodounsky. Upstream's `license.md` is kept beside this file.
- **Taken:** 465 files, unmodified: the solution, its 2 projects (whole folders), `get-git.msbuild` (the test
  project's build calls it), `license.md` and `readme.md`. Each file was written from upstream's blob for that commit,
  at upstream's path.
- **Not taken:** `Bonobo.Git.Server/App_Data/Git/` (150 files, 53 MB: a bundled Git for Windows and its tools, which
  the web project lists as `Content`), `appveyor.yml`, `changelog.md`, `contributing.md` and the editor settings files.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

A wide-tier app (quelvo ADR 0025, ADR 0150, quelvo issue #49). It brings Windows authentication, a target older
than any other app here, and a real test suite.

## Shape

- 2 old-style projects with `packages.config`, both on .NET Framework 4.6: the MVC 5.2.7 web app (152 `Compile`
  items, 39 Razor views) and an MSTest 2.1 test project (202 `TestMethod` attributes).
- EF 6.1.3 on SQLite (`System.Data.SQLite.EF6`), with SQL Server as a commented alternative; Unity 5 for
  dependency injection; LibGit2Sharp.
- Sign-in is chosen by an `AuthenticationProvider` appSetting: OWIN cookies, Windows, or WS-Federation (commented
  out). `<authentication mode="None" />`, so OWIN does the work.

## What has been checked

The `Wide tier` workflow runs quelvo's wide-tier check on it: `quelvo scan`, then every codemod alone and chained.
It fails if a codemod throws or changes its own output. quelvo's eval runs it through the codemods, the build → fix
loop and the tests (`evals/manifests/corpus.json`).

The `Bonobo replay` workflow records a signed-in session of the legacy app on IIS Express (`smoke/`), migrates
a copy with `quelvo migrate` plus one hand step, its cookie sign-in (`smoke/sign-in-hand-step.ps1`), and replays the
session against both (quelvo ADR 0238). The files under `smoke/` are this repo's own, not upstream's.

A secret sweep before import found nothing to remove. The connection strings use a SQLite file in `App_Data` or
SQL Server with integrated security, and there are no keys or certificates.
