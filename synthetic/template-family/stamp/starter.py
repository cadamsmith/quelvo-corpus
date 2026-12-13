"""The skeleton every Fenwick app got from the starter template, before anyone changed it."""

from web import views_web_config


def starter_files(app):
    ns = app.web_ns
    f = {}
    f["Global.asax"] = '<%%@ Application Codebehind="Global.asax.cs" Inherits="%s.MvcApplication" Language="C#" %%>\n' % ns

    usings = ["System", "System.Collections.Generic", "System.Linq", "System.Web", "System.Web.Mvc"]
    if app.bundling:
        usings.append("System.Web.Optimization")
    usings.append("System.Web.Routing")
    start = ["        protected void Application_Start()", "        {"]
    if app.areas:
        start.append("            AreaRegistration.RegisterAllAreas();")
    start += ["            AutofacConfig.Register();", "            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);",
              "            RouteConfig.RegisterRoutes(RouteTable.Routes);"]
    if app.bundling:
        start.append("            BundleConfig.RegisterBundles(BundleTable.Bundles);")
    start.append("        }")
    f["Global.asax.cs"] = "\n".join(
        ["using %s;" % u for u in usings] + ["", "namespace %s" % ns, "{",
         "    public class MvcApplication : System.Web.HttpApplication", "    {"] + start +
        ["", "        protected void Session_Start()", "        {",
         "            // The layout shows this name; set once per session so views need not look the user up.",
         '            Session["DisplayName"] = User != null && User.Identity.IsAuthenticated ? User.Identity.Name : "Guest";',
         "        }", "    }", "}", ""])

    route_defaults = '                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }'
    route = ["            routes.MapRoute(", '                name: "Default",', '                url: "{controller}/{action}/{id}",']
    if app.areas:
        route += [route_defaults + ",", '                namespaces: new[] { "%s.Controllers" }' % ns, "            );"]
    else:
        route += [route_defaults, "            );"]
    f["App_Start/RouteConfig.cs"] = "\n".join(
        ["using System;", "using System.Collections.Generic;", "using System.Linq;", "using System.Web;", "using System.Web.Mvc;",
         "using System.Web.Routing;", "", "namespace %s" % ns, "{", "    public class RouteConfig", "    {",
         "        public static void RegisterRoutes(RouteCollection routes)", "        {",
         '            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");', ""] + route + ["        }", "    }", "}", ""])

    f["App_Start/FilterConfig.cs"] = "\n".join(
        ["using System.Web;", "using System.Web.Mvc;", "", "namespace %s" % ns, "{", "    public class FilterConfig", "    {",
         "        public static void RegisterGlobalFilters(GlobalFilterCollection filters)", "        {",
         "            filters.Add(new HandleErrorAttribute());", "        }", "    }", "}", ""])

    reg = ["            builder.RegisterType<%s>().AsSelf().InstancePerRequest();" % m.container for m in app.models]
    reg += ["            " + r for r in app.registrations]
    f["App_Start/AutofacConfig.cs"] = "\n".join(
        ["using System.Web.Mvc;", "using Autofac;", "using Autofac.Integration.Mvc;"] +
        ["using %s;" % u for u in sorted(set([m.namespace for m in app.models] + app.autofac_usings))] +
        ["", "namespace %s" % ns, "{", "    public static class AutofacConfig", "    {", "        public static void Register()",
         "        {", "            var builder = new ContainerBuilder();", "",
         "            builder.RegisterControllers(typeof(MvcApplication).Assembly);",
         "            builder.RegisterModelBinders(typeof(MvcApplication).Assembly);",
         "            builder.RegisterModelBinderProvider();", "            builder.RegisterFilterProvider();", ""] + reg +
        ["", "            var container = builder.Build();",
         "            DependencyResolver.SetResolver(new AutofacDependencyResolver(container));", "        }", "    }", "}", ""])

    if app.bundling:
        f["App_Start/BundleConfig.cs"] = bundle_config(app)

    settings = ["        public static string %s" % name + " { get { return Get(\"%s:%s\", \"%s\"); } }" % (app.prefix, key, default)
                for name, key, default in app.typed_settings]
    f["Infrastructure/AppSettings.cs"] = "\n".join(
        ["using System.Configuration;", "", "namespace %s.Infrastructure" % ns, "{",
         "    /// <summary>Typed access to the appSettings in Web.config. Part of the Fenwick starter.</summary>",
         "    public static class AppSettings", "    {"] + settings +
        ["", "        public static int PageSize", "        {", "            get",
         "            {", "                int value;",
         '                return int.TryParse(Get("%s:PageSize", "25"), out value) ? value : 25;' % app.prefix,
         "            }", "        }", "", "        private static string Get(string key, string fallback)", "        {",
         "            var value = ConfigurationManager.AppSettings[key];",
         "            return string.IsNullOrEmpty(value) ? fallback : value;", "        }", "    }", "}", ""])

    f["Infrastructure/ExportFiles.cs"] = "\n".join(
        ["using System;", "using System.IO;", "using System.Text;", "using System.Web;", "",
         "namespace %s.Infrastructure" % ns, "{",
         "    /// <summary>Writes CSV exports under the configured export folder. Part of the Fenwick starter.</summary>",
         "    public static class ExportFiles", "    {", "        public static string Write(string prefix, string csv)",
         "        {", "            var folder = HttpContext.Current.Server.MapPath(AppSettings.ExportFolder);",
         "            Directory.CreateDirectory(folder);",
         '            var path = Path.Combine(folder, prefix + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv");',
         "            File.WriteAllText(path, csv, Encoding.UTF8);", "            return path;", "        }", "",
         "        public static string Quote(object value)", "        {",
         '            var text = value == null ? "" : Convert.ToString(value);',
         '            return "\\"" + text.Replace("\\"", "\\"\\"") + "\\"";', "        }", "    }", "}", ""])

    f["Views/_ViewStart.cshtml"] = '@{\n    Layout = "~/Views/Shared/_Layout.cshtml";\n}\n'
    f["Views/Web.config"] = views_web_config(app)
    f["Views/Shared/_Layout.cshtml"] = layout(app)
    login = ['<ul class="nav navbar-nav navbar-right">',
             '    <li class="navbar-text">Signed in as @HttpContext.Current.Session["DisplayName"]</li>']
    if app.platform:
        login.append('    <li>@PlatformLayout.SignOutLink("Sign out")</li>')
    login.append("</ul>")
    f["Views/Shared/_LoginPartial.cshtml"] = "\n".join(login) + "\n"
    f["Views/Shared/_Footer.cshtml"] = "\n".join([
        "<footer>",
        "    <p>&copy; @DateTime.Now.Year - Fenwick %s &middot; @AppSettings.Environment</p>" % app.product.replace("Fenwick ", ""),
        "</footer>", ""])
    f["Views/Shared/Error.cshtml"] = "\n".join([
        "@model System.Web.Mvc.HandleErrorInfo", "", "@{", '    ViewBag.Title = "Error";', "}", "",
        '<h1 class="text-danger">Error.</h1>', '<h2 class="text-danger">An error occurred while processing your request.</h2>', ""])
    f["Content/Site.css"] = "\n".join([
        "body {", "    padding-top: 50px;", "    padding-bottom: 20px;", "}", "", "/* Set padding to keep content from hitting the edges */",
        ".body-content {", "    padding-left: 15px;", "    padding-right: 15px;", "}", "", "/* Override the default bootstrap behavior where horizontal description lists ",
        "   will truncate terms that are too long to fit in the left column ", "*/", ".dl-horizontal dt {",
        "    white-space: normal;", "}", "", "/* Set width on the form input elements since they're 100% wide by default */",
        "input,", "select,", "textarea {", "    max-width: 280px;", "}", ""])
    if app.library:
        f.update(library_files(app.library))
    for area in app.areas:
        f["Areas/%s/%sAreaRegistration.cs" % (area, area)] = "\n".join(
            ["using System.Web.Mvc;", "", "namespace %s.Areas.%s" % (ns, area), "{",
             "    public class %sAreaRegistration : AreaRegistration" % area, "    {",
             "        public override string AreaName", "        {", "            get", "            {",
             '                return "%s";' % area, "            }", "        }", "",
             "        public override void RegisterArea(AreaRegistrationContext context)", "        {",
             "            context.MapRoute(", '                "%s_default",' % area, '                "%s/{controller}/{action}/{id}",' % area,
             '                new { action = "Index", id = UrlParameter.Optional }', "            );", "        }", "    }", "}", ""])
        f["Areas/%s/Views/Web.config" % area] = views_web_config(app)
        f["Areas/%s/Views/_ViewStart.cshtml" % area] = '@{\n    Layout = "~/Views/Shared/_Layout.cshtml";\n}\n'
    return f


def library_files(library):
    """
    Stand-ins for the files the jQuery, jQuery.Validation, Microsoft.jQuery.Unobtrusive.Validation, Modernizr and
    bootstrap NuGet packages copied into the starter's Scripts and Content folders: the real file names, so the
    bundles' {version}, wildcard, ignore and .min rules meet what they met in the starter, but invented content.
    """
    jquery, modernizr = library["jquery"], library["modernizr"]

    def stub(name, what):
        return "/* Stand-in for %s (%s package). Invented for this corpus: it holds no library code. */\n" % (name, what)

    f = {}
    for name in ["jquery-%s.js" % jquery, "jquery-%s.min.js" % jquery, "jquery-%s.intellisense.js" % jquery]:
        f["Scripts/" + name] = stub(name, "jQuery")
    f["Scripts/jquery-%s.min.map" % jquery] = '{"version":3,"file":"jquery-%s.min.js","sources":[],"names":[],"mappings":""}\n' % jquery
    for name in ["jquery.validate.js", "jquery.validate.min.js", "jquery.validate-vsdoc.js"]:
        f["Scripts/" + name] = stub(name, "jQuery.Validation")
    for name in ["jquery.validate.unobtrusive.js", "jquery.validate.unobtrusive.min.js"]:
        f["Scripts/" + name] = stub(name, "Microsoft.jQuery.Unobtrusive.Validation")
    f["Scripts/modernizr-%s.js" % modernizr] = stub("modernizr-%s.js" % modernizr, "Modernizr")
    for name in ["bootstrap.js", "bootstrap.min.js"]:
        f["Scripts/" + name] = stub(name, "bootstrap")
    for name in ["bootstrap.css", "bootstrap.min.css"]:
        f["Content/" + name] = stub(name, "bootstrap")
    return f


def bundle_config(app):
    w = ["using System.Web;", "using System.Web.Optimization;", "", "namespace %s" % app.web_ns, "{",
         "    public class BundleConfig", "    {",
         "        // For more information on bundling, visit https://go.microsoft.com/fwlink/?LinkId=301862",
         "        public static void RegisterBundles(BundleCollection bundles)", "        {"]
    if app.bundling == "cdn":
        w += ["            bundles.UseCdn = true;", "",
              '            var jquery = new ScriptBundle("~/bundles/jquery", "https://ajax.aspnetcdn.com/ajax/jQuery/jquery-3.3.1.min.js")',
              '                .Include("~/Scripts/jquery-{version}.js");',
              '            jquery.CdnFallbackExpression = "window.jQuery";', "            bundles.Add(jquery);", ""]
    else:
        w += ['            bundles.Add(new ScriptBundle("~/bundles/jquery").Include(',
              '                        "~/Scripts/jquery-{version}.js"));', ""]
    w += ['            bundles.Add(new ScriptBundle("~/bundles/jqueryval").Include(',
          '                        "~/Scripts/jquery.validate*"));', "",
          "            // Use the development version of Modernizr to develop with and learn from. Then, when you're",
          "            // ready for production, use the build tool at https://modernizr.com to pick only the tests you need.",
          '            bundles.Add(new ScriptBundle("~/bundles/modernizr").Include(',
          '                        "~/Scripts/modernizr-*"));', "",
          '            bundles.Add(new ScriptBundle("~/bundles/bootstrap").Include(',
          '                      "~/Scripts/bootstrap.js"));', ""]
    if app.bundling == "cdn":
        w += ["            // Pages scripts depend on site.js, so the order is kept as listed.",
              '            var site = new ScriptBundle("~/bundles/site").Include(',
              '                      "~/Scripts/app/site.js",', '                      "~/Scripts/app/forms.js",',
              '                      "~/Scripts/app/reports.js");', "            site.Orderer = new AsIsBundleOrderer();",
              "            bundles.Add(site);", ""]
    w += ['            bundles.Add(new StyleBundle("~/Content/css").Include(',
          '                      "~/Content/bootstrap.css",', '                      "~/Content/Site.css"));']
    if app.bundling == "cdn":
        w += ["", "#if !DEBUG", "            BundleTable.EnableOptimizations = true;", "#endif"]
    w += ["        }"]
    if app.bundling == "cdn":
        w += ["", "        private class AsIsBundleOrderer : IBundleOrderer", "        {",
              "            public System.Collections.Generic.IEnumerable<BundleFile> OrderFiles(BundleContext context, "
              "System.Collections.Generic.IEnumerable<BundleFile> files)", "            {", "                return files;",
              "            }", "        }"]
    w += ["    }", "}", ""]
    return "\n".join(w)


def layout(app):
    title = app.product
    head = ["<!DOCTYPE html>", "<html>", "<head>", '    <meta charset="utf-8" />',
            '    <meta name="viewport" content="width=device-width, initial-scale=1.0">',
            "    <title>@ViewBag.Title - %s</title>" % title]
    if app.bundling:
        head += ['    @Styles.Render("~/Content/css")', '    @Scripts.Render("~/bundles/modernizr")']
    else:
        head += ['    <link href="~/Content/bootstrap.min.css?v=@AssetVersion.Value" rel="stylesheet" />',
                 '    <link href="~/Content/Site.css?v=@AssetVersion.Value" rel="stylesheet" />',
                 '    <script src="~/Scripts/modernizr-2.8.3.js"></script>']
    head += ["</head>", "<body>"]
    if app.platform:
        head += ["    @PlatformLayout.Header()"]
    nav = []
    for text, action, controller, area in app.nav:
        nav.append('                    <li>@Html.ActionLink("%s", "%s", "%s", new { area = "%s" }, null)</li>'
                   % (text, action, controller, area))
    body = ['    <div class="navbar navbar-inverse navbar-fixed-top">', '        <div class="container">',
            '            <div class="navbar-header">',
            '                <button type="button" class="navbar-toggle" data-toggle="collapse" data-target=".navbar-collapse">',
            '                    <span class="icon-bar"></span>', '                    <span class="icon-bar"></span>',
            '                    <span class="icon-bar"></span>', "                </button>",
            '                @Html.ActionLink("%s", "Index", "Home", new { area = "" }, new { @class = "navbar-brand" })' % title,
            "            </div>", '            <div class="navbar-collapse collapse">', '                <ul class="nav navbar-nav">']
    body += nav
    body += ["                </ul>", '                @Html.Partial("_LoginPartial")', "            </div>", "        </div>",
             "    </div>", '    <div class="container body-content">', "        @RenderBody()", "        <hr />",
             '        @{ Html.RenderPartial("_Footer"); }', "    </div>", ""]
    if app.bundling:
        body += ['    @Scripts.Render("~/bundles/jquery")', '    @Scripts.Render("~/bundles/bootstrap")']
        if app.bundling == "cdn":
            body += ['    @Scripts.Render("~/bundles/site")']
    else:
        body += ['    <script src="~/Scripts/jquery-3.4.1.min.js"></script>',
                 '    <script src="~/Scripts/bootstrap.min.js?v=@AssetVersion.Value"></script>',
                 '    <script src="~/Scripts/app/site.js?v=@AssetVersion.Value"></script>']
    if app.platform:
        body += ["    @PlatformLayout.Footer()"]
    body += ['    @RenderSection("scripts", required: false)', "</body>", "</html>", ""]
    return "\n".join(head + body)
