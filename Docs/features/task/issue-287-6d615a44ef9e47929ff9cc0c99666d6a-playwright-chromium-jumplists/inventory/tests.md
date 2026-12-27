# Tests und Test-Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt: Start der Bestandsaufnahme 2026-12-27 00:16 (+01:00); serielle Läufe bis ca. 00:30 (+01:00).
- Branch: `task/issue-287-6d615a44ef9e47929ff9cc0c99666d6a-playwright-chromium-jumplists`
- Commit: `956353d175dedbf1b7ffb1af5edde506702ee57a` (Backmerge from main to staging (#285))
- Uncommittete Änderungen im getesteten Stand: nur `Docs/features/task/issue-287-6d615a44ef9e47929ff9cc0c99666d6a-playwright-chromium-jumplists/` (untracked: Anforderung, Todo, dieses Inventar). Am Produktivcode, an Tests oder Testkonfiguration wurde nichts geändert.
- Testumgebung: Windows 11 Pro 10.0.26300; .NET SDK 11.0.101 (`global.json`); Konfiguration `Release`; Node.js v24.15.0; npx 11.10.0; Microsoft.Playwright 1.65.2 (Chromium-Revision 1255); xunit.v3 4.0.4 / xunit.runner.visualstudio 4.0.2 (aus csproj).
- Testsuiten und Quellen der Befehle: `Docs/testing.md` (Abschnitte „Unit“/„Browser-Tests“ und Filter) sowie `.github/workflows/staging-ci.yml` bzw. `pr-staging-ci.yml` (Lanes). Die Browser-Lane in CI ist nicht blockierend (best-effort).
- Playwright-Browser: die Revisionen 1255 (.NET) und 1234 (JS) sind im lokalen Cache vorhanden.

## Testläufe

Alle Läufe seriell, ohne Hintergrundprozesse. Arbeitsverzeichnis jeweils Repository-Wurzel. Nachweise in [test-results/](test-results/).

| Lauf | Befehl inkl. Filter | Exit | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|------|-------------|----------------|--------------|----------|
| 01 Build | `dotnet build Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release` | 0 | – | – | – | [01-build-browser.log](test-results/01-build-browser.log) |
| 10 Unit (ohne OsInterface) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-restore --filter "Category!=OsInterface"` | 1 | 1043 (von 1053) | 8 | 2 | [10-unit-nonosinterface.log](test-results/10-unit-nonosinterface.log), [unit-nonosinterface.trx](test-results/unit-nonosinterface.trx) |
| 11 Unit (OsInterface) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-restore --filter "Category=OsInterface"` | 0 | 25 | 0 | 0 | [11-unit-osinterface.log](test-results/11-unit-osinterface.log), [unit-osinterface.trx](test-results/unit-osinterface.trx) |
| 12 Browser (vollständig) | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-restore` | 1 | 57 (von 58) | 1 | 0 | [12-browser.log](test-results/12-browser.log), [browser.trx](test-results/browser.trx) |
| 13 Health isoliert | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-restore --filter "FullyQualifiedName~Rezepte.Tests.Health"` | 1 | 8 (von 16) | 8 | 0 | [13-health-serial-isolated.log](test-results/13-health-serial-isolated.log), [health-serial.trx](test-results/health-serial.trx) |
| 14 PluginWorkspace isoliert | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-restore --filter "FullyQualifiedName~PluginWorkspaceBrowserTests"` | 0 | 2 (von 2) | 0 | 0 | [14-browser-pluginworkspace-serial.log](test-results/14-browser-pluginworkspace-serial.log), [browser-pluginworkspace.trx](test-results/browser-pluginworkspace.trx) |

Gesamtergebnis der Ausgangsläufe: Unit ohne OsInterface 1053 Tests (8 fehlgeschlagen, 2 übersprungen), OsInterface 25/25, Browser 58 (1 fehlgeschlagen).

### Nachgewiesene bestehende Testfehler

Die Nachweisregel gilt: Ein Fehler ist nur dann „vorhanden“, wenn derselbe Test mit demselben Fehlerbild in einem dokumentierten, seriellen Ausgangslauf fehlschlägt.

| Test-ID inkl. Testfall | Suite / Dateipfad | Fehlerbild / Fehlermeldung | Lauf und Nachweis |
|-----------------------|------------------|---------------------------|-------------------|
| `Rezepte.Tests.Health.HealthEndpointTests.Ready_ShouldReturn200ForNonCriticalPluginStates` mit `status`/`enabled`/`expected` = `RuntimeFailed`/`True`/`Degraded`; `Missing`/`True`/`Degraded`; `LoadFailed`/`True`/`Degraded`; `LoadFailed`/`False`/`Healthy`; `Incompatible`/`True`/`Degraded` | `Rezepte.Tests/Health/HealthEndpointTests.cs:115` | „Expected the enum to be HttpStatusCode.OK {value: 200}, but found HttpStatusCode.ServiceUnavailable {value: 503}.“ | Lauf 10 und Lauf 13 (seriell, jeweils identisch) |
| `Rezepte.Tests.Health.HealthEndpointTests.Endpoint_ShouldAnswerHealthyAnonymouslyWithoutUsers(path: "/health/ready")` | `Rezepte.Tests/Health/HealthEndpointTests.cs:39` | 503 statt 200 (gleiches Fehlerbild) | Lauf 10, Lauf 13 |
| `Rezepte.Tests.Health.HealthEndpointTests.Endpoint_ShouldNotRedirectToLoginWhenUsersExist` | `Rezepte.Tests/Health/HealthEndpointTests.cs:57` | 503 statt 200 | Lauf 10, Lauf 13 |
| `Rezepte.Tests.Health.HealthEndpointPathBaseTests.Endpoint_ShouldAnswerUnderPathBase(path: "/health/ready")` | `Rezepte.Tests/Health/HealthEndpointTests.cs` (Klasse `HealthEndpointPathBaseTests` in derselben Datei) | 503 statt 200 | Lauf 10, Lauf 13 |

Die Ursache der 503-Antworten ist **nicht ermittelt**. Es ist nicht bekannt, ob der Health-Status durch Plugin-Zustände im Build-Output (`Rezepte.Web/bin/Release/.../publish/plugins`) oder durch den Testaufbau verursacht wird. Die Health-Tests betreffen Plugins und sind vom Browser-Thema nicht abgedeckt.

### Nicht reproduzierte Einzelfehler

- `Rezepte.Tests.Browser.PluginWorkspaceBrowserTests.CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` ist im vollständigen seriellen Browser-Lauf 12 fehlgeschlagen („Expected string ... to contain 'Version v9.9.9 installiert.'“; Ursache: „Access to the path 'Rezepte.Import.Abstractions.dll' is denied“). Im isolierten Lauf 14 (2 von 2 Tests) war er **erfolgreich**. Das ist ein reihenfolge- oder zustandsabhängiger Fehler. Er ist **nicht** als vorhandener Fehler nachgewiesen. Ein wiederholter vollständiger Lauf steht aus.

## Verworfene Läufe (parallele Ausführung)

Ein erster Versuch wurde durch einen Hintergrundprozess parallel zu Vordergrundläufen ausgeführt. Belege: `WARNUNG: Ergebnisdatei wird überschrieben` in den Logs der Unit- und Browser-Läufe, zwei `EXIT=`-Zeilen in einer Log-Datei. Die Ergebnisse sind daher **ungültig** und dienen nicht als Ausgangszustand. Die Logs bleiben unverändert erhalten unter [test-results/verworfen-parallel/](test-results/verworfen-parallel/):

- 02 Unit ohne OsInterface (7 Fehlschläge, nur Health)
- 03 Unit OsInterface
- 04 Browser (6 Fehlschläge: 5× `PluginIntegrityBrowserTests` mit `IOException` „being used by another process“ beim Kopieren der Testassemblies, 1× `PluginWorkspaceBrowserTests`)
- 05 Health isoliert (7 von 13 Fehlschläge)

Der parallele Lauf zeigt, dass gleichzeitige Testläufe die Browser- und Plugin-Tests durch Dateisperren stören. Die Browser-Lane ist deshalb nur sinnvoll seriell auszuführen.

## Messung: CustomDestinations (Messgrenze)

- Pfad: `%AppData%\Microsoft\Windows\Recent\CustomDestinations` (`C:\Users\Martin\AppData\Roaming\...`).
- Vor dem seriellen Browser-Lauf (Lauf 12): 69 Einträge (Liste: [customdestinations-before-browser.txt](test-results/customdestinations-before-browser.txt)).
- Nach dem Lauf: 69 Einträge (Liste: [customdestinations-after-browser.txt](test-results/customdestinations-after-browser.txt)). Neue Dateien: 0.
- Die Messgrenze ist eng: Gemessen wurde nur der Browser-Lauf, nicht die Unit-Läufe. Es wurden nur Dateinamen verglichen, nicht Inhalte oder Änderungszeiten. Die Dateiflut im Issue (1.984 Dateien) war zum Messzeitpunkt nicht vorhanden. Die Reproduktion ist deshalb **nicht nachgewiesen**. Ob die Browser-Läufe die Dateien erzeugen, kann in dieser Messung weder bestätigt noch ausgeschlossen werden. Der Ausgangszustand ist mit 69 Einträgen dokumentiert.

## Testlücken und Ausführungsprobleme

- **Keine Tests** für Chromium-Launch-Argumente oder Jumplist-Verhalten. Der aktuelle Start ist durch keinen Test abgesichert.
- **Screenshot-Skript** (`scripts/screenshots/generate-screenshots.js`): keine Tests, kein Lockfile, nicht in CI ausgeführt.
- **Browser-Lane ist nicht blockierend** (CI-Job `browser-tests`, best-effort). Ein Fehler dort bricht den Build nicht ab.
- **Build-/Setup-Fehler:** keine. Der Build von `Rezepte.Tests.Browser` war erfolgreich (Lauf 01).
- **Übersprungen:** 2 Unit-Tests in `Rezepte.Tests/Services/Import/PluginIntegrityVerifierTests.cs` (`VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive`, `VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable`). Grund laut Quelltext: `Assert.SkipUnless(!OperatingSystem.IsWindows(), "Unix file modes are not supported on Windows.")`. Die Skips sind erwartet und unter Windows nicht ausführbar.
- **Temp-Verzeichnisse:** Die Meldungen `TempDirectoryCleanup ... could not be deleted` (Dateisperren in `%TEMP%\rezepte-plugin-tests\...`) traten nur in den verworfenen parallelen Läufen auf. In den seriellen Läufen 10 und 12 gab es keine solche Meldung.

## Testklassen und Hilfsmethoden (für die Umsetzung relevant)

### Guard-/Konventionstests

- `Rezepte.Tests/Deployment/LoadingBarWiringTests.cs` — Quelltextprüfung von `.razor`-Dateien mit `RepositoryPaths.ReadRepositoryFile` und Regex.
- `Rezepte.Tests/Deployment/FrontendAssetsTests.cs` — liest `scripts/frontend-assets.json`, Beispiel für Dateien unter `scripts/`.
- `Rezepte.Tests/ContractExport/ContractExportScriptTests.cs` und `Rezepte.Tests/Scripts/RuntimePatchLevelScriptTests.cs` — Tests für Skripte unter `scripts/` (PowerShell/Export).
- `Rezepte.Tests/TestHelpers/FlakyConventionTests.cs` — Konventionstest für Trait-Regeln; über `Compile Include` auch im Browser-Projekt eingebunden.
- `Rezepte.Tests/Security/ApiMutationCsrfGuardTests.cs`, `RemoteUrlGuardTests.cs` — Guard-Tests im Sicherheitsbereich (nicht Browser-bezogen).

### Hilfsklassen

- `Rezepte.Tests/TestHelpers/RepositoryPaths.cs` — `FindRepositoryRoot()` (sucht `Rezepte.sln`), `ReadRepositoryFile(params string[])`. Im Browser-Projekt per `<Compile Include ... Link>` eingebunden.
- `Rezepte.Tests/TestHelpers/TestCategories.cs` — `Category`, `OsInterface`, `Flaky`. Steuert die CI-Lanes über `dotnet test --filter`.
- `Rezepte.Tests/TestHelpers/TempDirectoryCleanup.cs` — Best-effort-Löschen von Temp-Ordnern.
- `Rezepte.Tests.Browser/Infrastructure/BrowserTimeouts.cs` — zentrale Timeout-Konstanten (Präzedenz für zentrale Browser-Konfiguration).

### Browser-Tests (Bestand)

- 15 Testklassen mit `PlaywrightBrowserFixture` (Liste in [logic.md](logic.md)). Die Testklassen sind über Collections gruppiert und nutzen je eigene App-Fixtures (`RezepteAppFixture`, `PluginIntegrityAppFixture` u. a.).
- Eine Regressionssicherung für Chromium-Starts existiert nicht.
