# 🧪 quelvo-corpus

[![Build legacy apps](https://github.com/cadamsmith/quelvo-corpus/actions/workflows/build-legacy.yml/badge.svg)](https://github.com/cadamsmith/quelvo-corpus/actions/workflows/build-legacy.yml)
[![Wide tier](https://github.com/cadamsmith/quelvo-corpus/actions/workflows/wide-tier.yml/badge.svg)](https://github.com/cadamsmith/quelvo-corpus/actions/workflows/wide-tier.yml)

The legacy ASP.NET apps that [**Quelvo**](https://github.com/cadamsmith/quelvo) is tested against. Quelvo migrates
.NET Framework apps to .NET 10 and proves the migrated app behaves the same; this repo holds the apps it proves that on.

- **Real apps, unmodified.** Open-source MVC 5, Web API and Web Forms apps, copied in byte for byte at a pinned
  upstream commit, each with its own licence and an `UPSTREAM.md` saying where it came from.
- **Run, not just read.** On Windows, CI builds the legacy apps, runs them on IIS Express with LocalDB, sends them
  real requests, records the traffic with Quelvo's recorder, and replays it against their migrations.
- **Hand migrations to compare against.** eShopModernizing's MVC and Web Forms apps, migrated to .NET 10 by hand,
  each with a migration log.
- **Two invented apps** built to have the awkward parts real legacy apps have: fat controllers, `HttpContext.Current`
  everywhere, a private NuGet package, email, PDF and spreadsheet side effects.

Quelvo's eval references each app here by commit SHA (`evals/manifests/` in quelvo), so a result can always be
reproduced against the exact code it ran on.

> **🚧 Work in progress: growing alongside Quelvo, which is being built in the open and isn't released yet.** New apps
> arrive as Quelvo's scouting finds and vets them. See [Quelvo's roadmap](https://github.com/cadamsmith/quelvo/blob/main/docs/roadmap.md).

## what's in here

### deep tier: built, run and replayed by CI

| path | what | license |
|---|---|---|
| [`eShopModernizing/`](eShopModernizing/UPSTREAM.md) | Microsoft's legacy MVC and Web Forms samples, unmodified, plus hand migrations of the MVC app to .NET 10 (`eShopMigratedMVC/`) and of the Web Forms app to Razor Pages (`eShopMigratedWebForms/`), each with a `MIGRATION-LOG.md` | MIT (upstream's) |
| [`MarloweFleet/`](MarloweFleet/README.md) | **Invented:** vehicle maintenance for a made-up depot operator. `Fleet/` is one MVC 5 app with fat controllers, EF6 (EDMX), inline role checks, ELMAH and spreadsheet, PDF, email and file side effects; `Platform/` is `Tidewater.Platform`, the internal package it restores from a stand-in private feed. Replayed end to end with side-effect stubs, and the app Quelvo's recorder probe runs in | MIT ([LICENSE](MarloweFleet/LICENSE)) |
| [`PinecrestBookings/`](PinecrestBookings/README.md) | **Invented:** room bookings for a made-up community centre. MVC 5 with static helpers over `HttpContext.Current`, role filters, two JSON serializers, ordered bundles and a small NUnit 2 project. Replayed signed in, against itself and against its migration | MIT ([LICENSE](PinecrestBookings/LICENSE)) |

### wide tier: migrated and built by the eval, never run as apps

| path | what | license |
|---|---|---|
| [`NuGetGallery/`](NuGetGallery/UPSTREAM.md) | The NuGet Gallery at a 2020 commit | Apache-2.0 |
| [`Bonobo-Git-Server/`](Bonobo-Git-Server/UPSTREAM.md) | Bonobo Git Server at its 2021 `master`, without its bundled Git for Windows | MIT |
| [`BlogEngine.NET/`](BlogEngine.NET/UPSTREAM.md) | BlogEngine.NET at its 2023 `master`; the planned second deep-tier app | MS-RL |
| [`YAFNET/`](YAFNET/UPSTREAM.md) | YetAnotherForum.NET at `v2.31.16`, the solution only | Apache-2.0 |
| [`SmartStoreNET/`](SmartStoreNET/UPSTREAM.md) | SmartStoreNET at `4.2.0`, without its closed licensing binary. Its human port is `smartstore/Smartstore` | GPL-3.0 |
| [`Chiro-Gap/`](Chiro-Gap/UPSTREAM.md) | Chiro's GAP, a youth organisation's member administration, at its 2017 `dev` | Apache-2.0 |
| [`GeCo/`](GeCo/UPSTREAM.md) | GeCo (Lombardy regional council) at its 2026 `main`, without a test config holding a password, publish profiles, photos, PDFs and bundled binaries | AGPL-3.0 |
| [`Umbraco8/`](Umbraco8/UPSTREAM.md) | Umbraco CMS `release-8.18.15`, the last on MVC 5 and .NET Framework. Its human port is Umbraco 9 | MIT |
| [`Orchard/`](Orchard/UPSTREAM.md) | Orchard CMS 1.x at the `1.10.x` head (2025). Its successor, Orchard Core, is a rewrite | BSD-3-Clause |

### scouting: tuning and holdout apps

Found and vetted by Quelvo's scouting (quelvo ADR 0215). Tuning apps are worked on; holdout apps are only scored, so
they show whether a fix generalises.

| path | what | role | license |
|---|---|---|---|
| [`Opserver/`](Opserver/UPSTREAM.md) | Stack Exchange's Opserver at a 2017 commit, the last before `PackageReference` | tuning | MIT |
| [`ModernWorkplaceConcierge/`](ModernWorkplaceConcierge/UPSTREAM.md) | Microsoft 365 automation over Microsoft Graph, MVC 5 with SignalR, at its 2022 head | tuning | MIT |
| [`CarrotCakeCMS-MVC/`](CarrotCakeCMS-MVC/UPSTREAM.md) | CarrotCake CMS (MVC 5) at its 2026 `master` | holdout | MIT |
| [`joinrpg-net/`](joinrpg-net/UPSTREAM.md) | JoinRPG, a LARP organiser site, at a 2019 commit, the last before `PackageReference` | holdout | MIT |

Imported apps are unmodified apart from what each `UPSTREAM.md` lists as left out (usually `.gitattributes`,
`.gitignore`, bundled binaries or files holding credentials).

### tools

[`tools/`](tools/README.md) holds the scripts CI uses to run the apps and Quelvo's recorder in them, and to run them
locally. MIT ([LICENSE](tools/LICENSE)).

## using it with quelvo

```sh
git clone https://github.com/cadamsmith/quelvo
git clone https://github.com/cadamsmith/quelvo-corpus
cd quelvo
dotnet run --project src/Quelvo.Cli -- eval evals/manifests/corpus.json --corpus ../quelvo-corpus \
  --baseline evals/baselines/corpus.json
```

The eval checks out each app at its pinned commit, runs Quelvo's codemods and build over a copy, and compares the
result with the baseline. To run an app and the recorder locally, see
[tools/README.md](tools/README.md): its recording checks expect a quelvo checkout at `./quelvo` inside this repo, where
CI puts one.

## rules

- **Imported apps keep their licence file and an `UPSTREAM.md`** naming the source repo, the commit and what was
  taken. Check the licence before importing, and again before publishing anything derived from it.
- **Imported trees stay byte for byte as upstream.** `.gitattributes` turns off line-ending conversion for that reason.
  Migrated output goes on a branch or in a sibling folder, never over the original.
- **Invented apps are invented.** No code, names, connection strings or keys copied from any real app.
  Open-source libraries may appear as NuGet packages or as the library files a package installs.
- **No customer code, recordings or secrets**, the same as in quelvo.

## license

There is no single licence for this repo. Each imported app keeps its upstream licence (tables above). The invented
apps, `tools/` and the workflows are MIT.

This repo started fresh on 2026-12-13 from a private one; issue and PR numbers in older notes refer to that private
archive.
