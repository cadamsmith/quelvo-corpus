# quelvo-corpus

Legacy .NET apps used by [Quelvo](https://github.com/cadamsmith/quelvo) for evals, hand migrations and case studies.
Public, alongside [Quelvo](https://github.com/cadamsmith/quelvo). Quelvo's `evals/manifests/` reference each app here by
commit SHA. This repo started fresh on 2026-12-13 from a private one; issue and PR numbers in older notes refer to that
private archive.

## Layout

| Path | What | Licence |
|---|---|---|
| `eShopModernizing/` | Imported copies of the legacy MVC and Web Forms solutions from `dotnet-architecture/eShopModernizing`, unmodified, and the hand migrations of the MVC app to .NET 10 in `eShopMigratedMVC/` and of the Web Forms app to Razor Pages in `eShopMigratedWebForms/` (see each one's `MIGRATION-LOG.md`). See [eShopModernizing/UPSTREAM.md](eShopModernizing/UPSTREAM.md). | MIT (upstream's) |
| `NuGetGallery/` | Imported copy of the NuGet Gallery solution at a 2020 commit, unmodified. A wide-tier app: scanned and run through the codemods by the `Wide tier` workflow, never built or run. See [NuGetGallery/UPSTREAM.md](NuGetGallery/UPSTREAM.md). | Apache-2.0 (upstream's) |
| `Bonobo-Git-Server/` | Imported copy of Bonobo Git Server at its 2021 `master`, unmodified, without its bundled Git for Windows. A wide-tier app, also in quelvo's eval. See [Bonobo-Git-Server/UPSTREAM.md](Bonobo-Git-Server/UPSTREAM.md). | MIT (upstream's) |
| `BlogEngine.NET/` | Imported copy of BlogEngine.NET at its 2023 `master`, unmodified. A wide-tier app, also in quelvo's eval; the planned second deep-tier app. See [BlogEngine.NET/UPSTREAM.md](BlogEngine.NET/UPSTREAM.md). | MS-RL (upstream's README) |
| `YAFNET/` | Imported copy of YetAnotherForum.NET at tag `v2.31.16`, unmodified: the solution only. A wide-tier app, also in quelvo's eval. See [YAFNET/UPSTREAM.md](YAFNET/UPSTREAM.md). | Apache-2.0 (upstream's) |
| `SmartStoreNET/` | Imported copy of SmartStoreNET at tag `4.2.0`, unmodified, without its closed licensing binary. A wide-tier app, also in quelvo's eval; its human port is `smartstore/Smartstore`. See [SmartStoreNET/UPSTREAM.md](SmartStoreNET/UPSTREAM.md). | GPL-3.0 (upstream's) |
| `Chiro-Gap/` | Imported copy of Chiro's GAP (a youth organisation's member administration) at its 2017 `dev`, unmodified: the main solution and the three tool projects it references. A wide-tier app, also in quelvo's eval. See [Chiro-Gap/UPSTREAM.md](Chiro-Gap/UPSTREAM.md). | Apache-2.0 (upstream's) |
| `GeCo/` | Imported copy of GeCo (Lombardy regional council) at its 2026 `main`, unmodified, without a test config holding a password, publish profiles, photos, council PDFs and bundled binaries. A wide-tier app, also in quelvo's eval. See [GeCo/UPSTREAM.md](GeCo/UPSTREAM.md). | AGPL-3.0 (upstream's) |
| `Umbraco8/` | Imported copy of Umbraco CMS at tag `release-8.18.15` (2024), the last version on MVC 5 and .NET Framework, unmodified, without `.gitattributes`/`.gitignore` and one publish profile. A wide-tier app, also in quelvo's eval; its human port is Umbraco 9 (`release-9.0.0`, same repo). See [Umbraco8/UPSTREAM.md](Umbraco8/UPSTREAM.md). | MIT (upstream's) |
| `Orchard/` | Imported copy of Orchard CMS 1.x at the `1.10.x` head `78ee4efb` (2025), unmodified, without `.gitattributes`/`.gitignore`. A wide-tier app, also in quelvo's eval; its successor Orchard Core is a rewrite. See [Orchard/UPSTREAM.md](Orchard/UPSTREAM.md). | BSD-3-Clause (upstream's) |
| `Opserver/` | Imported copy of Stack Exchange's Opserver at a 2017 commit, the last before its move to `PackageReference`, unmodified, without its committed `packages/` folder. Quelvo's first scouting **tuning** app (quelvo ADR 0215). See [Opserver/UPSTREAM.md](Opserver/UPSTREAM.md). | MIT (upstream's) |
| `CarrotCakeCMS-MVC/` | Imported copy of CarrotCake CMS (MVC 5) at its 2026 `master`, unmodified, without its `.gitattributes` files. Quelvo's first scouting **holdout** app (quelvo ADR 0215): only its totals are read. See [CarrotCakeCMS-MVC/UPSTREAM.md](CarrotCakeCMS-MVC/UPSTREAM.md). | MIT (upstream's) |
| `ModernWorkplaceConcierge/` | Imported copy of ModernWorkplaceConcierge (Microsoft 365 automation over Microsoft Graph, MVC 5 with SignalR) at its 2022 head, unmodified, without `.gitattributes`/`.gitignore`. Quelvo's second scouting **tuning** app (quelvo ADR 0215). See [ModernWorkplaceConcierge/UPSTREAM.md](ModernWorkplaceConcierge/UPSTREAM.md). | MIT (upstream's) |
| `joinrpg-net/` | Imported copy of JoinRPG (LARP organiser site) at a 2019 commit, the last before its move to `PackageReference`, unmodified, without `.gitattributes`/`.gitignore`. Quelvo's second scouting **holdout** app (quelvo ADR 0215): only its totals are read. See [joinrpg-net/UPSTREAM.md](joinrpg-net/UPSTREAM.md). | MIT (upstream's) |
| `MarloweFleet/` | **Invented** for this repo: vehicle maintenance for a made-up depot operator. `Fleet/` is one MVC 5 app with fat controllers, direct EF6 (EDMX) access, inline role checks, ELMAH and spreadsheet, PDF, email and file side effects; `Platform/` is `Tidewater.Platform`, the internal shared package it restores from a stand-in private feed (`.feed/`). Replayed end to end with side-effect stubs. See [MarloweFleet/README.md](MarloweFleet/README.md). | MIT ([LICENSE](MarloweFleet/LICENSE)) |
| `PinecrestBookings/` | **Invented** for this repo: room bookings for a made-up community centre. MVC 5 with static helpers over `HttpContext.Current`, role filter attributes, two JSON serializers, ordered bundles and a small NUnit 2 project. Replayed signed in, against itself and against its migration. See [PinecrestBookings/README.md](PinecrestBookings/README.md). | MIT ([LICENSE](PinecrestBookings/LICENSE)) |
| `tools/` | The scripts CI uses to run the apps and Quelvo's recorder in them. See [tools/README.md](tools/README.md). | MIT ([LICENSE](tools/LICENSE)) |

## Rules

- **Imported apps keep their licence file and an `UPSTREAM.md`** naming the source repo, commit and what was taken.
  Check the licence before importing, and again before publishing anything derived from it.
- **Imported trees stay byte-for-byte as upstream.** `.gitattributes` turns off line-ending conversion for that reason.
  Migrated output goes on a branch or in a sibling folder, never over the original.
- **Invented apps are invented.** No code, names, connection strings or keys copied from any real app.
  Open-source libraries may appear as NuGet packages or as the library files a package installs.
- **No customer code, recordings or secrets**, the same as in `quelvo`.

## Licence

Each imported app keeps its upstream licence (table above). The invented apps, `tools/` and the workflows are MIT.
