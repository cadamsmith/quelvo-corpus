# Upstream

- **Source:** https://github.com/NuGet/NuGetGallery (public, active)
- **Commit:** `14e370ad90860be6e19c8daf8094eef9ba03d078` (2020-11-04, a merge of `dev` into `main`)
- **Imported:** 2026-11-26
- **Licence:** Apache-2.0, copyright .NET Foundation. Upstream's `LICENSE.txt`, `COPYRIGHT.txt` and `CREDITS.txt`
  are kept beside this file.
- **Taken:** 2,151 files, unmodified: the 18 projects in `NuGetGallery.sln` (whole folders), the solution, and the
  root files they use (`Directory.Build.props`, `NuGet.config`, `sign.thirdparty.props`, `.editorconfig`, `.nuget/`,
  `src/CommonAssemblyInfo.cs`, `src/Frontend.ruleset`, `tests/NuGet.Config`). Every file was compared with
  upstream's blob hash for that commit.
- **Not taken:** the 7 csproj outside the solution (functional, web UI and load tests, and their solution),
  `tools/`, `content/`, `docs/`, the build and deploy scripts, `.github/` and `.vs/`.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this commit

It is a wide-tier app (quelvo ADR 0025, quelvo issue #49): only scanned and run through the codemods, never built
or run. Today's `main` is mostly SDK-style. This commit is the last merge to `main` before upstream's first SDK-style
conversion (`NuGetGallery.Core`, 2020-11-11), so all 25 csproj in the tree are old-style and every project targets
.NET Framework 4.7.2. Upstream's later conversions are a partial human port to compare against.

## Shape

- 18 projects: the MVC 5 web app (`src/NuGetGallery`, 793 `Compile` items), core, services and entities
  libraries, database migration tools, console jobs, and 7 xUnit test projects.
- EF6 code-first with migrations (EF 6.4 preview; 342 files in `src/NuGetGallery/Migrations`), Autofac with OWIN,
  MVC 5.2.3 with Web API 2 and OData feeds, a few `.aspx` error pages and a Dynamic Data admin area.
- Old-style csproj that all restore `<PackageReference>` items. The only `packages.config` is the solution-level
  `.nuget/packages.config`.

## What has been checked

The `Wide tier` workflow runs quelvo's wide-tier check on it: `quelvo scan`, then every codemod alone and chained.
It fails if a codemod throws or changes its own output.

A secret sweep before import found nothing to remove. The `machineKey` in `Web.config` is an empty
`<EncryptedData/>` placeholder, the connection strings are LocalDB with integrated security, and the one
certificate file (`tests/NuGetGallery.Facts/TestData/certificate.cer`) is a public certificate with no private key.
