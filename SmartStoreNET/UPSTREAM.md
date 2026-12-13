# Upstream

- **Source:** https://github.com/smartstore/SmartStoreNET (public, not archived, last push 2023-06)
- **Commit:** `626ce90f4d3d5f0828be8eb781eec3d39273cd75`, tag `4.2.0` (2021-12-17), the latest release tag.
- **Imported:** 2026-12-09
- **Licence:** GPL-3.0. Upstream's `LICENSE.txt` and `CREDITS.txt` are kept beside this file. GPL stays GPL: a
  published migrated fork must be GPL-3.0 too.
- **Human port:** https://github.com/smartstore/Smartstore (AGPL-3.0), the same product rewritten by its own team for
  ASP.NET Core. It is the ground truth to compare against. It is not imported.
- **Taken:** 5,199 files, unmodified: all of `src/` (both solutions, all 25 projects, and the shared files they import:
  `.nuget/`, `FixRazorIntellisense.targets`, `AssemblySharedInfo.cs`, `AssemblyVersionInfo.cs`), `lib/Telerik/`
  (`Telerik.Web.Mvc.dll`, GPL-3.0 per `CREDITS.txt`, referenced by 8 projects), `LICENSE.txt`, `CREDITS.txt` and
  `README.md`. Each file was written from upstream's blob for that commit, at upstream's path.
- **Not taken:**
  - `lib/SmartStore.Licensing/SmartStore.Licensing.dll`, a closed binary with no source and no licence stated in
    the repo. `SmartStore.Admin.csproj` references it, so that reference does not resolve here.
  - The rest of `lib/` (NUnit runner, SQL CE and C++ runtime binaries, MSBuild extensions and others that no project
    references by `HintPath`).
  - `assets/`, the build scripts (`build.bat`, `ClickToBuild.cmd`, `ClickToTest.cmd`, `SmartStoreNET.proj`,
    `SmartStoreNET.Tasks.Targets`), `how-to-build.txt` and `changelog.md`.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

Wide tier and eval (quelvo ADR 0151, quelvo issue #49). It is on quelvo #3's "second eval set" line. It is the first
corpus app with a human-made modern port, and the first with a plugin architecture.

## Shape

- 25 old-style projects with `packages.config`, all on .NET Framework 4.7.2:
  - 3 libraries (Core, Data, Services: 582 `Compile` items);
  - 3 presentation projects (the MVC 5.2.7 web app, the admin area as its own project, the web framework);
  - 12 plugins, each its own MVC project loaded at run time;
  - 5 NUnit 2.6.3 test projects with RhinoMocks;
  - 2 tools (a WinForms packager and a Web API client).
- 679 Razor views, no Web Forms.
- EF 6.4.4 code-first with 191 migration files. Autofac 5 with MVC and Web API integration. OData through
  `Microsoft.AspNet.OData` 5.10 in the Web API plugin.
- `src/SmartStoreNET.Minimal.sln` is upstream's smaller solution. The eval builds every solution at the top of the
  folder, so both.

## What has been checked

The `Wide tier` workflow runs quelvo's wide-tier check on it: `quelvo scan`, then every codemod alone and chained.
It fails if a codemod throws or changes its own output. quelvo's eval runs it through the codemods, the build → fix
loop and the tests (`evals/manifests/corpus.json`).

## Secret sweep

Nothing was removed. `Config/ConnectionStrings.config` holds only commented examples. The long `<value>` strings in
`SmartStore.Data/Migrations/*.resx` are EF model snapshots, not keys. `TestSettings.Password` in
`SmartStore.Services.Tests/App.config` is the placeholder `password`. There are no certificates or key files.
