# Upstream

- **Source:** https://github.com/nicolonsky/ModernWorkplaceConcierge (public; MIT). A web app that automates
  Microsoft 365 cloud tasks (Intune and Conditional Access configuration exports and imports) through Microsoft Graph.
- **Commit:** `ef036f4a` (2022-07-11), "Update README.md": upstream's head, which still uses `packages.config`.
- **Imported:** 2026-12-12
- **Licence:** MIT. Upstream's `LICENSE.md` is kept in this folder.
- **Taken:** 394 files, unmodified: the whole tree at that commit, except the files listed below. Each file was
  checked against upstream's blob hash.
- **Not taken:**
  - `.gitattributes` and `.gitignore`, so this repo's own `* -text` keeps every file byte-for-byte, as for YAFNET.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

Found by quelvo's second scouting run (quelvo ADR 0215, issue #306); the owner chose it as the second **tuning** app,
in quelvo's `evals/manifests/scouting.json`. It uses SignalR 2, which no other eval entry does, and OWIN OpenID
Connect sign-in, at small size.

## Shape

- `ModernWorkplaceConcierge.sln`: 1 old-style C# project on .NET Framework 4.7.2, with `packages.config`. No test
  project.
  - MVC 5.2.7 and Web API 2, 10 controllers, 21 Razor views, bundling through Web Optimization.
  - A SignalR 2 hub that reports progress of long-running Graph calls to the browser.
  - OWIN startup with cookie and OpenID Connect authentication (Microsoft.Identity.Client).
- 45 C# files.
- **Packages:** Microsoft.Graph.Beta and Microsoft.Graph.Core, Microsoft.Identity.Client, Microsoft.Owin.Security.*,
  Microsoft.AspNet.SignalR, Newtonsoft.Json.
- **Data:** no database: it reads and writes the signed-in tenant through Microsoft Graph.

## What has been checked

- The licence of every package the solution references, on nuget.org: MIT, Apache-2.0, BSD-style, and Microsoft's
  .NET Library and ASP.NET licences.
- No binaries are committed, and no `packages/` folder.

## Secret sweep

Nothing was removed. The app secret in `Web.config` is a placeholder. `ApplicationInsights.config` and the shared
layout carry an Application Insights instrumentation key; it is kept, because the layout sends it to every visitor's
browser and Microsoft documents it as an identifier, not a secret. The GUIDs in `Helpers/` are Microsoft's well-known
first-party application ids.
