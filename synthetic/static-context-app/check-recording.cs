// Reads what Quelvo's recorder wrote while smoke.ps1 ran against the static-context app under IIS Express, and checks
// what sign-in replay (quelvo ADR 0038) relies on: the login POST is recorded with its user name and password
// redacted, the seed password is in no file, and every request made while signed in carries the user key of the seed
// account under this run's hash key. Run with the quelvo repository checked out at ./quelvo (as CI does):
//   $env:QUELVO_HASH_KEY = "..."; dotnet run synthetic/static-context-app/check-recording.cs -- C:\temp\recording
// Checks fail the run.
#:project ../../quelvo/src/Quelvo.Replay/Quelvo.Replay.csproj
#:property PublishAot=false

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Quelvo.Recording;
using Quelvo.Replay;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: check-recording.cs <recording folder>");
    return 2;
}

var directory = args[0];
var hashKey = Environment.GetEnvironmentVariable("QUELVO_HASH_KEY");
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
// The seed account's password, as smoke.ps1 sends it. It must not be in any recorded file.
Check(
    Directory.GetFiles(directory, "*.json").All(f => !File.ReadAllText(f).Contains("pinecrest-local", StringComparison.Ordinal)),
    "the seed password is in no recorded file");

var exchanges = RecordingLoader.LoadDirectory(directory);
Console.WriteLine($"Loaded {exchanges.Count} recordings from {directory}:");
foreach (var e in exchanges)
{
    Console.WriteLine($"  {e.Request.Method,-6} {e.Request.PathAndQuery} -> {e.Response.StatusCode} | session {Short(e.SessionKey)} | user {Short(e.UserKey)}");
}

static string Short(string? key) => key is null ? "-" : key[..8];

var logins = exchanges.Where(e => e.Request.Method == "POST" && e.Request.PathAndQuery.StartsWith("/Account/Login", StringComparison.OrdinalIgnoreCase)).ToList();
Check(logins.Count == 1, "one login POST is recorded");
var login = logins.FirstOrDefault() ?? new RecordedExchange();
Check(login.Response.StatusCode == 302, $"the login POST redirected (status {login.Response.StatusCode})");
Check(login.UserKey is null, "the login POST itself was made signed out");
var body = login.Request.Body ?? "";
Check(Regex.IsMatch(body, @"(^|&)Password=%5BREDACTED%5D(&|$)"), "the password is redacted in the login body");
Check(Regex.IsMatch(body, @"(^|&)UserName=%5BREDACTED%5D(&|$)"), "the user name is redacted too (not allow-listed)");
Check(login.Request.Redacted.Contains("form:Password") && login.Request.Redacted.Contains("form:UserName"), "both are listed as redacted");
Check(login.Request.Headers.ContainsKey("Cookie"), "the login POST was sent with cookies");

var after = exchanges.SkipWhile(e => !ReferenceEquals(e, login)).Skip(1)
    .Where(e => e.SessionKey == login.SessionKey && !e.Request.PathAndQuery.StartsWith("/quelvo-recording-marker", StringComparison.Ordinal))
    .ToList();
var calendar = after.FirstOrDefault(e => e.Request.PathAndQuery == "/calendar/2030-03-06");
Check(calendar is { Response.StatusCode: 200 }, "the calendar page after the login is recorded with 200");
Check(calendar?.UserKey is not null, "and with a user key");
var signedIn = after.Where(e => e.UserKey is not null).ToList();
Check(signedIn.Count >= 5 && signedIn.Select(e => e.UserKey).Distinct().Count() == 1, $"{signedIn.Count} requests after the login carry one user key");

if (hashKey is { Length: >= 16 })
{
    // The recorder's user key (quelvo ADR 0023), computed here so this check does not depend on a newer quelvo.
    var expected = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(hashKey), Encoding.UTF8.GetBytes("frontdesk")));
    Check(calendar?.UserKey == expected, "the user key is the seed account's under QUELVO_HASH_KEY");
}
else
{
    Check(false, "QUELVO_HASH_KEY is set to the recorder's hash key");
}

Check(exchanges.Where(e => e.Request.PathAndQuery == "/Home/Ping").All(e => e.UserKey is null), "the anonymous ping has no user key");
Check(login.Request.BodyOmitted is null && !login.Request.BodyTruncated, "the login body is recorded in full, so replay can send it");

Console.WriteLine(failures.Count == 0 ? $"All {checks} checks passed." : $"{failures.Count} of {checks} checks failed.");
return failures.Count == 0 ? 0 : 1;
