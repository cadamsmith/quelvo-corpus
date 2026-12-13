using System.Data.Entity;
using System.Globalization;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using eShopLegacyMVC;
using eShopLegacyMVC.Controllers;
using eShopLegacyMVC.Models;
using eShopLegacyMVC.Models.Infrastructure;
using eShopLegacyMVC.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Replaces Global.asax, App_Start/*.cs and the runtime parts of Web.config.
var builder = WebApplication.CreateBuilder(args);

// Was <appSettings> in Web.config.
var useMockData = builder.Configuration.GetValue<bool>("UseMockData");

// Was RegisterContainer() in Global.asax: Autofac stays, through its ASP.NET Core integration.
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container =>
    container.RegisterModule(new ApplicationModule(useMockData)));

builder.Services
    // Web API 2 honoured the browser's Accept header (XML for most browsers); MVC Core ignores it unless told.
    .AddControllersWithViews(options => options.RespectBrowserAcceptHeader = true)
    // Web API 2 wrote PascalCase JSON and could answer in XML when asked to.
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null)
    .AddXmlDataContractSerializerFormatters()
    // MVC 5 wrote data-val-number on integer inputs too; Core only on decimals and floats (MIGRATION-LOG entry 27).
    .AddViewOptions(options => options.ClientModelValidatorProviders.Add(new IntegerClientValidatorProvider()));

// Was <sessionState mode="InProc" /> and MVC 5's anti-forgery defaults.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => options.Cookie.Name = "ASP.NET_SessionId");
builder.Services.AddAntiforgery(options => options.Cookie.Name = "__RequestVerificationToken");
// MVC 5 sent X-Frame-Options with every page that rendered a token; Core only with a new cookie (MIGRATION-LOG entry 26).
builder.Services.AddAntiforgeryFrameOptionsOnEveryToken();

// Was App_Start/BundleConfig.cs: the same bundle URLs, built from the same files.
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
app.Use(MvcApplication.BeginRequest);

// Was <globalization culture="en-US" uiCulture="en-US" />: fixed, whatever the browser asks for.
var enUs = new CultureInfo("en-US");
app.UseRequestLocalization(options =>
{
    options.DefaultRequestCulture = new RequestCulture(enUs);
    options.SupportedCultures = [enUs];
    options.SupportedUICultures = [enUs];
    options.RequestCultureProviders.Clear();
});

// Was FilterConfig's HandleErrorAttribute (Views/Shared/Error.cshtml) and the yellow screen for local requests.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler(ErrorController.Path);
}

// Was IIS's httpErrors and ASP.NET's 404 page: an MVC 400 or 404 without a body got an HTML error page. Kestrel sends
// none, so a user saw a blank page (MIGRATION-LOG entry 24). The Web API controllers opt out: Web API 2 told IIS to
// leave its responses alone.
app.UseStatusCodePagesWithReExecute(ErrorController.Path + "/{0}");

app.UseWebOptimizer();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.Use(MvcApplication.SessionStart);

// Was RouteConfig and WebApiConfig. The Web API controllers carry their routes as attributes.
app.MapControllers();
app.MapControllerRoute(name: "Default", pattern: "{controller=Catalog}/{action=Index}/{id?}");

app.Run();
