# Upstream

- **Source:** https://github.com/opserver/Opserver (public, active; MIT). Stack Exchange's monitoring system,
  known there as "status". Today's `main` runs on ASP.NET Core.
- **Commit:** `9fa9c21d` (2017-08-19), "Fix NuGet bug.": the last commit before upstream moved to `<PackageReference>`
  (`d40a2472`, the next day) and later to ASP.NET Core.
- **Imported:** 2026-12-12
- **Licence:** MIT. Upstream's `license.txt` is kept in this folder.
- **Taken:** 597 files, unmodified: the whole tree at that commit, except the files listed below. Each file was
  checked against upstream's blob hash.
- **Not taken:**
  - `packages/` (154 files): restored NuGet package contents, committed upstream. They include
    `Microsoft.Net.Compilers` 2.1.0, whose licence does not allow redistribution. The eval restores the packages from
    nuget.org instead;
  - `.gitattributes` and `.gitignore`, so this repo's own `* -text` keeps every file byte-for-byte, as for YAFNET.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

Found by quelvo's first scouting run (quelvo ADR 0215, issue #306); the owner chose it as the first **tuning** app,
in quelvo's `evals/manifests/scouting.json`. It is MVC 5 without Entity Framework, a shape the EF6-heavy corpus
lacks, at moderate size.

## Shape

- `Opserver.sln`: 2 old-style C# projects on .NET Framework 4.6, with `packages.config`. No test project.
  - `Opserver`: the web app, MVC 5.2.3, 26 controllers, 111 Razor views, bundling through Web Optimization.
  - `Opserver.Core`: the monitoring providers (SQL Server, Redis, Elasticsearch, HAProxy, WMI dashboards, CloudFlare,
    exception logs, Jira and PagerDuty) and Active Directory sign-in.
- 253 C# files.
- **Packages:** Dapper, Jil and Sigil, StackExchange.Redis, MiniProfiler, StackExchange.Exceptional,
  UnconstrainedMelody.
- **Data:** no database of its own: it reads the systems it monitors, with settings in JSON files.

## What has been checked

- The licence of every package the solution references, on nuget.org: MIT, Apache-2.0, MS-PL, BSD-style, and
  Microsoft's .NET Library and ASP.NET licences. `Microsoft.Net.Compilers` (Microsoft's non-redistributable library
  licence) is restored, not committed, as for eShopModernizing and Bonobo.
- No binaries are committed outside `packages/`, which is not taken.

## Secret sweep

Nothing was removed for secrets: none were found. Passwords appear only as code (settings properties and arguments).
The JSON settings examples use placeholders and `example.com`-style addresses.
