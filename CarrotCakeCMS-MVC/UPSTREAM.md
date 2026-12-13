# Upstream

- **Source:** https://github.com/ninianne98/CarrotCakeCMS-MVC (public, active). CarrotCake CMS, a template-based
  CMS on MVC 5 and SQL Server. The same author keeps a Web Forms version in a separate repository, which is not
  imported.
- **Commit:** `bfc5c38e` (2026-09-29), the head of `master`.
- **Imported:** 2026-12-12
- **Licence:** MIT. Upstream's `LICENSE` is kept in this folder; its README offers MIT or GPL-3.0.
- **Taken:** 2,382 files, unmodified: the whole tree at that commit, except the files listed below. Each file was
  checked against upstream's blob hash.
- **Not taken:** six `.gitattributes` files (the root one and five under `CMSComponents` and `WebComponents`), so
  this repo's own `* -text` keeps every file byte-for-byte, as for YAFNET.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

Found by quelvo's first scouting run (quelvo ADR 0215, issue #306); the owner chose it as the first **holdout** app,
in quelvo's `evals/manifests/holdout.json`. It is a common shape (MVC 5, OWIN, ASP.NET Identity) at the size of a
real product. As a holdout, only its totals are read: its causes are not studied, and no codemod is written for it.

## Shape

- Seven solutions. `CarrotCakeMVC.sln` holds the CMS's 8 projects, and `CarrotCakeMVC_All.sln` holds those plus the
  sample plugins. All 14 projects are old-style C# on .NET Framework 4.5, with `packages.config`. No test project.
  - `CMSAdmin` (`CMSAdminMVC.csproj`): the admin and site web app, MVC 5.3.
  - Libraries: `CMSCore`, `CMSData` (`CarrotCMSData`), `CMSComponents`, `CMSSecurity`, `CMSInterfaces`,
    `CMSDBUpdater`, `WebComponents`.
  - Plugins and samples: `PluginCalendarModule`, `PluginEventCalendarModule`, `PluginFAQ2Module`,
    `PluginPhotoGallery`, `LoremIpsum`, `Northwind`.
- 349 C# files, 30 controllers, 301 Razor views and 1 `.aspx` view.
- **Data access:** LINQ to SQL (6 `.dbml` models); Entity Framework 6 only under ASP.NET Identity 2.2 on OWIN.
  52 SQL scripts, including a Northwind sample database script.
- **Data:** SQL Server Express, connection strings to a local instance.

## What has been checked

- The licence of every package the solutions reference, on nuget.org: MIT, Apache-2.0, BSD-style, jQuery's, and
  Microsoft's .NET Library and ASP.NET licences. `jQuery.Validation` publishes no licence metadata; its upstream
  repository is MIT.
- No binaries are committed.

## Secret sweep

Nothing was removed for secrets: none were found. Connection strings use integrated security against a local SQL
Server Express. Passwords appear only as code, and email addresses only at `example.com`.
