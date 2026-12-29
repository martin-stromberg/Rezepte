# Lizenzprüfung der Abhängigkeiten

## unbewiesen

- Die Eignung der QuestPDF-Community-Lizenz (Kategorie 1 „Individuelle Nutzung" bzw. Kategorie 5 „Open-Source-Projekt") und der FluentAssertions-Community-Lizenz (Ausnahme für Open-Source-Projekte) beruht weiterhin auf Selbstzertifizierung anhand der in der Umgebungsbeschreibung dokumentierten Fakten (persönliches, nicht-kommerzielles Projekt ohne Umsatz, öffentliches MIT-lizenziertes Repository). Ein Nachweis des tatsächlichen Jahresumsatzes/Geschäftsmodells wurde nicht erbracht und ist durch diesen Agenten nicht erbringbar. Unverändert gegenüber der letzten vollständigen Prüfung (Issue #288).
- Die npm-Lizenzen von `semantic-release`/`@semantic-release/*`, `conventional-changelog-conventionalcommits` sowie `playwright`/`pngjs`/`gifenc` (`scripts/screenshots`) wurden nicht gegen eine installierte `node_modules`-Kopie oder eine mitgelieferte `LICENSE`-Datei je Paket neu geprüft; deren transitive Abhängigkeiten wurden nicht ermittelt. Keines dieser Pakete ist Teil der ausgelieferten Anwendung, und keines wurde in diesem Branch geändert.

## kaputt

Keine.

## unbekannt

Keine.

---

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Systemform (Betriebsvertrag §1)

Diese Prüfung ist ein einmaliger Analyse-/Dokumentationsschritt ohne Hintergrundbetrieb (Abgleich von Paketmanifesten und Erstellen eines Berichts) und damit nicht dienstförmig; die Dienstpflichten aus Betriebsvertrag §§2–4 sind nicht anwendbar.

## Umgebungsreferenz (Betriebsvertrag §0/§3)

Laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, geprüft am 2026-12-28: Repository `martin-stromberg/Rezepte` öffentlich, Eigenbetrieb durch den Projekteigentümer ohne kommerziellen Charakter. Snapshot dieser Prüfung: Branch `task/issue-295-bd99e46167404ea09acc660f8af76a71-inkonsistente-e-mail-pflicht-u`, Basis-Commit `06adf46` (letzter Commit vor dieser Prüfung), SDK `dotnet 11.0.101` (`global.json`), `dotnet list Rezepte.sln package --include-transitive` am 2026-12-28 ausgeführt.

## Projektlizenz und Vertriebsmodell

- Projektlizenz: MIT (Quelle: `LICENSE` im Repository-Root, mit zusätzlichem, nicht rechtlich bindendem Hinweis „AI Training Restriction")
- Vertriebsmodell: Öffentliches Open-Source-Release (GitHub, `martin-stromberg/Rezepte`) **und** Betrieb als persönlicher Netzwerkdienst durch den Projekteigentümer selbst (laut Umgebungsbeschreibung, Revision r2, Prüfdatum 2026-12-28: Eigenbetrieb ohne kommerziellen Charakter, keine Fremdkunden/Umsatz bekannt)

## Diff gegenüber dem Basisbranch

Basisbranch `main`; `git merge-base HEAD main` liefert `07538472de22c0900121a1090ce7b416da44b414`.

`git diff --name-only --diff-filter=AM 07538472de22c0900121a1090ce7b416da44b414 HEAD` auf allen relevanten Manifestmustern (`*.csproj`, `packages.config`, `Directory.Packages.props`, `package.json`, `package-lock.json`, `yarn.lock`, `requirements.txt`, `pyproject.toml`, `Pipfile.lock`, `go.mod`, `go.sum`, `Cargo.toml`, `Cargo.lock`, `pom.xml`, `build.gradle(.kts)`) liefert genau einen Treffer: `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj`. Der Diff dieser Datei (`git diff 0753847..HEAD -- Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj`) zeigt ausschließlich zwei zusätzliche `<Compile Include>`-Verweise auf bereits vorhandene Testhilfsklassen (`CustomDestinationsProfileMatcher.cs`, `CustomDestinationsAttribution.cs`) — **keine** `<PackageReference>`-Änderung. Diese Implementierung (E-Mail-Entfernung inkl. EF-Core-Migration, Lokalisierung, Erweiterung zweier bestehender Python-Git-Hooks) fügt damit, wie im Plan unter „Seiteneffekte und Risiken" angegeben und hier eigenständig verifiziert, **keine neue Drittanbieter-Abhängigkeit** hinzu und ändert keine Version einer bestehenden.

Zusätzlich zur reinen Diff-Prüfung wurde `dotnet list Rezepte.sln package --include-transitive` erneut ausgeführt: Das Ergebnis (u. a. QuestPDF 2026.9.2, msTools.Updater 0.10.4, Serilog-Ökosystem, Microsoft.EntityFrameworkCore.* 11.0.1, Microsoft.IdentityModel.* 8.19.2) stimmt mit dem letzten vollständigen Prüflauf (Issue #288) überein — keine Drift festgestellt. Die beiden `package.json`-Dateien (`package.json`, `scripts/screenshots/package.json`) sind ebenfalls unverändert.

## Abhängigkeiten

Ermittelt aus `dotnet list Rezepte.sln package --include-transitive` (direkte und transitive NuGet-Pakete aller Projekte), den beiden `package.json`-Dateien (npm, nur Build-/Release-/Screenshot-Tooling, nicht Teil der ausgelieferten Anwendung) sowie `lib/nuget/msTools.Updater.0.10.4.nupkg` (lokales Paket). Keine der Abhängigkeiten ist im aktuellen Branch neu oder geändert; Lizenzkategorien und Bewertungen sind gegenüber der letzten vollständigen Prüfung (Issue #288) unverändert.

| Paket | Version | Neu/geändert in diesem Branch | Lizenz | Kategorie | Bewertung |
|-------|---------|-------------------------------|--------|-----------|-----------|
| msTools.Updater (NuGet, lokal) | 0.10.4 | Nein | MIT | Permissiv | Unauffällig (eigenes Paket des Projekteigentümers) |
| QuestPDF (NuGet) | 2026.9.2 | Nein | Source-available Community/Commercial (dual-licensed, nicht OSI-genehmigt) | Proprietär/Kommerziell | Unauffällig unter der Annahme, dass die Nutzung unter die Community-Lizenz fällt (Kategorie 1 „Individuelle, nicht-kommerzielle Nutzung" und/oder Kategorie 5 „Open-Source-Projekt unter OSI-genehmigter Lizenz"); siehe „unbewiesen" |
| Google.Cloud.Vision.V1 (NuGet) | 3.8.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Bcl.Cryptography | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Design / .Sqlite / .Sqlite.Core / Core / Abstractions / Analyzers / Relational / InMemory | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.* (Hosting, DependencyInjection, Logging, Configuration, Options, Caching, Http, Diagnostics, Localization.Abstractions, Validation usw.) | diverse 10.0.7–11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.* / System.IdentityModel.Tokens.Jwt | 8.19.2 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.* (Components, Mvc.Testing, TestHost, Authorization, Metadata, WebAssembly, JSInterop) | 11.0.0/11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Data.Sqlite.Core | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.CodeAnalysis.* / Microsoft.Build.Framework / Microsoft.NET.StringTools / Microsoft.VisualStudio.SolutionPersistence / Mono.TextTemplating | diverse | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.ApplicationInsights | 2.23.0 | Nein | MIT | Permissiv | Unauffällig |
| Newtonsoft.Json | 13.0.4 | Nein | MIT | Permissiv | Unauffällig |
| OpenTelemetry / OpenTelemetry.Api / .Exporter.OpenTelemetryProtocol / .Extensions.Hosting | 1.21.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog / Serilog.AspNetCore / .Extensions.Hosting / .Extensions.Logging / .Formatting.Compact / .Settings.Configuration | diverse 11.0.1/4.4.2 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Sinks.Console | 6.1.2 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Sinks.File | 8.0.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Sinks.Debug | 3.0.1 | Nein | Apache-2.0 (Serilog-Ökosystem) | Permissiv | Unauffällig |
| SQLitePCLRaw.* | 3.0.5 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| SQLite (Metapaket) | 3.53.4 | Nein | Public Domain (SQLite selbst) | Permissiv | Unauffällig |
| System.CodeDom / System.Composition.* / System.Management / System.Security.AccessControl / System.Diagnostics.EventLog / System.Win32.Registry | diverse | Nein | MIT | Permissiv | Unauffällig |
| Google.Api.* / Google.Apis.* / Google.LongRunning / Google.Protobuf / Grpc.* | diverse | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Humanizer.Core | 3.0.10 | Nein | MIT | Permissiv | Unauffällig |
| AngleSharp / AngleSharp.Css / AngleSharp.Diffing | 1.10.5/1.4.1/1.1.1 | Nein | MIT | Permissiv | Unauffällig |
| bunit | 2.15.2 | Nein | MIT | Permissiv | Unauffällig |
| FluentAssertions | 8.11.0 | Nein | Xceed Community License (Non-Commercial Use), nicht OSI-genehmigt | Proprietär/Kommerziell | Unauffällig — Lizenztext erlaubt ausdrücklich „developing or testing open-source software or open-source projects"; Rezepte ist MIT-lizenziert und öffentlich, Nutzung erfolgt ausschließlich in `Rezepte.Tests`/`Rezepte.Tests.Browser` (Testprojekte), nicht in der ausgelieferten Anwendung |
| Moq | 4.21.0 | Nein | BSD-3-Clause | Permissiv | Unauffällig |
| Castle.Core (transitiv über Moq) | 5.2.1 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Microsoft.NET.Test.Sdk / Microsoft.TestPlatform.* / Microsoft.Testing.* | 18.12.0/2.5.3 | Nein | MIT | Permissiv | Unauffällig |
| xunit.v3 / xunit.v3.* / xunit.analyzers / xunit.runner.visualstudio | 4.0.2–4.0.4/2.4.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| coverlet.collector | 10.1.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Playwright | 1.65.2 | Nein | MIT | Permissiv | Unauffällig |
| semantic-release (npm, devDependency) | 25.0.9 | Nein | MIT | Permissiv | Unauffällig (reines Release-Tooling, nicht Teil der ausgelieferten Anwendung) |
| @semantic-release/commit-analyzer | 13.0.1 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/github | 12.0.9 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/release-notes-generator | 14.1.1 | Nein | MIT | Permissiv | Unauffällig |
| conventional-changelog-conventionalcommits (npm, devDependency) | 9.3.1 | Nein | ISC | Permissiv | Unauffällig |
| playwright (npm, `scripts/screenshots`) | 1.62.0 | Nein | Apache-2.0 | Permissiv | Unauffällig (Screenshot-Werkzeug, nicht Teil der ausgelieferten Anwendung) |
| pngjs (npm, `scripts/screenshots`) | 7.0.0 | Nein | MIT | Permissiv | Unauffällig |
| gifenc (npm, `scripts/screenshots`) | 1.0.3 | Nein | MIT | Permissiv | Unauffällig |

## Unstimmigkeiten

Keine festgestellten Unstimmigkeiten. Zwei Pakete (QuestPDF, FluentAssertions) verwenden proprietäre, nicht OSI-genehmigte Source-available-Lizenzen mit Non-Commercial/Community-Ausnahmen; beide greifenden Ausnahmen (offenes MIT-Repository bzw. individuelle, nicht-kommerzielle Nutzung ohne Umsatz) sind nach den in der Umgebungsbeschreibung dokumentierten Fakten einschlägig. Da dies auf Selbstzertifizierung beruht und sich bei einer Änderung des Geschäftsmodells (z. B. Umsatz, kommerzieller Betrieb für Dritte) ändern könnte, ist dies unter „unbewiesen" oben vermerkt, nicht als Unstimmigkeit gewertet. Beide Bewertungen sind unverändert gegenüber Issue #288; dieser Branch ändert an ihnen nichts.

## Einschränkungen der Prüfung

- Die Eignung der Community-Lizenzen von QuestPDF und FluentAssertions beruht auf dokumentierten Fakten zum Projekt (persönliches, nicht-kommerzielles, öffentliches MIT-Projekt), nicht auf einer rechtlichen Prüfung des tatsächlichen Umsatzes/Geschäftsmodells.
- Für die npm-Pakete von `semantic-release`/`@semantic-release/*`/`conventional-changelog-conventionalcommits` sowie `playwright`, `pngjs`, `gifenc` wurde keine installierte `node_modules`-Kopie oder mitgelieferte `LICENSE`-Datei je Paket gegengeprüft; deren transitive Abhängigkeiten wurden nicht ermittelt. Keines dieser Pakete ist Teil der ausgelieferten Anwendung oder wurde in diesem Branch geändert.
- Diese Prüfung bewertet ausschließlich Software-Lizenzkompatibilität, keine Patente, Markenrechte oder sonstigen Rechtsfragen, und ersetzt keine rechtliche Prüfung durch eine Juristin/einen Juristen.
