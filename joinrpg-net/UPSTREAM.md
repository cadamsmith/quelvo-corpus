# Upstream

- **Source:** https://github.com/joinrpg/joinrpg-net (public, active; MIT). The site that connects LARP organisers
  with players. Today's `master` runs on ASP.NET Core.
- **Commit:** `c18b0c43` (2019-02-01), "repair xunit runners": the last commit before upstream moved to
  `<PackageReference>` (`c7614be7`, the same day) and later to ASP.NET Core.
- **Imported:** 2026-12-12
- **Licence:** MIT. Upstream's `LICENSE.MD` is kept in this folder. The README at this commit says "Apache 2.0";
  the licence file says MIT here and at upstream's head, and the head README no longer names a licence. Both are on
  quelvo's list.
- **Taken:** 1,287 files, unmodified: the whole tree at that commit, except the files listed below. Each file was
  checked against upstream's blob hash.
- **Not taken:**
  - `.gitattributes` and `.gitignore`, so this repo's own `* -text` keeps every file byte-for-byte, as for YAFNET.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

Found by quelvo's second scouting run (quelvo ADR 0215, issue #306); the owner chose it as the second **holdout**
app, in quelvo's `evals/manifests/holdout.json`: only its totals are read. It is the corpus's most common shape
(MVC 5, Web API 2 and EF6 over many projects) with xUnit tests, so it shows whether fixes made on the tuning apps
generalise.

## Shape

- `Joinrpg.sln`: 35 old-style C# projects on .NET Framework 4.7.2 (one on 4.5.2), with `packages.config`.
  - `JoinRpg.Web`: MVC 5.2.3 and Web API 2, 33 controllers, 211 Razor views, OWIN Identity with external sign-in,
    Unity DI.
  - Domain, data (EF6), services, e-mail, export, Markdown and plugin projects.
  - 8 xUnit test projects, plus test helpers and mocks.
- 672 C# files.
- **Packages:** EntityFramework 6, Unity, Markdig, ClosedXML, QRCoder, HtmlSanitizer, BouncyCastle, mailgun_csharp,
  JetBrains.Annotations, xUnit and Shouldly.
- **Data:** SQL Server through EF6 code-first migrations; no database is committed.

## What has been checked

- The licence of every package the solution references, on nuget.org: MIT, Apache-2.0, MS-PL, BSD-style, and
  Microsoft's .NET Library and ASP.NET licences.
- No binaries are committed, and no `packages/` folder.

## Secret sweep

Nothing was removed. The one key in `Web.config` is a short development value for anti-forgery, and the connection
string uses LocalDB with integrated security. The shared layout carries an Application Insights instrumentation key;
it is kept, because the layout sends it to every visitor's browser and Microsoft documents it as an identifier, not
a secret.
