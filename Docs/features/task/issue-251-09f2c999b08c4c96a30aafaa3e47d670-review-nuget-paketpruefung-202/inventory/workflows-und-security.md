# Workflows, Security-Scans und wiederverwendete Actions

Reine Faktenerhebung zu vorhandenen Automatisierungen; keine Bewertung oder Planung.

## Wöchentlicher Vulnerability-Scan

`.github/workflows/security-scan.yml`:

- Name: `Security Scan` (`.github/workflows/security-scan.yml:1`).
- Läuft wöchentlich montags um 04:00 UTC per Cron `'0 4 * * 1'` sowie manuell per `workflow_dispatch` (`.github/workflows/security-scan.yml:8-13`).
- Läuft auf `ubuntu-latest` mit `timeout-minutes: 20` (`.github/workflows/security-scan.yml:20-22`).
- Verwendet `actions/checkout@v7` und `actions/setup-dotnet@v6` mit `dotnet-version: '11.0.x'` (`.github/workflows/security-scan.yml:25-31`).
- Führt `dotnet restore Rezepte.sln` aus und ruft danach die lokale Composite Action `./.github/actions/security-scan` mit `solution-path: Rezepte.sln` und `artifact-name: vulnerable-packages-scan` auf (`.github/workflows/security-scan.yml:33-40`).
- Der Workflow-Kommentar beschreibt den Lauf als unabhängigen, schedule-getriebenen Scan für direkte und transitive NuGet-Abhängigkeiten und verweist auf denselben Scan als PR-Gate (`.github/workflows/security-scan.yml:3-7`).

## Composite Action `.github/actions/security-scan`

`.github/actions/security-scan/action.yml`:

- Führt `dotnet list <solution> package --vulnerable --include-transitive` aus und schreibt die Ausgabe nach `vulnerable-packages-scan.log` (`.github/actions/security-scan/action.yml:31-34`).
- Setzt `DOTNET_CLI_UI_LANGUAGE=en`, damit die Auswertung sprachunabhängig bleibt (`.github/actions/security-scan/action.yml:27-30`).
- Lässt den Schritt mit Exit 1 fehlschlagen, wenn die Ausgabe `has the following vulnerable packages` oder `Severity` enthält (`.github/actions/security-scan/action.yml:35-38`).
- Lädt das Log mit `actions/upload-artifact@v7` auch im Fehlerfall hoch; Aufbewahrung 14 Tage (`.github/actions/security-scan/action.yml:42-48`).
- Wird laut Beschreibung sowohl vom wöchentlichen Workflow als auch als Gate 2 in `pr-staging-ci.yml` und `staging-ci.yml` verwendet (`.github/actions/security-scan/action.yml:3-10`).

## Verwendung des Security-Scans in PR- und Staging-CI

`pr-staging-ci.yml`:

- `static-checks` führt nach `dotnet restore Rezepte.sln` zuerst `dotnet format ... --verify-no-changes`, dann die Composite Security-Scan-Action und danach `dotnet build Rezepte.sln --configuration Release --no-restore -p:TreatWarningsAsErrors=true` aus (`.github/workflows/pr-staging-ci.yml:82-101`).
- Die Action wird dort mit `artifact-name: vulnerable-packages-pr` aufgerufen (`.github/workflows/pr-staging-ci.yml:92-98`).

`staging-ci.yml`:

- Derselme Ablauf ist im `static-checks`-Job des Staging-Workflows vorhanden; Artifact-Name ist `vulnerable-packages-staging` (`.github/workflows/staging-ci.yml:77-90`).

## Wöchentlicher NuGet-Review-Issue-Workflow

`.github/workflows/review-nuget-packages.yml`:

- Name: `NuGet Package Review` (`.github/workflows/review-nuget-packages.yml:1`).
- Läuft wöchentlich dienstags um 05:00 UTC per Cron `'0 5 * * 2'` sowie per `workflow_dispatch` (`.github/workflows/review-nuget-packages.yml:12-17`).
- Der Workflow-Kommentar nennt die Staffelung gegenüber dem montäglichen `security-scan.yml` und dass Schedule/Manual Dispatch nur auf Default-Branch `main` aktiv sind (`.github/workflows/review-nuget-packages.yml:10-11`, `.github/workflows/review-nuget-packages.yml:14-16`).
- Berechtigungen: `contents: read`, `issues: write` (`.github/workflows/review-nuget-packages.yml:19-21`).
- Verwendet `actions/checkout@v7` und anschließend `./.github/actions/create-review-issue` (`.github/workflows/review-nuget-packages.yml:32-39`).
- Parameter: Label `review-nuget-check`, Titelpräfix `[Review] NuGet-Paketprüfung`, Datumsformat `yyyy-MM-dd` (`.github/workflows/review-nuget-packages.yml:40-44`).
- Der aktuelle Issue-Body beginnt mit `@softwarewerkstatt` und fordert Analyse aller verwendeten NuGet-Pakete; genannt werden Updates, Security-Updates, Schwachstellen, veraltete/ungepflegte Pakete, Nachfolgepakete und Breaking Changes sowie konkrete Update-Empfehlungen mit Risikobewertung (`.github/workflows/review-nuget-packages.yml:45-59`).
- Der Body fordert außerdem, unbedenkliche Empfehlungen mit niedrigem bis mittlerem Risiko direkt in einem Pull Request umzusetzen und risikoreiche/aufgeschobene Empfehlungen im PR-Body oder als Folge-Issue zu dokumentieren (`.github/workflows/review-nuget-packages.yml:59-63`).

## Composite Action `.github/actions/create-review-issue`

`.github/actions/create-review-issue/action.yml`:

- Wird von drei Review-Workflows gemeinsam genutzt: `review-architecture-security.yml`, `review-nuget-packages.yml`, `review-compliance.yml` (`.github/actions/create-review-issue/action.yml:8-11`).
- Stellt das Label idempotent per `gh label create ... --force` sicher (`.github/actions/create-review-issue/action.yml:36-42`).
- Prüft per `gh issue list --state open --label <label>` auf offene Issues desselben Labels (`.github/actions/create-review-issue/action.yml:49-52`).
- Erzeugt nur dann ein neues Issue, wenn kein offenes Issue mit diesem Label existiert; Titel erhält ein UTC-Datumssuffix (`.github/actions/create-review-issue/action.yml:52-59`).
- Bei vorhandenem offenem Issue wird die Erstellung übersprungen (`.github/actions/create-review-issue/action.yml:60-62`).

## Build- und Test-Infrastruktur in CI

`pr-staging-ci.yml` und `staging-ci.yml` sind für diese Anforderung die zentralen Verifikationsworkflows:

- Beide verwenden .NET `11.0.x` in den Jobs `static-checks`, `build-and-test` und `browser-tests` (`.github/workflows/pr-staging-ci.yml:77-80`, `.github/workflows/pr-staging-ci.yml:113-116`, `.github/workflows/pr-staging-ci.yml:224-227`; `.github/workflows/staging-ci.yml:72-75`, `.github/workflows/staging-ci.yml:102-105`, `.github/workflows/staging-ci.yml:207-210`).
- Die blockierende Test-Lane baut `Rezepte.Web` und `Rezepte.Tests` und führt `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --collect:"XPlat Code Coverage"` mit TRX- und Console-Logger aus (`.github/workflows/pr-staging-ci.yml:121-138`, `.github/workflows/staging-ci.yml:110-127`).
- Die Coverage-Schwelle beträgt 70 % Zeilenabdeckung und wird mit ReportGenerator `5.5.11` geprüft (`.github/workflows/pr-staging-ci.yml:140-161`, `.github/workflows/staging-ci.yml:129-148`).
- Die Browser-Lane ist best-effort (`continue-on-error: true`), baut zusätzlich `Rezepte.Tests.Browser`, installiert Playwright-Chromium über das erzeugte `playwright.ps1`, publisht `Rezepte.Web` und führt sowohl `Rezepte.Tests.Browser` als auch die `Category=OsInterface`-Teilmenge von `Rezepte.Tests` aus (`.github/workflows/pr-staging-ci.yml:207-270`, `.github/workflows/staging-ci.yml:192-253`).
- Für `Flaky`-markierte Tests existiert in der Browser-Lane genau ein automatisierter Retry über `scripts/Retry-FlakyTests.ps1`; danach läuft `scripts/Analyze-FlakyTestResults.ps1` als Sichtbarkeitsreport (`.github/workflows/pr-staging-ci.yml:272-293`, `.github/workflows/staging-ci.yml:255-276`).

## Composite Action `.github/actions/build-and-package`

Diese Action ist nicht Teil der PR-Testlanes, aber für den Updater-/Release-Kontext vorhanden:

- Sie stellt .NET 11 bereit, restauriert die Solution und baut `Rezepte.Web` (`.github/actions/build-and-package/action.yml:25-36`).
- Sie publisht `Rezepte.Web` self-contained für `linux-x64` und `win-x64` mit `--framework net11.0` (`.github/actions/build-and-package/action.yml:38-68`).
- Sie schreibt je Runtime eine `release-metadata.json`; der Kommentar nennt `msTools.Updater` und dessen `ReleaseMetadataInstalledVersionProvider` als Consumer dieser Datei (`.github/actions/build-and-package/action.yml:70-101`).
- Sie erzeugt `release-linux-x64.zip`, `release-win-x64.zip` und ein `update.json`-Manifest mit Version, Release-Notes, Veröffentlichungszeitpunkt sowie Plattform, Asset-URL, SHA-256 und Größe je Asset (`.github/actions/build-and-package/action.yml:103-166`).

## Dokumentierte Workflow-Zusammenhänge

`Docs/help/github-actions.md` bestätigt:

- Der Vulnerability-Scan ist im PR-Job `static checks` ein blockierendes Gate; transitive Pakete werden mitgeprüft (`Docs/help/github-actions.md:45-48`).
- `review-nuget-packages.yml` ist der wöchentliche Review-Issue-Workflow mit Label `review-nuget-check` (`Docs/help/github-actions.md:109-114`).
- Alle drei Review-Workflows nutzen die gemeinsame `create-review-issue`-Sequenz „Label sicherstellen → Duplikatprüfung → Issue erzeugen“ (`Docs/help/github-actions.md:116-120`).
- Der wöchentliche NuGet-Review ist bewusst gegen den montäglichen Security-Scan gestaffelt (`Docs/help/github-actions.md:122`).
