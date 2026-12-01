# Tests — Plugin-Bereich und Test-Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-01, Läufe ca. 03:17–03:25 Uhr +01:00 (CET)
- Branch und Commit-ID: `task/issue-59-3e7ba63b096a4ac581879c8c021c3f62-security-f-03-integritaet-gela`, Commit `68a93dcf1d2bb4150894fd73bfe153b004f65fbe` („Security F-01: JWT-Secret und Fallback absichern (#248)", 2026-11-30 05:30:50 +0100)
- Uncommittete Änderungen im getesteten Stand: nur untracked `Docs/features/task/issue-59-3e7ba63b096a4ac581879c8c021c3f62-security-f-03-integritaet-gela/` (requirement.md und diese Bestandsaufnahme); keine Änderungen an Produktivcode, Tests oder Konfiguration
- Testumgebung und Runtime-/SDK-Versionen: .NET SDK 11.0.100 (`global.json`: `11.0.100`, `rollForward: latestFeature`), Windows 10.0.26300, RID `win-x64`, Git Bash; Testframework xunit.v3 4.0.3 mit `xunit.runner.visualstudio` über VSTest (`IsTestingPlatformApplication=false`); `Rezepte.Tests.Browser` mit Microsoft.Playwright 1.65.1 (lokal installiertes Chromium unter `%LOCALAPPDATA%\ms-playwright`)
- Ermittelte Testsuiten und Quellen der Testbefehle: `Docs/testing.md` (`dotnet test` führt lokal alle Suiten aus; CI-Filter `Category!=OsInterface`/`Category=OsInterface` aus `TestCategories`); CI-Befehle in `.github/workflows/pr-staging-ci.yml` bzw. `staging-ci.yml` (Release-Build, `Rezepte.Web` zuerst, dann `Rezepte.Tests`/`Rezepte.Tests.Browser` mit `--no-build`). Es existieren genau zwei Testprojekte in `Rezepte.sln`; `Rezepte.Updater.TestHost` ist eine ausführbare Hilfs-App, kein Testprojekt. Die unten dokumentierten Läufe wurden bewusst ohne Filter (alle Kategorien) und in Debug-Konfiguration (Projekt-Default von `dotnet test`) ausgeführt.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| 1 | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --logger "trx;LogFileName=rezepte-tests-baseline.trx" --logger "console;verbosity=normal"` | Repo-Root | 1 | 0 ausgeführt | 0 (kein Test ausgeführt) | unbekannt | [Konsolenlog](test-results/rezepte-tests-console-run1-buildfailed.log) — Build-/Setup-Fehler, siehe unten |
| 2 | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --logger "trx;LogFileName=rezepte-tests-baseline.trx" --logger "console;verbosity=normal"` | Repo-Root | 0 | 796 | 0 | 0 | [TRX](test-results/rezepte-tests-baseline.trx), [Konsolenlog](test-results/rezepte-tests-console.log) |
| 3 | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --logger "trx;LogFileName=rezepte-tests-browser-baseline.trx" --logger "console;verbosity=normal"` | Repo-Root | 0 | 45 | 0 | 0 | [TRX](test-results/rezepte-tests-browser-baseline.trx), [Konsolenlog](test-results/rezepte-tests-browser-console.log) |

Zu Lauf 1 (Infrastrukturfehler, kein Testfehler): Der direkte Build von `Rezepte.Tests` löste die Pluginprojekte `Rezepte.Import.Plugins.AIUrl`/`.AIFoto` als Projektreferenzen aus, bevor `Rezepte.Web.dll` existierte; deren `HintPath`-Referenz `..\Rezepte.Web\bin\Debug\net11.0\Rezepte.Web.dll` war nicht auflösbar (CS0234/CS0246/CS0535, MSB3245). Innerhalb desselben Laufs wurde `Rezepte.Web` anschließend über den `BuildImportPlugins`-Targetpfad gebaut; Lauf 2 mit identischem Befehl lief danach vollständig. Die CI vermeidet das durch die Reihenfolge `Rezepte.Web` → `Rezepte.Tests`. Kein Code oder Test wurde für die Bestandsaufnahme geändert.

### Nachgewiesene bestehende Testfehler

Keine. Alle ausgeführten Tests waren erfolgreich (`Rezepte.Tests`: 796/796, `Rezepte.Tests.Browser`: 45/45; TRX-Counter jeweils `failed="0" notExecuted="0"`).

### Testlücken und Ausführungsprobleme

- **Lauf 1 war kein Testlauf** (Build-/Setup-Abbruch, 0 ausgeführte Tests); der dokumentierte Baseline-Nachweis ist Lauf 2. Der Umstand ist oben gesondert erklärt.
- **Zwei `OsInterface`-Tests in `PluginManagerTests` prüfen effektiv nichts auf dieser Maschine**: `InitializeAsync_ShouldLoadPublishedExternalChefkochPluginWithoutAdjacentContractAssembly` und `InitializeAsync_ShouldLoadAllPublishedExternalOnlinePluginsWithoutAdjacentContractAssembly` (`PluginManagerTests.cs` Z. 159–244) kehren sofort zurück, wenn `external/rezepte-import-plugins-private` (bzw. `REZEPTE_EXTERNAL_PLUGINS_PATH`) nicht existiert — hier nicht vorhanden; sie zählen formal als bestanden (1 ms), nicht als übersprungen. Die Echtabdeckung des externen-Plugin-Publish-Pfads ist damit lokal unbekannt.
- **Übrige `OsInterface`-Tests liefen mit** (kein Filter aktiv): u. a. Unix-Modus-Szenarien in `PluginDirectoryRegistryTests_PendingDeletes`/`PluginPackageInstallerTests`, die unter Windows den Datei-Lock-Zweig statt `File.SetUnixFileMode` nutzen — die Unix-Modusvariante der Berechtigungsverletzungen ist unter Windows nicht ausgeführt.
- Temp-Cleanup-Warnungen im Konsolenlog („could not be deleted ... Access to the path 'Rezepte.Import.*.dll' is denied") sind bekannte Cleanup-Reste durch geladene Assemblies, keine Testfehler.
- Keine deaktivierten oder abgebrochenen Tests festgestellt; keine Skipped-Einträge in den TRX-Reports.

## Testklassen

Plugin-relevante Testdateien unter `Rezepte.Tests/Services/Import/` (Konvention: `Plugin*Tests.cs`, Registry-Tests gesplittet als `PluginDirectoryRegistryTests_<Area>.cs`):

### `PluginManagerTests` (`PluginManagerTests.cs`, 853 Zeilen)
- `InitializeAsync_ShouldDiscoverExternalPluginDirectlyUnderPlugins` — Discovery flacher `*.dll` im Plugin-Root
- `InitializeAsync_ShouldDiscoverExternalPluginFromSubfolderWithAdjacentAbstractionsAssembly` — Discovery aus `plugins/<Name>/`
- `InitializeAsync_ShouldDiscoverExternalPluginFromApplicationBaseDirectory` — zweiter Plugin-Root `{BaseDirectory}/plugins`
- `InitializeAsync_ShouldMarkBrokenDllAsLoadFailed` — Fehlerstatus `loadfailed:<name>` für defekte DLLs
- `InitializeAsync_ShouldIgnoreAdjacentContractAssemblyWithoutPlugin` — `Rezepte.Import.Abstractions.dll` erzeugt keinen Deskriptor
- `InitializeAsync_ShouldDiscoverProductiveExternalImportPlugins` — Repo-Plugins `ai-foto`, `ai-url`, `backup`
- `InitializeAsync_ShouldUseDefaultPriorityForInitialOrder`, `..._ShouldKeepExistingOrderAndAppendNewPlugins`, `..._ShouldRecreatePluginSettingAfterRemoval` — `SynchronizeSettingsAsync`-Verhalten
- `InitializeAsync_ShouldMarkPluginWithInvalidHandlerTypeAsIncompatible` — `Incompatible`-Status
- `InitializeAsync_ShouldMarkPreviouslyConfiguredPluginAsMissing` — `Missing`-Status
- `InitializeAsync_ShouldExcludePendingDeleteDirectories`, `..._ShouldIgnoreWorkDirectory`, `..._ShouldSelectCurrentVersionedDirectory`, `..._ShouldShadowFlatDirectory_WhenVersionedExists`, `..._ShouldCleanPendingDirectoriesOnSuccessfulInit` — Ausschlüsse/Selektion über `PluginDirectoryRegistry`
- `DiscoverFromDirectory_ShouldNotKeepAssembliesLoadedFromTemporaryDirectory` — collectible LoadContext-Unload (deckt den Validator-Pfad ab)
- `GetActiveHandlersAsync_ShouldNotInstantiateDisabledPlugins` — nur Enabled+Loaded erzeugen Handler
- `GetPluginsUsabilityAsync_*` (3 Tests) — Usability-Abfrage

### `PluginDirectoryRegistryTests_<Area>` (6 Dateien + `PluginDirectoryRegistryTestsBase.cs`)
- `_IsManagedRoot` (4 Tests), `_Names` (2 Tests), `_Marking` (3 Tests), `_EffectiveSelection` (3 Tests), `_Exclusions` (3 Tests), `_State` (3 Tests), `_PendingDeletes` (5 Tests) — State-File, Versionsnamen, Ausschlusslogik, Pending-Delete-Lifecycle inkl. gelockter Verzeichnisse (Windows-Lock bzw. `File.SetUnixFileMode` unter Unix)

### `PluginPackageValidatorTests` (`PluginPackageValidatorTests.cs`)
- `ValidateAsync_ShouldRejectZipPathTraversal`, `..._ShouldAcceptMultiplePluginSubdirectoriesWhenDiscoverySucceeds`, `..._ShouldPropagateWorkspaceException_WhenWorkDirectoryUnavailable`, `..._ShouldDeleteExtractedRoot_WhenCancelled` — ZIP-Prüfpfad (Traversal-Schutz, Discovery, Workspace-Fehler)

### `PluginPackageInstallerTests` (`PluginPackageInstallerTests.cs`)
- 11 Tests: versionierte Installation, Pending-Deletion der Vorgänger, Drop derselben Quelle, Rollback bei Reload-/Kopierfehlern, Shadowing flacher Verzeichnisse, Persistenzverhalten bei Löschfehlern (Unix-Modus-Variante), Backup-Räumung, `InstallFailed` bei fehlendem Workspace

### `PluginUpdateServiceTests*` (4 Dateien + `PluginUpdateServiceTestsBase.cs`)
- `CheckForUpdatesAsync_Should*` — deaktivierte Quellen, Retry fehlgeschlagener Releases, getrenntes Reload-Fehler-Tracking, ReleaseTag/SourceKey-Übergabe, Gate-Serialisierung
- `CheckSourceForUpdatesAsync_Should*` — Install/NoUpdate/Retry/Kein-Release/Kein-ZIP/Privat-ohne-PAT/Install-Fehler/unerwartete Exception/Workspace-Fehler, Vorbedingungen (unbekannt/deaktiviert/nicht bestätigt), Serialisierung des CheckGate

### `GitHubReleaseClientTests` (`GitHubReleaseClientTests.cs`)
- `GetLatestReleaseAsync_ShouldUseAssetApiUrlForDownload`, `DownloadAssetAsync_ShouldRequestAssetApiUrlAsOctetStream`, `..._ShouldRetryRetryAfterRateLimitAndThenSucceed`, `..._ShouldThrowDedicatedRateLimitExceptionForRateLimitedForbidden` — HTTP-Verhalten inkl. Rate-Limit

### `PluginSettingsServiceTests*` (3 Dateien + `PluginSettingsServiceTestsBase.cs`)
- Aktivierung/Reihenfolge, Quellenverwaltung (Kanonisierung, Trust-Pflicht, Admin-Prüfung), Usability-Befüllung, `RemovePluginAsync` (nur `Missing`), `CheckSourceForUpdatesAsync`-Delegation

### `PluginWorkspaceProviderTests` (`PluginWorkspaceProviderTests.cs`)
- Kandidatenreihenfolge WorkDirectory/Temp/`plugins/.work`, Fehlerpfad `PluginWorkspaceException`, Stale-Cleanup

### `PluginSourceReleaseTests` / `PluginSourceReleaseMigrationTests`
- `GitHubRepository.Parse`-Kanonisierung, `GitHubReleaseInfo.FindZipAsset` (variable ZIP-Namen), Migration der Reload-Spalten

### Browser-Suite (`Rezepte.Tests.Browser`)
- `PluginSettingsBrowserTests` — Plugin-/Quellen-UI: Info-Text, Update-Button-Verhalten (PAT fehlt, Quelle deaktiviert, bereits installiert), Entfernen von `Missing`-Plugins
- `PluginWorkspaceBrowserTests` — Update-Installation über `plugins/.work`-Fallback bei defektem System-Temp; Fehleranzeige bei vollständigem Workspace-Ausfall

## Hilfsmethoden und Test-Doubles

### `PluginManagerTests.PluginWorkspace` (privat, `PluginManagerTests.cs` Z. 709–852)
- `Create()`/`CreateWithoutPluginRoot()` — Temp-ContentRoot mit/ohne `plugins`-Root
- `CopyFixturePlugin(targetDirectory)` — kopiert `Rezepte.Tests.PluginFixture.dll` + `Rezepte.Import.Abstractions.dll` aus dem Test-Output
- `CopyProductivePlugins()` — kopiert die drei produktiven Plugin-DLLs in eigene Unterverzeichnisse
- `CopyOutputAssembly(fileName, targetDirectory)` — Assembly-Kopie aus `AppContext.BaseDirectory`
- `PublishExternalPlugin(projectName)` — `dotnet publish` externer Plugin-Repos (nur `OsInterface`-Tests)
- `ExternalPluginRepositoryExists()`, `ReadChefkochFixture()`, `GetExternalPluginRepositoryRoot()` — externes Repo via `REZEPTE_EXTERNAL_PLUGINS_PATH` bzw. `external/rezepte-import-plugins-private`

### `PluginDirectoryRegistryTestsBase`
- `CreateRegistry(TempWorkspace)` — Registry gegen `TestHostEnvironment` im Temp-Root
- `TempWorkspace` — Temp-Root + `plugins`-Root, `Dispose` via `TempDirectoryCleanup`

### `PluginUpdateServiceTestsBase`
- `CreateDb()` — InMemory `RezepteDbContext`
- `AddSource(...)` — `PluginSource`-Fixture
- `CreateSut(...)` — Service mit Fakes: `FakeSecretStore`, Gated/Fake `IGitHubReleaseClient` (`DownloadAssetAsync` schreibt Fixture-ZIP), erfolgreiche/fehlschlagende `IPluginPackageInstaller`-Doubles, `StubWorkspaceProvider`

### Weitere Doubles und Helfer
- `StubWorkspaceProvider` (`StubWorkspaceProvider.cs`) — legt echte Arbeitsverzeichnisse unter einer Basis an
- `ThrowingWorkspaceProvider` (`ThrowingWorkspaceProvider.cs`) — wirft konfigurierte Exception (Workspace-Fehlerpfade)
- `TempDirectoryCleanup` (`Rezepte.Tests/TestHelpers/TempDirectoryCleanup.cs`) — best-effort Löschung mit Retries
- `TestCategories` (`Rezepte.Tests/TestHelpers/TestCategories.cs`) — Trait-Namen `Category`, `OsInterface`, `Flaky`
- `Rezepte.Tests.PluginFixture/TestImportPlugin.cs` — Fixture-Plugin (`external-test-plugin`, `invalid-handler-plugin`, `throwing-usability-plugin`)
- `File.SetUnixFileMode`-Nutzung in `PluginDirectoryRegistryTests_PendingDeletes.cs` (Z. 48, 68) und `PluginPackageInstallerTests.cs` (Z. 245, 267) — vorhandenes Muster für Berechtigungsszenarien unter Unix

### Nicht vorhandene Abdeckung (anforderungsbezogen)
- Keine Tests für Integritäts-/Hash-/Signaturverifikation — es gibt keinen solchen Codepfad.
- Keine Tests für Dateirechte-Vorgaben auf `plugins/` (nur Unix-Modus als Test-Hilfsmittel für Lösch-/Kopierfehler).
