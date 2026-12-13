# Upstream

- **Source:** https://github.com/BlogEngine/BlogEngine.NET (public, not archived, last push 2023-08)
- **Commit:** `95c84261ed94402f45094c1fda85afbbf6f4d833` (2023-01-12, the head of `master`)
- **Imported:** 2026-12-09
- **Licence:** MS-RL (Microsoft Reciprocal License) for the code, Creative Commons for the docs, as upstream's
  `README.md` says ("Copyright and License"). Upstream has no licence file, so its `README.md` is kept beside this
  file as the statement. GitHub detects no licence. MS-RL is file-level copyleft: a published migrated fork keeps
  the MS-RL files under MS-RL and must include the licence text.
- **Taken:** 2,156 files, unmodified: everything under `BlogEngine/` (the solution and its 3 projects), the three
  assemblies `BlogEngine.Core` references from `lib/` by `HintPath` (`ajaxminify/AjaxMin.dll`, `blogml/BlogML.dll`,
  `ICSharpCode.SharpZipLib.dll`), and `README.md`. Each file was written from upstream's blob for that commit, at
  upstream's path.
- **Not taken:** the rest of `lib/` (`System.Web.Http.dll`, `nuget/` and a SyntaxHighlighter source copy, which no
  project references), `.gitignore`.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

A wide-tier app (quelvo ADR 0150, quelvo issue #49), and the planned second deep-tier app in Milestone 2 (quelvo
issue #3). It brings a real Web Forms app mixed with Razor, a Web API, and the oldest target here.

## Shape

- 3 old-style projects with `packages.config`, all on .NET Framework 4.5:
  - `BlogEngine.NET`: a Web Site-style web application project (153 `Compile` items) with 48 `.aspx`/`.ascx`/`.master`
    files and 37 Razor `.cshtml` files (themes and widgets), Web API 2.2 (5.2.3), SimpleInjector 3.1;
  - `BlogEngine.Core`: the library (237 `Compile` items);
  - `BlogEngine.Tests`: MSTest on the old `Microsoft.VisualStudio.QualityTools.UnitTestFramework` reference
    (61 `TestMethod` attributes) and Coded UI.
- No EF: an XML file store in `App_Data`, with SQL Server, MySQL, SQLite and SQL CE providers set up by
  `BlogEngine.NET/setup/` (which holds `MySql.Data.dll` and `System.Data.SQLite.dll`).
- `BlogEngine.Core` is strong-named with upstream's `key.snk`.

## What has been checked

The `Wide tier` workflow runs quelvo's wide-tier check on it: `quelvo scan`, then every codemod alone and chained.
It fails if a codemod throws or changes its own output. quelvo's eval runs it through the codemods, the build → fix
loop and the tests (`evals/manifests/corpus.json`). Not yet run or recorded: that is the deep-tier item in quelvo #3.

## Secret sweep

Nothing was removed, because nothing here is a secret of anyone's. Kept as upstream publishes them:

- **A fixed `machineKey`** (`validationKey` and `decryptionKey`) in `BlogEngine.NET/Web.Config` and in the five
  sample configs under `setup/`. It is the same published value in every BlogEngine download. Upstream's README tells
  installers to replace it after a 2019 exploit report. It stays because the config codemods have to handle a real
  `machineKey`; it must never be used by a running copy reachable from outside.
- **The default `admin` account** in `App_Data/users.xml`, stored as a password hash, as shipped.
- **`BlogEngine.Core/key.snk`**, upstream's published strong-name key. Strong naming is identity, not security.
