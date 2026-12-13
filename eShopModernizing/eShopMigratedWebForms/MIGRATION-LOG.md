# Migration log: eShop legacy Web Forms to Razor Pages on .NET 10

The hand migration of [`../eShopLegacyWebFormsSolution/`](../eShopLegacyWebFormsSolution/) (ASP.NET Web Forms on
.NET Framework 4.7.2, EF 6.2, Autofac, log4net) to ASP.NET Core Razor Pages on `net10.0`, for Quelvo's Milestone 1
(quelvo issue #2). Pages are rewritten to Razor Pages as decided in quelvo
[ADR 0012](https://github.com/cadamsmith/quelvo/blob/main/docs/decisions/0012-webforms-to-razor-pages.md); EF6 is
kept (EF Core is parked, quelvo #9). The legacy tree is unchanged; this folder started as a byte-for-byte copy of it
(commit `34344ed`), so `git diff 34344ed -- eShopModernizing/eShopMigratedWebForms` shows the whole migration.

**Done when** the legacy smoke checks pass against this app: [`smoke/webforms-migrated/smoke.ps1`](../smoke/webforms-migrated/smoke.ps1)
is the legacy app's [`smoke/webforms/smoke.ps1`](../smoke/webforms/smoke.ps1) with the changes a rewrite needs
(commit `9474847` is the unchanged copy). It does: 26 of 26 checks pass on Kestrel with LocalDB in the
`Build legacy apps` workflow, job "eShop migrated Web Forms (.NET 10)", run 45619685915 on branch
`hand-migrate-eshop-webforms`, on the first run. 22 are the legacy checks with the same meaning (2 of them with a wider error-text pattern, entry 15); 4 replace checks of Web Forms mechanics
(entry 12). The same run's legacy job passed its 26 with the unchanged legacy script, and both apps gave the new
product hi/lo id 13 and the nameless one 14.

## How to read the entries

- **What broke** is the exact compiler, NuGet or runtime text where there was one. "Found by reading" means no error
  appeared because the fix went in first; such entries say how they were checked afterwards.
- **Inferred** marks a statement about legacy's behaviour that comes from its code, its configuration or how Web
  Forms is documented to behave, not from running it. Statements about its behaviour without that mark were observed
  in CI (the legacy smoke run or the compare job).
- **Time** is wall-clock time taken by an AI agent (Claude Code), from the timestamps of the session. It is not an
  estimate of a human's time and must not be used as one.
- **Tag**: `codemod-candidate` (mechanical, a Roslyn/XML rewrite could do it), `recipe` (needs judgment; belongs in a
  recipe), `one-off` (specific to this app or to this session).

Environment: macOS with the .NET 10.0.202 SDK for the build and local runs (no LocalDB, so `UseMockData=true`
locally, and PowerShell 7.6.0 installed as a .NET tool for the smoke script); GitHub's hosted `windows-latest` runner
with LocalDB for the database runs, as in [ADR 0013 of
quelvo](https://github.com/cadamsmith/quelvo/blob/main/docs/decisions/0013-iis-express-localdb-for-legacy-runs.md).

## Result

| | Legacy | Migrated |
|---|---|---|
| Projects | 1 old-style csproj with `packages.config` (44 packages, 38 `HintPath` references, no `<PackageReference>`) | 1 SDK-style csproj, 7 package references |
| Target | .NET Framework 4.7.2 | `net10.0` |
| Pages | 7 `.aspx` pages with code-behind and designer files, 2 master pages, 1 user control | 7 Razor Pages with page models, 1 layout, 1 partial |
| Host in CI | IIS Express | Kestrel (`dotnet eShopLegacyWebForms.dll`, working directory = publish folder) |
| Database | LocalDB, `Microsoft.eShopOnContainers.Services.CatalogDb`, created and seeded by the EF6 initializer | the same |
| Data access | EF 6.2, `System.Data.SqlClient` | EF 6.5.2, `Microsoft.Data.SqlClient` |
| DI | Autofac 4.9.1 + Autofac.Web 4.0.0 (property injection into pages) | Autofac 9.3 through `Autofac.Extensions.DependencyInjection` (constructor injection into page models), `ApplicationModule` unchanged |
| Logging | log4net 2.0.10, `log4Net.xml` | log4net 3.6.0, the same file and format |
| Bundling | System.Web.Optimization + ScriptManager | LigerShark.WebOptimizer.Core for `/bundles/modernizr` and `/Content/css`; plain script tags for the rest |
| Form protection | ViewState MAC and event validation, no anti-forgery token | anti-forgery token |
| Smoke checks | 26 pass | 26 pass: 22 with the same meaning (2 with a wider error-text pattern), 4 replaced (entry 12) |
| Build warnings | not measured | 0 (`TreatWarningsAsErrors` on) |

## Entries

### 1. Duplicate assembly attributes after the SDK-style conversion

- **What broke:** `error CS0579: Duplicate 'System.Reflection.AssemblyCompanyAttribute' attribute`, and the same for
  5 more attributes: 6 of the 105 errors of the first build.
- **Fix:** `<GenerateAssemblyInfo>false</GenerateAssemblyInfo>`, keeping `Properties/AssemblyInfo.cs`, which also holds
  the log4net attribute. As MVC entry 1.
- **Time:** under 1 minute (12:54).
- **Tag:** codemod-candidate.

### 2. Every System.Web, EF6, Autofac and log4net type is missing after the conversion

- **What broke:** the first build of the SDK-style project, with no packages: 105 errors, 57 `CS0234` (namespace not
  found) and 42 `CS0246` (type not found) besides entry 1's 6. `System.Web.UI` alone accounts for 45, then `ILog` (8),
  `System.Data.Entity` (5), `System.Web.Routing` (3), `System.Web.Optimization` (2), `System.Web.Hosting` (1),
  `Microsoft.AspNet` (FriendlyUrls, 1), and the Autofac, EF6 and Web Forms base types (`Page`, `MasterPage`,
  `HttpApplication`, `DbContext`, `ContainerBuilder`, `IContainerProvider`).
- **Fix:** the MVC app's package map, minus what Web Forms did not use. Kept with a newer version: EntityFramework
  6.2.0 → 6.5.2 (+ `Microsoft.EntityFramework.SqlServer` 6.5.2), log4net 2.0.10 → 3.6.0. Replaced: Autofac 4.9.1 +
  Autofac.Web 4.0.0 → `Autofac.Extensions.DependencyInjection` 11.0.2; Microsoft.ApplicationInsights.Web 2.9.1 →
  `Microsoft.ApplicationInsights.AspNetCore` 2.23.0; Microsoft.AspNet.Web.Optimization (+ `.WebForms`) →
  `LigerShark.WebOptimizer.Core` 3.0.477. Dropped: Microsoft.AspNet.FriendlyUrls (+ `.Core`, entry 19),
  Microsoft.AspNet.ScriptManager.MSAjax and `.WebForms`, AspNet.ScriptManager.bootstrap and `.jQuery` (entry 9),
  SessionState.SessionStateModule, TelemetryCorrelation, CodeDom.Providers.DotNetCompilerPlatform, Net.Compilers,
  Web.Infrastructure, WebGrease, Antlr, Newtonsoft.Json, Pipelines.Sockets.Unofficial and the `System.*` polyfills.
  Client libraries (bootstrap, jQuery, Modernizr, popper.js, Respond) were content-only packages: their files stay
  under `wwwroot`. Unlike the MVC project (MVC entry 21), this one really is `packages.config`-based, so the list came
  from `packages.config`. 63 errors were left, all in code that used System.Web, Autofac's Web Forms integration or
  FriendlyUrls.
- **Time:** under 1 minute (12:54).
- **Tag:** codemod-candidate.

### 3. A vulnerable package arrives with the EF6 SQL Server provider

- **What broke:** `error NU1903: Warning As Error: Package 'System.Security.Cryptography.Pkcs' 9.0.11 has a known high
  severity vulnerability, https://github.com/advisories/GHSA-846f-f764-76mx` and `NU1902` (moderate,
  GHSA-2fmv-rv2c-59x7), the same as MVC entry 4.
- **Fix:** a direct reference to `System.Security.Cryptography.Pkcs` 10.0.15.
- **Time:** under 1 minute (12:54).
- **Tag:** recipe.

### 4. The model layer: the MVC migration's changes applied as a patch

- **What broke:** `CatalogDBInitializer.cs: error CS0234: The type or namespace name 'Hosting' does not exist in the
  namespace 'System.Web'`, the only error of the 63 outside the web layer. Behind it, found by reading: the same
  `ConfigurationManager.AppSettings`, `name=CatalogDBContext`, missing `DbConfigurationType` and backslash `.sql`
  paths that gave MVC entries 16 to 20 at run time.
- **Fix:** the two apps share their model layer apart from the namespace. `git diff` of the MVC migration for
  `Models/CatalogDBContext.cs` and `Models/Infrastructure/CatalogDBInitializer.cs`, with `eShopLegacyMVC` replaced
  by `eShopLegacyWebForms`, applied cleanly with `git apply` (2 hunks moved by one line). The run-time errors of MVC
  entries 16 and 17 therefore never appeared. Checked locally: with `UseMockData=false` the first request gets as far
  as `Microsoft.Data.SqlClient.SqlConnection.Open` and `LocalDB is not supported on this platform.` (expected on
  macOS), and in CI the initializer creates and seeds the database (the hi/lo id check passes).
- **Time:** under 1 minute (between 12:54 and 12:59).
- **Tag:** codemod-candidate. A change made to one app transfers to another app with the same code as a patch; the
  codemod is the general form of that patch.

### 5. Every page, designer file and master page is Web Forms

- **What broke:** the 63 errors left after entry 2 were mostly `System.Web.UI`: 45 `CS0234`, 26 of them in the 5
  `.designer.cs` files (the generated control fields), plus `CS0246` for `Page` (3) and `MasterPage`.
- **Fix:** each page rewritten as a Razor Page, as ADR 0012 says: `X.aspx` + `X.aspx.cs` → `Pages/X.cshtml` +
  `Pages/X.cshtml.cs`. Page model classes keep the code-behind class names and namespaces (`eShopLegacyWebForms._Default`,
  `eShopLegacyWebForms.Catalog.Edit`), so log4net logger names do not change. The mapping used:
  - `Page_Load` → `OnGet`; on pages where `Page_Load` also ran on postback (Create, Delete) `OnPost` does that work
    too; a `!IsPostBack` branch (Edit) is `OnGet` only. Click handlers → `OnPost`.
  - `Site.Master` → `Pages/Shared/_Layout.cshtml`, `ContentPlaceHolder` → `RenderBody()`. Legacy's master wrapped the
    whole body in one `<form runat="server">`; only the three pages that post now have a form.
  - `asp:ListView` (layout, item and empty templates) → an `if` and a `foreach`; `asp:HyperLink` and `GetRouteUrl` →
    `<a href>`; `asp:Label` → `<span>` (entry 18); `asp:TextBox` → `<input>`; `asp:DropDownList` with
    `SelectMethod` → `<select>` filled from the same service call; `asp:Image` → `<img>`.
  - The designer files are deleted: Razor Pages have no control fields.
  - Form fields keep the legacy control ids as their names and ids (`Name`, `BrandDropDownList`); see entry 12.
- **Time:** about 5 minutes for the rewrite of all pages with entries 6 to 13 (12:54 to 12:59).
- **Tag:** recipe.

### 6. `MapPageRoute` routes and physical `.aspx` paths

- **What broke:** `RouteConfig.cs`: `CS0246` for `RouteCollection`, `CS0234` for `System.Web.Routing`. Behind them,
  found by reading: legacy answered each page at its route *and* at its physical path (`/Default.aspx`,
  `/Catalog/Edit.aspx`), and About and Contact, which have no route, only at `/About.aspx` and `/Contact.aspx` (the
  legacy smoke run observed `/About` 404 and `/About.aspx` 200).
- **Fix:** each route in the page's `@page` directive (`@page "{id}"` for Edit, Details and Delete) or in
  `AddPageRoute` (`""`, `Default/index/{index}/size/{size}`). Every `.aspx` path that legacy served is an extra
  `AddPageRoute`, and About and Contact use `@page "/About.aspx"`, which replaces Razor's default `/About`. Route
  values stay strings without an `int` constraint and are parsed with `Convert.ToInt32` as before, so
  `/Catalog/Details/abc` is still a 500 (`FormatException`), not a 404, and `/Catalog/Details.aspx` (no id, so id 0)
  is still a 500 (inferred for legacy from `Convert.ToInt32(null)` = 0 and the unknown-id behaviour; a 500 here).
  Checked locally: `/About` 404, `/About.aspx` 200, `/Default.aspx` 200, `/Default/index/abc/size/10` 500.
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe.

### 7. Autofac property injection into pages

- **What broke:** `Global.asax.cs`: `CS0246` for `IContainerProviderAccessor` and `IContainerProvider` (2), `CS0234`
  for `Autofac.Integration`. Legacy's pages declared `public ICatalogService CatalogService { get; set; }`, and
  Autofac's `PropertyInjectionModule` filled it before `Page_Load`.
- **Fix:** Autofac kept through `AutofacServiceProviderFactory` with `ApplicationModule` unchanged, as in MVC entry 8.
  Each page model takes `ICatalogService` in its constructor and keeps the public property.
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe.

### 8. Global.asax

- **What broke:** `CS0246: 'HttpApplication'`, `'RouteCollection'`, `'BundleCollection'`.
- **Fix:** `Program.cs` and a static `Global` class with the per-request events as middleware, as MVC entry 8, with
  one difference: `Session_Start` runs only for Razor Pages endpoints (`PageActionDescriptor`), because in legacy only
  pages had session state. Checked locally: `/` sets `ASP.NET_SessionId`, `/Content/css` sets no cookie.
  `UseMockData` stays `true` in `appsettings.json`, as legacy's `Web.config` shipped it; CI sets it to `false`.
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe.

### 9. Bundling and the ScriptManager

- **What broke:** `BundleConfig.cs`: `CS0234` for `System.Web.Optimization` and `System.Web.UI` (for
  `ScriptManager.ScriptResourceMapping`), `CS0246` for `BundleCollection`. In `Site.Master` (not compiled, so no
  errors), `Scripts.Render`, `<webopt:BundleReference>` and an `asp:ScriptManager` with 13 script references.
- **Fix:** WebOptimizer for the two bundles the pages still use, at the same URLs: `/bundles/modernizr` (legacy's
  `modernizr-*` matched one file here, 2.8.3) and `/Content/css` (the same four files in the same order). The
  ScriptManager's `jquery`, `bootstrap` and `respond` references become plain `<script>` tags for the `.min.js`
  files, which is what those mappings render outside debug (inferred from the AspNet.ScriptManager packages' mappings,
  not observed). `/bundles/WebFormsJs` and `/bundles/MsAjaxJs` (the Web Forms and ASP.NET AJAX client runtime) are no
  longer served: the rewritten pages do not use `__doPostBack`, partial rendering or the Web Forms validators.
  Legacy's `Bundle.config` also declared `~/Content/css`, with only `bootstrap.css` and `Site.css`; which declaration
  won in legacy is measured below.
- **Measured afterwards:** the CI compare job (run 45619685915) finds `/Pics/1.png` (151,640 bytes),
  `/images/brand.png` (4,023) and `/favicon.ico` (32,038) identical byte for byte, and both bundles different, as
  expected with another minifier: `/bundles/modernizr` 11,095 bytes in legacy against 11,378, `/Content/css` 163,501
  against 159,733. Legacy's CSS bundle is again not minified at all (`/* Minification failed. Returning unminified
  contents.`, as in MVC entry 9), which shows what it holds: `base.css` is in it (its Montserrat rules), so legacy
  served `BundleConfig`'s four files, not `Bundle.config`'s two. Both bundles' `Content-Type` says `charset=UTF-8`
  where legacy says `charset=utf-8`.
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe.

### 10. Validators run in the browser only, and the server must not start checking

- **What broke:** found by reading. Legacy's `RequiredFieldValidator` and `RangeValidator`s rendered client-side
  validation, but the click handlers checked `ModelState.IsValid`, which nothing ever makes false on these pages, not
  `Page.IsValid`. So the server accepted an empty name and parsed the numbers with `int.Parse` and `decimal.Parse`,
  failing with a 500 on `abc` (all observed by the legacy smoke run). Razor Pages' model binding would change all of
  that: a bound `CatalogItem` turns `abc` into a model-state error instead of a 500, and nullable reference types
  would make `Name` required.
- **Fix:** no model binding and no `[BindProperty]`: `OnPost` reads `Request.Form` and parses with the same calls.
  Nullable stays off. The browser-side checks are kept with jQuery Validation and its unobtrusive adapter
  (`data-val-*` attributes with legacy's messages, the scripts taken from the legacy MVC tree of the same upstream
  repository), and nothing checks them on the server. Checked by the smoke run: empty name saved (302), `abc` a 500.
  Not checked in a browser: nothing here runs page scripts (the same gap as legacy, see "Not checked").
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe.

### 11. Values that ViewState carried across the postback

- **What broke:** found by reading. On Edit, legacy's picture name box is a `ReadOnly` `TextBox`, and a read-only
  `TextBox` ignores the value posted for it, so the saved picture name came from ViewState, as rendered (inferred from
  Web Forms' documented `TextBox` behaviour, not observed; the smoke test posts `dummy.png` and never looks at the
  saved picture name). Likewise a control left out of a post keeps its rendered value (inferred). Without ViewState,
  a straight port would save whatever the client posts, or nothing.
- **Fix:** Edit's `OnPost` loads the stored item and takes the picture name, and any field missing from the post,
  from it. It then sets the fields legacy's new `CatalogItem` had (so `PictureUri` null and `OnReorder` false, as
  before) and saves it as `Modified`, as legacy did. Saving the loaded item instead of a new one avoids EF6's
  "an entity with the same key is already attached" for the second instance. Create falls back to its markup's
  defaults (`0.00`, `0`, the first brand and type) for missing fields.
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe.

### 12. ViewState and event validation become an anti-forgery token

- **What broke:** found by reading and decided with the owner before the smoke script was changed. Four legacy
  checks tested Web Forms mechanics: the `__VIEWSTATE` and `__EVENTVALIDATION` fields, control-tree post names
  (`ctl00$MainContent$Name`), a drop-down value the page never rendered (event validation, 500) and a corrupted
  ViewState (500). A Razor Page has none of them. Legacy had no anti-forgery token, and Razor Pages validates one on
  every POST, answering 400 when it is missing or bad.
- **Fix:** the forms post under the legacy control ids and carry an anti-forgery token. A bad token is a 500, as a
  tampered postback was: Razor Pages' own check is switched off (`IgnoreAntiforgeryTokenAttribute`) and
  `ValidateAntiForgeryTokenOrThrowAttribute`, the MVC migration's filter extended to skip safe methods, lets
  `AntiforgeryValidationException` reach the error page. A brand that does not exist now reaches the database, whose
  foreign key refuses it. The four smoke checks are replaced, each with a `Changed:` comment: the form carries an
  anti-forgery token and no ViewState; fields post under the legacy ids; brand 999 is refused by the database
  (observed in CI: a 500 whose title contains `FOREIGN KEY constraint`); a corrupted token is a 500. Checked locally: a corrupted token, an empty one and no cookie at all are
  each a 500. Razor Pages' 400 was not reproduced.
- **Time:** part of entry 5's 5 minutes, plus the owner's decision.
- **Tag:** recipe.

### 13. Error pages: the yellow screen for local requests

- **What broke:** found by reading. Five legacy checks identify a 500 by the `<title>` of the error page, which is
  the exception's message: legacy's `Web.config` has no `<customErrors>`, so ASP.NET used `RemoteOnly` and showed local
  requests the detailed error page (inferred from the configuration; the titles were observed). ASP.NET Core in
  Production writes an empty 500 body without an exception handler, and its developer page is titled differently (both
  not reproduced).
- **Fix:** `LegacyErrorPage`, an `UseExceptionHandler` delegate: a 500 titled with the innermost exception's message,
  the exception and its stack trace for local requests; a generic "Runtime Error" page for remote ones (its wording is
  not legacy's, which was not observed). Innermost, because Web Forms wrapped a page's exception in
  `HttpUnhandledException` and its error page showed the inner one (inferred from the observed titles).
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe.

### 14. Extension methods not found with implicit usings off

- **What broke:** `BundleConfig.cs(14,21): error CS1061: 'IAssetPipeline' does not contain a definition for
  'AddJavaScriptBundle'` (and `AddCssBundle`), `Program.cs(24,61): error CS1593: Delegate
  'Action<HostBuilderContext, ContainerBuilder>' does not take 1 arguments`: the first build of the rewrite.
- **Fix:** `using Microsoft.Extensions.DependencyInjection;` and `using Microsoft.Extensions.Hosting;`, where those
  extension methods live. The MVC app had them; they were left out when this code was written.
- **Time:** about 1 minute (12:59 to 13:00). The build then passed with 0 warnings.
- **Tag:** one-off.

### 15. .NET 10 words `FormatException` differently

- **What broke:** two legacy checks compare the error title with `Input string was not in a correct format.`. On
  .NET 10, `Convert.ToInt32("abc")` and `decimal.Parse("abc")` both throw `System.FormatException: The input string
  'abc' was not in a correct format.` (reproduced with a two-line program before the checks were changed).
- **Fix:** none in the app; the exception and the status are the same. The two checks now match
  `*nput string*was not in a correct format.`, which both messages satisfy, with a `Changed:` comment each.
- **Time:** under 1 minute (before 12:51).
- **Tag:** recipe. Any comparison of error text between .NET Framework and .NET 10 needs a normalizer for this one.

### 16. A corrupted token's innermost exception is a Base-64 error

- **What broke:** the first local smoke run: `FAIL a corrupted anti-forgery token is refused: 500`. The response was
  a 500, but its title was `The input is not a valid Base-64 string as it contains a non-base 64 character, more than
  two padding characters, or an illegal character among the padding characters.`, the inner exception of
  `AntiforgeryValidationException: The antiforgery token could not be decrypted.` (entry 13 shows the innermost).
- **Fix:** the check looks for `The antiforgery token could not be decrypted.` in the body, as the legacy check
  looked for ViewState's message in the body rather than the title. 22 of 26 checks then passed locally with mock
  data; the other 4 need the database (see "Local runs").
- **Time:** about 1 minute (13:01).
- **Tag:** one-off.

### 17. .NET 10's en-US time has a narrow no-break space before PM

- **What broke:** nothing failed; seen in the rendered footer of a local run:
  `<span id="SessionInfoLabel">(machine name), 11/25/2026 1:01:54&#x202F;PM</span>`. .NET 10 takes en-US formats from
  ICU, whose time pattern puts U+202F before AM/PM, and Razor encodes it; .NET Framework's put a plain space. The
  smoke check (`*, *M</span>*`) passes either way. On the Windows runner .NET also uses ICU (inferred, not checked).
- **Fix:** the session start time is written with an explicit `M/d/yyyy h:mm:ss tt` pattern. Checked:
  `11/25/2026 1:02:29 PM`. The MVC migration has the same code (`eShopMigratedMVC/src/eShopLegacyMVC/Global.cs`,
  `DateTime.Now.ToString(LegacyCulture)`) and so the same difference; it is not changed here.
- **Time:** about 1 minute (13:01 to 13:02).
- **Tag:** recipe.

### 18. `asp:Label` did not HTML-encode

- **What broke:** found by reading. Details and Delete show each field through `<asp:Label Text='<%# ... %>'>`, and
  `Label` writes its text as is (inferred from Web Forms' documented behaviour; not observed, as the seeded data has no
  HTML characters). With `ValidateRequest="false"` on Create and Edit, a product name containing markup was stored and
  then rendered as markup: a stored cross-site scripting hole. Razor encodes `@product.Name`.
- **Fix:** none: Razor's encoding is kept, on purpose. This is the one behaviour not reproduced because it is a
  security flaw; it is listed under "Known differences" and in quelvo ADR [0015](https://github.com/cadamsmith/quelvo/blob/main/docs/decisions/0015-webforms-rewrite-keeps-behaviour-not-mechanics.md). Responses differ only for values
  containing `<`, `>`, `&`, `"` or `'`.
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe.

### 19. The mobile master page and view switcher were never used

- **What broke:** `Site.Mobile.Master.cs` and `ViewSwitcher.ascx.cs`: `CS0246` for `MasterPage`, `CS0234` for
  `Microsoft.AspNet` (FriendlyUrls). Found by reading: FriendlyUrls is never enabled (`RouteConfig` has no
  `EnableFriendlyUrls()`), so no request could select the mobile master, and the view switcher hides itself when the
  FriendlyUrls switch route is missing. The legacy smoke run is consistent with that: `/About` is a 404.
- **Fix:** both deleted with the FriendlyUrls packages.
- **Time:** part of entry 5's 5 minutes.
- **Tag:** recipe. A FriendlyUrls package reference is not evidence that FriendlyUrls is on.

### 20. Files legacy never published

- **What broke:** nothing; found by comparing the legacy csproj's `Content` items under `Scripts`, `Content`, `Pics`,
  `fonts` and `images` (107 files) with what had been moved to `wwwroot` (109 before the two new jQuery Validation
  files). `Scripts/index.d.ts` and `Scripts/jquery-3.3.1.intellisense.js` were on disk but never published.
- **Fix:** both removed from `wwwroot`, as in the MVC migration.
- **Time:** about 1 minute (13:04).
- **Tag:** recipe.
## Avoided before they broke

Handled from the start because the MVC migration had met them; not counted as entries.

- **Content root and `wwwroot`** (MVC entry 12): the app is run from the publish folder, locally and in CI.
- **log4net paths** (MVC entry 15): `logFiles\myapp.log` → `logFiles/myapp.log`; the attribute's `log4net.xml` →
  `log4Net.xml`; the file is copied to the output and publish folders. Checked locally: the log has legacy's layout,
  including `(null)` for `%property{activity}` (the code sets `activityid`), a legacy quirk kept.
- **Files read at run time** (MVC entry 20): the `.sql` scripts, `log4Net.xml` and `Setup/*` are copied with
  `CopyToOutputDirectory` and `CopyToPublishDirectory`.
- **Culture** fixed to en-US with `UseRequestLocalization` (MVC entry 8), for prices and `decimal.Parse`.
- **No HTTPS redirection or HSTS**, as legacy had neither.

## Local runs

With `UseMockData=true` (no LocalDB on macOS) the smoke script was run with a copy of `smoke-common.ps1` that reports
failures instead of stopping at the first. 22 of 26 passed. The 4 that failed depend on the database, not on the
rewrite: the mock stores `19.5` where SQL Server's `decimal(18,2)` returns `19.50`; the mock has no EF validation
(`1.234` is saved) and no foreign key (brand 999 is saved); and the mock gives a new item the highest id plus one,
so after a delete the nameless product gets 13 again instead of a new hi/lo value.

## Known differences, not reproduced on purpose

- Pages carry no `__VIEWSTATE`, `__EVENTVALIDATION` or `__EVENTTARGET` fields, no `WebResource.axd` or
  `ScriptResource.axd` scripts, and form fields are named `Name` instead of `ctl00$MainContent$Name`; submit buttons
  have no name. A recorded legacy postback cannot be replayed against this app as it is (the open "Web Forms replay"
  item on quelvo #2).
- Forms carry an anti-forgery token and set an anti-forgery cookie, which legacy did not. A POST without a valid
  token is a 500. In legacy, a POST without `__VIEWSTATE` was not treated as a postback and rendered the page (inferred).
- `/bundles/WebFormsJs` and `/bundles/MsAjaxJs` are 404s (entry 9).
- Product text on Details and Delete is HTML-encoded (entry 18).
- An Edit post to an unknown id is a 500 from a `NullReferenceException` (the stored item is loaded first, entry 11);
  legacy saved a new item as `Modified`, which EF6 fails with a concurrency exception (inferred). A Delete post to an
  unknown id is a 500 from EF6's `ArgumentNullException`; legacy's was a `NullReferenceException` in data binding
  (inferred). Both stay 500s.
- The catalog list's item template had a stray `</a>` after each thumbnail; it is not reproduced.
- The generic error page for remote requests is not ASP.NET's wording (entry 13).
- Response headers: `Server: Kestrel` instead of `Microsoft-IIS/10.0`; no `X-AspNet-Version` or `X-Powered-By`.
- Cookie values and attributes differ (`SameSite=Lax`, data-protection format); the session cookie keeps its name,
  `ASP.NET_SessionId`.
- Razor's encoder writes some characters differently from `HttpUtility.HtmlEncode` (non-ASCII as `&#x...;`, `'` as
  `&#x27;`). Not observed: the seeded data is ASCII.
- Application Insights sends nothing without a connection string, as legacy sent nothing without a key.

## Not checked

Page scripts in a browser (client-side validation, in legacy or here), the remote-request error page, `UseCustomizationData=true`.

## What the log says about quelvo's recipes

The recipes were not edited.

| Recipe | Verdict | From entries |
|---|---|---|
| `webforms-to-razor-pages` | **Missing** (a placeholder). This log is its first source: the page and control mapping (5), routes and `.aspx` paths (6), property injection (7), client-only validators and no model binding (10), ViewState-carried values (11), ViewState and event validation versus anti-forgery (12), unencoded `Label` output (18), dead FriendlyUrls code (19). | 5, 6, 7, 10, 11, 12, 18, 19 |
| `sdk-style-conversion` | **Confirms** step 5 and the gotcha about copy-to-output items. **Confirms** that `packages.config` can be the real list: here it was, unlike in MVC. | 1, 2 |
| `ef6-on-net10` | **Confirms** steps 1, 2 and 4 and the vulnerable `System.Security.Cryptography.Pkcs` note. | 3, 4 |
| `webconfig-to-appsettings` | **Confirms**, through the patch of entry 4. | 4 |
| `di-container-to-builtin` | **Confirms** step 1 (keep Autofac through its integration). **Missing:** Autofac's Web Forms property injection becomes constructor injection on page models; the module itself is unchanged. | 7 |
| `global-asax-to-program` | **Confirms** the gotchas on `Application_BeginRequest`, `Session_Start` and `<globalization>`. **Missing:** for Web Forms, "handlers with session state" means pages. **Missing:** an app with no `<customErrors>` got `RemoteOnly`, so local requests saw the detailed error page and tests may read its title. | 8, 13 |
| `bundling-replacement` | **Confirms** step 2's runtime-bundler option and the wildcard gotcha. **Missing:** the ScriptManager is a second source of script tags (`ScriptResourceMapping`, `ScriptReference Name="jquery"`), and its Web Forms and AJAX bundles have nothing left to serve. **Missing:** `Bundle.config` can declare the same bundle as `BundleConfig`. | 9 |
| `antiforgery-failure-status` | **Confirms** step 2's filter; for Razor Pages it also needs `IgnoreAntiforgeryTokenAttribute` and a check for safe methods. **Contradicts** nothing, but its gotcha "actions that lacked validation must not gain it silently" was overruled on purpose here, with the owner, because ViewState and event validation did that job. | 12 |
| `static-files-wwwroot` | **Confirms** step 1 (move what was published, not what is on disk). | 20 |
| `case-sensitivity-linux` | **Confirms**: `log4net.xml` named for `log4Net.xml`, and a backslash log path. | Avoided list |
| `httpcontext-current` | **Confirms** steps 1 and 2 (the master page's session label, the log4net helper). | 8 |
| `json-casing-and-dates` | **Missing** a neighbour: dates and times formatted for HTML change too (ICU's U+202F), not only in JSON. | 17 |
| `binaryformatter-payloads`, `webapi2-to-controllers`, `controller-discovery`, `html-helper-overloads`, `child-actions-to-view-components`, `forms-auth-to-cookie-auth`, `membership-to-identity`, `wcf-to-corewcf`, `httpmodules-to-middleware` | Not exercised: the app has none of these, or (modules) only the ones a package replaced. | |

**No recipe exists** for: .NET 10's changed exception messages (15) and ICU date and time formats (17), which matter
to anything that compares responses.

## Counts

20 entries: 3 `codemod-candidate` (1, 2, 4), 15 `recipe` (3, 5, 6, 7, 8, 9, 10, 11, 12, 13, 15, 17, 18, 19,
20), 2 `one-off` (14, 16).

How each was seen: 11 from compiler or NuGet output (1 to 9, 14, 19; for 4 to 9 and 19 the error was only the
visible part, and the rest was found by reading), 2 at run time on macOS (16, 17; 17 produces no error, only different
HTML), 1 reproduced with a two-line program (15), 6 by reading only (10, 11, 12, 13, 18, 20). Of these, 12 and 13
were then checked locally and by CI, and 4's database path by CI. CI found nothing new: the first run passed.

## Timeline

Times are from the session, on one clock (UTC), 2026-11-25.

| Time | Step |
|---|---|
| before 12:51 | .NET 10's `FormatException` wording checked (entry 15) |
| 12:51 | Copy committed (`34344ed`) |
| 12:54 | First build of the SDK-style project: 105 errors; packages added, 63 left |
| 12:59 | First build of the rewritten pages: 3 errors |
| 13:00 | Everything compiles, 0 warnings |
| 13:01 | First local smoke run (mock data): 21 of 26, then 22 after entry 16 |
| 13:02 | Database path runs as far as macOS allows |
| 13:03 | Pushed; CI run 45619685915 started |
| 13:04 | CI: 26 of 26 against LocalDB on the first run; legacy 26 of 26 in the same run |
| 13:06 | CI compare job: the 3 static files identical, the 2 bundles different |
