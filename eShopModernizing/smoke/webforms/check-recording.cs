// Reads what Quelvo's recorder wrote while smoke.ps1 ran against the legacy eShop Web Forms app under IIS Express, with
// Quelvo's RecordingLoader on .NET 10, and checks it before the replay-webforms job replays it (quelvo ADR 0193). The
// session is the smoke test: catalog pages, the page route, details and bad ids, and the create, edit and delete
// postbacks. Run with the quelvo repository checked out at ./quelvo (as CI does):
//   dotnet run eShopModernizing/smoke/webforms/check-recording.cs -- C:\temp\recording
// Checks fail the run. Findings are printed, not checked.
#:project ../../../quelvo/src/Quelvo.Replay/Quelvo.Replay.csproj
#:property PublishAot=false

using System.Text.RegularExpressions;
using Quelvo.Recording;
using Quelvo.Replay;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: check-recording.cs <recording folder>");
    return 2;
}

var directory = args[0];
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

Check(Directory.GetFiles(directory, "*.tmp").Length == 0, "no half-written .tmp files");
var exchanges = RecordingLoader.LoadDirectory(directory);
Console.WriteLine($"Loaded {exchanges.Count} recordings from {directory}:");
foreach (var e in exchanges)
{
    var body = e.Request.BodyOmitted != null ? $"omitted: {e.Request.BodyOmitted}" : e.Request.Body == null ? "-" : $"{e.Request.BodyBytes} bytes";
    var response = e.Response.BodyOmitted != null ? $"omitted: {e.Response.BodyOmitted}" : e.Response.Body == null ? "-" : $"{e.Response.BodyBytes} bytes";
    Console.WriteLine($"  {e.Request.Method,-6} {e.Request.PathAndQuery} -> {e.Response.StatusCode} | request {body} | response {response}");
}

List<RecordedExchange> All(string method, string pathPattern, int? status = null) =>
    exchanges.Where(e => e.Request.Method == method && Regex.IsMatch(e.Request.PathAndQuery, "^" + pathPattern + "$")
                         && (status == null || e.Response.StatusCode == status)).ToList();

// The first match: the smoke test creates and edits its named product before the nameless one and the edits it refuses.
RecordedExchange One(string method, string pathPattern, int status, string what)
{
    var found = All(method, pathPattern, status);
    Check(found.Count > 0, $"{what}: {method} {pathPattern} recorded with status {status}");
    return found.FirstOrDefault() ?? new RecordedExchange();
}

// Every kind of request the smoke test makes is recorded, with the status the app gave it.
One("GET", "/", 200, "home page");
// Some requests to / are recorded without a body (the run's warm-up requests among them), in an order that varies:
// the home page is the last one with a body.
var home = All("GET", "/", 200).LastOrDefault(e => e.Response.Body != null) ?? new RecordedExchange();
One("GET", "/Default/index/1/size/10", 200, "page route");
One("GET", "/Catalog/Details/1", 200, "details");
One("GET", "/Catalog/Details/9999", 500, "unknown id");
var createForm = One("GET", "/Catalog/Create", 200, "create form");
var created = One("POST", "/Catalog/Create", 302, "create postback");
One("GET", @"/Catalog/Edit/\d+", 200, "edit form");
var edited = One("POST", @"/Catalog/Edit/\d+", 302, "edit postback");
One("POST", @"/Catalog/Edit/\d+", 500, "edit postback the app refuses");
One("GET", @"/Catalog/Delete/\d+", 200, "delete form");
One("POST", @"/Catalog/Delete/\d+", 302, "delete postback");

Dictionary<string, string> Fields(RecordedExchange e) =>
    (e.Request.Body ?? "").Split('&', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2))
        .GroupBy(p => Uri.UnescapeDataString(p[0])).ToDictionary(g => g.Key, g => g.Last().Length > 1 ? g.Last()[1] : "");

// Postbacks: control-tree names, the allow-listed controls kept by their last segment, the page's state redacted.
var create = Fields(created);
Check(create.GetValueOrDefault("ctl00$MainContent$Name") == "Smoke+Test+Mug" && create.GetValueOrDefault("ctl00$MainContent$Price") == "4.25"
      && create.GetValueOrDefault("ctl00$MainContent$Brand") == "2",
    $"create postback: the allow-listed controls are recorded as sent, under control-tree names ({created.Request.Body})");
var edit = Fields(edited);
Check(edit.GetValueOrDefault("ctl00$MainContent$Description") == "Edited+by+the+smoke+test" && edit.GetValueOrDefault("ctl00$MainContent$BrandDropDownList") == "2",
    $"edit postback: the allow-listed controls are recorded as sent ({edited.Request.Body})");

// A submit button without an ID posts under an generated name (ctl00$MainContent$ctl00); its text is all it carries.
static bool IsGeneratedButton(string name) => Regex.IsMatch(name, @"^form:.*\$ctl\d+$");
var postbacks = exchanges.Where(e => e.Request.Method == "POST" && e.Request.PathAndQuery.StartsWith("/Catalog/", StringComparison.Ordinal)).ToList();
foreach (var post in postbacks)
{
    var fields = Fields(post);
    var what = $"{post.Request.PathAndQuery} ({post.Response.StatusCode})";
    Check(post.Request.Body != null && post.Request.BodyOmitted == null, $"{what}: the form body is recorded");
    Check(fields.GetValueOrDefault("__VIEWSTATE") == "%5BREDACTED%5D" && fields.GetValueOrDefault("__EVENTVALIDATION") == "%5BREDACTED%5D",
        $"{what}: ViewState and event validation are redacted (quelvo ADR 0023)");
    var unlisted = post.Request.Redacted.Where(n => n.StartsWith("form:", StringComparison.Ordinal)
        && n is not "form:__VIEWSTATE" and not "form:__EVENTVALIDATION" && !IsGeneratedButton(n)).ToList();
    Check(unlisted.Count == 0, $"{what}: the allow-list covers every other control ({string.Join(", ", unlisted)})");
}

// Credentials never reach a file, and the pages replay reads its fresh fields from are kept whole.
Check(exchanges.All(e => !e.Request.Headers.TryGetValue("Cookie", out var c) || c == "[REDACTED]"), "every Cookie header is redacted");
Check(exchanges.All(e => !e.Response.Headers.TryGetValue("Set-Cookie", out var c) || c == "[REDACTED]"), "every Set-Cookie header is redacted");
Check(home.Response.Body?.Contains("Showing 10 of 12 products") == true, "home page: the HTML response is recorded");
Check(createForm.Response.Body?.Contains("name=\"__VIEWSTATE\"") == true, "create form: the page is recorded with its ViewState field");
Check(postbacks.All(p => p.SessionKey != null), "every postback belongs to a recorded session, so replay keeps its cookies and form page");

Console.WriteLine();
Console.WriteLine("Findings (not checked):");
Console.WriteLine($"  exchanges: {exchanges.Count}; by status: " +
    string.Join(", ", exchanges.GroupBy(e => e.Response.StatusCode).OrderBy(g => g.Key).Select(g => $"{g.Key} x{g.Count()}")));
Console.WriteLine("  redacted request names (count of exchanges): " + string.Join(", ",
    exchanges.SelectMany(e => e.Request.Redacted).GroupBy(n => n).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => $"{g.Key} ({g.Count()})")));
Console.WriteLine($"  session keys: {exchanges.Where(e => e.SessionKey != null).Select(e => e.SessionKey).Distinct().Count()} distinct, on {exchanges.Count(e => e.SessionKey != null)} exchanges");

Console.WriteLine();
if (failures.Count > 0)
{
    Console.WriteLine($"Recording check FAILED: {failures.Count} of {checks} checks.");
    return 1;
}

Console.WriteLine($"Recording check passed: {checks} checks, {exchanges.Count} recordings.");
return 0;
