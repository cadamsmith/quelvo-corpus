// Reads a folder the recorder wrote under IIS Express with Quelvo's RecordingLoader on .NET 10, so net48-written
// files are proved readable, and checks what was recorded for the Fleet app's smoke requests and the probe's.
// Run with the quelvo repository checked out at ./quelvo (as CI does):
//   dotnet run tools/recorder/check-recordings.cs -- C:\temp\recording tools/recorder/QuelvoProbe.txt
// Checks fail the run. Known gaps (quelvo #40) are printed as findings, not failed, until they are decided.
#:project ../../quelvo/src/Quelvo.Replay/Quelvo.Replay.csproj
#:property PublishAot=false

using System.Text;
using System.Text.Json;
using Quelvo.Recording;
using Quelvo.Replay;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: check-recordings.cs <recording folder> <probe file>");
    return 2;
}

var directory = args[0];
var probeFile = File.ReadAllText(args[1]);
var failures = new List<string>();
var checks = 0;

void Check(bool condition, string what)
{
    checks++;
    Console.WriteLine($"{(condition ? "ok  " : "FAIL")} {what}");
    if (!condition)
    {
        failures.Add(what);
    }
}

var leftovers = Directory.GetFiles(directory, "*.tmp");
Check(leftovers.Length == 0, $"no half-written .tmp files ({leftovers.Length})");

var exchanges = RecordingLoader.LoadDirectory(directory);
Console.WriteLine($"Loaded {exchanges.Count} recordings from {directory}:");
foreach (var e in exchanges)
{
    Console.WriteLine($"  {e.Request.Method,-4} {e.Request.PathAndQuery} -> {e.Response.StatusCode}" +
        $" | request {Describe(e.Request.Body, e.Request.BodyBytes, e.Request.BodyTruncated, e.Request.BodyOmitted)}" +
        $" | response {Describe(e.Response.Body, e.Response.BodyBytes, e.Response.BodyTruncated, e.Response.BodyOmitted)}");
}

RecordedExchange? Find(string method, string pathAndQuery) =>
    exchanges.LastOrDefault(e => e.Request.Method == method && e.Request.PathAndQuery == pathAndQuery);

RecordedExchange Require(string method, string pathAndQuery)
{
    var found = Find(method, pathAndQuery);
    Check(found != null, $"{method} {pathAndQuery} was recorded");
    return found ?? new RecordedExchange();
}

bool Complete(RecordedResponse r) =>
    r.Body != null && !r.BodyTruncated && r.BodyOmitted == null && Encoding.UTF8.GetByteCount(r.Body) == r.BodyBytes;

// The Fleet app's smoke requests (MarloweFleet/Fleet/smoke.ps1): MVC 5 Json() responses. "status" is on the
// allow-list, so the work order list's query is recorded as sent.
foreach (var path in new[] { "/Home/DashboardCounts", "/Vehicles/List", "/WorkOrders/List?status=AllOpen", "/WorkOrders/Get/1" })
{
    var e = Require("GET", path);
    Check(e.Response.StatusCode == 200 && Complete(e.Response), $"{path}: status 200 and the whole body ({e.Response.BodyBytes} bytes)");
}

var vehicles = Require("GET", "/Vehicles/List");
Check(vehicles.Response.Body != null && JsonDocument.Parse(vehicles.Response.Body).RootElement.GetProperty("data").GetArrayLength() == 5,
    "/Vehicles/List: the recorded body is the five vehicles");
var counts = Require("GET", "/Home/DashboardCounts");
Check(counts.Response.Headers.TryGetValue("Content-Type", out var countsType) && countsType.StartsWith("application/json", StringComparison.Ordinal),
    "/Home/DashboardCounts: Content-Type is recorded");

// ADR 0019 assumption 2, replaced by the request filter (quelvo ADR 0022): the request body is recorded however the
// app read it, or if it never did.
const string Json = "{\"probe\":\"json body\",\"n\":1}";
var bigJson = "{\"pad\":\"" + new string('x', 256 * 1024) + "\"}";
void RequestBody(string pathAndQuery, string expected, string what)
{
    var e = Require("POST", pathAndQuery);
    Check(e.Request.Body == expected && e.Request.BodyBytes == Encoding.UTF8.GetByteCount(expected) && !e.Request.BodyTruncated,
        $"{what}: the request body is recorded in full");
}

RequestBody("/QuelvoProbe.ashx?mode=echo", Json, "app reads and disposes InputStream");
RequestBody("/QuelvoProbe.ashx?mode=echo&case=chunked", Json, "app reads and disposes InputStream, chunked");
RequestBody("/QuelvoProbe.ashx?mode=echo&case=chunked-large", bigJson, "app reads and disposes InputStream, 256 KiB chunked");
RequestBody("/QuelvoProbe.ashx?mode=read-keep", Json, "app reads InputStream without disposing it");
RequestBody("/QuelvoProbe.ashx?mode=buffered", Json, "app reads GetBufferedInputStream and disposes it");
RequestBody("/QuelvoProbe.ashx?mode=ignore", Json, "app never reads the body");
RequestBody("/QuelvoProbe.ashx?mode=ignore&case=chunked", Json, "app never reads the body, chunked");
RequestBody("/QuelvoProbe.ashx?mode=ignore&case=chunked-large", bigJson, "app never reads the body, 256 KiB chunked");
var echo = Require("POST", "/QuelvoProbe.ashx?mode=echo");
Check(echo.Response.Body == "echo:" + Json, "echo: the response body is recorded");

// ADR 0019 assumption 1: the response filter has every byte before AddOnRequestCompleted.
var flush = Require("GET", "/QuelvoProbe.ashx?mode=flush");
Check(flush.Response.Body == "first|second" && flush.Response.BodyBytes == 12, "flush: both halves of a flushed response are recorded");
var large = Require("GET", "/QuelvoProbe.ashx?mode=large");
Check(large.Response.BodyTruncated && large.Response.BodyBytes == 2 * 1024 * 1024 && large.Response.Body?.Length == 1024 * 1024,
    "large: a 2 MiB body is recorded truncated at 1 MiB with its real length");

// Scrubbing (quelvo ADR 0023). probe.ps1 planted these; none may reach a recording file, in any form.
var planted = new[] { "PROBE-PASSWORD-1", "PROBE-PASSWORD-2", "PROBE-CSRF-1", "PROBE-TOKEN-1", "PROBE-ACCESS-1",
    "PROBE-NOTE-1", "PROBE-NOTE-2", "PROBE-QUERY-1", "PROBE-HEADER-1", "probe-person@example.invalid", "probe-person%40example.invalid" };
var files = Directory.GetFiles(directory, "*.json").Select(File.ReadAllText).ToList();
foreach (var secret in planted)
{
    Check(!files.Any(f => f.Contains(secret, StringComparison.OrdinalIgnoreCase)), $"no recording file contains {secret}");
}

var form = Require("POST", "/QuelvoProbe.ashx?mode=form");
var fields = (form.Request.Body ?? "").Split('&').Select(p => p.Split('=', 2)).ToDictionary(p => p[0], p => p.Length > 1 ? p[1] : "");
Check(fields.Count == 5 && fields.GetValueOrDefault("Quantity") == "2" && fields.GetValueOrDefault("contact") == "%5BREDACTED%3Aemail%5D"
      && new[] { "Notes", "Password", "__RequestVerificationToken" }.All(n => fields.GetValueOrDefault(n) == "%5BREDACTED%5D"),
    $"form post: recorded through the request filter, scrubbed field by field ({form.Request.Body})");
Check(new[] { "form:Notes", "form:Password", "form:__RequestVerificationToken", "pii:email" }.All(form.Request.Redacted.Contains),
    $"form post: redacted names listed ({string.Join(", ", form.Request.Redacted)})");
Check(form.Response.Body == "form:5:2", "form post: the app saw all five fields with the recorder on");

var secrets = Require("POST", "/QuelvoProbe.ashx?mode=ignore&case=secrets");
Check(secrets.Request.Body == "{\"probe\":\"secrets\",\"password\":\"[REDACTED]\",\"apiToken\":\"[REDACTED]\",\"contact\":\"[REDACTED:email]\",\"note\":\"[REDACTED]\"}",
    $"JSON post: allow-listed values kept, the rest and secret names redacted ({secrets.Request.Body})");
Check(new[] { "json:$.password", "json:$.apiToken", "json:$.note", "pii:email" }.All(secrets.Request.Redacted.Contains),
    $"JSON post: redacted names listed ({string.Join(", ", secrets.Request.Redacted)})");

var token = Require("GET", "/QuelvoProbe.ashx?mode=token");
Check(token.Response.Body == "{\"access_token\":\"[REDACTED]\",\"expires_in\":3600,\"user\":\"[REDACTED:email]\"}",
    $"JSON response: the token and the email are redacted, the rest kept ({token.Response.Body})");

var marker = Require("GET", "/QuelvoProbe.ashx?mode=marker&secret=%5BREDACTED%5D");
Check(marker.Request.Redacted.Contains("query:secret"), "query: an unlisted parameter is redacted and listed");
var session = Require("GET", "/QuelvoProbe.ashx?mode=session");
Check(session.SessionKey is { Length: 64 } && session.SessionKey.All(Uri.IsHexDigit), $"session: a keyed hash is recorded ({session.SessionKey})");
Check(marker.SessionKey == session.SessionKey, "session: a later request in the same session gets the same key");
Check(marker.Request.Headers.GetValueOrDefault("Cookie") == "[REDACTED]", "session: the Cookie header is redacted");
Check(marker.Request.Headers.GetValueOrDefault("X-Probe-Depot") == "[REDACTED]"
    && marker.Request.Redacted.Contains("header:X-Probe-Depot", StringComparer.OrdinalIgnoreCase),
    $"headers: a custom input header is redacted and listed ({string.Join(", ", marker.Request.Redacted)})");

// Known gaps: report what is recorded.
Console.WriteLine();
Console.WriteLine("Findings (not checked):");
RequestFinding("bufferless POST, request", Find("POST", "/QuelvoProbe.ashx?mode=bufferless")?.Request, Json);
ResponseFinding("TransmitFile, response", Find("GET", "/QuelvoProbe.ashx?mode=transmit")?.Response, probeFile);
ResponseFinding("WriteFile, response", Find("GET", "/QuelvoProbe.ashx?mode=writefile")?.Response, probeFile);
var headers = Find("GET", "/QuelvoProbe.ashx?mode=headers");
Console.WriteLine($"  repeated header X-Probe: {Quote(headers?.Response.Headers.GetValueOrDefault("X-Probe"))}");
Console.WriteLine($"  two cookies, Set-Cookie: {Quote(headers?.Response.Headers.GetValueOrDefault("Set-Cookie"))}");

Console.WriteLine();
if (failures.Count > 0)
{
    Console.WriteLine($"Recording check FAILED: {failures.Count} of {checks} checks.");
    return 1;
}

Console.WriteLine($"Recording check passed: {checks} checks, {exchanges.Count} recordings.");
return 0;

static string Describe(string? body, long bytes, bool truncated, string? omitted) =>
    omitted != null ? $"omitted ({bytes} bytes: {omitted})"
    : body == null ? "none"
    : $"{bytes} bytes{(truncated ? ", truncated" : "")}";

static string Quote(string? value) => value == null ? "(not recorded)" : $"\"{value}\"";

static void RequestFinding(string what, RecordedRequest? request, string expected) =>
    Console.WriteLine($"  {what}: {Summary(request?.Body, request?.BodyBytes, request?.BodyOmitted, expected, request == null)}");

static void ResponseFinding(string what, RecordedResponse? response, string expected) =>
    Console.WriteLine($"  {what}: {Summary(response?.Body, response?.BodyBytes, response?.BodyOmitted, expected, response == null)}");

static string Summary(string? body, long? bytes, string? omitted, string expected, bool missing) =>
    missing ? "no recording"
    : omitted != null ? $"omitted, {bytes} bytes ({omitted})"
    : body == null ? $"no body recorded ({bytes} bytes)"
    : body == expected ? $"recorded in full ({bytes} bytes)"
    : $"recorded but different from what was sent: {bytes} bytes, {Quote(body.Length > 80 ? body[..80] + "..." : body)}";
