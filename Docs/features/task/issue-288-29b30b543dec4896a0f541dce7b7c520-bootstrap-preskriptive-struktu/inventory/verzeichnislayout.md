# Verzeichnislayout des Repositorys

Stand: 2026-12-28, Branch `task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu`, Commit `890af6b`.
Quelle: `git ls-files` (841 getrackte Dateien) und Dateisystem-Abgleich.

## Solution und Projekte

`Rezepte.sln` enthält 11 Projekte (`.csproj`), alle unter Projektwurzel-Verzeichnissen:

| Projektverzeichnis | Rolle | Getrackte Dateien |
|---|---|---|
| `Rezepte.Web/` | Hauptanwendung (Blazor, API, Services, EF Core) | 367 (inkl. 56 Migrationen, 24 Dateien in `wwwroot`) |
| `Rezepte.Import.Abstractions/` | Import-Verträge (Interfaces, Ergebnis-/Datenmodelle) | 14 |
| `Rezepte.Import.PluginSdk/` | Isoliert baubare Parser-/URL-Hilfen für Plugins | 4 |
| `Rezepte.Import.Plugins.Backup/` | Backup-Import-Plugin | 2 |
| `Rezepte.Import.Plugins.AIFoto/` | KI-Foto-Import-Plugin | 3 |
| `Rezepte.Import.Plugins.AIUrl/` | KI-Webseiten-Import-Plugin | 3 |
| `Rezepte.Tests/` | Unit-/Komponenten-/Service-Tests (xunit.v3, bUnit) | 153 |
| `Rezepte.Tests.Browser/` | Browser-/E2E-Tests (Playwright) | 48 |
| `Rezepte.Tests.PluginFixture/` | Test-Fixture: `TestImportPlugin.cs` + csproj | 2 |
| `Rezepte.Tests.PhotoImportPlugin/` | Test-Plugin für Foto-Import | 3 |
| `Rezepte.Updater.TestHost/` | Testhost für Auto-Update-Prozess | 5 |

Hinweis: Die Projekte liegen flach in der Repository-Wurzel (kein `src/`- oder `tests/`-Ordner). Die Namenskonvention ist Präfix `Rezepte.` plus Verantwortungssuffix.

## Verzeichnisse auf oberster Ebene (Repository-Wurzel)

| Verzeichnis / Datei | Inhalt | Anmerkung |
|---|---|---|
| `.claude/` | Claude-Code-Konfiguration | nicht getrackt (`??` in `git status`) |
| `.githooks/` | pre-commit/pre-push und Prüfskripte (Python/PowerShell) | 11 Dateien |
| `.github/` | Workflows (11), Actions (3), Issue-Templates (3), `copilot-instructions.md`, `dependabot.yml` | |
| `Docs/` | Dokumentation, Feature-/Projektartefakte, Screenshots | Groß geschrieben, siehe [dokumentation.md](dokumentation.md) |
| `site/` | Statische Projektseite (`index.html`, `assets/`, `screenshots/` als `.webp`) | 10 Dateien; separate Website, siehe [skripte-konfiguration.md](skripte-konfiguration.md) |
| `scripts/` | PowerShell-/Node-Skripte, `lib/`, `screenshots/` | 16 Dateien, siehe [skripte-konfiguration.md](skripte-konfiguration.md) |
| `lib/nuget/` | Eine lokale NuGet-Paketdatei `msTools.Updater.0.10.4.nupkg` | siehe [skripte-konfiguration.md](skripte-konfiguration.md) |
| `contract-baselines/import-contract/` | Baseline-DLLs `0.2.0` und `0.3.0` (Import-Vertrag) | 4 Binärdateien |
| `Rezepte.sln`, `Directory.Build.props`, `global.json`, `NuGet.config` | Build-Konfiguration | |
| `package.json`, `package-lock.json`, `release.config.js` | Node-Tooling (semantic-release bzw. Screenshot-/Site-Skripte) | |
| `CLAUDE.md`, `README.md`, `THIRD-PARTY-NOTICES.md`, `LICENSE` | Root-Dokumente | Kein `AGENTS.md` vorhanden (`ls AGENTS.md` → nicht vorhanden) |
| `changes.log` | Änderungslog im Root (44,7 KB) | getrackt; daneben `Docs/RELEASE_NOTES.md` |
| `issue.md` | Lokale Issue-Datei im Root | **nicht getrackt**, durch `.gitignore` Zeile 409 ignoriert (siehe Hinweis unten) |
| `.editorconfig`, `.gitattributes`, `.gitignore` | Repo-Konfiguration | |

Hinweis zu `issue.md`: Die Datei ist nicht getrackt (`git ls-files --error-unmatch issue.md` → nicht bekannt) und wird durch `.gitignore:409` ignoriert (`git check-ignore -v issue.md`). Sie liegt damit im Root, ohne versioniert zu sein.

## Verzeichnisse innerhalb `Rezepte.Web/` (Ebene 1)

Dateianzahl = getrackte Dateien; "direkt" = Dateien unmittelbar im Verzeichnis.

| Verzeichnis | direkt | gesamt | Inhalt (Kurz) |
|---|---|---|---|
| `Assets/Fonts/` | 0 | 2 | Font `NotoEmoji-Regular.ttf` + `OFL.txt` (Lizenz) |
| `Components/` | 4 | 61 | `App.razor`, `Routes.razor`, `RedirectToLogin.razor`, `_Imports.razor` + Unterordner |
| `Components/Layout/` | 5 | 5 | Layouts, LoadingBar |
| `Components/Pages/` | 19 | 19 | Seiten (Razor-Routen) |
| `Components/Settings/` | 12 | 12 | Einstellungs-Komponenten (inkl. `UsageStats.razor`, `SecurityTxtSettings.razor`) |
| `Components/Shared/` | 21 | 21 | Wiederverwendbare Dialoge/Komponenten, plus `.cs`-Hilfsklassen (`CollectionImportSelectionState.cs`, `ImageCropperUploadResult.cs`) |
| `Configuration/` | 14 | 14 | Options-/Settings-Klassen |
| `Contracts/` | 2 | 2 | Request-/Response-Records (`AuthDtos.cs`, `UserDtos.cs`) |
| `Controllers/` | 20 | 20 | API-Controller |
| `Data/` | 1 | 1 | `RezepteDbContext.cs` |
| `DemoData/` | 1 | 1 | `demo-images.zip` (4,06 MB) |
| `Dto/` | 1 | 1 | `UserStatsDto.cs` |
| `Dtos/` | 2 | 2 | `ScheduledRecipeDto.cs`, `SecurityTxtSettings.cs` |
| `Entities/` | 19 | 19 | EF-Core-Entitäten |
| `Extensions/` | 11 | 11 | Erweiterungsmethoden, DI-Registrierung (`ServiceCollectionExtensions.cs`) |
| `Health/` | 2 | 2 | Health Checks |
| `Middleware/` | 2 | 2 | Middleware |
| `Migrations/` | 56 | 56 | EF-Core-Migrationen |
| `Models/` | 1 | 1 | `CalendarEventDto.cs` |
| `Properties/` | 1 | 1 | `launchSettings.json` |
| `Resources/` | 2 | 2 | `UiStrings.cs`, `UiStrings.resx` |
| `Security/` | 8 | 8 | Sicherheitskomponenten (Hashing, Keys, RemoteUrlGuard, …) |
| `Services/` | 39 | 127 | Fachlogik + Infrastruktur, Unterordner siehe unten |
| `Telemetry/` | 1 | 1 | `TelemetryRedactionProcessor.cs` |
| `ViewModels/` | 3 | 3 | ViewModels für Settings/User |
| `wwwroot/` | 0 | (Assets) | Statische Dateien: `css`, `js` (8), `icons` (4), `lib/` (Vendor: bootstrap, bootstrap-icons, cropperjs) |
| Root-Dateien | 6 | 6 | `Program.cs`, `GlobalUsings.cs`, `ApplicationVersion.cs`, `Rezepte.Web.csproj`, `appsettings.json`, `appsettings.Development.json` |

Laufzeit-Verzeichnisse (nicht getrackt, per `.gitignore` ignoriert, bzw. leer und daher nicht in Git):
- `Rezepte.Web/plugins/` existiert auf Platte (ignoriert durch `.gitignore` Zeile 418: `/Rezepte.Web/plugins/`); enthält `.install-state.json` und mehrere `.install-state.json.*.tmp`-Dateien mit Zeitstempel 09:16 (Testlauf, siehe [tests.md](tests.md)).
- `Rezepte.Web/updates/` ist ignoriert (`.gitignore` Zeile 412) und enthält leere Unterordner `pending/` und `staging/` (Platte).
- `Rezepte.Web/exports/` existiert auf Platte als leerer Ordner; wird von `ExportJobFileStore.cs` zur Laufzeit verwendet (`Path.Combine(ContentRootPath, "exports")`). Die Ignorierung in `.gitignore` ist für diesen Pfad nicht vorhanden (Git trackt leere Ordner ohnehin nicht).

Empty-Dir-Check (Platte, ohne bin/obj/node_modules): genau diese drei Ordner (`Rezepte.Web/exports`, `Rezepte.Web/updates/pending`, `Rezepte.Web/updates/staging`) sind leer.

## Verzeichnisse innerhalb `Rezepte.Tests/` (Ebene 1)

| Verzeichnis | getrackte Dateien | Spiegelt Quellverzeichnis |
|---|---|---|
| `Components/` (inkl. `Shared/`) | 16 (+1) | `Rezepte.Web/Components/` (teilweise) |
| `Controllers/` | 16 | `Rezepte.Web/Controllers/` |
| `Services/` | 77 direkt+Unter | `Rezepte.Web/Services/` |
| `Services/Import/` | 39 | `Rezepte.Web/Services/Import/` |
| `Services/BackgroundJobs/` | 3 | `Rezepte.Web/Services/BackgroundJobs/` |
| `Services/Http/` | 2 | `Rezepte.Web/Services/Http/` |
| `Services/Validation/` | 1 | `Rezepte.Web/Services/Validation/` |
| `Security/` | 7 | `Rezepte.Web/Security/` |
| `Deployment/` | 5 | — (prüft Build/Deployment-Artefakte, Dokumentation) |
| `ContractExport/` | 1 | — (testet `scripts/Export-ImportContract.ps1`) |
| `Scripts/` | 1 | — (testet `scripts/Test-RuntimePatchLevel.ps1`) |
| `Extensions/` | 4 | `Rezepte.Web/Extensions/` |
| `Health/` | 2 | `Rezepte.Web/Health/` |
| `Telemetry/` | 1 | `Rezepte.Web/Telemetry/` |
| `ViewModels/` | 3 | `Rezepte.Web/ViewModels/` |
| `TestHelpers/` | 16 | — (gemeinsame Test-Hilfsklassen) |
| `TestSupport/` | 3 | — (WebApplicationFactory-Varianten, FixedTimeProvider) |

Es gibt keine Testverzeichnisse ohne korrespondierenden Quellbereich außer den oben markierten Spezialordnern (`Deployment`, `ContractExport`, `Scripts`, `TestHelpers`, `TestSupport`).

## Verzeichnisse innerhalb `Rezepte.Tests.Browser/`

`Auth/` (3), `Infrastructure/` (29), Testklassen direkt im Projektverzeichnis (16). Der Ordner `Auth/` enthält Page-Objects (`LoginPage.cs`, `RegisterPage.cs`) und `RegisterTests.cs`; Page-Objects sind teils in `Infrastructure/` (`SecurityTxtPageObject.cs`, `ShareLinkPageObject.cs`, `LoadingBarPageObject.cs`, `PluginSettingsPageObject.cs`) und teils in `Auth/` abgelegt.
