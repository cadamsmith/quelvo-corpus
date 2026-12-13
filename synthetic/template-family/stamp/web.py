"""The Fenwick MVC 5 starter: what every app stamped from it shares, plus Visual Studio's MVC 5 scaffolding.

`starter_files` is the skeleton that came from the template. `scaffold` writes what Visual Studio's "MVC 5
Controller with views, using Entity Framework" item produces for one entity. `project`, `solution` and the config
writers turn an App (variants.py) into files on disk.
"""

import uuid

from edmx import STRING, associations, camel, nav_name

# --- packages -----------------------------------------------------------------------------------------------

# (assembly name, path inside the package) for each package a project references.
PACKAGE_ASSEMBLIES = {
    "Antlr": [("Antlr3.Runtime", r"lib\Antlr3.Runtime.dll")],
    "Autofac": [("Autofac", r"lib\{autofac_lib}\Autofac.dll")],
    "Autofac.Mvc5": [("Autofac.Integration.Mvc", r"lib\net45\Autofac.Integration.Mvc.dll")],
    "elmah.corelibrary": [("Elmah", r"lib\Elmah.dll")],
    "EntityFramework": [("EntityFramework", r"lib\net45\EntityFramework.dll"),
                        ("EntityFramework.SqlServer", r"lib\net45\EntityFramework.SqlServer.dll")],
    "Microsoft.AspNet.Mvc": [("System.Web.Mvc", r"lib\net45\System.Web.Mvc.dll")],
    "Microsoft.AspNet.Razor": [("System.Web.Razor", r"lib\net45\System.Web.Razor.dll")],
    "Microsoft.AspNet.Web.Optimization": [("System.Web.Optimization", r"lib\net40\System.Web.Optimization.dll")],
    "Microsoft.AspNet.WebPages": [("System.Web.Helpers", r"lib\net45\System.Web.Helpers.dll"),
                                  ("System.Web.WebPages", r"lib\net45\System.Web.WebPages.dll"),
                                  ("System.Web.WebPages.Deployment", r"lib\net45\System.Web.WebPages.Deployment.dll"),
                                  ("System.Web.WebPages.Razor", r"lib\net45\System.Web.WebPages.Razor.dll")],
    "Microsoft.Web.Infrastructure": [("Microsoft.Web.Infrastructure", r"lib\net40\Microsoft.Web.Infrastructure.dll")],
    "Newtonsoft.Json": [("Newtonsoft.Json", r"lib\net45\Newtonsoft.Json.dll")],
    "Tidewater.Platform": [("Tidewater.Platform", r"lib\net48\Tidewater.Platform.dll")],
    "WebGrease": [("WebGrease", r"lib\WebGrease.dll")],
}

FRAMEWORK_REFERENCES = ["Microsoft.CSharp", "System", "System.ComponentModel.DataAnnotations", "System.Configuration",
                        "System.Core", "System.Data", "System.Drawing", "System.Net.Http", "System.Runtime.Serialization",
                        "System.Security", "System.Web", "System.Web.Abstractions", "System.Web.Extensions",
                        "System.Web.Routing", "System.Xml", "System.Xml.Linq"]

LIBRARY_REFERENCES = ["System", "System.ComponentModel.DataAnnotations", "System.Configuration", "System.Core",
                      "System.Data", "System.Runtime.Serialization", "System.Security", "System.Xml", "System.Xml.Linq"]


def guid(name):
    return str(uuid.uuid5(uuid.NAMESPACE_URL, "quelvo-corpus/template-family/" + name)).upper()


def tfm_short(tfm):
    return "net" + tfm.replace(".", "")


# --- scaffolding ----------------------------------------------------------------------------------------------

class Scaffold:
    """One entity's controller and five views, as Visual Studio's MVC 5 scaffolder writes them."""

    def __init__(self, model, entity, controller=None, area=None, inject=False, extra=None, usings=()):
        self.model = model
        self.extra = extra  # actions the team added to the scaffolded controller
        self.usings = list(usings)
        self.entity = model.entity(entity)
        self.controller = controller or self.entity.set_name
        self.area = area
        self.inject = inject  # constructor-injected context instead of `new`: changed by hand after scaffolding


def scalar_props(e):
    return [p for p in e.props if not p.identity]


def fk_for(e, prop_name):
    return next((fk for fk in e.fks if fk.prop == prop_name), None)


def scaffold(app, s):
    """{path: text} for one scaffolded controller and its views."""
    e, m = s.entity, s.model
    ns = app.web_ns + (".Areas.%s.Controllers" % s.area if s.area else ".Controllers")
    var = camel(e.name)
    lam = e.name[0].lower()
    key = e.key.name
    assocs = [(p, fk) for name, p, d, fk, opt in associations(m) if d is e]
    bind = ",".join(p.name for p in e.props)

    def select_lists(selected):
        out = []
        for principal, fk in assocs:
            sel = (", %s.%s" % (var, fk.prop)) if selected else ""
            out.append('            ViewBag.%s = new SelectList(db.%s, "%s", "%s"%s);'
                       % (fk.prop, principal.set_name, principal.key.name, principal.display, sel))
        return out

    route = "%s/%s" % (s.area, s.controller) if s.area else s.controller
    c = ["using System;", "using System.Collections.Generic;", "using System.Data;", "using System.Data.Entity;",
         "using System.Linq;", "using System.Net;", "using System.Web;", "using System.Web.Mvc;",
         "using %s;" % m.namespace] + ["using %s;" % u for u in s.usings] + ["", "namespace %s" % ns, "{",
         "    public class %sController : Controller" % s.controller, "    {"]
    if s.inject:
        c += ["        private readonly %s db;" % m.container, "",
              "        public %sController(%s db)" % (s.controller, m.container), "        {",
              "            this.db = db;", "        }", ""]
    else:
        c += ["        private %s db = new %s();" % (m.container, m.container), ""]
    c += ["        // GET: %s" % route, "        public ActionResult Index()", "        {"]
    if assocs:
        inc = "".join(".Include(%s => %s.%s)" % (lam, lam, nav_name(fk)) for _, fk in assocs)
        c += ["            var %s = db.%s%s;" % (camel(e.set_name), e.set_name, inc),
              "            return View(%s.ToList());" % camel(e.set_name)]
    else:
        c += ["            return View(db.%s.ToList());" % e.set_name]
    c += ["        }", ""]
    find = ["            if (id == null)", "            {",
            "                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);", "            }",
            "            %s %s = db.%s.Find(id);" % (e.name, var, e.set_name),
            "            if (%s == null)" % var, "            {", "                return HttpNotFound();", "            }"]
    c += ["        // GET: %s/Details/5" % route, "        public ActionResult Details(int? id)", "        {"] + find
    c += ["            return View(%s);" % var, "        }", ""]
    c += ["        // GET: %s/Create" % route, "        public ActionResult Create()", "        {"]
    c += select_lists(False)
    c += ["            return View();", "        }", ""]
    overpost = ["        // To protect from overposting attacks, enable the specific properties you want to bind to, for ",
                "        // more details see https://go.microsoft.com/fwlink/?LinkId=317598."]
    c += ["        // POST: %s/Create" % route] + overpost
    c += ["        [HttpPost]", "        [ValidateAntiForgeryToken]",
          '        public ActionResult Create([Bind(Include = "%s")] %s %s)' % (bind, e.name, var), "        {",
          "            if (ModelState.IsValid)", "            {", "                db.%s.Add(%s);" % (e.set_name, var),
          "                db.SaveChanges();", '                return RedirectToAction("Index");', "            }", ""]
    c += select_lists(True)
    c += ["            return View(%s);" % var, "        }", ""]
    c += ["        // GET: %s/Edit/5" % route, "        public ActionResult Edit(int? id)", "        {"] + find
    c += select_lists(True)
    c += ["            return View(%s);" % var, "        }", ""]
    c += ["        // POST: %s/Edit/5" % route] + overpost
    c += ["        [HttpPost]", "        [ValidateAntiForgeryToken]",
          '        public ActionResult Edit([Bind(Include = "%s")] %s %s)' % (bind, e.name, var), "        {",
          "            if (ModelState.IsValid)", "            {",
          "                db.Entry(%s).State = EntityState.Modified;" % var, "                db.SaveChanges();",
          '                return RedirectToAction("Index");', "            }"]
    c += select_lists(True)
    c += ["            return View(%s);" % var, "        }", ""]
    c += ["        // GET: %s/Delete/5" % route, "        public ActionResult Delete(int? id)", "        {"] + find
    c += ["            return View(%s);" % var, "        }", ""]
    c += ["        // POST: %s/Delete/5" % route, '        [HttpPost, ActionName("Delete")]', "        [ValidateAntiForgeryToken]",
          "        public ActionResult DeleteConfirmed(int id)", "        {",
          "            %s %s = db.%s.Find(id);" % (e.name, var, e.set_name),
          "            db.%s.Remove(%s);" % (e.set_name, var), "            db.SaveChanges();",
          '            return RedirectToAction("Index");', "        }"]
    if s.extra:
        c += [""] + s.extra.rstrip("\n").split("\n")
    if not s.inject:
        c += ["", "        protected override void Dispose(bool disposing)", "        {", "            if (disposing)",
              "            {", "                db.Dispose();", "            }", "            base.Dispose(disposing);", "        }"]
    c += ["    }", "}", ""]

    base = ("Areas/%s/" % s.area if s.area else "") + "Views/%s/" % s.controller
    cpath = ("Areas/%s/Controllers/" % s.area if s.area else "Controllers/") + "%sController.cs" % s.controller
    files = {cpath: "\n".join(c)}
    files.update(scaffold_views(app, s, base))
    return files


def scaffold_views(app, s, base):
    e, m = s.entity, s.model
    full = "%s.%s" % (m.namespace, e.name)
    props = scalar_props(e)
    principals = {fk.prop: m.entity(fk.principal) for fk in e.fks}

    def disp(p, prefix):
        if p.name in principals:
            return "%s.%s.%s" % (prefix, nav_name(fk_for(e, p.name)), principals[p.name].display)
        return "%s.%s" % (prefix, p.name)

    files = {}
    # Index
    v = ["@model IEnumerable<%s>" % full, "", "@{", '    ViewBag.Title = "Index";', "}", "", "<h2>Index</h2>", "",
         "<p>", '    @Html.ActionLink("Create New", "Create")', "</p>", '<table class="table">', "    <tr>"]
    for p in props:
        v += ["        <th>", "            @Html.DisplayNameFor(model => %s)" % disp(p, "model"), "        </th>"]
    v += ["        <th></th>", "    </tr>", "", "@foreach (var item in Model) {", "    <tr>"]
    for p in props:
        v += ["        <td>", "            @Html.DisplayFor(modelItem => %s)" % disp(p, "item"), "        </td>"]
    k = e.key.name
    v += ["        <td>",
          '            @Html.ActionLink("Edit", "Edit", new { id=item.%s }) |' % k,
          '            @Html.ActionLink("Details", "Details", new { id=item.%s }) |' % k,
          '            @Html.ActionLink("Delete", "Delete", new { id=item.%s })' % k,
          "        </td>", "    </tr>", "}", "", "</table>", ""]
    files[base + "Index.cshtml"] = "\n".join(v)

    def dl():
        out = ["<div>", "    <h4>%s</h4>" % e.name, "    <hr />", '    <dl class="dl-horizontal">']
        for p in props:
            out += ["        <dt>", "            @Html.DisplayNameFor(model => %s)" % disp(p, "model"), "        </dt>", "",
                    "        <dd>", "            @Html.DisplayFor(model => %s)" % disp(p, "model"), "        </dd>", ""]
        out += ["    </dl>"]
        return out

    # Details
    v = ["@model %s" % full, "", "@{", '    ViewBag.Title = "Details";', "}", "", "<h2>Details</h2>", ""] + dl()
    v += ["</div>", "<p>", '    @Html.ActionLink("Edit", "Edit", new { id = Model.%s }) |' % k,
          '    @Html.ActionLink("Back to List", "Index")', "</p>", ""]
    files[base + "Details.cshtml"] = "\n".join(v)

    def form(title, button, edit):
        out = ["@model %s" % full, "", "@{", '    ViewBag.Title = "%s";' % title, "}", "", "<h2>%s</h2>" % title, "", ""]
        out += ["@using (Html.BeginForm())", "{", "    @Html.AntiForgeryToken()", "    ", '    <div class="form-horizontal">',
                "        <h4>%s</h4>" % e.name, "        <hr />",
                '        @Html.ValidationSummary(true, "", new { @class = "text-danger" })']
        if edit:
            out.append("        @Html.HiddenFor(model => model.%s)" % k)
        out.append("")
        for p in props:
            out += ['        <div class="form-group">']
            if p.name in principals:
                out += ['            @Html.LabelFor(model => model.%s, "%s", htmlAttributes: new { @class = "control-label col-md-2" })'
                        % (p.name, p.name),
                        '            <div class="col-md-10">',
                        '                @Html.DropDownList("%s", null, htmlAttributes: new { @class = "form-control" })' % p.name,
                        '                @Html.ValidationMessageFor(model => model.%s, "", new { @class = "text-danger" })' % p.name,
                        "            </div>"]
            elif p.sql == "bit":
                out += ['            @Html.LabelFor(model => model.%s, htmlAttributes: new { @class = "control-label col-md-2" })' % p.name,
                        '            <div class="col-md-10">', '                <div class="checkbox">',
                        "                    @Html.EditorFor(model => model.%s)" % p.name,
                        '                    @Html.ValidationMessageFor(model => model.%s, "", new { @class = "text-danger" })' % p.name,
                        "                </div>", "            </div>"]
            else:
                out += ['            @Html.LabelFor(model => model.%s, htmlAttributes: new { @class = "control-label col-md-2" })' % p.name,
                        '            <div class="col-md-10">',
                        '                @Html.EditorFor(model => model.%s, new { htmlAttributes = new { @class = "form-control" } })' % p.name,
                        '                @Html.ValidationMessageFor(model => model.%s, "", new { @class = "text-danger" })' % p.name,
                        "            </div>"]
            out += ["        </div>", ""]
        out += ['        <div class="form-group">', '            <div class="col-md-offset-2 col-md-10">',
                '                <input type="submit" value="%s" class="btn btn-default" />' % button,
                "            </div>", "        </div>", "    </div>", "}", "", "<div>",
                '    @Html.ActionLink("Back to List", "Index")', "</div>", "", "@section Scripts {"]
        out += ["    " + l for l in app.validation_scripts()]
        out += ["}", ""]
        return "\n".join(out)

    files[base + "Create.cshtml"] = form("Create", "Create", False)
    files[base + "Edit.cshtml"] = form("Edit", "Save", True)

    v = ["@model %s" % full, "", "@{", '    ViewBag.Title = "Delete";', "}", "", "<h2>Delete</h2>", "",
         "<h3>Are you sure you want to delete this?</h3>"] + dl()
    v += ["", "    @using (Html.BeginForm()) {", "        @Html.AntiForgeryToken()", "",
          '        <div class="form-actions no-color">',
          '            <input type="submit" value="Delete" class="btn btn-default" /> |',
          '            @Html.ActionLink("Back to List", "Index")', "        </div>", "    }", "</div>", ""]
    files[base + "Delete.cshtml"] = "\n".join(v)
    return files


# --- config files ---------------------------------------------------------------------------------------------

def connection_string(model, server, extra=""):
    meta = "|".join("res://*/%s%s.%s" % (model.resource_prefix, model.name, x) for x in ("csdl", "ssdl", "msl"))
    return ("metadata=%s;provider=System.Data.SqlClient;provider connection string=&quot;data source=%s;"
            "initial catalog=%s;integrated security=True;MultipleActiveResultSets=True;App=EntityFramework&quot;%s"
            % (meta, server, model.database, extra))


def redirects(app):
    out = []

    def add(name, token, old, new):
        out.append((name, token, old, new))

    v = app.versions
    if "Newtonsoft.Json" in app.packages:
        major = app.packages["Newtonsoft.Json"].split(".")[0]
        add("Newtonsoft.Json", "30ad4fe6b2a6aeed", "0.0.0.0-%s.0.0.0" % major, "%s.0.0.0" % major)
    if app.bundling:
        add("WebGrease", "31bf3856ad364e35", "0.0.0.0-1.6.5135.21930", "1.6.5135.21930")
        add("Antlr3.Runtime", "eb42632606e9261f", "0.0.0.0-3.5.0.2", "3.5.0.2")
    autofac = v["autofac_assembly"]
    add("Autofac", "17863af14b0044da", "0.0.0.0-%s" % autofac, autofac)
    add("System.Web.Helpers", "31bf3856ad364e35", "1.0.0.0-3.0.0.0", "3.0.0.0")
    add("System.Web.WebPages", "31bf3856ad364e35", "1.0.0.0-3.0.0.0", "3.0.0.0")
    add("System.Web.Mvc", "31bf3856ad364e35", "1.0.0.0-%s.0" % app.packages["Microsoft.AspNet.Mvc"],
        "%s.0" % app.packages["Microsoft.AspNet.Mvc"])
    w = ['  <runtime>', '    <assemblyBinding xmlns="urn:schemas-microsoft-com:asm.v1">']
    for name, token, old, new in out:
        w += ['      <dependentAssembly>',
              '        <assemblyIdentity name="%s" publicKeyToken="%s" culture="neutral" />' % (name, token),
              '        <bindingRedirect oldVersion="%s" newVersion="%s" />' % (old, new),
              '      </dependentAssembly>']
    w += ['    </assemblyBinding>', '  </runtime>']
    return w


def web_config(app):
    p = app.prefix
    w = ['<?xml version="1.0" encoding="utf-8"?>', '<!--',
         '  For more information on how to configure your ASP.NET application, please visit',
         '  https://go.microsoft.com/fwlink/?LinkId=301880', '  -->', '<configuration>', '  <configSections>',
         '    <!-- For more information on Entity Framework configuration, visit http://go.microsoft.com/fwlink/?LinkID=237468 -->',
         '    <section name="entityFramework" type="System.Data.Entity.Internal.ConfigFile.EntityFrameworkSection, EntityFramework, '
         'Version=6.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" requirePermission="false" />',
         '    <sectionGroup name="elmah">',
         '      <section name="security" requirePermission="false" type="Elmah.SecuritySectionHandler, Elmah" />',
         '      <section name="errorLog" requirePermission="false" type="Elmah.ErrorLogSectionHandler, Elmah" />',
         '      <section name="errorMail" requirePermission="false" type="Elmah.ErrorMailSectionHandler, Elmah" />',
         '      <section name="errorFilter" requirePermission="false" type="Elmah.ErrorFilterSectionHandler, Elmah" />',
         '    </sectionGroup>', '  </configSections>', '  <connectionStrings>']
    for m in app.models:
        w.append('    <add name="%s" connectionString="%s" providerName="System.Data.EntityClient" />'
                 % (m.container, connection_string(m, "(localdb)\\MSSQLLocalDB")))
    w += ['  </connectionStrings>', '  <appSettings>', '    <add key="webpages:Version" value="3.0.0.0" />',
          '    <add key="webpages:Enabled" value="false" />', '    <add key="ClientValidationEnabled" value="true" />',
          '    <add key="UnobtrusiveJavaScriptEnabled" value="true" />']
    for key, value in app.settings:
        w.append('    <add key="%s:%s" value="%s" />' % (p, key, value) if not key.startswith("!") else
                 '    <add key="%s" value="%s" />' % (key[1:], value))
    if app.platform:
        w += ['    <add key="Platform:Enabled" value="true" />',
              '    <add key="Platform:ApplicationCode" value="%s" />' % app.platform,
              '    <add key="Platform:SignOnUrl" value="http://localhost:9101/signon" />',
              '    <add key="Platform:RolesServiceUrl" value="http://localhost:9101/roles" />',
              '    <add key="Platform:LayoutServiceUrl" value="http://localhost:9101/layout" />',
              '    <add key="Platform:ErrorServiceUrl" value="http://localhost:9101/errorlog" />',
              '    <add key="Platform:RoleCacheMinutes" value="15" />']
    w += ['  </appSettings>', '  <system.web>',
          '    <compilation debug="true" targetFramework="%s" />' % app.tfm,
          '    <httpRuntime targetFramework="%s" maxRequestLength="10240" />' % app.tfm,
          '    <authentication mode="Forms">',
          '      <forms loginUrl="~/" timeout="480" slidingExpiration="true" />', '    </authentication>',
          '    <sessionState mode="InProc" timeout="60" />', '    <customErrors mode="RemoteOnly" />',
          '    <globalization culture="en-GB" uiCulture="en-GB" />', '    <httpModules>',
          '      <add name="ErrorLog" type="Elmah.ErrorLogModule, Elmah" />',
          '      <add name="ErrorMail" type="Elmah.ErrorMailModule, Elmah" />',
          '      <add name="ErrorFilter" type="Elmah.ErrorFilterModule, Elmah" />', '    </httpModules>',
          '  </system.web>', '  <system.webServer>', '    <validation validateIntegratedModeConfiguration="false" />',
          '    <modules>']
    if app.platform:
        w.append('      <add name="TidewaterPlatform" type="Tidewater.Platform.PlatformModule, Tidewater.Platform" preCondition="managedHandler" />')
    w += ['      <add name="ErrorLog" type="Elmah.ErrorLogModule, Elmah" preCondition="managedHandler" />',
          '      <add name="ErrorMail" type="Elmah.ErrorMailModule, Elmah" preCondition="managedHandler" />',
          '      <add name="ErrorFilter" type="Elmah.ErrorFilterModule, Elmah" preCondition="managedHandler" />',
          '    </modules>', '    <handlers>', '      <remove name="ExtensionlessUrlHandler-Integrated-4.0" />',
          '      <remove name="OPTIONSVerbHandler" />', '      <remove name="TRACEVerbHandler" />',
          '      <add name="ExtensionlessUrlHandler-Integrated-4.0" path="*." verb="*" type="System.Web.Handlers.TransferRequestHandler" '
          'preCondition="integratedMode,runtimeVersionv4.0" />', '    </handlers>', '  </system.webServer>',
          '  <system.net>', '    <mailSettings>',
          '      <smtp deliveryMethod="Network" from="%s-noreply@fenwick.example">' % app.short,
          '        <network host="localhost" port="25" />', '      </smtp>', '    </mailSettings>', '  </system.net>',
          '  <elmah>', '    <security allowRemoteAccess="false" />',
          '    <errorLog type="Elmah.XmlFileErrorLog, Elmah" logPath="~/App_Data/elmah" />',
          '    <errorMail from="%s-noreply@fenwick.example" to="apps-support@fenwick.example" subject="%s error" async="true" />'
          % (app.short, app.product), '    <errorFilter>', '      <test>',
          '        <equal binding="HttpStatusCode" value="404" type="Int32" />', '      </test>', '    </errorFilter>',
          '  </elmah>', '  <location path="elmah.axd" inheritInChildApplications="false">', '    <system.web>',
          '      <httpHandlers>', '        <add verb="POST,GET,HEAD" path="elmah.axd" type="Elmah.ErrorLogPageFactory, Elmah" />',
          '      </httpHandlers>', '      <authorization>', '        <allow roles="%s.Admin" />' % p,
          '        <deny users="*" />', '      </authorization>', '    </system.web>', '    <system.webServer>',
          '      <handlers>',
          '        <add name="ELMAH" verb="POST,GET,HEAD" path="elmah.axd" type="Elmah.ErrorLogPageFactory, Elmah" preCondition="integratedMode" />',
          '      </handlers>', '    </system.webServer>', '  </location>']
    w += redirects(app)
    w += ['  <entityFramework>',
          '    <defaultConnectionFactory type="System.Data.Entity.Infrastructure.LocalDbConnectionFactory, EntityFramework">',
          '      <parameters>', '        <parameter value="mssqllocaldb" />', '      </parameters>',
          '    </defaultConnectionFactory>', '    <providers>',
          '      <provider invariantName="System.Data.SqlClient" type="System.Data.Entity.SqlServer.SqlProviderServices, EntityFramework.SqlServer" />',
          '    </providers>', '  </entityFramework>', '</configuration>']
    return "\n".join(w) + "\n"


def transform(app, env):
    if env == "Debug":
        return "\n".join([
            '<?xml version="1.0" encoding="utf-8"?>', '',
            '<!-- For more information on using web.config transformation visit https://go.microsoft.com/fwlink/?LinkId=125889 -->', '',
            '<configuration xmlns:xdt="http://schemas.microsoft.com/XML-Document-Transform">',
            '  <!--', '    In the example below, the "SetAttributes" transform will change the value of',
            '    "connectionString" to use "ReleaseSQLServer" only when the "Match" locator',
            '    finds an attribute "name" that has a value of "MyDB".', '',
            '    <connectionStrings>', '      <add name="MyDB"',
            '        connectionString="Data Source=ReleaseSQLServer;Initial Catalog=MyReleaseDB;Integrated Security=True"',
            '        xdt:Transform="SetAttributes" xdt:Locator="Match(name)"/>', '    </connectionStrings>', '  -->',
            '  <system.web>', '  </system.web>', '</configuration>', ''])
    if env == "Release":
        return "\n".join([
            '<?xml version="1.0" encoding="utf-8"?>', '',
            '<!-- For more information on using web.config transformation visit https://go.microsoft.com/fwlink/?LinkId=125889 -->', '',
            '<configuration xmlns:xdt="http://schemas.microsoft.com/XML-Document-Transform">',
            '  <system.web>', '    <compilation xdt:Transform="RemoveAttributes(debug)" />', '  </system.web>',
            '</configuration>', ''])
    server = app.servers[env]
    w = ['<?xml version="1.0" encoding="utf-8"?>',
         '<!-- Applied on top of Web.config when the project is published with the %s configuration. -->' % env,
         '<configuration xmlns:xdt="http://schemas.microsoft.com/XML-Document-Transform">', '  <connectionStrings>']
    for m in app.models:
        w.append('    <add name="%s" connectionString="%s" xdt:Transform="SetAttributes" xdt:Locator="Match(name)" />'
                 % (m.container, connection_string(m, server)))
    w += ['  </connectionStrings>', '  <appSettings>',
          '    <add key="%s:Environment" value="%s" xdt:Transform="SetAttributes" xdt:Locator="Match(key)" />' % (app.prefix, env)]
    if app.platform and env in ("Production", "UAT", "Staging"):
        host = "platform.tidewater.example" if env == "Production" else "platform-%s.tidewater.example" % env.lower()
        for k in ("SignOnUrl", "RolesServiceUrl", "LayoutServiceUrl", "ErrorServiceUrl"):
            path = {"SignOnUrl": "signon", "RolesServiceUrl": "roles", "LayoutServiceUrl": "layout", "ErrorServiceUrl": "errorlog"}[k]
            w.append('    <add key="Platform:%s" value="https://%s/%s" xdt:Transform="SetAttributes" xdt:Locator="Match(key)" />'
                     % (k, host, path))
    w += ['  </appSettings>', '  <system.web>']
    if env != "Dev":
        w.append('    <compilation xdt:Transform="RemoveAttributes(debug)" />')
    if env == "Production":
        w.append('    <customErrors mode="On" xdt:Transform="SetAttributes" />')
    w += ['  </system.web>']
    if env in ("Production", "UAT", "Staging", "Test"):
        w += ['  <system.net>', '    <mailSettings>', '      <smtp>',
              '        <network host="smtp.fenwick.example" xdt:Transform="SetAttributes" />', '      </smtp>',
              '    </mailSettings>', '  </system.net>']
    w += ['</configuration>', '']
    return "\n".join(w)


def views_web_config(app):
    mvc = app.packages["Microsoft.AspNet.Mvc"]
    ns = ["System.Web.Mvc", "System.Web.Mvc.Ajax", "System.Web.Mvc.Html"]
    if app.bundling:
        ns.append("System.Web.Optimization")
    ns += ["System.Web.Routing", app.web_ns, app.web_ns + ".Infrastructure"]
    if app.platform:
        ns.append("Tidewater.Platform")
    w = ['<?xml version="1.0"?>', '', '<configuration>', '  <configSections>',
         '    <sectionGroup name="system.web.webPages.razor" type="System.Web.WebPages.Razor.Configuration.RazorWebSectionGroup, '
         'System.Web.WebPages.Razor, Version=3.0.0.0, Culture=neutral, PublicKeyToken=31BF3856AD364E35">',
         '      <section name="host" type="System.Web.WebPages.Razor.Configuration.HostSection, System.Web.WebPages.Razor, '
         'Version=3.0.0.0, Culture=neutral, PublicKeyToken=31BF3856AD364E35" requirePermission="false" />',
         '      <section name="pages" type="System.Web.WebPages.Razor.Configuration.RazorPagesSection, System.Web.WebPages.Razor, '
         'Version=3.0.0.0, Culture=neutral, PublicKeyToken=31BF3856AD364E35" requirePermission="false" />',
         '    </sectionGroup>', '  </configSections>', '', '  <system.web.webPages.razor>',
         '    <host factoryType="System.Web.Mvc.MvcWebRazorHostFactory, System.Web.Mvc, Version=%s.0, Culture=neutral, '
         'PublicKeyToken=31BF3856AD364E35" />' % mvc, '    <pages pageBaseType="System.Web.Mvc.WebViewPage">',
         '      <namespaces>']
    w += ['        <add namespace="%s" />' % n for n in ns]
    w += ['      </namespaces>', '    </pages>', '  </system.web.webPages.razor>', '', '  <appSettings>',
          '    <add key="webpages:Enabled" value="false" />', '  </appSettings>', '', '  <system.webServer>',
          '    <handlers>', '      <remove name="BlockViewHandler"/>',
          '      <add name="BlockViewHandler" path="*" verb="*" preCondition="integratedMode" type="System.Web.HttpNotFoundHandler" />',
          '    </handlers>', '  </system.webServer>', '', '  <system.web>', '    <compilation>', '      <assemblies>',
          '        <add assembly="System.Web.Mvc, Version=%s.0, Culture=neutral, PublicKeyToken=31BF3856AD364E35" />' % mvc,
          '      </assemblies>', '    </compilation>', '  </system.web>', '</configuration>', '']
    return "\n".join(w)


def packages_config(packages, tfm):
    w = ['<?xml version="1.0" encoding="utf-8"?>', '<packages>']
    for pid in sorted(packages, key=str.lower):
        w.append('  <package id="%s" version="%s" targetFramework="%s" />' % (pid, packages[pid], tfm_short(tfm)))
    w.append('</packages>')
    return "\r\n".join(w) + "\r\n"


def assembly_info(name, description, version, company="Fenwick"):
    return "\n".join([
        "using System.Reflection;", "using System.Runtime.CompilerServices;", "using System.Runtime.InteropServices;", "",
        "// General Information about an assembly is controlled through the following",
        "// set of attributes. Change these attribute values to modify the information",
        "// associated with an assembly.",
        '[assembly: AssemblyTitle("%s")]' % name, '[assembly: AssemblyDescription("%s")]' % description,
        '[assembly: AssemblyConfiguration("")]', '[assembly: AssemblyCompany("%s")]' % company,
        '[assembly: AssemblyProduct("%s")]' % name,
        '[assembly: AssemblyCopyright("Synthetic sample. Invented for the quelvo-corpus repository.")]',
        '[assembly: AssemblyTrademark("")]', '[assembly: AssemblyCulture("")]', "",
        "// Setting ComVisible to false makes the types in this assembly not visible",
        "// to COM components.  If you need to access a type in this assembly from",
        "// COM, set the ComVisible attribute to true on that type.", "[assembly: ComVisible(false)]", "",
        "// The following GUID is for the ID of the typelib if this project is exposed to COM",
        '[assembly: Guid("%s")]' % guid(name + "/typelib").lower(), "",
        '[assembly: AssemblyVersion("%s")]' % version, '[assembly: AssemblyFileVersion("%s")]' % version, ""])


# --- project files ---------------------------------------------------------------------------------------------

def project(name, files, references, packages, app, web, project_refs=(), generated=()):
    """An old-style csproj that lists every file, as Visual Studio keeps it."""
    tools = app.tools_version
    w = ['<?xml version="1.0" encoding="utf-8"?>',
         '<Project ToolsVersion="%s" DefaultTargets="Build" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">' % tools]
    w += ['  <Import Project="$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props" '
          'Condition="Exists(\'$(MSBuildExtensionsPath)\\$(MSBuildToolsVersion)\\Microsoft.Common.props\')" />',
          '  <PropertyGroup>', "    <Configuration Condition=\" '$(Configuration)' == '' \">Debug</Configuration>",
          "    <Platform Condition=\" '$(Platform)' == '' \">AnyCPU</Platform>",
          '    <ProductVersion />', '    <SchemaVersion>2.0</SchemaVersion>',
          '    <ProjectGuid>{%s}</ProjectGuid>' % guid(name)]
    if web:
        w.append('    <ProjectTypeGuids>{349c5851-65df-11da-9384-00065b846f21};{fae04ec0-301f-11d3-bf4b-00c04f79efbc}</ProjectTypeGuids>')
    w += ['    <OutputType>Library</OutputType>', '    <AppDesignerFolder>Properties</AppDesignerFolder>',
          '    <RootNamespace>%s</RootNamespace>' % name, '    <AssemblyName>%s</AssemblyName>' % name,
          '    <TargetFrameworkVersion>v%s</TargetFrameworkVersion>' % app.tfm]
    if web:
        w += ['    <MvcBuildViews>false</MvcBuildViews>', '    <UseIISExpress>true</UseIISExpress>',
              '    <Use64BitIISExpress />', '    <IISExpressSSLPort />', '    <IISExpressAnonymousAuthentication />',
              '    <IISExpressWindowsAuthentication />', '    <IISExpressUseClassicPipelineMode />',
              '    <UseGlobalApplicationHostFile />']
    w += ['    <FileAlignment>512</FileAlignment>', '    <NuGetPackageImportStamp>', '    </NuGetPackageImportStamp>',
          '  </PropertyGroup>',
          "  <PropertyGroup Condition=\" '$(Configuration)|$(Platform)' == 'Debug|AnyCPU' \">",
          '    <DebugSymbols>true</DebugSymbols>', '    <DebugType>full</DebugType>', '    <Optimize>false</Optimize>',
          '    <OutputPath>bin\\%s</OutputPath>' % ("" if web else "Debug\\"),
          '    <DefineConstants>DEBUG;TRACE</DefineConstants>', '    <ErrorReport>prompt</ErrorReport>',
          '    <WarningLevel>4</WarningLevel>', '  </PropertyGroup>',
          "  <PropertyGroup Condition=\" '$(Configuration)|$(Platform)' == 'Release|AnyCPU' \">",
          '    <DebugType>pdbonly</DebugType>', '    <Optimize>true</Optimize>',
          '    <OutputPath>bin\\%s</OutputPath>' % ("" if web else "Release\\"),
          '    <DefineConstants>TRACE</DefineConstants>', '    <ErrorReport>prompt</ErrorReport>',
          '    <WarningLevel>4</WarningLevel>', '  </PropertyGroup>']
    for env in app.transforms:
        if web and env not in ("Debug", "Release"):
            w += ["  <PropertyGroup Condition=\" '$(Configuration)|$(Platform)' == '%s|AnyCPU' \">" % env,
                  '    <DebugType>pdbonly</DebugType>', '    <Optimize>true</Optimize>', '    <OutputPath>bin\\</OutputPath>',
                  '    <DefineConstants>TRACE</DefineConstants>', '    <ErrorReport>prompt</ErrorReport>',
                  '    <WarningLevel>4</WarningLevel>', '  </PropertyGroup>']
    w.append('  <ItemGroup>')
    for r in references:
        w.append('    <Reference Include="%s" />' % r)
    for pid in sorted(packages, key=str.lower):
        for asm, path in PACKAGE_ASSEMBLIES.get(pid, []):
            path = path.format(autofac_lib=app.versions["autofac_lib"])
            w += ['    <Reference Include="%s">' % asm,
                  '      <HintPath>..\\..\\packages\\%s.%s\\%s</HintPath>' % (pid, packages[pid], path),
                  '      <Private>True</Private>' if web else '', '    </Reference>']
    w = [l for l in w if l != '']
    w.append('  </ItemGroup>')

    compile_, content, none, deploy = [], [], [], []
    for path in sorted(files, key=lambda p: p.lower()):
        win = path.replace("/", "\\")
        if path.endswith(".edmx"):
            deploy.append(win)
        elif path.endswith(".cs"):
            compile_.append(win)
        elif path in ("packages.config",) or (path.startswith("Web.") and path.endswith(".config") and path != "Web.config") \
                or path.endswith(".edmx.diagram"):
            none.append(win)
        elif path == "App.config" and not web:
            none.append(win)
        else:
            content.append(win)
    w.append('  <ItemGroup>')
    for c in compile_:
        if c == "Global.asax.cs":
            w += ['    <Compile Include="Global.asax.cs">', '      <DependentUpon>Global.asax</DependentUpon>', '    </Compile>']
        elif c.replace("\\", "/") in generated:
            edmx_name = generated[c.replace("\\", "/")]
            w += ['    <Compile Include="%s">' % c, '      <AutoGen>True</AutoGen>', '      <DesignTime>True</DesignTime>',
                  '      <DependentUpon>%s</DependentUpon>' % edmx_name, '    </Compile>']
        else:
            w.append('    <Compile Include="%s" />' % c)
    w.append('  </ItemGroup>')
    if deploy:
        w.append('  <ItemGroup>')
        for d in deploy:
            w += ['    <EntityDeploy Include="%s">' % d, '      <Generator>EntityModelCodeGenerator</Generator>',
                  '      <LastGenOutput>%s.Designer.cs</LastGenOutput>' % d.split("\\")[-1][:-5], '    </EntityDeploy>']
        w.append('  </ItemGroup>')
    if content:
        w.append('  <ItemGroup>')
        for c in content:
            w.append('    <Content Include="%s" />' % c)
        w.append('  </ItemGroup>')
    if none:
        w.append('  <ItemGroup>')
        for n in none:
            if n.startswith("Web.") and n != "packages.config":
                w += ['    <None Include="%s">' % n, '      <DependentUpon>Web.config</DependentUpon>', '    </None>']
            else:
                w.append('    <None Include="%s" />' % n)
        w.append('  </ItemGroup>')
    if project_refs:
        w.append('  <ItemGroup>')
        for ref_name, ref_path in project_refs:
            w += ['    <ProjectReference Include="%s">' % ref_path, '      <Project>{%s}</Project>' % guid(ref_name).lower(),
                  '      <Name>%s</Name>' % ref_name, '    </ProjectReference>']
        w.append('  </ItemGroup>')
    if web:
        w += ['  <ItemGroup>', '    <Folder Include="App_Data\\" />', '  </ItemGroup>', '  <PropertyGroup>',
              "    <VisualStudioVersion Condition=\"'$(VisualStudioVersion)' == ''\">10.0</VisualStudioVersion>",
              "    <VSToolsPath Condition=\"'$(VSToolsPath)' == ''\">$(MSBuildExtensionsPath32)\\Microsoft\\VisualStudio\\v$(VisualStudioVersion)</VSToolsPath>",
              '  </PropertyGroup>', '  <Import Project="$(MSBuildBinPath)\\Microsoft.CSharp.targets" />',
              "  <Import Project=\"$(VSToolsPath)\\WebApplications\\Microsoft.WebApplication.targets\" Condition=\"'$(VSToolsPath)' != ''\" />",
              '  <Import Project="$(MSBuildExtensionsPath32)\\Microsoft\\VisualStudio\\v10.0\\WebApplications\\Microsoft.WebApplication.targets" Condition="false" />',
              '  <Target Name="MvcBuildViews" AfterTargets="AfterBuild" Condition="\'$(MvcBuildViews)\'==\'true\'">',
              '    <AspNetCompiler VirtualPath="temp" PhysicalPath="$(WebProjectOutputDir)" />', '  </Target>',
              '  <ProjectExtensions>', '    <VisualStudio>',
              '      <FlavorProperties GUID="{349c5851-65df-11da-9384-00065b846f21}">', '        <WebProjectProperties>',
              '          <UseIIS>True</UseIIS>', '          <AutoAssignPort>True</AutoAssignPort>',
              '          <DevelopmentServerPort>%d</DevelopmentServerPort>' % app.port,
              '          <DevelopmentServerVPath>/</DevelopmentServerVPath>',
              '          <IISUrl>http://localhost:%d/</IISUrl>' % app.port,
              '          <NTLMAuthentication>False</NTLMAuthentication>', '          <UseCustomServer>False</UseCustomServer>',
              '          <CustomServerUrl>', '          </CustomServerUrl>',
              '          <SaveServerSettingsInUserFile>False</SaveServerSettingsInUserFile>', '        </WebProjectProperties>',
              '      </FlavorProperties>', '    </VisualStudio>', '  </ProjectExtensions>']
    else:
        w.append('  <Import Project="$(MSBuildToolsPath)\\Microsoft.CSharp.targets" />')
    w += ['</Project>', '']
    return "\r\n".join(w)


def solution(app, projects):
    vs = {"14.0": ("Visual Studio 14", "14.0.25420.1"), "15.0": ("Visual Studio 15", "15.0.28307.1500")}
    label, version = vs[app.tools_version]
    w = ["", "Microsoft Visual Studio Solution File, Format Version 12.00", "# " + label,
         "VisualStudioVersion = " + version, "MinimumVisualStudioVersion = 10.0.40219.1"]
    for name, path in projects:
        w += ['Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "%s", "%s", "{%s}"' % (name, path, guid(name)), "EndProject"]
    configs = ["Debug", "Release"] + [e for e in app.transforms if e not in ("Debug", "Release")]
    w += ["Global", "\tGlobalSection(SolutionConfigurationPlatforms) = preSolution"]
    w += ["\t\t%s|Any CPU = %s|Any CPU" % (c, c) for c in configs]
    w += ["\tEndGlobalSection", "\tGlobalSection(ProjectConfigurationPlatforms) = postSolution"]
    for name, path in projects:
        g = guid(name)
        for c in configs:
            # Library projects have only Debug and Release; the extra solution configurations build them as Release.
            target = c if (c in ("Debug", "Release") or name == app.web_project) else "Release"
            w += ["\t\t{%s}.%s|Any CPU.ActiveCfg = %s|Any CPU" % (g, c, target),
                  "\t\t{%s}.%s|Any CPU.Build.0 = %s|Any CPU" % (g, c, target)]
    w += ["\tEndGlobalSection", "\tGlobalSection(SolutionProperties) = preSolution", "\t\tHideSolutionNode = FALSE",
          "\tEndGlobalSection", "\tGlobalSection(ExtensibilityGlobals) = postSolution",
          "\t\tSolutionGuid = {%s}" % guid(app.solution + "/solution"), "\tEndGlobalSection", "EndGlobal", ""]
    return "\r\n".join(w)
