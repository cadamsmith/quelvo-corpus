# Larkspur.Helpdesk.Web (Web Forms app)

Internal IT helpdesk tickets for an invented firm. ASP.NET Web Forms on .NET Framework 4.8.
7 pages, 1 master page, 1 user control, 1 `.ashx` handler, 1 `.asmx` service, 1,311 lines of hand-written C#.
No NuGet packages, no tests.

**This app is not modelled on a profiled app.** None of the real apps studied was Web Forms, so this is built
from general knowledge of what Web Forms apps contain.

## What makes it awkward to migrate

- **Postbacks and ViewState.** Every page is one server form in the master page. `Tickets/Browse.aspx` keeps
  the grid's sort column in ViewState; `Tickets/Create.aspx` is a three-step `MultiView` wizard that carries an
  uploaded file's temporary name in ViewState; `Tickets/Detail.aspx` keeps the ticket id there.
- **Server controls with behaviour**: `GridView` paging, sorting and row commands; validators with validation
  groups; the `Login` control; `LoginView`; `SiteMapPath` over `Web.sitemap`.
- **Partial rendering**: an `UpdatePanel` with a `Timer` on the home page, and one around the comments.
- **SQL in the markup**: `Admin/Categories.aspx` reads and writes through a `SqlDataSource`.
- **Script services**: an `.asmx` `[ScriptService]` called through the generated proxy, and a static
  `[WebMethod]` page method. Both answer in the `{ "d": ... }` envelope.
- **Control-tree names** on inputs (`ctl00$MainContent$LoginForm$UserName`) that a rewritten page will not have.
- **Authorization in `Web.config`** (`<location path="Admin">`), with roles rebuilt in `Global.asax` from the
  forms authentication ticket.
- **Plain ADO.NET**: `DataTable` and `DataSet` everywhere, through one static `Db` class.
- **Session state**, a file upload stored under `App_Data`, a CSV written with `Response.End()`.

## Status

Compiles; 12 pages, controls and handlers compile; `smoke.ps1` passes 11 checks, including a sign-in through
the `Login` control, a sort postback on the grid and a call to the script service.

The seed script creates three sign-in accounts that share one password. It is written in `db/03-seed.sql`
and exists only for local copies of this invented app.
