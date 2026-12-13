using System.Data.Entity;
using System.Globalization;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using eShopLegacyWebForms;
using eShopLegacyWebForms.Models;
using eShopLegacyWebForms.Models.Infrastructure;
using eShopLegacyWebForms.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Replaces Global.asax, App_Start/RouteConfig.cs and the runtime parts of Web.config.
var builder = WebApplication.CreateBuilder(args);

// Was <appSettings> in Web.config.
var useMockData = builder.Configuration.GetValue<bool>("UseMockData");

// Was ConfigureContainer() in Global.asax: Autofac stays, through its ASP.NET Core integration. Pages took their
// ICatalogService by property injection (Autofac's PropertyInjectionModule); page models take it in the constructor.
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container =>
    container.RegisterModule(new ApplicationModule(useMockData)));

builder.Services.AddRazorPages(options =>
{
    // Was RouteConfig.RegisterRoutes (MapPageRoute). Each page's own route is in its @page directive.
    options.Conventions.AddPageRoute("/Default", "");
    options.Conventions.AddPageRoute("/Default", "Default/index/{index}/size/{size}");

    // Legacy also answered every page at its physical .aspx path. About and Contact never had a route, so they
    // answer only there (their @page directives say so).
    options.Conventions.AddPageRoute("/Default", "Default.aspx");
    options.Conventions.AddPageRoute("/Catalog/Create", "Catalog/Create.aspx");
    options.Conventions.AddPageRoute("/Catalog/Edit", "Catalog/Edit.aspx");
    options.Conventions.AddPageRoute("/Catalog/Details", "Catalog/Details.aspx");
    options.Conventions.AddPageRoute("/Catalog/Delete", "Catalog/Delete.aspx");

    // A bad anti-forgery token is a 500, as a tampered postback was (see ValidateAntiForgeryTokenOrThrowAttribute).
    options.Conventions.ConfigureFilter(new IgnoreAntiforgeryTokenAttribute());
    options.Conventions.ConfigureFilter(new ValidateAntiForgeryTokenOrThrowAttribute());
});

// Was <sessionState mode="InProc" />.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => options.Cookie.Name = "ASP.NET_SessionId");

// Was App_Start/BundleConfig.cs: the bundle URLs the pages use, built from the same files.
builder.Services.AddWebOptimizer(BundleConfig.RegisterBundles);

// Was the ApplicationInsights.config and its HTTP modules. Without a connection string it sends nothing, as legacy did without a key.
builder.Services.AddApplicationInsightsTelemetry();

var app = builder.Build();

// Was ConfigDataBase() in Global.asax.
if (!useMockData)
{
    Database.SetInitializer<CatalogDBContext>(app.Services.GetRequiredService<CatalogDBInitializer>());
}

// Was Application_BeginRequest: it ran for every request, static files included, so it goes first.
app.Use(Global.BeginRequest);

// Was <globalization culture="en-US" uiCulture="en-US" />: fixed, whatever the browser asks for.
var enUs = new CultureInfo("en-US");
app.UseRequestLocalization(options =>
{
    options.DefaultRequestCulture = new RequestCulture(enUs);
    options.SupportedCultures = [enUs];
    options.SupportedUICultures = [enUs];
    options.RequestCultureProviders.Clear();
});

// Was ASP.NET's default error handling (no <customErrors> in Web.config): see LegacyErrorPage.
app.UseExceptionHandler(new ExceptionHandlerOptions { ExceptionHandler = LegacyErrorPage.Write });

app.UseWebOptimizer();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.Use(Global.SessionStart);

app.MapRazorPages();

app.Run();
