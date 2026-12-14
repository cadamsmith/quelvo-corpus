# The one hand step after `quelvo migrate`: Bonobo's OWIN cookie sign-in, as ASP.NET Core cookie authentication
# (quelvo ADR 0238). Bonobo picks its sign-in provider at run time from the AuthenticationProvider setting (Cookies,
# Windows or Federation), and each provider's Configure(IAppBuilder) registers its own OWIN middleware, so no codemod
# moves it (quelvo #61). This adds what CookieAuthenticationProvider.Configure set up, for the Cookies setting this
# copy uses:
#   - the cookie under OWIN's default name, .AspNet.Cookies, so the Set-Cookie headers compare;
#   - LoginPath /Home/LogOn, a 3-day expiry, sliding;
#   - its OnApplyRedirect: no redirect when the request has an AuthNoRedirect header (the 401 stands).
#   ./sign-in-hand-step.ps1 -Program C:\temp\bonobo-migrated\Bonobo.Git.Server\Program.cs
param([Parameter(Mandatory)][string]$Program)
$ErrorActionPreference = "Stop"
$text = Get-Content $Program -Raw
if ($text -match "AddAuthentication\(") { throw "$Program already registers authentication: quelvo may now do this step; drop it." }

$services = @'
// Hand step (quelvo-corpus Bonobo-Git-Server/smoke/sign-in-hand-step.ps1): CookieAuthenticationProvider.Configure's
// OWIN cookie, which no codemod moves.
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".AspNet.Cookies";
        options.LoginPath = "/Home/LogOn";
        options.ExpireTimeSpan = TimeSpan.FromDays(3);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Headers.ContainsKey("AuthNoRedirect"))
            {
                context.Response.StatusCode = 401;
            }
            else
            {
                context.Response.Redirect(context.RedirectUri);
            }

            return Task.CompletedTask;
        };
    });

var app = builder.Build();
'@
foreach ($anchor in "var app = builder.Build();", "app.UseRouting();") {
    if (([regex]::Matches($text, [regex]::Escape($anchor))).Count -ne 1) { throw "Expected one '$anchor' in $Program." }
}
$text = $text.Replace("var app = builder.Build();", $services.Replace("`r`n", "`n").TrimEnd("`n"))
$text = $text.Replace("app.UseRouting();", "app.UseRouting();`napp.UseAuthentication();")
Set-Content $Program $text -NoNewline -Encoding UTF8
Write-Host "Added cookie authentication to $Program."
