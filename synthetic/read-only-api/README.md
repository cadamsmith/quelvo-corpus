# Harborline.Rates.Api (read-only API)

Tariff, surcharge and sailing lookups for an invented port operator. Web API 2 on .NET Framework 4.8.
One project, 7 controllers, 13 actions, 520 lines of hand-written C#, no views, no authentication.

## What makes it awkward to migrate

- **Inputs arrive in custom request headers** (`X-Harborline-Origin`, `-Destination`, `-Container`, ...), read
  through a static class over `HttpContext.Current`. A recorder that redacts unknown headers loses the request.
- **Version 1 actions return `string`.** The stored procedures build the JSON (`FOR JSON`), and the action hands
  that string to the default formatter, which quotes and escapes it. Callers decode twice. On ASP.NET Core a
  returned string is sent as plain text, so the body changes.
- **Version 2 sends the same JSON as the body itself**, through `HttpResponseMessage`. Both styles are live.
- **The API versions are MVC Areas** whose `AreaRegistration` classes map Web API routes, so the project needs
  MVC only for that. Web API ignores areas when it picks a controller, so `api/v1/quotes/price` also works.
- **An EDMX model with no entities**: six function imports, three returning `Collection(String)` and three
  returning complex types that reach the caller with their generated PascalCase names.
- **Errors come back with status 200** and an `{"error": ...}` body in the string-returning actions.
- No database writes, so replay needs no state reset.

## Layout

- `db/`: schema, procedures and seed data (SQL Server 2016 or later).
- `src/Harborline.Rates.Api/Areas/V1`, `Areas/V2`: the controllers.
- `src/Harborline.Rates.Api/Data`: the EDMX model and the classes that go with it.
- `smoke.ps1`: 11 request checks, including the double-encoded version 1 body.
