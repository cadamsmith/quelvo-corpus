// Reads what Quelvo's recorder wrote while smoke.ps1 ran against the legacy eShop MVC app under IIS Express, with
// Quelvo's RecordingLoader on .NET 10, and checks it (quelvo issue #2, "Record a real session"). The session is the
// smoke test: catalog pages, Web API 2, a picture, a BinaryFormatter payload, and the anti-forgery-protected create,
// edit and delete forms bound by MVC 5. Run with the quelvo repository checked out at ./quelvo (as CI does):
//   dotnet run eShopModernizing/smoke/mvc/check-recording.cs -- C:\temp\recording
// Checks fail the run. Findings are printed for the issue, not checked.
#:project ../../../quelvo/src/Quelvo.Replay/Quelvo.Replay.csproj
#:property PublishAot=false

using System.Text.Json;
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

RecordedExchange One(string method, string pathPattern, int status, string what)
{
    var found = All(method, pathPattern, status);
    Check(found.Count > 0, $"{what}: {method} {pathPattern} recorded with status {status}");
    return found.LastOrDefault() ?? new RecordedExchange();
}

// Every request the smoke test makes is recorded, with the status the app gave it.
var home = One("GET", "/", 200, "home page");
var page2 = One("GET", @"/Catalog/Index\?pageSize=10&pageIndex=1", 200, "second page, paging parameters allow-listed");
One("GET", "/Catalog/Details/1", 200, "details");
var picture = One("GET", "/items/1/pic", 200, "picture");
One("GET", "/Catalog/Details", 400, "details without an id");
One("GET", "/Catalog/Details/9999", 404, "unknown id");
var brands = One("GET", "/api/brands", 200, "Web API list");
One("GET", "/api/brands/4", 200, "Web API by id");
One("GET", "/api/brands/99", 404, "Web API unknown id");
One("DELETE", "/api/brands/2", 200, "Web API delete");
var files = One("GET", "/api/files", 200, "BinaryFormatter payload");
One("GET", "/api", 404, "dead api route");
One("GET", "/Catalog/Create", 200, "create form");
var created = One("POST", "/Catalog/Create", 302, "create post");
One("POST", "/Catalog/Create", 500, "create post without a token");
One("GET", @"/Catalog/Edit/\d+", 200, "edit form");
var edited = One("POST", @"/Catalog/Edit/\d+", 302, "edit post");
var invalid = One("POST", @"/Catalog/Edit/\d+", 200, "invalid edit post");
One("GET", @"/Catalog/Delete/\d+", 200, "delete form");
var deleted = One("POST", @"/Catalog/Delete/\d+", 302, "delete post");

// Form posts: recorded through the request filter while MVC 5 bound them, scrubbed field by field.
Dictionary<string, string> Fields(RecordedExchange e) =>
    (e.Request.Body ?? "").Split('&', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2))
        .GroupBy(p => Uri.UnescapeDataString(p[0])).ToDictionary(g => g.Key, g => g.Last().Length > 1 ? g.Last()[1] : "");

var create = Fields(created);
Check(create.GetValueOrDefault("Name") == "Smoke+Test+Mug" && create.GetValueOrDefault("Price") == "4.25"
      && create.GetValueOrDefault("CatalogBrandId") == "2" && create.GetValueOrDefault("AvailableStock") == "7",
    $"create post: the allow-listed fields are recorded as sent ({created.Request.Body})");
var edit = Fields(edited);
Check(edit.GetValueOrDefault("Description") == "Edited+by+the+smoke+test" && edit.GetValueOrDefault("Price") == "5.75" && edit.ContainsKey("Id"),
    $"edit post: the allow-listed fields are recorded as sent ({edited.Request.Body})");
Check(Fields(invalid).GetValueOrDefault("Price") == "1.234", "invalid edit post: the rejected value is recorded, so replay can repeat it");

var posts = exchanges.Where(e => e.Request.Method == "POST" && e.Request.PathAndQuery.StartsWith("/Catalog/", StringComparison.Ordinal)).ToList();
foreach (var post in posts)
{
    var fields = Fields(post);
    var token = fields.GetValueOrDefault("__RequestVerificationToken");
    Check(post.Request.Body != null && post.Request.BodyOmitted == null, $"{post.Request.PathAndQuery} ({post.Response.StatusCode}): the form body is recorded");
    Check(token == null || token == "%5BREDACTED%5D", $"{post.Request.PathAndQuery} ({post.Response.StatusCode}): the anti-forgery token is redacted");
    var unlisted = post.Request.Redacted.Where(n => n.StartsWith("form:", StringComparison.Ordinal) && n != "form:__RequestVerificationToken").ToList();
    Check(unlisted.Count == 0, $"{post.Request.PathAndQuery} ({post.Response.StatusCode}): the allow-list covers every other field ({string.Join(", ", unlisted)})");
}

// Credentials never reach a file: cookies and any token value in a request.
Check(exchanges.All(e => !e.Request.Headers.TryGetValue("Cookie", out var c) || c == "[REDACTED]"), "every Cookie header is redacted");
Check(exchanges.All(e => !e.Response.Headers.TryGetValue("Set-Cookie", out var c) || c == "[REDACTED]"), "every Set-Cookie header is redacted");
var rawFiles = Directory.GetFiles(directory, "*.json").Select(File.ReadAllText).ToList();
Check(rawFiles.All(f => !Regex.IsMatch(f, @"__RequestVerificationToken=(?!%5BREDACTED%5D)")), "no recording file holds a posted anti-forgery token");

// Responses: HTML and Web API JSON kept whole, binary bodies omitted with a reason.
Check(home.Response.Body?.Contains("Showing 10 of 12 products") == true, "home page: the HTML response is recorded");
Check(page2.Response.Body?.Contains("Prism White TShirt") == true, "second page: the HTML response is recorded");
Check(brands.Response.Body != null && JsonDocument.Parse(brands.Response.Body).RootElement.GetArrayLength() == 5,
    "Web API list: the JSON response is recorded and holds the five brands");
Check(picture.Response.Body == null && picture.Response.BodyOmitted == "content type is not text" && picture.Response.BodyBytes > 0,
    "picture: omitted as binary, with its length");
// The app sets no content type, so ASP.NET sends the BinaryFormatter bytes as text/html.
Check(files.Response.Body == null && files.Response.BodyOmitted == "binary bytes under a text content type" && files.Response.BodyBytes > 0,
    $"BinaryFormatter payload sent as text/html: omitted as binary, with its length ({files.Response.BodyOmitted})");

// Findings for the issue: what a replay of this recording would work with.
Console.WriteLine();
Console.WriteLine("Findings (not checked):");
Console.WriteLine($"  exchanges: {exchanges.Count}; by status: " +
    string.Join(", ", exchanges.GroupBy(e => e.Response.StatusCode).OrderBy(g => g.Key).Select(g => $"{g.Key} x{g.Count()}")));
Console.WriteLine("  redacted names (count of exchanges): " + string.Join(", ",
    exchanges.SelectMany(e => e.Request.Redacted.Select(n => "request " + n).Concat(e.Response.Redacted.Select(n => "response " + n)))
        .GroupBy(n => n).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => $"{g.Key} ({g.Count()})")));
Console.WriteLine($"  session keys: {exchanges.Where(e => e.SessionKey != null).Select(e => e.SessionKey).Distinct().Count()} distinct, on {exchanges.Count(e => e.SessionKey != null)} exchanges; user keys: {exchanges.Count(e => e.UserKey != null)}");
Console.WriteLine($"  request bodies omitted: {exchanges.Count(e => e.Request.BodyOmitted != null)}; response bodies omitted: " +
    string.Join(", ", exchanges.Where(e => e.Response.BodyOmitted != null).GroupBy(e => e.Response.BodyOmitted).Select(g => $"{g.Key} x{g.Count()}")));
Console.WriteLine($"  recorded HTML responses that carry an anti-forgery hidden field: " +
    exchanges.Count(e => e.Response.Body?.Contains("name=\"__RequestVerificationToken\"") == true));
Console.WriteLine($"  recording size: {rawFiles.Sum(f => (long)f.Length) / 1024} KiB in {rawFiles.Count} files");

Console.WriteLine();
if (failures.Count > 0)
{
    Console.WriteLine($"Recording check FAILED: {failures.Count} of {checks} checks.");
    return 1;
}

Console.WriteLine($"Recording check passed: {checks} checks, {exchanges.Count} recordings.");
return 0;
