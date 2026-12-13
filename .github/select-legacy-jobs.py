"""Which jobs of "Build legacy apps" a pull request needs (quelvo ADR 0196).

Reads the changed paths, one per line, on stdin, and the legacy apps (.github/legacy-apps.yml as JSON) from the file
named by the first argument. Writes `groups` (a JSON list) and `matrix` (the build job's matrix entries for those
groups, as JSON) as GITHUB_OUTPUT lines to stdout, and explains its choice on stderr.

Each group is one app with the jobs that use it. A path that belongs to no group, under the folders this workflow
watches, runs everything: shared scripts, the workflow, this file. Only Markdown is ignored, as in the workflow's
paths filter. With --all (workflow_dispatch) everything runs.

Standard library only, so it runs on the hosted runner without installing anything:
  git diff --name-only origin/main... | python3 .github/select-legacy-jobs.py apps.json
"""

import json
import sys

# Path prefixes per group. The first match wins, so the more specific prefix goes first.
GROUP_PATHS = [
    # compare-webforms runs the MVC folder's compare.ps1.
    ("eShopModernizing/smoke/mvc/compare.ps1", ["eshop-mvc", "eshop-webforms"]),
    ("eShopModernizing/eShopLegacyMVCSolution/", ["eshop-mvc"]),
    ("eShopModernizing/eShopMigratedMVC/", ["eshop-mvc"]),
    ("eShopModernizing/smoke/mvc/", ["eshop-mvc"]),
    ("eShopModernizing/eShopLegacyWebFormsSolution/", ["eshop-webforms"]),
    ("eShopModernizing/eShopMigratedWebForms/", ["eshop-webforms"]),
    ("eShopModernizing/smoke/webforms/", ["eshop-webforms"]),
    ("eShopModernizing/smoke/webforms-migrated/", ["eshop-webforms"]),
    ("synthetic/platform-module/", ["platform"]),
    ("synthetic/pack-platform.ps1", ["platform"]),
    ("synthetic/.feed/", ["platform"]),
    ("synthetic/read-only-api/", ["read-only-api"]),
    ("synthetic/recorder/", ["read-only-api"]),
    ("synthetic/fat-controller-app/", ["fat-controller"]),
    ("synthetic/static-context-app/", ["static-context"]),
    ("synthetic/webforms-app/", ["webforms-app"]),
    ("synthetic/template-family/visitors/", ["template-visitors"]),
    ("synthetic/template-family/training/", ["template-training"]),
    ("synthetic/template-family/permits/", ["template-permits"]),
    ("synthetic/template-family/assets/", ["template-assets"]),
    # Anything else in the family (stamp/, the shared files): all four apps.
    ("synthetic/template-family/", ["template-visitors", "template-training", "template-permits", "template-assets"]),
]

# Groups whose builds use another group's output: the apps built against the Tidewater.Platform package.
BRINGS_IN = {
    "platform": ["fat-controller", "template-permits", "template-assets"],
}

# Folders the workflow watches. Outside them a path is not this workflow's business (the wide tier covers the
# imported apps), so it neither selects a group nor runs everything.
WATCHED = ("eShopModernizing/", "synthetic/", ".github/")


def select(paths, all_groups):
    groups, reasons = set(), []
    for path in paths:
        if not path or path.endswith(".md"):
            continue
        if not path.startswith(WATCHED):
            continue
        if path.startswith(".github/") and not path.startswith((".github/workflows/build-legacy.yml", ".github/legacy-apps.yml", ".github/select-legacy-jobs.py")):
            continue
        match = next((g for prefix, g in GROUP_PATHS if path.startswith(prefix)), None)
        if match is None:
            reasons.append(f"{path}: shared, runs everything")
            return set(all_groups), reasons
        reasons.append(f"{path}: {', '.join(match)}")
        groups.update(match)
    for group in list(groups):
        groups.update(BRINGS_IN.get(group, []))
    return groups, reasons


def main():
    apps = json.load(open(sys.argv[1]))
    all_groups = sorted({app["group"] for app in apps})
    if "--all" in sys.argv[2:]:
        groups, reasons = set(all_groups), ["not a pull request: runs everything"]
    else:
        groups, reasons = select([line.strip() for line in sys.stdin], all_groups)
    for reason in reasons:
        print(reason, file=sys.stderr)
    selected = sorted(groups)
    print(f"Selected: {', '.join(selected) if selected else 'nothing'}", file=sys.stderr)
    print(f"groups={json.dumps(selected)}")
    print(f"matrix={json.dumps([app for app in apps if app['group'] in groups])}")


if __name__ == "__main__":
    main()
