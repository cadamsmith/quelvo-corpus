# Tidewater.Platform (platform module package)

A class library that stands in for the internal shared package most legacy apps in a company depend on.
.NET Framework 4.8 only, built on `System.Web`. 10 C# files, 655 lines.

## What makes it awkward to migrate

- **`PlatformModule` is an `IHttpModule`** hooked into `AuthenticateRequest`, `PostAuthenticateRequest`,
  `EndRequest` and `Error`. ASP.NET Core has no HTTP modules.
- **It makes outbound HTTP calls during the request**, with a blocking `WebClient`: ticket validation at the
  sign-on site, role lookup at the roles service, page chrome from the layout service, error reports to the
  error service. Replay needs a stand-in for each.
- **Static helpers that read `HttpContext.Current`**: `PlatformUser.IsInRole(...)`, `PlatformUser.Current`,
  `PlatformLayout.Header()`. Consumers call them from controllers, helpers and views.
- **Sign-on by ticket in the query string**, then a forms authentication cookie. Roles come from the lookup,
  cached in the application cache.
- **It installs through a `web.config.transform`** that registers the module and adds appSettings.
- **It is consumed as a NuGet package from a private feed**, not as a project reference. `../pack-platform.ps1`
  packs version 2.3.0 into `../.feed`, and `../nuget.config` lists that folder as a source. The package CI built is
  committed there (`Tidewater.Platform.2.3.0.nupkg`), so the apps also restore where msbuild cannot run. After a change
  to the module, replace it with the `tidewater-platform-package` artifact of the `Build legacy apps` run.

## Status

It compiles and packs, and the fleet app builds against the package. **Its request-time behaviour has never
run**: there are no sign-on, roles, layout or error services to call.
