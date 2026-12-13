# Marlowe.Fleet.Web (fat-controller app)

Vehicle maintenance for an invented depot operator: vehicles, work orders, parts, inspections.
One MVC 5 project on .NET Framework 4.8. 7 controllers, 77 public actions, 12 views, 2,433 lines of
hand-written C#. The largest controller is `WorkOrdersController` at 826 lines. No tests.

## What makes it awkward to migrate

- **The logic is in the controllers.** They hold a `FleetEntities` context and call `SaveChanges` 37 times;
  there is no service or repository layer.
- **Authorization is inline.** 49 calls to two helpers (`Access.CanEdit()`, `Access.CanManage()`) and to
  `PlatformUser.IsInRole(...)` sit inside actions and return `{ success: false }` with status 200.
  Only `AdminController` has an `[Authorize]` attribute. A lost check changes no status code.
- **It depends on `Tidewater.Platform`**, restored from a private feed (`../.feed`). The module is registered in
  `Web.config`; the layout calls `PlatformLayout.Header()`, which fetches HTML over HTTP while the page renders.
- **JSON everywhere**: almost every action returns `Json(...)` through the MVC serializer. Most dates are
  formatted to strings first, but some are left as `DateTime` and arrive as `/Date(...)/`, and the script parses
  that form.
- **Multi-step writes with no transaction**: adding a part saves the stock change, then saves the line, then
  calls a stored procedure to recalculate the cost.
- **Side effects beyond the database**: spreadsheets (EPPlus), PDFs (PDFsharp), emails (`SmtpClient`), a CSV
  written to `App_Data/exports`, and the ELMAH XML error log.
- **An EDMX model** with 8 entities and 4 procedure imports, one of which is called for its side effect.
- **ELMAH**, a child action in the layout (`Html.Action`), a value kept in `Session`, front-end libraries
  loaded from CDNs, and **six config transforms**.

## Status

Compiles; 13 views and handlers compile; `smoke.ps1` passes 11 checks with `Platform:Enabled=false`.

**With the platform switched on** (`replay-stubs.ps1`, the `replay-stubs` job, quelvo ADR 0053 and 0054), its
services are stood in for by Quelvo's stubs (`replay-stubs.json`): sign-on, roles, layout, error service and SMTP.

- **Record:** `record-session.ps1` signs on with a ticket and passes 10 checks. The checks cover actions that need the
  supervisor role, the overdue digest mailed to one technician, and a request that fails with 500. `quelvo stubs`
  answered every call.
- **Replay, legacy against legacy:** 10 requests on two copies, clean. Each copy made 7 stub calls (ticket check,
  roles, header, footer, the error report, the digest mail, ELMAH's error mail), 3 of them compared. There are 0 open
  differences, 1 accepted (ELMAH's mail lists per-copy server variables, see `replay-accept.json`) and 19 harmless.
- **Replay with `Fleet:DigestCopyTo` set on copy b:** not clean, with exactly 2 meaningful differences. Both are on the
  digest request: the mail without the Cc on copy a and with it on copy b.
- **Gotcha:** both copies are restarted between replays. .NET Framework's `SmtpClient` keeps idle connections in a
  pool, and ELMAH leaves one open to the previous run's stub. Without the restart, the next mail fails on it.

There is no migrated copy of this app, so none of this says anything about a migration.
