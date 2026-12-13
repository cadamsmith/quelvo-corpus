# Upstream

- **Source:** https://github.com/umbraco/Umbraco-CMS (public, active). Umbraco is an open-source CMS. Version 8 is its
  last line on ASP.NET MVC 5 and .NET Framework.
- **Commit:** `4fbf8020` (2024-08-21), tag `release-8.18.15`, the last Umbraco 8 release.
- **Imported:** 2026-12-12
- **Licence:** MIT. Upstream's `LICENSE.md` is kept in this folder.
- **Taken:** 5,580 files, unmodified: the whole tree at that tag, except the files listed below. Each file was
  written from upstream's blob at upstream's path and checked against its hash.
- **Not taken:**
  - `.gitattributes` and `.gitignore` (three files), so this repo's own `* -text` keeps every file byte-for-byte, as
    for YAFNET;
  - one publish profile (`File export.pubxml`), which names a developer's local folder.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## The human port: ground truth in the same repository

Umbraco's own team moved the CMS to ASP.NET Core in version 9: tag `release-9.0.0` (`5bfab13d`) in the same
repository. Today's releases target modern .NET. Comparing Quelvo's output with version 9 compares it with what the
original authors did. The port is not imported.

## Why this app

The owner chose it (quelvo ADR 0205) to replace the UC Davis apps, whose shared toolkit (UcdArch) is licensed for
noncommercial use only. It is named in quelvo's Milestone 2 item "Second eval set" (apps with a human-made modern
port).

## Shape

- `src/umbraco.sln`: 8 old-style C# projects on .NET Framework 4.7.2, all with `<PackageReference>` and no
  `packages.config`. A shape no other corpus app has. The solution also holds the backoffice client, a Node/AngularJS
  build.
  - `Umbraco.Web.UI`: the web app, MVC 5.2 and Web API 2 on OWIN, with SignalR.
  - Libraries: `Umbraco.Core`, `Umbraco.Web`, `Umbraco.Examine` and `Umbraco.ModelsBuilder.Embedded`.
  - Tests: `Umbraco.Tests` (NUnit with Moq; 3,529 `[Test]`/`[TestCase]` attributes), `Umbraco.TestData` and
    `Umbraco.Tests.Benchmarks`.
- 3,223 C# files and 103 controller classes.
- **Packages:** LightInject (DI), NPoco (data access), Examine on Lucene.Net (search), Serilog, ClientDependency
  (bundling), ImageProcessor.
- **Data:** SQL Server or SQL Server CE.

## What has been checked

- The licence of every package the solution references, on nuget.org. MIT, Apache-2.0, BSD, MS-PL and LGPL dominate,
  with Microsoft's .NET Library licence for the ASP.NET packages; none is noncommercial or proprietary.
- No binaries are committed.
- The `Wide tier` workflow runs quelvo's wide-tier check on it, and quelvo's eval runs it through the codemods, the
  build → fix loop and the tests.

## Secret sweep

Nothing was removed for secrets: none were found. The connection strings point to SQL CE files in `|DataDirectory|`.
Passwords appear only as code (hashing, the unattended-install variable). The email addresses are the Umbraco team's
own and placeholders, in tests, seed data and package manifests, as published by them.
