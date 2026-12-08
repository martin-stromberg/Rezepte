# Tests und Test-Ausgangszustand

Nachweis des Ausgangszustands vor jeder Umsetzung. Alle Befehle wurden im Repository-Stammverzeichnis `D:\Repositories\softwareschmiede\09f2c999-b08c-4c96-a30a-afaa3e47d670` ausgeführt.

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt: 2026-12-08T04:01:37Z UTC / 2026-12-08T05:01:37+0100 lokal; Nachweis: [environment.txt](test-results/environment.txt).
- Branch: `task/issue-251-09f2c999b08c4c96a30aafaa3e47d670-review-nuget-paketpruefung-202`.
- Commit-ID: `65cb343b395437e44c64db86f8fe65eab288cf6c`.
- Uncommittete Änderungen im getesteten Stand: `git status --short --branch` zeigte vor dem Testlauf nur das untracked Feature-Verzeichnis `Docs/features/task/issue-251-09f2c999b08c4c96a30aafaa3e47d670-review-nuget-paketpruefung-202/`; exakter Nachweis in [environment.txt](test-results/environment.txt). Die Inventory-Artefakte selbst wurden erst während der Bestandsaufnahme in dieses Verzeichnis geschrieben.
- Testumgebung: Windows `win-x64`, .NET SDK `11.0.100`, .NET Runtime `11.0.0`, zusätzlich installiertes SDK `10.0.404`; Node `v24.15.0`, PowerShell `7.6.10`, Git `2.53.0.windows.2`. Details: [environment.txt](test-results/environment.txt).
- Testframework: `xunit.v3` `4.0.3` mit `xunit.runner.visualstudio` `4.0.1`, VSTest-Pfad über `<IsTestingPlatformApplication>false</IsTestingPlatformApplication>` (`Rezepte.Tests/Rezepte.Tests.csproj:9-17`, `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:9-17`).

## Ermittelte Testsuiten und Quellen der Testbefehle

| Suite / Lane | Projekt | Quelle der Befehle/Konvention |
|--------------|---------|-------------------------------|
| deterministische, blockierende Lane | `Rezepte.Tests` mit `--filter "Category!=OsInterface"` | `Docs/testing.md:11-21`, `.github/workflows/pr-staging-ci.yml:127-138` |
| umgebungssensitive Teilmenge | `Rezepte.Tests` mit `--filter "Category=OsInterface"` | `Docs/testing.md:11-21`, `.github/workflows/pr-staging-ci.yml:262-270` |
| Browser-/E2E-Suite | `Rezepte.Tests.Browser` | `Docs/testing.md:25-33`, `.github/workflows/pr-staging-ci.yml:240-260` |
| Vulnerability-Scan | gesamte `Rezepte.sln` | `Docs/testing.md:35-43`, `.github/actions/security-scan/action.yml:31-40` |

Weitere vorhandene Projekte `Rezepte.Tests.PluginFixture`, `Rezepte.Tests.PhotoImportPlugin` und `Rezepte.Updater.TestHost` enthalten keine eigenen xUnit-Testprojekt-Referenzen bzw. keine `Microsoft.NET.Test.Sdk`-/`xunit`-Paketreferenz; sie werden über die beiden eigentlichen Testprojekte bzw. die Solution mitgebaut.

## Build- und Scan-Läufe

| Lauf | Befehl | Exit-Code | Ergebnis | Nachweis |
|------|--------|----------:|----------|----------|
| Restore | `dotnet restore Rezepte.sln` | 0 | alle 11 Projekte wiederhergestellt | [Log](test-results/dotnet-restore-sln.txt), [Exit](test-results/dotnet-restore-sln.exit) |
| Build | `dotnet build Rezepte.sln --configuration Release --no-restore -p:TreatWarningsAsErrors=true` | 0 | erfolgreich, 0 Warnungen, 0 Fehler | [Log](test-results/dotnet-build-sln-release-twe.txt), [Exit](test-results/dotnet-build-sln-release-twe.exit) |
| Vulnerability-Scan | `DOTNET_CLI_UI_LANGUAGE=en dotnet list Rezepte.sln package --vulnerable --include-transitive` | 0 | für alle 11 Projekte keine vulnerable packages gemeldet | [Log](test-results/dotnet-list-package-vulnerable-include-transitive.txt), [Exit](test-results/dotnet-list-package-vulnerable-include-transitive.exit) |
| Deprecation-Scan | `DOTNET_CLI_UI_LANGUAGE=en dotnet list Rezepte.sln package --deprecated` | 0 | für alle 11 Projekte keine deprecated packages gemeldet | [Log](test-results/dotnet-list-package-deprecated.txt), [Exit](test-results/dotnet-list-package-deprecated.exit) |

## Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen / nicht ausgeführt | Nachweis |
|------|--------------------|--------------------|----------:|------------:|---------------:|--------------------------------:|----------|
| deterministische Lane, Erstlauf | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --logger "trx;LogFileName=inventory-deterministic.trx" --logger "console;verbosity=normal"` | Repository-Wurzel | 0 | 895 | 0 | 2 | [Log](test-results/dotnet-test-rezepte-tests-deterministic.txt), [TRX](test-results/inventory-deterministic.trx), [Exit](test-results/dotnet-test-rezepte-tests-deterministic.exit) |
| OsInterface-Teilmenge | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category=OsInterface" --logger "trx;LogFileName=inventory-os-interface.trx" --logger "console;verbosity=normal"` | Repository-Wurzel | 0 | 15 | 0 | 0 | [Log](test-results/dotnet-test-rezepte-tests-osinterface.txt), [TRX](test-results/inventory-os-interface.trx), [Exit](test-results/dotnet-test-rezepte-tests-osinterface.exit) |
| Browser-Suite | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build --logger "trx;LogFileName=inventory-browser.trx" --logger "console;verbosity=normal"` | Repository-Wurzel | 0 | 58 | 0 | 0 | [Log](test-results/dotnet-test-rezepte-tests-browser.txt), [TRX](test-results/inventory-browser.trx), [Exit](test-results/dotnet-test-rezepte-tests-browser.exit) |
| deterministische Lane, CI-naher Wiederholungslauf mit Coverage | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --collect:"XPlat Code Coverage" --logger "trx;LogFileName=inventory-deterministic-coverage.trx" --logger "console;verbosity=normal"` | Repository-Wurzel | 0 | 895 | 0 | 2 | [Log](test-results/dotnet-test-rezepte-tests-deterministic-coverage.txt), [TRX](test-results/inventory-deterministic-coverage.trx), [Coverage](test-results/inventory-coverage-cobertura.xml), [Exit](test-results/dotnet-test-rezepte-tests-deterministic-coverage.exit) |

Der Coverage-Wiederholungslauf erzeugte eine Cobertura-Datei mit `line-rate=0.7709999999999999`, `lines-covered=19983`, `lines-valid=25915`; Nachweis: [coverage-summary.txt](test-results/coverage-summary.txt). Ein ReportGenerator-Lauf wurde nicht ausgeführt; die CI-Schwelle von 70 % ist in `.github/workflows/pr-staging-ci.yml:146-161` dokumentiert.

## Nachgewiesene bestehende Testfehler

Es wurden keine fehlgeschlagenen Tests nachgewiesen. Alle vier dokumentierten `dotnet test`-Läufe endeten mit Exit-Code 0 und 0 fehlgeschlagenen Tests.

## Übersprungene Tests

Die beiden nicht ausgeführten Tests in beiden deterministischen Läufen sind dieselben Unix-only-Tests:

| Test-ID / Testname | Suite / Datei | Grund im Code | Lauf und Nachweis |
|--------------------|---------------|---------------|-------------------|
| `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive` | `Rezepte.Tests/Services/Import/PluginIntegrityVerifierTests.cs:607-615` | `Assert.SkipUnless(!OperatingSystem.IsWindows(), "Unix file modes are not supported on Windows.")` | [TRX Erstlauf](test-results/inventory-deterministic.trx), [TRX Coverage-Lauf](test-results/inventory-deterministic-coverage.trx) |
| `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable` | `Rezepte.Tests/Services/Import/PluginIntegrityVerifierTests.cs:630-638` | `Assert.SkipUnless(!OperatingSystem.IsWindows(), "Unix file modes are not supported on Windows.")` | [TRX Erstlauf](test-results/inventory-deterministic.trx), [TRX Coverage-Lauf](test-results/inventory-deterministic-coverage.trx) |

## Testlücken und Ausführungsprobleme

- Die zwei oben genannten Unix-only-Tests wurden auf Windows nicht ausgeführt. Sie sind weder erfolgreich noch fehlgeschlagen.
- Die Browser-Suite wurde lokal vollständig ausgeführt; Chromium/Playwright war auf dieser Maschine bereits verfügbar. Ein Playwright-Installationslauf war nicht erforderlich und wurde nicht ausgeführt.
- Im Erstlauf der deterministischen Lane erschienen 25 `TempDirectoryCleanup:`-Diagnosemeldungen, im Coverage-Wiederholungslauf 26 und im Browser-Lauf 4. Beispiele: DLL-Dateien unter temporären Plugin-Verzeichnissen oder eine Browser-Test-SQLite-Datei konnten nach 5 Versuchen nicht gelöscht werden (`Access denied` / Datei in Verwendung). Diese Meldungen sind best-effort-Cleanup-Diagnosen; die zugehörigen Tests und alle Läufe endeten dennoch erfolgreich. Nachweise: [deterministisches Log](test-results/dotnet-test-rezepte-tests-deterministic.txt), [Coverage-Log](test-results/dotnet-test-rezepte-tests-deterministic-coverage.txt), [Browser-Log](test-results/dotnet-test-rezepte-tests-browser.txt).
- Keine abgebrochenen, fehlgeschlagenen oder nicht startenden Testläufe.
- Eine Stichprobe per Muster-Suche über die gesicherten Nachweise fand keine offensichtlichen Zugangstoken; Treffer wie `JWT_KEY` oder `too-short-secret` sind Testparameter-/Platzhalter-Namen in Testfällen, keine verwendeten Geheimnisse.

## Testinfrastruktur und relevante Hilfsklassen

### `TestCategories`

Datei: `Rezepte.Tests/TestHelpers/TestCategories.cs`

- `Category = "Category"` (`Rezepte.Tests/TestHelpers/TestCategories.cs:8-12`)
- `OsInterface = "OsInterface"` für umgebungssensitive Tests (`Rezepte.Tests/TestHelpers/TestCategories.cs:14-19`)
- `Flaky = "Flaky"` für dokumentierte umgebungsbedingte Flakes; nur zusammen mit `OsInterface` zulässig (`Rezepte.Tests/TestHelpers/TestCategories.cs:21-26`)

### `FlakyConventionTests`

Datei: `Rezepte.Tests/TestHelpers/FlakyConventionTests.cs`

- `FlakyMarkedTests_AlwaysCarryOsInterface` — Meta-Test, der per Reflection beide Testassemblies darauf prüft, dass kein `Flaky`-Test ohne `OsInterface` existiert (`Rezepte.Tests/TestHelpers/FlakyConventionTests.cs:15-55`).
- Die Klasse wird per Compile-Link in beiden Testprojekten kompiliert (`Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:38-43`).

### `TempDirectoryCleanup`

Datei: `Rezepte.Tests/TestHelpers/TempDirectoryCleanup.cs`

- `DeleteBestEffort` — killt optional registrierte Prozesse und löscht Verzeichnisse best-effort mit bis zu 5 Versuchen; Restfehler gehen nur nach `Console.Error` (`Rezepte.Tests/TestHelpers/TempDirectoryCleanup.cs:17-63`).
- `DeleteFileBestEffort` — löscht einzelne Dateien best-effort, ebenfalls ohne Cleanup-Fehler über den Test zu legen (`Rezepte.Tests/TestHelpers/TempDirectoryCleanup.cs:65-96`).

### `RezepteAppFixture`

Datei: `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`

- Startet `Rezepte.Web` als eigenen Prozess gegen eine temporäre SQLite-Datenbank, seedet standardmäßig den Browser-Testbenutzer und räumt Prozess/Datenbank wieder ab (`Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs:10-15`).
- `InitializeAsync` löst den Publish-Pfad auf, erstellt die Datenbank, startet die Anwendung mit Retry und registriert optional den Testbenutzer (`Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs:75-106`).
- `RestartWithEmptyDatabaseAsync` startet die Anwendung mit neuer leerer Datenbank (`Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs:116-131`).
- Wichtige Konstanten: Startup-Timeout 120 s, Shutdown-Grace 5 s, maximal 3 Startversuche, Output-Ringpuffer 100 Zeilen (`Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs:26-34`).

### `PlaywrightBrowserFixture`

Datei: `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs`

- Initialisiert Playwright und startet headless Chromium (`Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs:29-46`).
- Fehlende Browser-Binaries werden als `BrowsersAvailable=false` plus `UnavailableReason` erkannt, damit abhängige Tests übersprungen statt fehlgeschlagen werden können (`Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs:6-9`, `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs:41-45`).

## Aktuell markierte OsInterface-/Flaky-Tests

Die Konvention und Klassifizierung ist in `Docs/help/os-interface-tests.md` beschrieben (`Docs/help/os-interface-tests.md:34-78`). Im aktuellen Quellstand sind u. a. folgende Klassen/Methoden markiert:

- Klassenebene in `Rezepte.Tests.Browser`: `RegisterTests`, `BlazorCleanupSmokeTests`, `ImportFileUploadPathBaseTests`, `ImportFileUploadTests`, alle `LoadingBar*BrowserTests`, `PluginIntegrityBrowserTests`, `PluginSettingsBrowserTests`, `PluginWorkspaceBrowserTests`, `RecipeSearchBrowserTests`, `SecurityTxtBrowserTests`, `ShareLinkBrowserTests` (Fundstellen z. B. `Rezepte.Tests.Browser/Auth/RegisterTests.cs:17`, `Rezepte.Tests.Browser/BlazorCleanupSmokeTests.cs:21`, `Rezepte.Tests.Browser/RecipeSearchBrowserTests.cs:13`).
- Klassenebene in `Rezepte.Tests`: `ContractExportScriptTests` (`Rezepte.Tests/ContractExport/ContractExportScriptTests.cs:15`).
- Methodenebene in `Rezepte.Tests`: `DeploymentDocumentationTests.FrameworkDependentLinuxPublish_ShouldProduceDocumentedEntrypointAndRuntimeFrameworks` (`Rezepte.Tests/Deployment/DeploymentDocumentationTests.cs:56`), zwei externe Plugin-Lade-Tests in `PluginManagerTests` (`Rezepte.Tests/Services/Import/PluginManagerTests.cs:160`, `Rezepte.Tests/Services/Import/PluginManagerTests.cs:195`) und `TempDirectoryCleanupTests.DeleteBestEffort_ProcessesToKill_KillsProcessAndDeletesDirectory` (`Rezepte.Tests/TestHelpers/TempDirectoryCleanupTests.cs:75`).
- `Flaky`: `RecipeSearchBrowserTests.DirectUrl_WithQuery_ShowsResults` (`Rezepte.Tests.Browser/RecipeSearchBrowserTests.cs:60`).

## Testklassenbestand

- `Rezepte.Tests`: 59 Dateien mit Namen `*Tests.cs` unterhalb von `Rezepte.Tests/`.
- `Rezepte.Tests.Browser`: 15 Dateien mit Namen `*Tests.cs` unterhalb von `Rezepte.Tests.Browser/`.
- Die konkrete Ausführungsmenge des Inventory-Laufs war höher als die älteren dokumentierten Baselines aus früheren Aufgaben: 897 Tests in der deterministischen Lane (davon 2 übersprungen), 15 OsInterface-Tests und 58 Browser-Tests. Das ist eine Bestandsfeststellung aus den oben verlinkten TRX-Dateien, keine Bewertung.
