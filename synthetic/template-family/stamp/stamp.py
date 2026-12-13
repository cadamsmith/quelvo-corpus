#!/usr/bin/env python3
"""Stamps the Fenwick template family: four MVC 5 apps from one starter.

    python3 synthetic/template-family/stamp/stamp.py

Deletes and rewrites each app's folder (visitors/, training/, permits/, assets/) next to this one. Everything in
those folders is generated, including their READMEs, so change the generator, not the output.
"""

import os
import re
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
FAMILY = os.path.dirname(HERE)
sys.path.insert(0, HERE)

from apps import APPS  # noqa: E402
from edmx import associations, check, generated_files, procedures_sql, schema_sql  # noqa: E402
from starter import starter_files  # noqa: E402
from web import (FRAMEWORK_REFERENCES, LIBRARY_REFERENCES, assembly_info, packages_config, project, scaffold,  # noqa: E402
                 solution, transform, web_config)

SCHEMA_NOTE = "Generated from the model by stamp.py; no seed data."


def library_app_config(app):
    w = ['<?xml version="1.0" encoding="utf-8"?>', '<configuration>', '  <configSections>',
         '    <!-- For more information on Entity Framework configuration, visit http://go.microsoft.com/fwlink/?LinkID=237468 -->',
         '    <section name="entityFramework" type="System.Data.Entity.Internal.ConfigFile.EntityFrameworkSection, EntityFramework, '
         'Version=6.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" requirePermission="false" />',
         '  </configSections>', '  <connectionStrings>']
    from web import connection_string
    for m in app.models:
        w.append('    <add name="%s" connectionString="%s" providerName="System.Data.EntityClient" />'
                 % (m.container, connection_string(m, "(localdb)\\MSSQLLocalDB")))
    w += ['  </connectionStrings>', '  <entityFramework>',
          '    <defaultConnectionFactory type="System.Data.Entity.Infrastructure.LocalDbConnectionFactory, EntityFramework">',
          '      <parameters>', '        <parameter value="mssqllocaldb" />', '      </parameters>', '    </defaultConnectionFactory>',
          '    <providers>',
          '      <provider invariantName="System.Data.SqlClient" type="System.Data.Entity.SqlServer.SqlProviderServices, EntityFramework.SqlServer" />',
          '    </providers>', '  </entityFramework>', '</configuration>', '']
    return "\n".join(w)


def write(root, files):
    for path, text in files.items():
        full = os.path.join(root, *path.split("/"))
        os.makedirs(os.path.dirname(full), exist_ok=True)
        with open(full, "w", newline="") as f:
            f.write(text)


def build(app):
    root = os.path.join(FAMILY, app.folder)
    if os.path.exists(root):
        shutil.rmtree(root)
    web, web_generated = {}, {}
    lib, lib_generated = {}, {}
    db = {}
    for m in app.models:
        folder = app.model_folders[m.name]
        m.resource_prefix = folder.replace("/", ".") + "." if folder else ""
        check(m)
        files = generated_files(m, folder)
        target, gen = (lib, lib_generated) if app.data_project else (web, web_generated)
        target.update(files)
        for path in files:
            if path.endswith(".cs"):
                gen[path] = m.name + ".edmx"
        db["db/%s-01-schema.sql" % m.database] = schema_sql(m, SCHEMA_NOTE)
        if m.functions:
            db["db/%s-02-procedures.sql" % m.database] = procedures_sql(m)

    web.update(starter_files(app))
    for s in app.scaffolds:
        web.update(scaffold(app, s))
    web.update(app.custom)
    web["Web.config"] = web_config(app)
    for env in app.transforms:
        web["Web.%s.config" % env] = transform(app, env)
    web["packages.config"] = packages_config(app.packages, app.tfm)
    web["Properties/AssemblyInfo.cs"] = assembly_info(app.web_project, app.description, app.version)

    projects = [(app.web_project, "src\\%s\\%s.csproj" % (app.web_project, app.web_project))]
    refs = []
    if app.data_project:
        lib.update(app.data_custom)
        lib["App.config"] = library_app_config(app)
        lib_packages = {"EntityFramework": app.packages["EntityFramework"]}
        lib["packages.config"] = packages_config(lib_packages, app.tfm)
        lib["Properties/AssemblyInfo.cs"] = assembly_info(app.data_project, "Data access for " + app.product + ".", app.version)
        lib[app.data_project + ".csproj"] = project(app.data_project, lib, LIBRARY_REFERENCES, lib_packages, app, web=False,
                                                    generated=lib_generated)
        write(os.path.join(root, "src", app.data_project), lib)
        projects.insert(0, (app.data_project, "src\\%s\\%s.csproj" % (app.data_project, app.data_project)))
        refs.append((app.data_project, "..\\%s\\%s.csproj" % (app.data_project, app.data_project)))

    web[app.web_project + ".csproj"] = project(app.web_project, web, FRAMEWORK_REFERENCES, app.packages, app, web=True,
                                               project_refs=refs, generated=web_generated)
    write(os.path.join(root, "src", app.web_project), web)
    write(root, db)
    write(root, {app.solution + ".sln": solution(app, projects), "README.md": readme(app, web, lib)})
    return summary(app, web, lib)


def summary(app, web, lib):
    every = dict(web)
    every.update(lib)
    controllers = [p for p in every if p.endswith("Controller.cs")]
    actions = sum(len(re.findall(r"public (?:ActionResult|JsonResult) \w+\(", every[p])) for p in controllers)
    views = [p for p in every if p.endswith(".cshtml") and "/_ViewStart" not in p]
    cs_lines = sum(every[p].count("\n") for p in every if p.endswith(".cs"))
    return {
        "app": app, "controllers": len(controllers), "actions": actions, "views": len(views),
        "scaffolded": len(app.scaffolds), "cs_lines": cs_lines,
        "edmx": len(app.models), "entities": sum(len(m.entities) for m in app.models),
        "imports": sum(len(m.functions) for m in app.models),
        "associations": sum(len(associations(m)) for m in app.models),
    }


def import_kinds(m):
    kinds = []
    for f in m.functions:
        if f.returns is None:
            kinds.append("no result" + (", output parameter" if any(p.output for p in f.params) else ""))
        else:
            kinds.append({"complex": "complex type", "entity": "entities (%s)" % f.returns[1],
                          "scalar": "scalars"}[f.returns[0]])
    return kinds


def readme(app, web, lib):
    s = summary(app, web, lib)
    p = app.packages
    lines = ["# %s" % app.solution, "",
             "Generated by [`../stamp/stamp.py`](../stamp/stamp.py); do not edit by hand. See [the family README](../README.md).", "",
             "%s Stamped from the Fenwick starter in %d." % (app.description, app.year), "", "| | |", "|---|---|",
             "| Target framework | .NET Framework %s |" % app.tfm,
             "| Projects | %s |" % (("2: `%s` and the class library `%s`" % (app.web_project, app.data_project))
                                    if app.data_project else "1: `%s`" % app.web_project),
             "| MVC / EF / Autofac | %s / %s / %s (Autofac.Mvc5 %s) |" % (p["Microsoft.AspNet.Mvc"], p["EntityFramework"],
                                                                          p["Autofac"], p["Autofac.Mvc5"]),
             "| Newtonsoft.Json | %s |" % p["Newtonsoft.Json"],
             "| Bundling | %s |" % {"standard": "`System.Web.Optimization`, the template's bundles",
                                    "cdn": "`System.Web.Optimization` with a CDN bundle, a fallback and an ordered bundle",
                                    None: "none: plain tags with a `?v=` cache-buster from appSettings"}[app.bundling],
             "| Areas | %s |" % (", ".join(app.areas) if app.areas else "none"),
             "| Config transforms | %d: %s |" % (len(app.transforms), ", ".join(app.transforms)),
             "| Shared platform package | %s |" % ("`Tidewater.Platform` 2.3.0 (module, layout, inline role checks)"
                                                 if app.platform else "no"),
             "| Controllers | %d (%d scaffolded), %d actions |" % (s["controllers"], s["scaffolded"], s["actions"]),
             "| Views | %d |" % s["views"], "| C# lines | %d, including generated model classes |" % s["cs_lines"], ""]
    lines += ["## EDMX models", ""]
    for m in app.models:
        folder = app.model_folders[m.name]
        where = ("`%s/%s.edmx` in `%s`" % (folder, m.name, app.data_project if app.data_project else app.web_project)
                 if folder else "`%s.edmx` in `%s`" % (m.name, app.data_project or app.web_project))
        lines.append("- %s, container `%s`, database `%s`: %d entities, %d associations, %d function imports%s"
                     % (where, m.container, m.database, len(m.entities), len(associations(m)), len(m.functions),
                        (" (" + "; ".join(import_kinds(m)) + ")") if m.functions else ""))
    lines += ["", "The `db/` scripts create the tables and procedures the models map to. They have no seed data.", ""]
    return "\n".join(lines)


def main():
    rows = [build(app) for app in APPS]
    for r in rows:
        a = r["app"]
        print("%-10s net%-5s MVC %-5s EF %-5s Autofac %-5s  %d controllers (%d scaffolded), %d actions, %d views, "
              "%d EDMX, %d entities, %d imports, %d C# lines"
              % (a.folder, a.tfm, a.packages["Microsoft.AspNet.Mvc"], a.packages["EntityFramework"], a.packages["Autofac"],
                 r["controllers"], r["scaffolded"], r["actions"], r["views"], r["edmx"], r["entities"], r["imports"],
                 r["cs_lines"]))


if __name__ == "__main__":
    main()
