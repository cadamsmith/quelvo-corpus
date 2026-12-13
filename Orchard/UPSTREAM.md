# Upstream

- **Source:** https://github.com/OrchardCMS/Orchard (public, maintained). Orchard 1.x is the open-source CMS on
  ASP.NET MVC 5 and .NET Framework.
- **Commit:** `78ee4efb` (2025-10-10), the head of the `1.10.x` branch when imported.
- **Imported:** 2026-12-12
- **Licence:** BSD-3-Clause. Upstream's `LICENSE.txt` and `CREDITS.txt` are kept in this folder.
- **Taken:** 7,241 files, unmodified: the whole tree at that commit except `.gitattributes` and `.gitignore`, so this
  repo's own `* -text` keeps every file byte-for-byte, as for YAFNET. Each file was written from upstream's blob at
  upstream's path and checked against its hash.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## The modern version

Orchard Core (https://github.com/OrchardCMS/OrchardCore) is the same project's ASP.NET Core successor. It is a
rewrite, not a port, so it is weak ground truth: it shows where the authors went, not how they moved this code. It is
not imported.

## Why this app

The owner chose it (quelvo ADR 0205) to replace the UC Davis apps, whose shared toolkit (UcdArch) is licensed for
noncommercial use only. It keeps the NHibernate shape they brought, and adds MVC 5 at a scale no other corpus app has.

## Shape

- `src/Orchard.sln`: 95 entries, mostly old-style C# projects with `packages.config`. 81 of them target .NET Framework
  4.8; a few tools target 4.0 or 4.5. `src/Orchard.Azure/` has two Azure solutions.
  - `Orchard.Web`: the web app, MVC 5.2.7 and Web API 2.
  - `Orchard.Framework` and `Orchard.Core`.
  - 69 modules and 7 themes, each its own project under `Orchard.Web/`.
  - 11 test projects: NUnit 2.5 with Moq (1,324 `[Test]`/`[TestCase]` attributes), plus SpecFlow specs.
- 3,544 C# files, 875 Razor views and 113 controller classes.
- **Packages:** Autofac 3.5 (DI and module loading), NHibernate 4.1 with FluentNHibernate, Lucene.Net, log4net,
  OWIN.
- **Committed binaries:** only SQL Server CE's runtime and build tools (MSBuild Community Tasks, SlowCheetah, XML
  transforms), all freely redistributable.

## What has been checked

- The licence of every package the solution references, on nuget.org. BSD, Apache-2.0, MIT, MS-PL and LGPL
  (NHibernate) dominate, with Microsoft's .NET Library licence for the ASP.NET packages; none is noncommercial or
  proprietary.
- The `Wide tier` workflow runs quelvo's wide-tier check on it, and quelvo's eval runs it through the codemods, the
  build → fix loop and the tests.

## Secret sweep

Nothing was removed for secrets: none were found.
- The only connection string is Azure's local development storage.
- A profiling script posts a placeholder admin password (`profiling-secret`) to a local site.
- The email addresses belong to the authors of bundled JavaScript libraries, as published by them.
