# Upstream

- **Source:** https://github.com/Chirojeugd-Vlaanderen/gap (public, last push 2017-05). Its description calls it a
  clone of the official repository; the official one was not found on GitHub.
- **Commit:** `95b9d8df2ce2c17b06e24b4f743c1cf982fa24d1` (2017-05-12, the head of `dev`, the default branch)
- **Imported:** 2026-12-09
- **Licence:** Apache-2.0. Upstream's `LICENSE` and `NOTICE` are kept beside this file.
- **Taken:** 1,076 files, unmodified:
  - all of `Solution/` (`Cg2Solution.sln` and its projects);
  - the three projects the solution references from `tools/`: `Chiro.CiviSync/Chiro.Kip.ServiceContracts`,
    `Chiro.LoginService/Chiro.Cdf.Mailer` and `Chiro.LoginService/Chiro.Ad.ServiceContracts`;
  - `LICENSE`, `NOTICE` and `README.md`.

  Each file was written from upstream's blob for that commit, at upstream's path.
- **Not taken:** the rest of `tools/` (other solutions, among them an SSO decryption tool and a login service with a
  publish profile), `database/`, `db/`, `Analyse/`, `doc/`, `setup/`, `voorbeelden/` and `docker-compose.yml`.
- **Missing upstream too:** `tools/DotNetCasClient` is a git submodule pointing to a private GitLab
  (`gitlab.chiro.be`), so it is absent in every public clone. `Cg2Solution.sln` lists its project, and
  `Chiro.Cdf.Authentication.Cas` references it, so that reference does not resolve. That is upstream's state, not ours.

This is a copy, not a GitHub fork: a fork of a public repository cannot be private.

## Why this app

Wide tier and eval (quelvo ADR 0152). It was found by searching GitHub code for patterns common in in-house apps,
not by popularity. It is the first real line-of-business app in the corpus from an organisation's own IT team, and
it has several shapes typical of in-house apps: CAS sign-on, database-first EDMX, WCF services behind an MVC front
end, and a large test suite.

## Shape

- 54 project entries in `Cg2Solution.sln`, all old-style on .NET Framework 4.5. One of them is the missing CAS
  client.
- The web app is MVC 5.2.2 with the **Web Forms view engine**: 120 `.aspx`/`.ascx` views and no Razor.
- WCF services (7 `.svc` files) with Unity 3.5 extensions; a Web API 2 project with OWIN OAuth.
- **EF 6.1.2 database-first:** `Chiro.Gap.Poco.Context/ChiroGroepModel.edmx`, 71 entity types and no function imports.
- Sign-in through CAS, Active Directory or a development dummy, each its own authentication project.
- 12 test projects: NUnit 2.6.4 (one on NUnit 3.6.1) and MSTest with Moq, 203 `[Test]`/`[TestMethod]` attributes.
- Code and identifiers are in Dutch.

## What has been checked

The `Wide tier` workflow runs quelvo's wide-tier check on it: `quelvo scan`, then every codemod alone and chained.
It fails if a codemod throws or changes its own output. quelvo's eval runs it through the codemods, the build → fix
loop and the tests (`evals/manifests/corpus.json`).

## Secret sweep

Nothing was removed. The connection strings use SQL Express with integrated security. The email addresses are the
organisation's own helpdesk and IT addresses, plus made-up test addresses. There are no keys, certificates or
publish profiles in what was taken.
