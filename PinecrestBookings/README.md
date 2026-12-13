# Pinecrest.Bookings.Web (static-context app)

Room and equipment bookings for an invented community centre. MVC 5 on .NET Framework 4.8, with a small
NUnit 2 test project. 6 controllers, 24 public actions, 12 views, 2,027 lines of hand-written C# across
both projects.

## What makes it awkward to migrate

- **Static helpers over the current request.** `CurrentUser`, `RequestInfo`, `SiteSettings`, `ActivityLog`,
  `Flash` and `CacheHelper` read `HttpContext.Current` 24 times between them. `RequestInfo` reaches it through a
  `using Ctx = System.Web.HttpContext;` alias, and `SiteSettings` uses it inside an `#if DEBUG` block.
- **Services resolved by Autofac still call the statics**, so `BookingService` only works inside a web request.
- **One attribute per role** (`[StaffOnly]`, `[ManagerOnly]`, `[AdminOnly]`), each asking the static
  `CurrentUser`. The role travels in the forms authentication ticket's user data.
- **Two JSON serializers feed the Knockout screens.** The calendar gets camelCase names and ISO dates from
  Json.NET; the members screen gets PascalCase names and `/Date(...)/` values from `JavaScriptSerializer`;
  older actions return `Json(...)`. The script handles both date forms.
- **Ordered bundles** (`System.Web.Optimization`) with a custom `IBundleOrderer` because the scripts depend on
  load order.
- **Session state** for the display name, recent rooms and one-time messages; **anti-forgery tokens** on forms.
- **An EDMX model** with 6 entities and 2 procedure imports; a text log written to `App_Data`.
- The Release transform sets `requireSSL` on the sign-in cookie, so the published site cannot sign anyone in
  over plain HTTP.

## Status

Compiles; 13 views compile; 22 NUnit tests pass (pricing, slot arithmetic, password hashing);
`smoke.ps1` passes 13 checks, including a sign-in with the seed account and both JSON styles.

CI also records the smoke session with Quelvo's recorder (`check-recording.cs` checks it) and replays it against two
copies of the app with `quelvo replay --sign-in replay-sign-in.json` (`replay-sign-in.ps1`, quelvo ADR 0038): once
with its own login filled in, once without the login so replay has to sign in first.

CI also migrates a copy with `quelvo migrate` and replays the same session against legacy (IIS Express) and the
migrated app (.NET 10, Kestrel) with `replay-migrated.ps1` (quelvo ADR 0127). The migrated copy is quelvo's output
alone: since quelvo ADR 0187 and 0188 it embeds the EDMX model and moves it to Microsoft.Data.SqlClient itself, which
the `ef6-hand-step.cs` that used to sit between the two did by hand. Differences are reported; the job fails only if replay cannot run, a sign-in fails, or
the calendar page is not signed in on either side.

The seed script creates three sign-in accounts that share one password. It is written in `db/03-seed.sql`
and exists only for local copies of this invented app.
