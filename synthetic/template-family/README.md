# Template family

Four MVC 5 apps stamped from one in-house starter between 2015 and 2021, each changed afterwards by its own team.
Invented for this repo: the company (Fenwick), the apps, the data and the code. The only third-party code is the
NuGet packages restored at build time. The script and style files the starter got from the jQuery, jQuery.Validation,
Microsoft.jQuery.Unobtrusive.Validation, Modernizr and bootstrap packages are stand-ins in the apps that bundle
(visitors, training, assets): the real file names and versions of each app's era, so the bundles match files as
they did, with invented one-line content.

Quelvo issue #12 proposed this shape and quelvo ADR 0039 put it in milestone 1. Quelvo ADR 0041 adds the EDMX
growth from #52 to it, because #52's search found no suitable public database-first app. It is a **wide-tier** app
(quelvo ADR 0025): it is compiled, but never run, and it exists so that `quelvo scan` and every codemod meet the
same starter in four versions.

## Why a family

In-house MVC 5 apps often share a skeleton and differ in their package versions, bundling, areas and config
transforms. Most use EF6 database-first (EDMX), often with stored-procedure imports, while the corpus had no real
EDMX app (eShop and NuGet Gallery are code-first). A codemod tuned on one app tends to fit that app's versions. Four versions of one skeleton show
whether it holds up across the spread.

| | [visitors](visitors/README.md) | [training](training/README.md) | [permits](permits/README.md) | [assets](assets/README.md) |
|---|---|---|---|---|
| Stamped | 2015 | 2017 | 2019 | 2021 |
| .NET Framework | 4.6.1 | 4.7.2 | 4.8 | 4.8 |
| Project format | VS 2015 (ToolsVersion 14) | VS 2017 (15) | VS 2017 (15) | VS 2017 (15) |
| MVC / Razor | 5.2.3 / 3.2.3 | 5.2.4 / 3.2.4 | 5.2.7 / 3.2.7 | 5.2.9 / 3.2.9 |
| Entity Framework | 6.1.3 | 6.2.0 | 6.4.4 | 6.4.4 |
| Autofac / Autofac.Mvc5 | 3.5.2 / 3.3.4 | 4.6.2 / 4.0.2 | 4.9.4 / 4.0.2 | 4.9.4 / 4.0.2 |
| Newtonsoft.Json | 6.0.4 | 11.0.1 | 12.0.2 | 13.0.3 |
| Bundling | template's bundles | CDN bundle with fallback, ordered bundle | removed: tags with a `?v=` cache-buster | template's bundles |
| Areas | none | Admin | Admin, Reports | Admin |
| Config transforms | 2 | 6 | 5 | 6 |
| Shared platform package | no | no | `Tidewater.Platform` | `Tidewater.Platform` |
| Projects | 1 | 1 | 1 | 2 (web and a data library) |
| EDMX files | 1 | 1 | 2, on two databases | 1, in the library |
| Entities | 5 | 8 | 12 (9 + 3) | 11 |
| Function imports | 0 | 5 | 5 (4 + 1) | 5 |
| Controllers (scaffolded) | 5 (4) | 7 (5) | 7 (4) | 7 (4) |
| Actions | 36 | 46 | 40 | 40 |
| Views | 26 | 33 | 27 | 30 |

The counts come from `stamp.py`'s output.

### EDMX coverage

Between them the models have every kind of function import the EF 6 designer generates: a complex-type result,
entities mapped to an entity set (with the generated `MergeOption` overload), a collection of scalars (`int` and
`string`), no result, and an output parameter (`ObjectParameter`). There are optional and required associations,
`date`, `datetime`, `decimal(p,s)`, `varchar`, `nvarchar` and `nvarchar(max)` columns, and three places a model can
live: `Data/` in the web project, `Data/Reference/` with its own namespace and connection string, and the root of a
class library, where the metadata resources lose their folder prefix (`res://*/AssetsModel.csdl`).

### Patterns the next codemods will meet

Planted where a real team would have put them, and listed here so a codemod's "changed" count can be checked:

| Pattern | Codemod (quelvo #26) | Where |
|---|---|---|
| `ConfigurationManager.AppSettings[...]` in controllers, beside the starter's typed `AppSettings` wrapper | rank 6 | training, permits and assets controllers; every app's `Infrastructure/AppSettings.cs` |
| EDMX contexts with `base("name=...")`, two contexts in one app, a context in a library | rank 7 | every `*.Context.cs` |
| `Views/Web.config` namespaces, one per area; `HttpContext.Current.Session[...]` in a view | rank 8 | every `Views/Web.config`; `Views/Shared/_LoginPartial.cshtml` |
| `Html.Partial` and `Html.RenderPartial` | rank 9 | every layout; training's dashboard; assets' pager |
| `Server.MapPath` in a controller and in a static helper over `HttpContext.Current` | rank 10 | assets' `ReportsController`; every app's `Infrastructure/ExportFiles.cs` |
| `Html.ActionLink(text, action, null, new { ... })` | rank 1 | visitors' About page; assets' asset details and depreciation pages |
| `HttpStatusCodeResult`, `HttpNotFound()`, `[Bind(Include = ...)]` | rank 5 | every scaffolded controller |

## How it is made

[`stamp/stamp.py`](stamp/stamp.py) writes all four apps; nothing in their folders is edited by hand.

```sh
python3 synthetic/template-family/stamp/stamp.py
```

- `stamp/starter.py` is the starter's skeleton: `Global.asax`, `App_Start/` (routes, filters, Autofac, bundles),
  the typed `AppSettings` and `ExportFiles` helpers, the layout and its partials, ELMAH in `Web.config`.
- `stamp/web.py` writes what Visual Studio's "MVC 5 Controller with views, using Entity Framework" item produces for
  an entity (the controller and its five views), and the project, solution and config files.
- `stamp/edmx.py` writes the `.edmx`, the classes the EF 6 DbContext templates generate from it, and the SQL schema
  and procedures in each app's `db/`.
- `stamp/models.py` holds the four models; `stamp/apps.py` holds each app's settings, packages and the code its team
  added after stamping: services, repositories, report pages, inline role checks, the dropped bundling.

## What has been checked

In CI on 2026-11-27:

- **Build legacy apps** (Windows): each solution restores, compiles with MSBuild (which validates each EDMX), publishes
  with the Release transform, and `aspnet_compiler` compiles every published view.
- **Wide tier** (Linux, quelvo pinned at `2da103d`): `quelvo scan` and every codemod alone and chained, with
  idempotency. All four pass with no codemod failure. Scan reports each EDMX file (QV3001) and the
  `ActionLink(..., null, ...)` sites where they were planted (QV2010: 1 in visitors, 2 in assets), and the
  `actionlink-named-arguments` codemod changes the same files (1 and 2).

**Not checked:** none of the apps has run. The `db/` scripts have no seed data, so there is no smoke test, and
`Tidewater.Platform`'s sign-on is never exercised here.

## Known gaps against the real thing

- **Scripts and styles are missing.** Bundles and tags name jQuery, Bootstrap and Modernizr files that are not in the
  apps, and their NuGet packages are not referenced. The pages compile; a browser would get 404s for them.
- **No T4 templates and empty designer diagrams**, as in the other synthetic apps. The EDMX designer section has only
  its options.
- **Generated by a script, not by Visual Studio.** The files follow Visual Studio's formats but have never been opened
  or saved by it.
- **Drift is modest.** The four apps share more code than real ones stamped years apart usually do: the scaffolded
  controllers and views are identical in shape, and each team's changes are a few hundred lines.
