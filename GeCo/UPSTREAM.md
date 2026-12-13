# Upstream

- **Source:** https://github.com/Consiglio-Regionale-della-Lombardia/GeCo (public, maintained: last push 2026-09)
- **Commit:** `1ec3893baabe5aae85262ffad152cd315dc8ea79` (2026-09-15, the head of `main`)
- **Imported:** 2026-12-09
- **Licence:** AGPL-3.0. Upstream's `LICENSE` is kept beside this file. A published migrated fork must be AGPL-3.0
  too, with its source offered to anyone who uses it over a network.
- **Taken:** 565 files, unmodified: `Sources/GC.sln` and its three projects (`Sources/GC/`, `Sources/GC_Public/`,
  `Sources/GC_Auth_2/`), `LICENSE` and `README.md`. Each file was written from upstream's blob for that commit, at
  upstream's path.
- **Not taken, for safety:**
  - `Sources/GC/web-di-test.config`: it holds a working password for the council's internal test database.
  - The four publish profiles (`*.pubxml`): FTP accounts and deployment targets.
  - `Sources/GC/foto/`: 4 photos of people.
  - The PDFs in `Sources/GC/filesAllegati/` and `Sources/GC_Public/filesAllegatiAmmTrasp/`: real council documents.
  - `Sources/GC/Bin/` and `Sources/GC_Public/Bin/`: third-party binaries, among them Microsoft ReportViewer, which is
    proprietary. They were AjaxControlToolkit, iTextSharp, iTextSharp XMLWorker, ReportViewer (Common, WebForms,
    WinForms), RSClientPrint and Npo.Fractions.
  - `publiccode.yml`: it names a council employee.
- **Not taken, not needed:** `Database/` and `Sources/GeCo.Database/` with `GC.Database.sln` (a SQL Server database
  project and data scripts), `Documents/`, `Screenshots/` and `Struttura.PNG`.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

Wide tier and eval (quelvo ADR 0152). It was found by searching GitHub code for Web Forms patterns. It is a public
body's own line-of-business app (councillor management for the Lombardy regional council), still maintained in 2026.
It is also the corpus's first example of the **ASP.NET Web Site project** shape, which Quelvo does not handle yet.

## Shape

- `GC.sln` holds two **Web Site projects** with no project file, `GC` (the back office) and `GC_Public` (the public
  site), plus one old-style Web Application project, `GC_Auth_2` (sign-in, .NET Framework 4.7.2, `packages.config`).
- `GC` is 109 `.aspx` pages with code-behind, user controls, `App_Code` and `App_WebReferences`, on ADO.NET (44 code files) and
  `SqlDataSource` (100 files). Its references came from `Bin/`.
- Passwords are stored as MD5 hashes (`Utility.getMd5Hash`), and single sign-on between `GC_Auth_2` and `GC` uses a
  shared-secret helper whose secret is a placeholder ("CAMBIA-QUESTA-CHIAVE-LUNGA-E-SEGRETA", Italian for "change
  this long, secret key").
- No test projects. Code and UI are in Italian.

**What Quelvo sees today:** `quelvo scan` and the codemods find only `GC_Auth_2` (869 lines). The two Web Site
projects are invisible to them, so the eval measures only `GC_Auth_2` until Quelvo handles that shape.

## What has been checked

The `Wide tier` workflow runs quelvo's wide-tier check on it: `quelvo scan`, then every codemod alone and chained.
It fails if a codemod throws or changes its own output. quelvo's eval runs it through the codemods and the
build → fix loop (`evals/manifests/corpus.json`).

## Secret sweep

Besides the files left out above, nothing was removed. The sample configs (`web.config.txt`) hold `[SERVER]` and
`[PASSWORD]` placeholders. The email addresses are `example.com` samples and the supplier's support address.
