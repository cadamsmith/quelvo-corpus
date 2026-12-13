# Upstream

- **Source:** https://github.com/YAFNET/YAFNET (public, active)
- **Commit:** `7435be389709e493854b09cdc622115e537544b8`, tag `v2.31.16` (2021-09-24), the last 2.x tag, on ASP.NET
  Web Forms.
- **Imported:** 2026-12-09
- **Licence:** Apache-2.0. Upstream's `LICENSE.md` is kept beside this file. Vendored code carries its own notices
  in its folders (`YAF.UrlRewriter/License.txt`, and the ServiceStack and Lucene.Net sources).
- **Taken:** 5,502 files, unmodified: `yafsrc/YAF.NET.sln`, the 19 projects it lists (whole folders), the files they
  use from outside their folders (`yafsrc/GlobalAssemblyInfo.cs`, `yafsrc/YetAnotherForum.NET.snk`, and the
  `Directory.Build.props`, `Directory.Build.targets` and `.snk` files in `yafsrc/Lucene.Net/` and
  `yafsrc/ServiceStack/`), `LICENSE.md` and `README.md`. Each file was written from upstream's blob for that commit,
  at upstream's path.
- **Not taken:** `yafsrc/Tools/` (a language-sync tool outside the solution, with its `.exe`), `yafsrc/deploy/`,
  `yafsrc/packages/repositories.config`, the build scripts, `CHANGES.md`, `.gitattributes` and `.gitignore`.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

**Paths that differ only by case.** Upstream has both `controls/` and `Controls/`, `pages/` and `Pages/` (and
`pages/admin/` and `Pages/admin/`), and `resources/` and `Resources/` under `yafsrc/YetAnotherForum.NET/`, holding
different files. They are kept exactly. On a case-insensitive file system (Windows, default macOS) each pair checks
out into one folder. On Linux they are separate, so a project item written with the other casing is not found there.

## Why this app

A wide-tier app (quelvo ADR 0150, quelvo issue #49). It is the first real Web Forms app at scale in the corpus, and
it has no EF.

## Shape

- 19 projects, all on .NET Framework 4.7.2. Only the web project, `YetAnotherForum.NET/YAF.csproj`, is old-style
  with `packages.config` (398 `Compile` items, 180 `.aspx`/`.ascx`/`.master` files with code-behind). The other 18
  are already SDK-style, so the codemods must leave them alone: the YAF libraries, plus vendored source copies of
  ServiceStack (OrmLite, Text, Common, Interfaces) and Lucene.Net (5 projects).
- Data access is ServiceStack OrmLite on SQL Server, no EF. Autofac 6 for dependency injection, Web API 2.2 (5.2.7).
  Forms authentication with YAF's own ASP.NET Membership and Role providers.
- **No `Web.config`.** Upstream ships `recommended.web.config` (and Azure and upgrade variants) for the installer to
  copy, plus `db.config`, `mail.config` and `UrlRewriter.config` included from it.
- No test projects.
- Every project is strong-named with upstream's published `.snk` files.

## What has been checked

The `Wide tier` workflow runs quelvo's wide-tier check on it: `quelvo scan`, then every codemod alone and chained.
It fails if a codemod throws or changes its own output. quelvo's eval runs it through the codemods and the
build → fix loop (`evals/manifests/corpus.json`).

## Secret sweep

Nothing was removed:

- The connection string in `db.config` uses SQL Server with integrated security. The commented example with a user
  and password holds the placeholders `YOURUSER` and `YOURPASSWORD`.
- The `machineKey` in `recommended.web.config` and `recommended-azure.web.config` is a commented-out sample value,
  published by upstream.
- The `.snk` files are upstream's published strong-name keys. Strong naming is identity, not security.
