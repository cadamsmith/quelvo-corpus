# MarloweFleet

An invented company's legacy estate in miniature: one app and the internal package it depends on. Nothing here is
copied from a real app; the company, people, data and code are made up. MIT ([LICENSE](LICENSE)).

| Folder | What it is |
|---|---|
| [`Fleet/`](Fleet/README.md) | `Marlowe.Fleet.Web`: vehicle maintenance (vehicles, work orders, parts, inspections). One MVC 5 project with large controllers, direct EF6 (EDMX) access, inline role checks, ELMAH, six config transforms, and spreadsheet, PDF, email and file side effects. No tests |
| [`Platform/`](Platform/README.md) | `Tidewater.Platform`: the shared package every app in the company uses. An HttpModule that signs users on and looks up their roles over HTTP during the request, plus static helpers. .NET Framework only |
| `.feed/`, `nuget.config` | A stand-in private NuGet feed holding the package (`pack-platform.ps1` rebuilds it) |

Quelvo's eval scores `Fleet` and `Platform` as two entries. Migrating Fleet means porting the package first, then
moving the app to the ported version (quelvo ADR 0102). CI replays the legacy app against its migration with Quelvo's
side-effect stubs standing in for the platform's services and the mail server (quelvo ADR 0190, 0191), and runs
Quelvo's recorder probe and safety checks inside it ([../tools/README.md](../tools/README.md)).
