# Tools

Scripts the `Build legacy apps` workflow uses to run the legacy apps in this repo (the invented
[MarloweFleet](../MarloweFleet/README.md) and [PinecrestBookings](../PinecrestBookings/README.md), and the eShop
apps), and Quelvo's recorder inside them. MIT, like the invented apps ([LICENSE](LICENSE)).

| Script | What it does |
|---|---|
| [`run-smoke.ps1`](run-smoke.ps1) | Creates the app's database on LocalDB from its `db/` scripts, serves a published site with IIS Express, and runs the app's `smoke.ps1` |
| [`run-smoke-kestrel.ps1`](run-smoke-kestrel.ps1) | The same for a migrated app on Kestrel |
| [`smoke-common.ps1`](smoke-common.ps1) | Helpers each `smoke.ps1` dot-sources |
| [`save-responses.ps1`](save-responses.ps1) | Saves responses for the replay jobs' compare steps |
| [`recorder/`](recorder/) | Switches Quelvo's recorder on, probes it, checks what it wrote, and checks its safety settings |

## What the workflow checks

On a GitHub-hosted Windows runner, for each app:

1. restores packages and compiles the solution with MSBuild (this validates the EDMX models);
2. publishes the web project to a folder and compiles every page and view with `aspnet_compiler`;
3. creates the database on LocalDB, serves the site with IIS Express, and runs the app's `smoke.ps1`, which makes
   real HTTP requests and checks the answers.

**Not checked:** `Tidewater.Platform`'s sign-on, role lookup and error reporting call central services that don't
exist here, so the Fleet smoke test runs with `Platform:Enabled=false` (the replay-stubs jobs stand those services
in). Each smoke test covers a handful of requests. Nothing has run on full IIS or full SQL Server.

## Quelvo's recorder

The Fleet job runs Quelvo's recorder inside the app. CI builds `Quelvo.Recorder.Web` from a quelvo checkout and
switches it on in the published site through `Web.config` alone ([`recorder/enable-recorder.ps1`](recorder/enable-recorder.ps1)).
After the smoke test, [`recorder/probe.ps1`](recorder/probe.ps1) sends requests to a CI-only handler,
`QuelvoProbe.ashx`, covering what the app does not: request bodies read in different ways, chunked uploads,
`TransmitFile`, `WriteFile`, flushes and a body over the cap. [`recorder/check-recordings.cs`](recorder/check-recordings.cs)
loads the folder with Quelvo's `RecordingLoader` on .NET 10 and checks it, including that planted secrets never
reach a file (quelvo ADR 0023). [`recorder/safety.ps1`](recorder/safety.ps1) then checks the off file and bad
settings keep the app serving, and measures the recorder's overhead (quelvo ADR 0143, 0144).

The eShop and Bookings jobs record their smoke sessions the same way, without the probe. Each job's scrubbing
allow-list is `record-fields` in [`.github/legacy-apps.yml`](../.github/legacy-apps.yml). Recordings are kept as
workflow artifacts and never committed.

## Running one locally (Windows)

```powershell
./MarloweFleet/pack-platform.ps1          # rebuilds MarloweFleet/.feed/Tidewater.Platform.2.3.0.nupkg, the stand-in private feed (committed)
nuget restore MarloweFleet/Fleet/Marlowe.Fleet.sln -ConfigFile MarloweFleet/nuget.config
msbuild MarloweFleet/Fleet/Marlowe.Fleet.sln
```

`run-smoke.ps1` creates the database and runs the smoke test against a published copy.

## Known gaps in the invented apps

- **No T4 templates.** The classes beside each `.edmx` are written in the shape the EF templates generate, but the
  `.tt` files are not included.
- **No Roslyn compiler package**, so views are limited to C# 5. Many real apps have it.
- **They are small.** The largest controller is 826 lines; real in-house apps often have controllers over 1,000 lines.
- The project files were produced by a script. They follow the old Visual Studio format but have never been opened or
  saved by Visual Studio.
