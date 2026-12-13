# Upstream

- **Source:** https://github.com/dotnet-architecture/eShopModernizing (public, archived by its owner, read-only)
- **Commit:** `63bc9ec4414d7e281dc9f9d7bdcf70030950457d` (2023-10-25, head of `main` when imported)
- **Imported:** 2026-11-24
- **Licence:** MIT, copyright .NET Foundation and Contributors. The upstream `LICENSE` is kept beside this file.
- **Taken:** `LICENSE`, the whole `eShopLegacyMVCSolution/` folder (283 files) and the whole `eShopLegacyWebFormsSolution/` folder (174 files), unmodified.
- **Not taken:** the N-tier/WCF and "Modernized" solutions, deployment folders, docs and `nuget.exe`.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## What is in `eShopLegacyMVCSolution/`

| Project | Kind |
|---|---|
| `src/eShopLegacyMVC` | The legacy app: ASP.NET MVC 5.2.7 on .NET Framework 4.7.2, old-style csproj that restores `<PackageReference>` items (its `packages.config` is stale), EF 6.2, Autofac |
| `eShopLegacy.Utilities` | Old-style class library used by the app |
| `eShopPorted` | Upstream's own partial port: ASP.NET Core 2.2 and EF Core 2.2, still targeting .NET Framework 4.6.1 |

## What is in `eShopLegacyWebFormsSolution/`

| Project | Kind |
|---|---|
| `src/eShopLegacyWebForms` | The same catalog app on ASP.NET Web Forms: .NET Framework 4.7.2, 7 `.aspx` pages each with code-behind, old-style csproj with `packages.config`, EF 6.2, Autofac, FriendlyUrls, ScriptManager, log4net |

## What has been checked

The `Build legacy apps` workflow restores and compiles both solutions on a hosted Windows runner. For the MVC app it
also publishes the site, compiles its views, serves it with IIS Express on LocalDB (`UseMockData=false`, so the app
creates and seeds its own database through its EF6 initializer) and runs [`smoke/mvc/smoke.ps1`](smoke/mvc/smoke.ps1):
22 checks across the catalog list and paging, details, the picture route, the Web API 2 brand and file endpoints,
and create, edit, invalid edit and delete through the anti-forgery-protected forms.

Found by running it: `Controllers/Api/CatalogController2` carries `[Route("api")]` but is never discovered, because its
name does not end in "Controller", so `/api` is a 404.

Not checked: full IIS or full SQL Server, any page script in a browser, `UseMockData=true`, `UseCustomizationData=true`.

## Hand migration

`eShopMigratedMVC/` is not from upstream: it is the MVC app hand-migrated to ASP.NET Core on .NET 10 (EF6 kept),
started from an unmodified copy of `eShopLegacyMVCSolution/`. The workflow's "eShop migrated MVC (.NET 10)" job
builds it, runs it on Kestrel with LocalDB and the same database name, and runs the same `smoke/mvc/smoke.ps1`,
unchanged: 22 checks pass. Every problem met on the way is in
[eShopMigratedMVC/MIGRATION-LOG.md](eShopMigratedMVC/MIGRATION-LOG.md).

## The Web Forms app

The same workflow publishes the Web Forms app, compiles its pages, serves it on IIS Express with LocalDB
(`UseMockData=false`; its `Web.config` ships with `true`) and runs [`smoke/webforms/smoke.ps1`](smoke/webforms/smoke.ps1):
26 checks across the list and its page route, details, pictures, and create, edit and delete through postbacks with
ViewState and event validation. The checks were written from a probe run, so they pin what the app does, quirks
included:

- The validators run only in the browser: the code checks `ModelState.IsValid`, not `Page.IsValid`, so an empty name
  is saved, a price of `1.234` fails in EF6 (500) and `abc` in `decimal.Parse` (500).
- Unknown and deleted ids are 500s (`NullReferenceException`), not 404s.
- Tampered event validation and a corrupted ViewState are refused with 500s.

Not checked for Web Forms: page scripts in a browser (so client-side validation), `UseMockData=true`, the
`Site.Mobile.Master` view switcher.

## Web Forms hand migration

`eShopMigratedWebForms/` is not from upstream: it is the Web Forms app rewritten to ASP.NET Core Razor Pages on
.NET 10 (EF6 kept), started from an unmodified copy of `eShopLegacyWebFormsSolution/`. The workflow's "eShop migrated
Web Forms (.NET 10)" job builds it, runs it on Kestrel with LocalDB and the same database name, and runs
[`smoke/webforms-migrated/smoke.ps1`](smoke/webforms-migrated/smoke.ps1): the legacy checks, changed only where a
rewrite has to, each change marked `Changed:`. In run 45619685915, 26 of 26 pass, as do the legacy app's 26 with its
own script. The "compare-webforms" job requires the static files to match legacy's byte for byte (3 checked) and
reports the bundles. Every problem met on the way is in
[eShopMigratedWebForms/MIGRATION-LOG.md](eShopMigratedWebForms/MIGRATION-LOG.md).
