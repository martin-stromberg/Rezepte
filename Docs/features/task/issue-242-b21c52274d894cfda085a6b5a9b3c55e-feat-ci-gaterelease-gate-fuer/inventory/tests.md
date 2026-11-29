# Bestandsaufnahme: Tests

## Test-Ausgangszustand vor der Umsetzung

- **Zeitpunkt:** 2026-11-29, ca. 19:47–19:53 Uhr +0100 (CET)
- **Branch und Commit-ID:** `task/issue-242-b21c52274d894cfda085a6b5a9b3c55e-feat-ci-gaterelease-gate-fuer` @ `bf5a8d0e47578e1876a1ceb3e9fa2a766d15dc02` („Backmerge from main to staging (#241)")
- **Uncommittete Änderungen im getesteten Stand:** nur das untracked Feature-Verzeichnis `Docs/features/task/issue-242-…-feat-ci-gaterelease-gate-fuer/` (`requirement.md`, `todo.md`, diese `inventory/`)-Artefakte — keine Codeänderungen. Test-Artefakte (`Rezepte.Tests/TestResults/`, `playwright-traces/`, `browser-app-logs/`) sind gitignored.
- **Testumgebung und Runtime-/SDK-Versionen:** Windows (Git Bash), .NET SDK `11.0.100` (`global.json` pinnt `11.0.100`, `rollForward: latestFeature`), Node `v24.15.0`, Playwright-Browser lokal installiert (`ms-playwright`-Cache: u. a. `chromium-1255`).
- **Ermittelte Testsuiten und Quellen der Testbefehle:**
  - `Rezepte.Tests` (xunit.v3) — deterministische Lane `--filter "Category!=OsInterface"` und `OsInterface`-Subset; Befehle aus `Docs/testing.md` (Z. 15–21) und den CI-Workflows `pr-staging-ci.yml`/`staging-ci.yml` (`build-and-test`/`browser-tests`-Jobs).
  - `Rezepte.Tests.Browser` (xunit.v3 + Playwright/Chromium) — Befehl aus `Docs/testing.md` (Z. 29–33) und dem `browser-tests`-Job.
  - `Rezepte.Tests.PluginFixture` ist **kein** Testprojekt (Klassenbibliothek ohne xUnit-Referenz — Fixture-Plugin für `PluginManagerTests`); `Rezepte.Updater.TestHost` ist eine Test-Host-App, ebenfalls ohne Tests.
  - Es existiert **keine** Testsuite zur Validierung der Workflow-YAMLs (kein `actionlint`, kein Hook unter `.githooks/` prüft `.github/workflows/`).

### Vorbereitende Builds (alle erfolgreich, Exit 0)

1. `dotnet restore Rezepte.sln`
2. `dotnet build Rezepte.Web/Rezepte.Web.csproj --configuration Release --no-restore` (0 Warnungen, 0 Fehler)
3. `dotnet build Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-restore` (0 Warnungen, 0 Fehler)
4. `dotnet build Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-restore`
5. `dotnet publish Rezepte.Web/Rezepte.Web.csproj --configuration Release --no-restore` (Publish-Output für `RezepteAppFixture`)

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| 1 — deterministische Lane | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --logger "trx;LogFileName=inventory-baseline-deterministic.trx" --logger "console;verbosity=normal"` | Repo-Root | 0 | 779 | 0 | 0 (laut TRX/Konsole) | [TRX](test-results/inventory-baseline-deterministic.trx) |
| 2 — OsInterface-Subset | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category=OsInterface" --logger "trx;LogFileName=inventory-baseline-osinterface.trx" --logger "console;verbosity=normal"` | Repo-Root | 0 | 15 | 0 | 0 (laut TRX/Konsole) | [TRX](test-results/inventory-baseline-osinterface.trx) |
| 3 — Browser-Tests | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build --logger "trx;LogFileName=inventory-baseline-browser.trx" --logger "console;verbosity=normal"` | Repo-Root | 0 | 37 | 0 | 0 (laut TRX/Konsole) | [TRX](test-results/inventory-baseline-browser.trx), [Konsole](test-results/browser-tests-console.log) |

Gesamt: **831 Tests, alle bestanden, keine Fehlschläge, keine übersprungenen Tests.**

### Nachgewiesene bestehende Testfehler

**Keine.** Alle drei Suiten liefen im Ausgangslauf vollständig grün (Exit 0).
Damit gilt: Tritt bei späteren Arbeiten ein Fehlschlag in einem dieser Tests auf,
ist er **nicht** als preexisting belegt und muss untersucht werden.

### Testlücken und Ausführungsprobleme

- **Coverage-Gate (Gate 5) und Contract-Export** wurden lokal nicht ausgeführt —
  sie sind Workflow-Schritte (ReportGenerator/70-%-Threshold,
  `Export-ImportContract.ps1` mit ApiCompat), keine `dotnet test`-Suiten; für die
  Bestandsaufnahme nicht relevant, aber der Vollständigkeit halber vermerkt.
- **Keine Workflow-Validierungs-Tests:** Es gibt im Repo keinen Test/Lint für die
  GitHub-Actions-YAMLs — die in der Anforderung genannte Verifikation
  (YAML-Korrektheit, Check-Verhalten auf echten PRs) hat aktuell keine
  lokale automatisierbare Entsprechung.
- Während Laufs 1 schrieb `TempDirectoryCleanup` mehrfach `Console.Error`-Zeilen
  („could not be deleted after 5 attempts: Access to the path '…dll' is denied")
  — dokumentiertes, nie-werfendes Cleanup-Verhalten (`DeleteBestEffort`,
  `Docs/help/os-interface-tests.md` Z. 216–218); betroffene Tests bestanden
  trotzdem. Kein Testfehler, keine Infrastrukturblockade.

## Testklassen (für die Anforderung relevante Umfelder)

Die Anforderung ist ein reines CI-/Infrastruktur-Feature — **kein
Anwendungstest ist inhaltlich betroffen**. Relevant sind nur Tests, die
Workflow-Hilfsmittel prüfen, die auch die Gate-Vorgänger nutzen:

### `Rezepte.Tests.ContractExport.ContractExportScriptTests`

- `ExportFailsFastWhenDirectoryBuildPropsIsMissing`, `ExportFailsFastWhenRequiredPluginSdkPathIsMissing`, `ExportFailsFastWhenUnexpectedContractFileExists`, `ExportFailsFastWhenSensitiveContractFileExists`, `ExportFailsFastWhenParameterVersionDiffersFromDirectoryBuildProps`, `ExportIsReproducibleForSameSourcesAndCommit`, `ExportIgnoresBuildArtifactsInContractDirectories`, `ExportCreatesManifestWithSafeRelativePathsAndHashes`, `ExportedBaselineAssembliesUseContractVersion`, `ExportedWorkspaceBuildsOutsideRepository`, `ExportUsesLatestStoredApiCompatBaselineBelowCurrentVersion` — prüfen `scripts/Export-ImportContract.ps1` (Schritt in `build-and-test` und `prerelease`), alle `OsInterface`-markiert, im Baseline-Lauf 2 grün.

### `FlakyConventionTests` (per `<Compile Include>`-Link in `Rezepte.Tests` und `Rezepte.Tests.Browser`)

- Scannt die eigene Assembly und sichert die Lane-Konvention ab (`Flaky` nur in Kombination mit `OsInterface`, nie in der regulären Lane) — relevant, weil die Gate-Aggregation auf dieser Lane-Trennung aufbaut.

## Hilfsmethoden / Test-Hilfsmittel

### `Rezepte.Tests/TestHelpers/TestCategories.cs`

- `Category`/`OsInterface`/`Flaky`-Trait-Konstanten — Grundlage der
  `--filter`-Lane-Trennung, die die Gate-Aggregation referenziert.

### `Rezepte.Tests/TestHelpers/TempDirectoryCleanup.cs`

- `DeleteBestEffort`/`DeleteFileBestEffort` — nie-werfendes Cleanup (Kill vor
  Delete, Retry/Backoff); erklärt die harmlosen `Console.Error`-Zeilen in Lauf 1.

### `scripts/Retry-FlakyTests.ps1`, `scripts/Analyze-FlakyTestResults.ps1`

- Flaky-Einmal-Retry bzw. Flake-Statistik/Quarantäne-Report — Schritte des
  `browser-tests`-Jobs (außerhalb der Gate-Aggregation).

### `Rezepte.Tests.Browser`-Infrastruktur (`RezepteAppFixture`, `PlaywrightTraces`, `GitHubStubServer`)

- Startet echte Kestrel-Kindprozesse gegen den Publish-Output — läuft lokal
  unter Windows erfolgreich (Lauf 3), ist in CI aber bewusst best-effort.
