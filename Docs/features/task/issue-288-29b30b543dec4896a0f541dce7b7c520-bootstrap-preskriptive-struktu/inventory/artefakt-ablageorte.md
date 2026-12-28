# Ablageorte der Artefaktarten

Stand: 2026-12-28. Erfasst je Artefaktart, welche Verzeichnisse tatsächlich verwendet werden (Stichprobe über `git ls-files` und Dateinamen; Zählung über `.cs`/`.razor`-Dateien mit Präfix `Rezepte.Web/`).

## DTOs / Contracts / Request-Response-Records

Es existieren **vier Verzeichnisse im Projekt `Rezepte.Web`** sowie **ein Vertragsprojekt** für Import-DTOs:

| Verzeichnis | Dateien | Typen (Datei → Namespace) | Verwendet von (Auswahl, Referenzen über `*.cs`/`*.razor`) |
|---|---|---|---|
| `Rezepte.Web/Contracts/` | `AuthDtos.cs` | `RegisterRequest`, `LoginRequest`, `AuthResponse` → `Rezepte.Web.Contracts` | `RegisterRequest`, `AuthResponse`: `Controllers/AuthController.cs`. `LoginRequest`: keine Referenz außerhalb der Definitionsdatei. |
| `Rezepte.Web/Contracts/` | `UserDtos.cs` | `UserProfileDto`, `UpdateProfileRequest`, `ChangePasswordRequest` → `Rezepte.Web.Contracts` | `Controllers/UsersController.cs`, `ViewModels/UserProfileViewModel.cs` |
| `Rezepte.Web/Dto/` | `UserStatsDto.cs` | `UserStatsDto` → `Rezepte.Web.Dto` (Singular) | `Components/Settings/UsageStats.razor`, `Controllers/UserStatsController.cs` |
| `Rezepte.Web/Dtos/` | `ScheduledRecipeDto.cs` | `ScheduledRecipeDto` → `Rezepte.Web.Dtos` | **keine Referenz** außerhalb der Definitionsdatei (`*.cs`/`*.razor`) |
| `Rezepte.Web/Dtos/` | `SecurityTxtSettings.cs` | `SecurityTxtSettings` (record) → `Rezepte.Web.Dtos` | `Services/SecurityTxtSettingsService.cs`, `Services/SettingsService.cs`, `Services/SecurityTxtRenderer.cs`, `Controllers/SecurityTxtController.cs`, `Controllers/SettingsController.cs`, `Components/Settings/SecurityTxtSettings.razor`, `Components/Pages/Settings.razor` u. a. |
| `Rezepte.Web/Models/` | `CalendarEventDto.cs` | `CalendarEventDto` → `Rezepte.Web.Models` | `Components/Pages/Calendar.razor`, `Components/Pages/RecipePage.razor`, `Components/Shared/CalendarEventDialog.razor`, Test `Rezepte.Tests/Components/CalendarEventDialogTests.cs` |
| `Rezepte.Import.Abstractions/` | 14 Dateien, u. a. `ImportedRecipe.cs`, `ImportedIngredient.cs`, `ImportResult.cs`, `ImportCollectionModels.cs` | `Rezepte.Import.Abstractions` | Vertragsprojekt für Import-Plugins; Hauptdokument `Docs/project-structure.md` beschreibt es als „Gemeinsame Verträge und DTOs für Import-Plugins“ |

Fakt: Der Namespace von `Dto/UserStatsDto.cs` ist `Rezepte.Web.Dto` (Singular), der von `Dtos/*` ist `Rezepte.Web.Dtos`. `Dtos/ScheduledRecipeDto.cs` verwendet eine Block-Namespace-Schreibweise (`namespace Rezepte.Web.Dtos { ... }`); die übrigen DTO-Dateien verwenden File-Scoped-Namespaces (`namespace X;`).

Zusätzlich: `Rezepte.Web/ViewModels/` (3 Dateien) enthält ViewModels und verwendet die Typen aus `Contracts/`.

## Services und Interfaces

- Ablage: flach in `Rezepte.Web/Services/` (39 direkte Dateien). Interfaces liegen **neben** ihren Implementierungen (`ISettingsService.cs` + `SettingsService.cs`), es gibt kein `Interfaces/`-Verzeichnis.
- Unterordner: `Services/BackgroundJobs/` (8 Dateien, inkl. `Handlers/` mit 3 Dateien), `Services/Http/` (2), `Services/Import/` (19 direkt, plus `Plugins/` mit 49 Dateien), `Services/Updates/` (4), `Services/Validation/` (3).
- Besonderheit: `Services/IRecipeService.cs` enthält **nur** `using Rezepte.Web.Entities;` (29 Byte). Das Interface `IRecipeService` ist in `Services/RecipeService.cs` (Zeile 16) definiert.
- Demo-Daten-Logik: `Services/DemoRecipe.cs`, `Services/DemoCookbook.cs`, `Services/DemoDataSeeder.cs`, `Services/DemoDataSource.cs`, `Services/IDemoDataSeeder.cs` (siehe [parallelstrukturen.md](parallelstrukturen.md), Abschnitt Demo-Daten).
- SecurityTxt: `Services/ISecurityTxtSettingsService.cs`, `Services/SecurityTxtSettingsService.cs`, `Services/ISecurityTxtRenderer.cs`, `Services/SecurityTxtRenderer.cs` (flach in `Services/`); zugehöriger Record in `Dtos/SecurityTxtSettings.cs`.

## Import-Pipeline (Host und Plugins)

| Artefakt | Ablageort (Host) | Ablageort (Projekte) |
|---|---|---|
| Import-Verträge / Plugin-Interfaces | — | `Rezepte.Import.Abstractions/` (`IImportPlugin.cs`, `IImportHandler.cs`, …) |
| Parser-Basisklassen und Ingredient-Modell | `Services/Import/ImportParserBase.cs`, `Services/Import/ParsedIngredient.cs` | `Rezepte.Import.PluginSdk/ImportParserBase.cs`, `Rezepte.Import.PluginSdk/ParsedIngredient.cs` (**Duplikate**, siehe [parallelstrukturen.md](parallelstrukturen.md)) |
| Plugin-Infrastruktur (Manager, Installer, Validator, Integrität, Settings, Updates) | `Services/Import/Plugins/` (49 Dateien) | — |
| Import-Orchestrierung, Session, Persistenz | `Services/Import/` (`ImportOrchestrator.cs`, `ImportSessionService.cs`, `ImportedRecipePersister.cs`, …) | — |
| Plugin-Implementierungen | — | `Rezepte.Import.Plugins.Backup/`, `Rezepte.Import.Plugins.AIFoto/`, `Rezepte.Import.Plugins.AIUrl/` |
| Plugin-Testfixturen | — | `Rezepte.Tests.PluginFixture/`, `Rezepte.Tests.PhotoImportPlugin/` |

## Entities und Datenzugriff

- `Rezepte.Web/Entities/` (19 Dateien, flach), DbContext in `Rezepte.Web/Data/RezepteDbContext.cs` (1 Datei), Migrationen in `Rezepte.Web/Migrations/` (56 Dateien). Keine Entitäten außerhalb von `Entities/`.

## Controller

- `Rezepte.Web/Controllers/` (20 Dateien, flach). Namenskonvention `XxxController.cs`; `ApiControllerBase.cs` als Basisklasse. Sonderfall: `ImportTestController.cs` (Route `api/import`).

## UI-Komponenten (Blazor / Razor)

- Seiten: `Components/Pages/` (19 Dateien, Razor-Routen).
- Einstellungen: `Components/Settings/` (12 Dateien).
- Layouts: `Components/Layout/` (5 Dateien).
- Wiederverwendbare Komponenten: `Components/Shared/` (21 Dateien, darunter 2 C#-Klassen `CollectionImportSelectionState.cs`, `ImageCropperUploadResult.cs` im Namespace `Rezepte.Web.Components.Shared`).
- Root der Komponenten: `App.razor`, `Routes.razor`, `RedirectToLogin.razor`, `_Imports.razor` (4 Dateien direkt).
- Zusatz-Ablage für UI-nahe Modelle: `Rezepte.Web/ViewModels/` (3 Dateien).
- Ressourcen (UI-Lokalisierung): `Rezepte.Web/Resources/UiStrings.cs`, `UiStrings.resx`.

## Konfiguration

- Options-/Settings-Klassen: `Rezepte.Web/Configuration/` (14 Dateien). Enthält sowohl `LoadingBarOptions.cs` als auch `LoadingBarSettings.cs`.
- Laufzeitkonfiguration: `Rezepte.Web/appsettings.json`, `appsettings.Development.json`, `Rezepte.Web/Properties/launchSettings.json`.
- DI-Registrierung: `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` (plus weitere `*Extensions.cs` im selben Ordner).
- Build-Konfiguration: `Directory.Build.props` (Root), `global.json`, `Rezepte.Web/Rezepte.Web.csproj`.
- Updater-Testhost-Konfiguration: `Rezepte.Updater.TestHost/appsettings.json`.

## Sicherheit / Querschnitt

- `Rezepte.Web/Security/` (8 Dateien): Passwort-Hashing, Key-Ring, JWT-Schlüssel, `RemoteUrlGuard`, Rate-Limit-Policies, Session-Validierung.
- `Rezepte.Web/Middleware/` (2), `Rezepte.Web/Health/` (2), `Rezepte.Web/Telemetry/` (1).

## Tests

- Unit-/Service-Tests: `Rezepte.Tests/Services/` (Spiegel von `Rezepte.Web/Services/`).
- Komponenten-Tests: `Rezepte.Tests/Components/`, Controller-Tests: `Rezepte.Tests/Controllers/`.
- Test-Hilfsklassen: `Rezepte.Tests/TestHelpers/` (16) und `Rezepte.Tests/TestSupport/` (3) — zwei Ordner für Test-Hilfsklassen.
- Browser-/E2E-Tests: `Rezepte.Tests.Browser/` (Testklassen direkt, Infrastruktur in `Infrastructure/`, Login/Registrierung in `Auth/`).

## Skripte

- PowerShell/Node/Python-Skripte: `scripts/` (16 Dateien; Subordner `lib/` für PowerShell-Hilfsmodule, `screenshots/` für Node-Skripte).
- Git-Hooks/Prüfskripte: `.githooks/` (11 Dateien, Python und PowerShell).
- Skripttests liegen in `Rezepte.Tests/Scripts/` (1 Datei) und `Rezepte.Tests/ContractExport/` (1 Datei); `Rezepte.Tests/Deployment/` (5 Dateien) prüft u. a. Chromium-Launch-Regeln, Deployment-Dokumentation und Frontend-Assets.

## Dokumentation

- Projektweit: `Docs/` (siehe [dokumentation.md](dokumentation.md)); `README.md`, `CLAUDE.md`, `THIRD-PARTY-NOTICES.md` im Root; `.github/copilot-instructions.md`.
- Feature-Artefakte: `Docs/features/task/<branch>/` und `Docs/projects/task/<branch>/` (siehe [dokumentation.md](dokumentation.md)).
