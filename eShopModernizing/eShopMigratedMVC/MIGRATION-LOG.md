# Migration log: eShop legacy MVC to ASP.NET Core on .NET 10

The hand migration of [`../eShopLegacyMVCSolution/`](../eShopLegacyMVCSolution/) (ASP.NET MVC 5.2.7 + Web API 2 on
.NET Framework 4.7.2, EF 6.2) to ASP.NET Core on `net10.0`, for Quelvo's Milestone 1 (quelvo issue #2). The legacy
tree is unchanged; this folder started as a byte-for-byte copy of it (commit `9705028`), so
`git diff 9705028 -- eShopModernizing/eShopMigratedMVC` shows the whole migration.

**Done when** the legacy app's [`smoke/mvc/smoke.ps1`](../smoke/mvc/smoke.ps1), unchanged, passes against this app.
It does: 22 of 22 checks pass on Kestrel with LocalDB in the `Build legacy apps` workflow, job
"eShop migrated MVC (.NET 10)", run 45608504248 on branch `hand-migrate-eshop-mvc`. The same run's legacy job also
passed its 22, and both gave the new product hi/lo id 13.

## How to read the entries

- **What broke** is the exact compiler, NuGet or runtime text where there was one. "Found by reading" means no error
  appeared because the fix went in first; such entries say how they were checked afterwards.
- **Time** is wall-clock time taken by an AI agent (Claude Code), from the timestamps of the session. It is not an
  estimate of a human's time and must not be used as one.
- **Tag**: `codemod-candidate` (mechanical, a Roslyn/XML rewrite could do it), `recipe` (needs judgment; belongs in a
  recipe), `one-off` (specific to this app).

Environment: macOS with the .NET 10.0.202 SDK for the build and local runs (no LocalDB, so `UseMockData=true` locally);
GitHub's hosted `windows-latest` runner with LocalDB for the database runs, as in [ADR 0013 of
quelvo](https://github.com/cadamsmith/quelvo/blob/main/docs/decisions/0013-iis-express-localdb-for-legacy-runs.md).

## Result

| | Legacy | Migrated |
|---|---|---|
| Projects | 2 old-style csproj; the web one restores 48 `<PackageReference>` items (its `packages.config` is stale, entry 21) | 2 SDK-style csproj, 8 package references |
| Target | .NET Framework 4.7.2 (library: 4.6.1) | `net10.0` |
| Host in CI | IIS Express | Kestrel (`dotnet eShopLegacyMVC.dll`, working directory = publish folder) |
| Database | LocalDB, `Microsoft.eShopOnContainers.Services.CatalogDb`, created and seeded by the EF6 initializer | the same |
| Data access | EF 6.2, `System.Data.SqlClient` | EF 6.5.2, `Microsoft.Data.SqlClient` |
| DI | Autofac 6.1 + Autofac.Mvc5 4.0.2 + autofac.webapi2 6.0.1 | Autofac 9.3 through `Autofac.Extensions.DependencyInjection`, `ApplicationModule` unchanged |
| Logging | log4net 2.0.10, `log4Net.xml` | log4net 3.6.0, the same file and format |
| Bundling | System.Web.Optimization | LigerShark.WebOptimizer.Core, the same bundle URLs |
| Smoke checks | 22 pass | 22 pass, `smoke.ps1` unchanged |
| Build warnings | not measured | 0 (`TreatWarningsAsErrors` on), .NET SDK 10.0.404 in CI |

## Entries

### 1. Duplicate assembly attributes after the SDK-style conversion

- **What broke:** `error CS0579: Duplicate 'System.Reflection.AssemblyCompanyAttribute' attribute`, and the same for
  `AssemblyConfiguration`, `AssemblyFileVersion`, `AssemblyProduct`, `AssemblyTitle` and `AssemblyVersion`
  (6 errors in `eShopLegacy.Utilities`, the first project built).
- **Fix:** `<GenerateAssemblyInfo>false</GenerateAssemblyInfo>` in both projects, keeping `Properties/AssemblyInfo.cs`.
  Kept rather than moved into the csproj because the web app's file also holds the log4net attribute, and its
  version (1.0.0.0) is written into the `/api/files` payload (entry 2).
- **Time:** under 1 minute (11:41).
- **Tag:** codemod-candidate.

### 2. BinaryFormatter is obsolete at compile time and removed at run time

- **What broke:** at compile time, `error SYSLIB0011: 'BinaryFormatter' is obsolete: 'BinaryFormatter serialization is
  obsolete and should not be used. See https://aka.ms/binaryformatter for more information.'` (2 errors,
  `eShopLegacy.Utilities/Serializing.cs`). With SYSLIB0011 suppressed, `/api/files` is a 500 at run time:
  `System.PlatformNotSupportedException: BinaryFormatter serialization and deserialization have been removed.` With
  the compat package but without the switch: `System.NotSupportedException: BinaryFormatter serialization and
  deserialization are disabled within this application.` All three reproduced on .NET 10.
- **Fix:** keep the wire format, serialize-only, as decided in quelvo
  [ADR 0014](https://github.com/cadamsmith/quelvo/blob/main/docs/decisions/0014-binaryformatter-kept-serialize-only.md):
  `System.Runtime.Serialization.Formatters` 10.0.15 in the library, `EnableUnsafeBinaryFormatterSerialization=true` in
  the web project, SYSLIB0011 suppressed only in the library. The unused `DeserializeBinary` is removed. The assembly
  name and version stay `eShopLegacyMVC, Version=1.0.0.0`, because the payload names
  `eShopLegacyMVC.Controllers.WebApi.FilesController+BrandDTO, eShopLegacyMVC, Version=1.0.0.0` (read from a local
  response).
- **Checked afterwards:** the CI compare job saves `/api/files` from both apps and requires the same bytes. It
  failed at first, which gave entries 22 and 23; after them both apps send the same 721 bytes as `text/html`.
- **Time:** under 1 minute to get past the compiler (11:41); about 6 minutes to reproduce the three runtime outcomes and write ADR 0014 (11:53 to 11:58).
- **Tag:** recipe.

### 3. Every System.Web, EF6, Autofac and log4net type is missing after the conversion

- **What broke:** 95 errors, all `CS0246` (type not found, 74) or `CS0234` (namespace not found, 21):
  `System.Web.Mvc` (6), `System.Web.Http` (4), `System.Web.Optimization` (2), `System.Web.Routing` (2),
  `System.Web.Hosting` (1), `System.Data.Entity` (5), `System.Runtime.Remoting.Messaging` (1), plus `log4net`,
  `Autofac`, `DbContext`, `Controller`, `ApiController` and the attributes that come with them.
- **Fix:** a package map. Kept with a newer version: EntityFramework 6.2.0 → 6.5.2 (+ `Microsoft.EntityFramework.SqlServer`
  6.5.2), log4net 2.0.10 → 3.6.0. Replaced: Autofac 6.1.0 + Autofac.Mvc5 + autofac.webapi2 → `Autofac.Extensions.DependencyInjection` 11.0.2;
  Microsoft.ApplicationInsights.Web 2.9.1 → `Microsoft.ApplicationInsights.AspNetCore` 2.23.0;
  Microsoft.AspNet.Web.Optimization → `LigerShark.WebOptimizer.Core` 3.0.477. Dropped because ASP.NET Core or the
  runtime provides them, or they only served the old pipeline: Microsoft.AspNet.Mvc, Razor, WebPages,
  Microsoft.AspNet.WebApi (+ .Client, .Core, .WebHost), TelemetryCorrelation, SessionState.SessionStateModule, CodeDom.Providers.DotNetCompilerPlatform, Net.Compilers,
  Web.Infrastructure, WebGrease, Antlr, Newtonsoft.Json, and the `System.*` polyfills. Client libraries (jQuery,
  bootstrap, Modernizr, popper.js, Respond) were content-only packages: their files stay under `wwwroot`. 72 errors
  were left, all in code that used System.Web.
- **Time:** about 1 minute (11:42).
- **Tag:** codemod-candidate.

### 4. A vulnerable package arrives with the EF6 SQL Server provider

- **What broke:** `warning NU1903: Package 'System.Security.Cryptography.Pkcs' 9.0.11 has a known high severity
  vulnerability, https://github.com/advisories/GHSA-846f-f764-76mx` and `NU1902` (moderate,
  GHSA-2fmv-rv2c-59x7). It comes from `Microsoft.EntityFramework.SqlServer` 6.5.2 → `Microsoft.Data.SqlClient` 6.1.4
  (`dotnet nuget why`).
- **Fix:** a direct reference to `System.Security.Cryptography.Pkcs` 10.0.15.
- **Time:** about 1 minute (11:42 to 11:43).
- **Tag:** recipe.

### 5. MVC controller APIs that moved or changed shape

- **What broke:** `CS0246` for `Controller`, `ActionResult`, `HttpPost`, `ValidateAntiForgeryToken`, `ActionName`,
  `Bind`, `Route`, `HttpGet`. `HttpStatusCodeResult`, `HttpNotFound()`, `[Bind(Include = ...)]` and `Request.Url`
  were changed in the same pass, before a build could report them, so their own errors were never seen.
- **Fix:** `System.Web.Mvc` → `Microsoft.AspNetCore.Mvc` (+ `.Rendering` for `SelectList`);
  `new HttpStatusCodeResult(HttpStatusCode.BadRequest)` → `BadRequest()`; `HttpNotFound()` → `NotFound()`;
  `[Bind(Include = "...")]` → `[Bind("...")]`; `Request.Url.Scheme` → `Request.Scheme`. Applied with `sed` to
  `CatalogController` and by hand to `PicController`.
- **Time:** part of the 6-minute rewrite of entries 5 to 11 and 19 (11:42 to 11:48).
- **Tag:** codemod-candidate.

### 6. `Server.MapPath` in a controller

- **What broke:** found by reading during the rewrite: `Server.MapPath("~/Pics")` in `PicController`. There is no
  `Server` on an ASP.NET Core controller; the build at that point still failed earlier, on the missing `Controller`
  base type, so this error itself was never seen.
- **Fix:** inject `IWebHostEnvironment`; `Path.Combine(environment.WebRootPath, "Pics")`, because `Pics/` now lives
  under `wwwroot/`.
- **Time:** part of the 6-minute rewrite (11:42 to 11:48).
- **Tag:** codemod-candidate.

### 7. Web API 2 controllers

- **What broke:** `CS0246` for `ApiController` and `IHttpActionResult`; `CS0234` for an unused
  `using System.Runtime.Remoting.Messaging;`. Behind the errors: Web API 2 picked actions by HTTP verb and method name
  on the convention route `api/{controller}/{id}`, which ASP.NET Core does not do.
- **Fix:** `ControllerBase`, a class-level `[Route("api/brands")]` / `[Route("api/files")]`, and `[HttpGet]`,
  `[HttpGet("{id}")]`, `[HttpDelete("{id}")]` on the actions. The attribute route also keeps the MVC convention route
  away from these actions, as in legacy. `ResponseMessage(new HttpResponseMessage(HttpStatusCode.NotFound))` →
  `NotFound()`; `HttpStatusCode.OK` → `Ok()`. No `[ApiController]`: it would add automatic 400s and ProblemDetails
  bodies Web API 2 never sent. JSON stays PascalCase (`PropertyNamingPolicy = null`), and XML is still offered to
  clients that ask for it (`AddXmlDataContractSerializerFormatters`, `RespectBrowserAcceptHeader`). Checked locally:
  `GET /api/brands/4` with `Accept: application/json` gives `{"Id":4,"Brand":"SQL Server"}`, and a browser's
  `Accept` header gives `<CatalogBrand ...><Brand>SQL Server</Brand><Id>4</Id></CatalogBrand>`.
- **Time:** part of the 6-minute rewrite (11:42 to 11:48).
- **Tag:** recipe.

### 8. Global.asax and App_Start

- **What broke:** `CS0246: 'HttpApplication'`, `'GlobalFilterCollection'`, `'RouteCollection'`, `'HttpConfiguration'`,
  `'BundleCollection'`; `CS0234` for `Autofac.Integration`.
- **Fix:** `Program.cs`. Autofac through `UseServiceProviderFactory(new AutofacServiceProviderFactory())` with the
  unchanged `ApplicationModule`; the EF6 initializer set from the built container; routes as
  `MapControllers()` + the same `Default` route. The rest became middleware, in an order chosen to match legacy:
  - `Application_BeginRequest` (log4net context properties and a debug line) runs first, because it ran for every
    request, static files included.
  - `Session_Start` runs after `UseSession`, and only for MVC controllers, because Web API controllers and static
    files had no session in legacy. Checked locally: `/Catalog/Create` sets `ASP.NET_SessionId`, `/api/brands` sets no
    cookie.
  - `<globalization culture="en-US">` → `UseRequestLocalization` with only en-US and no culture providers.
  - `HandleErrorAttribute` → `UseExceptionHandler("/Error")` and an `ErrorController` that renders
    `Views/Shared/Error.cshtml` and answers 404 to a direct request, because legacy had no `/Error` URL.
  The class `MvcApplication` keeps its name so the log4net logger name does not change.
- **Time:** part of the 6-minute rewrite (11:42 to 11:48).
- **Tag:** recipe.

### 9. Bundling

- **What broke:** `CS0103: The name 'Scripts' does not exist in the current context` (5 places) and `'Styles'` (1),
  plus `BundleCollection` (entry 8).
- **Fix:** WebOptimizer, registered with the same bundle URLs (`/bundles/jquery`, `/bundles/jqueryval`,
  `/bundles/modernizr`, `/bundles/bootstrap`, `/Content/css`), and plain `<script src="~/bundles/...">` /
  `<link href="~/Content/css">` tags that its tag helper renders with a `?v=` hash, as `Scripts.Render` did in
  Release. Legacy's `{version}` and wildcards are now explicit file lists: `modernizr-*` matched two files
  (`modernizr-2.6.2.js` and `modernizr-2.8.3.js`), and both are in the bundle, as legacy's wildcard included both.
- **Measured afterwards** (CI compare job, run 45612848408): every bundle differs from legacy's, as expected with a
  different minifier. Both Modernizr bundles hold 2.6.2 and 2.8.3, so the file lists match. Legacy's `/Content/css`
  is not minified at all: it starts with `/* Minification failed. Returning unminified contents.` followed by
  `run-time error CSS1062: Expected semicolon or closing curly-brace, found '-'` (WebGrease cannot parse Bootstrap
  4's CSS custom properties), 163,336 bytes against 159,632 minified here. Left as a known difference.
- **Time:** part of the 6-minute rewrite (11:42 to 11:48).
- **Tag:** recipe.

### 10. `HttpContext.Current.Session` and `HtmlString` in the layout

- **What broke:** `_Layout.cshtml(35,60): error CS0103: The name 'HttpContext' does not exist in the current context`,
  `error CS0246: The type or namespace name 'HtmlString' could not be found`.
- **Fix:** `Context.Session.GetString(...)`, and a new `Views/_ViewImports.cshtml` that replaces the `<namespaces>`
  list of `Views/Web.config` (plus `Microsoft.AspNetCore.Html` and `Microsoft.AspNetCore.Http`). Legacy stored a
  `DateTime` in session; the session now stores the en-US string the footer used to print.
- **Time:** part of the 6-minute rewrite (11:42 to 11:48).
- **Tag:** codemod-candidate.

### 11. `Html.Partial` is flagged as a deadlock risk

- **What broke:** `Index.cshtml(12,6): error MVC1000: Use of IHtmlHelper.Partial may result in application deadlocks.
  Consider using <partial> Tag Helper or IHtmlHelper.PartialAsync.` (a warning, an error under
  `TreatWarningsAsErrors`).
- **Fix:** `@await Html.PartialAsync("CatalogTable", Model.Data)`.
- **Time:** part of the 6-minute rewrite (11:42 to 11:48).
- **Tag:** codemod-candidate.

### 12. The content root follows the working directory

- **What broke:** started from `bin/Debug/net10.0`, every page was a 500:
  `System.IO.FileNotFoundException: No files found matching exist in an asset /Content/css`, after
  `The WebRootPath was not found: .../bin/Debug/net10.0/wwwroot. Static files may be unavailable.`
- **Fix:** none in code. `wwwroot` is copied by `dotnet publish`, not by `dotnet build`; the app is run from the
  publish folder, which is also what CI does (`WorkingDirectory` = publish folder).
- **Time:** under 1 minute (11:48 to 11:49).
- **Tag:** recipe.

### 13. `CatalogController2` is discovered by ASP.NET Core

- **What broke:** nothing at compile time. MVC 5 needed the "Controller" suffix, so it never found
  `CatalogController2` and `/api` was a 404 (smoke check). ASP.NET Core takes any public class deriving from
  `Controller`. Found by reading, then confirmed by building without the fix: `GET /api` answered `HTTP/1.1 200 OK`,
  `Content-Type: application/json; charset=utf-8`, and set a session cookie.
- **Fix:** `[NonController]` on the class.
- **Time:** about 1 minute, including the confirmation build (11:50).
- **Tag:** codemod-candidate.

### 14. `Html.ActionLink(text, action, null, new { @class = ... })` picks a different overload

- **What broke:** nothing at compile time and nothing in the smoke checks. In MVC 5 (from its overload list; the legacy
  HTML was not looked at) the `null` is `routeValues` and the
  anonymous object is `htmlAttributes`. ASP.NET Core also has `ActionLink(linkText, actionName, string controllerName,
  object routeValues)`, and `null` converts better to `string`, so the class became a query string. Seen in the
  rendered HTML of `/Catalog/Create`: `<a href="/?class=btn%20esh-button%20esh-button-secondary">[ Cancel ]</a>`, with
  no `class` attribute. Five call sites, including the home page's "Create New" button.
- **Fix:** named arguments: `Html.ActionLink("[ Cancel ]", "Index", routeValues: null, htmlAttributes: new { ... })`.
  Checked: `<a class="btn esh-button esh-button-primary" href="/Catalog/Create">Create New</a>`.
- **Time:** about 1 minute (11:49 to 11:50).
- **Tag:** codemod-candidate.

### 15. log4net file paths

- **What broke:** on macOS the log went to a file literally named `logFiles\myapp.log` in the app folder, because the
  appender path uses a backslash. The assembly attribute also names `log4net.xml` while the file is `log4Net.xml`,
  which only works on a case-insensitive file system.
- **Fix:** `logFiles/myapp.log` (works on Windows too) and `ConfigFile = "log4Net.xml"`. `log4Net.xml` is copied to the
  output folder, because log4net resolves it against the app's base directory. Checked locally: the log has the same
  layout as legacy's, including `(null)` where the pattern asks for `%property{activity}` while the code sets
  `activityid`, a legacy quirk kept as is.
- **Time:** under 1 minute (11:50).
- **Tag:** recipe.

### 16. `ConfigurationManager.AppSettings` compiles and returns null

- **What broke:** nothing at compile time: `System.Configuration.ConfigurationManager` 9.0.11 arrives transitively with
  EntityFramework 6.5.2. At startup with `UseMockData=false`:
  `System.InvalidOperationException: An exception was thrown while activating
  eShopLegacyMVC.Models.Infrastructure.CatalogDBInitializer.` → `System.ArgumentNullException: Value cannot be null.
  (Parameter 'value')`, from `bool.Parse(ConfigurationManager.AppSettings["UseCustomizationData"])`.
- **Fix:** inject `IConfiguration` (Autofac resolves it from the ASP.NET Core container) and read
  `configuration["UseCustomizationData"]`. The values moved to `appsettings.json`.
- **Time:** under 1 minute (11:50).
- **Tag:** codemod-candidate.

### 17. EF6 cannot find a `name=` connection string

- **What broke:** `System.InvalidOperationException: No connection string named 'CatalogDBContext' could be found in
  the application config file.` on the first request with `UseMockData=false`.
- **Fix:** `CatalogDBContext(IConfiguration configuration) : base(configuration.GetConnectionString("CatalogDBContext"))`.
  The string is in `appsettings.json` and can be overridden with `ConnectionStrings__CatalogDBContext`.
- **Time:** under 1 minute (11:50 to 11:51).
- **Tag:** codemod-candidate.

### 18. Without code-based configuration, EF 6.5 quietly uses the deprecated SqlClient

- **What broke:** nothing fails. With no `<entityFramework>` section and no `DbConfiguration`, EF 6.5 still opens
  connections, through `System.Data.SqlClient` 4.8.6, which the EntityFramework package brings along. Seen in the stack
  trace of the next error: `at System.Data.SqlClient.SqlConnection.Open()`.
- **Fix:** `[DbConfigurationType(typeof(MicrosoftSqlDbConfiguration))]` on the context. The same local run then shows
  `at Microsoft.Data.SqlClient.SqlConnection.Open()`. Locally that call ends in
  `System.PlatformNotSupportedException: LocalDB is not supported on this platform.`, expected on macOS. In CI the
  unchanged connection string, with no `Encrypt` or `TrustServerCertificate` setting, connects to LocalDB through
  `Microsoft.Data.SqlClient` 6.1.4 without a certificate error.
- **Time:** about 1 minute (11:51).
- **Tag:** recipe.

### 19. `HostingEnvironment` in the database initializer

- **What broke:** `CatalogDBInitializer.cs(11,18): error CS0234: The type or namespace name 'Hosting' does not exist in
  the namespace 'System.Web'`. `HostingEnvironment.ApplicationPhysicalPath` was the site root, which held both
  `Setup/` and `Pics/`; they are now in two different roots.
- **Fix:** inject `IWebHostEnvironment`; `Setup/` from `ContentRootPath`, `Pics/` from `WebRootPath`. These paths are
  used only with `UseCustomizationData=true`, which nothing has run, in legacy or here.
- **Time:** part of the 6-minute rewrite (11:48).
- **Tag:** one-off.

### 20. The sequence scripts are found by a Windows path relative to the site root

- **What broke:** found by reading. `ExecuteScript` read `@"Models\Infrastructure\dbo.catalog_hilo.Sequence.sql"`
  relative to `AppDomain.CurrentDomain.BaseDirectory`. In legacy that was the site root, where the `.sql` files were
  published as Content. In ASP.NET Core it is the output folder, where nothing copied them, and the backslashes work
  only on Windows.
- **Fix:** copy the three scripts (and `log4Net.xml`, `Setup/*`) to the output and publish folders from the csproj;
  `Path.Combine(AppContext.BaseDirectory, "Models", "Infrastructure", name)`. Checked by CI: the EF6 initializer
  creates the sequences and seeds the database (the hi/lo id check passes).
- **Time:** about 1 minute (11:51 to 11:52).
- **Tag:** recipe.

### 21. `packages.config` is stale: the csproj restores something else

- **What broke:** nothing; found by reading while checking this log's numbers. The first version of entry 3 and of
  the table above was built from `packages.config`, and both were wrong. The legacy web project is old-style but
  restores 48 `<PackageReference>` items (the folder also holds upstream's `Convert-ToPackageReference.ps1`). Its
  `packages.config` still lists 42 packages and disagrees: Autofac 4.9.1 there, 6.1.0 in the csproj; the four
  `Microsoft.AspNet.WebApi*` packages, `autofac.webapi2` and `System.Net.Http` are only in the csproj.
- **Fix:** entry 3 and the table now use the csproj's list. Nothing in the migrated app changed: the package map had
  been chosen from the compiler errors, not from either list.
- **Time:** about 2 minutes (from 12:00).
- **Tag:** codemod-candidate. A conversion codemod, and `quelvo scan`, must read `<PackageReference>` items in
  old-style projects and must not trust `packages.config` when both exist.

### 22. `/api/files` had a `Content-Type` after all

- **What broke:** the CI compare job, `DIFFERS  api_files  legacy 721 bytes [200 text/html]  migrated 719 bytes
  [200]`. Entry 2 had assumed from the legacy code that no `Content-Type` was sent, because `StreamContent` sets none;
  ASP.NET filled in its response default, `text/html`.
- **Fix:** `Response.ContentType = "text/html"` in `FilesController`.
- **Time:** about 3 minutes, with entry 23 (12:14 to 12:17).
- **Tag:** recipe. A Web API 2 response without its own `Content-Type` still had one on the wire.

### 23. `ToList()` on .NET 10 changes the BinaryFormatter payload

- **What broke:** the same comparison, 721 bytes against 719, first difference at byte 370. The brand data was the
  same; the serialized `List<BrandDTO>`'s private fields were not. Legacy: `_version` 5 and an 8-slot `_items` array
  (5 brands, 3 nulls). Migrated: `_version` 1 and 5 slots. .NET Framework's `ToList()` added the items one by one
  (capacity 4, then 8; one version bump per add); .NET 10's `ToList()` over a `Select` sizes the list exactly.
  `BinaryFormatter` writes those fields, so a runtime library change shows in the wire format.
- **Fix:** build the list with `new List<BrandDTO>()` and `Add` in a loop, as legacy's `ToList()` did. CI then reports
  `SAME  api_files  legacy 721 bytes [200 text/html]  migrated 721 bytes [200 text/html]` (run 45612848408).
- **Time:** part of entry 22's 3 minutes.
- **Tag:** recipe. Any serializer that writes private fields (BinaryFormatter, `NetDataContractSerializer`) can show
  this; it is not visible in the data.

### 24. A 400 or 404 without a body is a blank page on Kestrel

- **What broke:** nothing failed; the smoke checks compare only statuses. The first `quelvo replay` of the recorded
  session (cadamsmith/quelvo-corpus#15, #16) showed that for `GET /Catalog/Details` (400),
  `GET /Catalog/Details/9999` (404), `GET /api` (404) and the item 13 GETs after the replayed create failed, legacy
  sends an HTML page with `Content-Type: text/html; charset=utf-8` and the migrated app sends the same status with an
  empty body and no `Content-Type`. A user sees a blank page.
- **Why:** `HttpNotFound()` and `new HttpStatusCodeResult(BadRequest)` write no body in MVC 5 either. IIS filled it:
  with its default `httpErrors` (`existingResponse="Auto"`), an empty error response gets IIS's error page, and a
  route miss throws an `HttpException` that ASP.NET turns into its "resource cannot be found" page. Kestrel does
  neither.
- **Fix:** `app.UseStatusCodePagesWithReExecute("/Error/{0}")` in `Program.cs`, before the static files and routing,
  and an `ErrorController.Status` action that renders `Views/Shared/Status.cshtml` (status and reason phrase, no
  layout, like IIS's page). It answers only a re-execute, so `/Error/404` requested directly is still a 404. The two
  Web API controllers carry `[SkipStatusCodePages]`: Web API 2 set `TrySkipIisCustomErrors`, so its empty 404s
  (`/api/brands/99`) stayed empty. The page text is not legacy's: CI runs legacy with `customErrors` Off, so its
  pages are the detailed local ones, which production would not show.
- **Then:** the next replay showed the error page starting a session on a URL no controller matched (`GET /api`
  without a cookie got `Set-Cookie: ASP.NET_SessionId`). Re-execution runs the pipeline again, and the `Session_Start`
  middleware saw an MVC controller. Legacy's page came from ASP.NET before any handler, with no session, so the
  middleware now skips re-executed requests. An action that returned the 404 itself had already started its session,
  as legacy did.
- **Time:** about 25 minutes over two CI runs (2026-11-26, cadamsmith/quelvo-corpus#19).
- **Tag:** recipe. Every MVC 5 app that returns `HttpNotFound()` or `HttpStatusCodeResult` on IIS needs it, but what
  the page should say is the owner's call.

### 25. Web API responses lost `Cache-Control: no-cache` and `Pragma: no-cache`

- **What broke:** nothing failed. `quelvo replay` with the accept file (cadamsmith/quelvo-corpus#20) listed
  `header Cache-Control` `no-cache` against none, and `header Pragma` `no-cache` against none, on every `/api/brands`
  and `/api/files` response. Web API 2 marks its responses not cacheable by default; ASP.NET Core sends no caching
  headers, so a proxy or browser may reuse an API answer that legacy always fetched again.
- **Fix:** `[ResponseCache(Location = ResponseCacheLocation.None)]` on both Web API controllers, which sends both
  headers.
- **Time:** about 5 minutes (2026-11-26).
- **Tag:** codemod-candidate. Every Web API 2 controller that becomes an ASP.NET Core controller needs it, unless the
  owner wants the API cacheable.

### 26. Pages after the first form lost `X-Frame-Options: SAMEORIGIN`

- **What broke:** nothing failed. `quelvo replay` with session continuity (cadamsmith/quelvo-corpus#17, #21) listed
  `header X-Frame-Options` `SAMEORIGIN` against none on `GET /Catalog/Edit/13` (twice), the invalid `POST
  /Catalog/Edit/13` and `GET /Catalog/Delete/13`, but not on `GET /Catalog/Create`, the session's first form. Those
  pages could be framed by another site (clickjacking); legacy's could not.
- **Why:** MVC 5's `@Html.AntiForgeryToken()` sends `X-Frame-Options: SAMEORIGIN` every time it renders a token.
  ASP.NET Core's antiforgery sends it only when it issues a new antiforgery cookie. The first form page of a visit gets
  one; every later one reuses the cookie and gets no header. A test that opens one page with a fresh client cannot see
  it.
- **Fix:** `App_Start/AntiforgeryFrameOptions.cs` wraps the registered `IAntiforgery` and sets the header in
  `GetAndStoreTokens` when the response has none, registered in `Program.cs` after `AddAntiforgery`. Checked locally on
  a minimal app (second page view with the cookie: header sent; a page without a token: none) and in CI.
- **Time:** about 20 minutes, with entry 27, over three CI runs (one failed on a compile error in entry 27's file, one
  diagnostic) (2026-11-26).
- **Tag:** recipe. Every MVC 5 app with anti-forgery tokens needs it unless it sets
  `SuppressXFrameOptionsHeader` or its own framing policy.

### 27. Integer inputs lost their client-side number check

- **What broke:** nothing failed. The same replay showed Stock, Restock and Max stock on Create and Edit carrying
  `data-val-number="The field Stock must be a number."` on legacy and not on migrated, and the hidden `Id` the same.
  Price kept it. jQuery validation on legacy rejected a non-number in those fields before posting; on migrated only the
  server does. Both render `type="number"`, so a browser already filters most input.
- **Why:** MVC 5's `ClientDataTypeModelValidatorProvider` adds `data-val-number` for every numeric type. ASP.NET Core's
  `NumericClientModelValidatorProvider` adds it only for `float`, `double` and `decimal`.
- **Fix:** `App_Start/IntegerClientValidation.cs`, an `IClientModelValidatorProvider` that adds `data-val-number` for
  the integer types with `ModelBindingMessageProvider.ValueMustBeANumberAccessor`, the same text as MVC 5. Registered
  with `AddViewOptions` in `Program.cs`. The dropdowns are unaffected: their metadata comes from the `SelectList` in
  `ViewData`, on both sides.
- **Time:** counted with entry 26.
- **Tag:** recipe. Any MVC 5 app with client-side validation on integer fields.

## Avoided before they broke

These were handled from the start, so they never produced an error. They are listed so the recipe update sees them;
they are not counted as entries.

- **Nullable reference types** stay off (`<Nullable>disable</Nullable>`). With them on, MVC treats non-nullable
  reference properties as `[Required]`, and the Create and Edit forms never post `PictureUri`, `CatalogBrand` or
  `CatalogType`. Not reproduced.
- **Anti-forgery failures stay a 500.** MVC 5's `[ValidateAntiForgeryToken]` threw; ASP.NET Core's answers 400, and
  the smoke check expects 500. `[ValidateAntiForgeryTokenOrThrow]` (in `App_Start/`) calls
  `IAntiforgery.ValidateRequestAsync` and lets the exception reach the exception handler. Checked locally and in CI: a
  post without the token is a 500 with the Error view. Not reproduced with Core's own attribute.
- **JSON casing** set to PascalCase before the first run (entry 7). The smoke checks cannot see casing, because
  PowerShell property names are case-insensitive, so it was checked on the raw body.
- **Culture** fixed to en-US (entry 8). The invalid-price check and the price display depend on it.
- **No HTTPS redirection or HSTS** from the project template: legacy had neither, and the smoke runs over HTTP.

## Known differences, not reproduced on purpose

- Response headers: `Server: Kestrel` instead of `Microsoft-IIS/10.0`; no `X-AspNet-Version`, `X-AspNetMvc-Version` or
  `X-Powered-By`.
- 400 and 404 pages have an HTML body again (entry 24), but not legacy's text: legacy's came from IIS and ASP.NET.
- Web API 2 answers unknown `/api/...` URLs with a JSON `{"Message":"No HTTP resource was found..."}` 404 (from Web API 2
  defaults, not observed); these are
  now empty 404s. Not covered by the smoke checks.
- Errors in Development show the developer exception page; in Production, the Error view. Legacy's configuration
  (`HandleErrorAttribute`, `customErrors` default `RemoteOnly`) gives the yellow screen to local requests and the
  Error view to remote ones (from the legacy config, not observed; the CI smoke run sets `customErrors` Off).
- Cookie values and attributes differ (`SameSite`, data-protection format), though the names are the same
  (`ASP.NET_SessionId`, `__RequestVerificationToken`).
- Static files legacy never published (`Scripts/*.intellisense.js`, `jquery.validate-vsdoc.js`, `index.d.ts`) are not
  copied. Files that IIS would probably have served from the site root (`/Setup/*.csv`, `/Setup/CatalogItems.zip`,
  `/log4Net.xml`) are outside `wwwroot` and are 404s here; legacy's answer for them was not checked.
- Bundle bodies differ (other minifier; legacy's CSS bundle is not minified at all, entry 9), and their
  `Content-Type` says `charset=UTF-8` where legacy says `charset=utf-8`. Measured in CI, run 45612848408.
- Redirects (302 after Create, Edit, Delete) have no body and no `Content-Type`; System.Web wrote an "Object moved"
  HTML page with a link. Browsers follow `Location`, which is the same. Accepted in `smoke/mvc/replay-accept.json`.
- A form posted with only field errors: `ValidationSummary(true)` renders an empty, hidden
  `validation-summary-errors` div on legacy and nothing here. With a form-level error (`AddModelError("", ...)`, which
  this app never adds) both render the same summary with the message; checked in a diagnostic CI run that added one to
  both apps (not committed). Accepted.
- The POST to Create without a token (500 on both sides) gets a session cookie here and none on legacy: the
  `Session_Start` middleware (entry 8) runs before the anti-forgery filter throws. Accepted.
- Attribute values and text are HTML-encoded by another encoder (`&#x2B;` where legacy writes `+`, `&#x27;` for `&#39;`).
  The browser decodes both the same; `quelvo replay` decodes them before comparing (quelvo ADR 0037).
- Application Insights sends nothing without a connection string, as legacy sent nothing without an instrumentation
  key. Neither has been run with one.

## What the log says about quelvo's recipes

For the next checklist item. The recipes were not edited.

| Recipe | Verdict | From entries |
|---|---|---|
| `sdk-style-conversion` | **Missing:** an old-style project can already use `<PackageReference>`, with a stale `packages.config` beside it (step 3 assumes `packages.config` is the list). **Confirms** step 5 (AssemblyInfo) and the gotcha that Content and copy-to-output items are easy to lose. **Missing:** files read at run time relative to the old site root (`.sql` scripts, `log4Net.xml`) need `CopyToOutputDirectory` *and* `CopyToPublishDirectory`. Step 6 (build on the old TFM first) was skipped: the library's only blocker appears only on the new TFM, and the web project is recreated anyway, as the recipe says. | 1, 3, 20, 21 |
| `webconfig-to-appsettings` | **Confirms** that `ConfigurationManager` is a bridge, not a destination. **Missing:** it compiles without any package added (EF 6.5 brings it) and returns null, so the failure is a run-time `ArgumentNullException`, not a build error. | 16, 17 |
| `ef6-on-net10` | **Confirms** steps 1, 2 and 4. **Missing:** without step 4, nothing fails: EF 6.5 runs on the deprecated `System.Data.SqlClient`. The `name=` lookup error text. `Microsoft.EntityFramework.SqlServer` 6.5.2 pulls a vulnerable `System.Security.Cryptography.Pkcs`. LocalDB worked with default `Encrypt`. | 4, 17, 18 |
| `di-container-to-builtin` | **Contradicts** the order of the steps for Autofac: keeping the container through `Autofac.Extensions.DependencyInjection` needed no change to the registrations at all (`ApplicationModule` is untouched), so "keep the container if it has an ASP.NET Core integration" should come before "recreate every registration". The recipe mentions it only as a gotcha. | 3, 8 |
| `global-asax-to-program` | **Confirms** steps 1 to 4. **Missing:** `Application_BeginRequest` ran for static files too, so its middleware goes before `UseStaticFiles`; `Session_Start` ran only for handlers with session state, so Web API and static files must not start a session; `HandleErrorAttribute` + `customErrors` need an error endpoint that is not reachable directly. | 8 |
| `bundling-replacement` | **Missing an option:** keep the bundle URLs with a runtime bundler (WebOptimizer) instead of plain tags or a build-time bundler, so recorded requests for `/bundles/*` still resolve. **Confirms** the gotcha about wildcards and `{version}` hiding which files were served (`modernizr-*` matched two). | 9 |
| `static-files-wwwroot` | **Confirms** steps 1 and 2. **Missing:** the content root is the working directory, and `wwwroot` exists only in publish output; `Server.MapPath` becomes `WebRootPath` or `ContentRootPath` depending on where the folder went; files legacy never published should not be copied. | 6, 12, 19 |
| `httpcontext-current` | **Confirms** steps 1 and 2 (views, and a log4net helper that now holds its request). | 8, 10 |
| `case-sensitivity-linux` | **Confirms**, three times over: `Site.css` named as `site.css`, `log4Net.xml` named as `log4net.xml`, and backslash paths (`logFiles\myapp.log`, the `.sql` scripts). The backslash one showed up on macOS, not only Linux. | 9, 15, 20 |
| `json-casing-and-dates` | **Confirms** the casing gotcha and steps 1, 2 and 4. Dates and decimals do not occur in this app's API. **Missing:** smoke tests written in PowerShell cannot catch casing, because property names are case-insensitive there. | 7 |
| `httpmodules-to-middleware` | Applies only lightly: the two modules (Application Insights, telemetry correlation) were replaced by a package, not rewritten. | 3 |
| `child-actions-to-view-components`, `forms-auth-to-cookie-auth`, `membership-to-identity`, `wcf-to-corewcf`, `webforms-to-razor-pages` | Not exercised: the app has none of these. | |

**No recipe existed** for: Web API 2 controllers to ASP.NET Core (entry 7), `BinaryFormatter` (entry 2), controller
discovery by name (entry 13), HTML helper overloads that change meaning (entry 14), and anti-forgery failures that
change from 500 to 400 ("Avoided" list). quelvo #25 added one for each and applied the verdicts above; entries 22
and 23 came later and go into the next recipe change. Entries 26 and 27 went into `antiforgery-failure-status` and
`html-helper-overloads` (cadamsmith/quelvo#70). `quelvo scan` has no rule for `BinaryFormatter`, for controller classes
without the "Controller" suffix, or for `Html.ActionLink(..., null, new { ... })`.

## Counts

27 entries: 12 `codemod-candidate` (1, 3, 5, 6, 10, 11, 13, 14, 16, 17, 21, 25), 14 `recipe` (2, 4, 7, 8, 9, 12, 15,
18, 20, 22, 23, 24, 26, 27), 1 `one-off` (19).

How each was seen: 11 from compiler or NuGet output (1, 2, 3, 4, 5, 7, 8, 9, 10, 11, 19), 7 at run time on macOS
(12 to 18; of these, 14 and 18 produce no error at all, only different behaviour), 3 by reading (6, 20, 21), 2 by
comparing responses with the legacy app in CI (22, 23), 4 by `quelvo replay` in CI (24, 25, 26, 27). The run-time half of 2 was also reproduced. 20 was then
confirmed by CI.

## Timeline

Times are from the session, on one clock (UTC), 2026-11-25.

| Time | Step |
|---|---|
| 11:41 | Copy committed; first build of the SDK-style projects |
| 11:42 | Packages added; 72 errors left, all System.Web |
| 11:48 | Everything compiles |
| 11:49 | First local run (mock data): 22 of 22 smoke checks |
| 11:51 | Database path runs as far as macOS allows (LocalDB is Windows-only) |
| 11:53 | Pushed; CI run 45608504248 started |
| 11:54 | CI: 22 of 22 against LocalDB, first try |
| 11:58 | ADR 0014 written; BinaryFormatter outcomes reproduced |
| 12:14 | CI compare job: `/api/files` differs from legacy (entries 22, 23) |
| 12:22 | CI compare job: `/api/files` identical, 721 bytes |
