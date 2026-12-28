# Code-Review

## unbewiesen

- **Tests nach der Umsetzung:** In diesem Review wurden keine Tests gestartet. Sie sind Aufgabe von Schritt 10.
- **Build:** In diesem Review nicht gestartet, weil auf derselben Maschine eine E2E-Testreihe eines anderen Projekts lief. Indiz für einen erfolgreichen Debug-Build: Die Debug-Assemblies von `Rezepte.Web`, `Rezepte.Tests` und `Rezepte.Tests.Browser` sind vom 2026-12-28, 14:10 Uhr, die letzte Quelltextänderung von 13:53 Uhr. `Rezepte.Web.dll` enthält die neuen Namespaces und `Rezepte.Web.Contracts` nicht mehr. Für den Release-Build gibt es keinen Beleg.
- **Extern gebaute Import-Plugins:** nicht geprüft. Die mitgelieferten Plugins mussten für die Verschiebungen nicht geändert werden.

## kaputt

- Kein Funktionsfehler gefunden. Zwei kleine Mängel ohne Einfluss auf das Laufzeitverhalten stehen unter „Befunde“.

## unbekannt

- Keine.

## Ergebnis

**Status:** Befunde vorhanden

Zwei Befunde, beide mit geringem Gewicht und je einer Zeile Korrektur. Kein Strukturverstoß.

**Verglichene Stände:** Merge-Base `890af6b` (`origin/staging`) gegen Arbeitsstand auf `9eef821`. Einzige nicht committete Änderung an einer versionierten Datei: `todo.md` dieses Features.

**Nachweisumgebung** (gilt für alle Aussagen):

| Snapshot | Anwendung / Commit | Laufzeitumgebung | Konfiguration | Externe Dienste | Testdaten | Rechte | Zielabweichungen | Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | `9eef821` | Windows 11, Git; Anwendung, Build und Tests nicht ausgeführt | nicht relevant, statische Prüfung | keine | keine | lokaler Lesezugriff | Dateisystem ohne Unterscheidung von Groß- und Kleinschreibung; Pfade deshalb über `git ls-files` geprüft | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27); Prüfdatum 2026-12-28 |

## Befunde

### Rezepte.Web/Extensions/ServiceCollectionExtensions.cs (ServiceCollectionExtensions)

- **Toter Code** — Zeile 21, `using Rezepte.Web.Services.BackgroundJobs;`, wird durch diesen Branch nicht mehr gebraucht. Vorher kamen `ExportJobFileStore` und `IBackgroundJobHandler` aus diesem Namespace. K11 hat den ersten Typ nach `Rezepte.Web.Services.Export` verschoben, K15 den zweiten nach `Rezepte.Web.Services.BackgroundJobs.Handlers`; beide Ziele sind bereits eingebunden. Keiner der sieben verbliebenen Typen des Namespaces kommt in der Datei vor. `AddBackgroundJobQueue()` steht in `Rezepte.Web.Extensions`.

  Empfehlung: Zeile 21 löschen. In derselben Korrektur kann `using Rezepte.Web.Dtos;` in `Rezepte.Web/Services/UserService.cs:3` entfallen: K1 hat die Zeile von `Rezepte.Web.Contracts` umgestellt, die Datei nutzt aber keinen Typ daraus. Das war schon vor dem Branch so und ist deshalb kein eigener Befund.

### .gitignore

- **Namenskonventionen und Einheitlichkeit** — Der neue Kommentar in Zeile 431 nennt den Konfigurationsschlüssel `UpdateBackup:Directory`. Diesen Schlüssel gibt es nicht. Der Abschnitt heißt `UpdateBackups` (`Rezepte.Web/appsettings.json:38`, `ServiceCollectionExtensions.cs:57`, `Docs/configuration.md:28`). Die Ignorierregel in Zeile 432 ist richtig.

  Empfehlung: Kommentar in `# Pre-update backups written at runtime (UpdateBackups:Directory default)` ändern.

## Strukturprüfung

### Quellen

- `AGENTS.md` (Repository-Root), Abschnitt „Projektstruktur und Ablagekonventionen“ mit R1–R29 und Tabelle „Dokumentierte Ausnahmen“ (A1–A4, A6, A7, A9–A12, A14–A17), vollständig gelesen. Geltungsbereich: gesamtes Repository. Es ist die einzige versionierte `AGENTS.md`. Sie verweist auf keine weitere Strukturdokumentation.
- `approval.md`, Stand 1: alle 30 IDs freigegeben. R1–R29 stimmen in `AGENTS.md`, `approval.md` und `plan.md` zeilenweise wortgleich überein.

### Abdeckung

Alle 126 geänderten oder neuen Dateien sind einer Regel oder einer bestätigten Ausnahme zugeordnet. Ergebnis je Gruppe: richtig abgelegt.

| Gruppe | Vorgabe |
|---|---|
| `Rezepte.Web/Dtos/` (4 Dateien) | R5, R4 |
| `Rezepte.Web/Controllers/` (8 Dateien) | R8, R4. Verschachtelte Records in `AdminExportCleanupController` und `AuthController`: Ausnahme A1 |
| `Rezepte.Web/Services/DemoData/` (5), `Services/SecurityTxt/` (4), `Services/Export/` (5), `Services/Updates/UpdateBackupService.cs` | R9, R10, R11, R4. `Export*Dto` in `ExportService.cs`: Ausnahme A2. `IExportService`, `IPdfGenerator`, `IExportCleanupService`, `IUpdateBackupService`: Ausnahme A3 |
| `Rezepte.Web/Services/BackgroundJobs/BackgroundJobHostedService.cs`, `BackgroundJobs/Handlers/` (4) | R9, R10 |
| `Rezepte.Web/Services/IRecipeService.cs`, `RecipeService.cs` | R10; flache Ablage: Ausnahme A15 |
| `Rezepte.Web/Services/SettingsService.cs`, `UserService.cs` | R9; `IUserService` in `UserService.cs`: Ausnahme A3 |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` | R14 |
| `Rezepte.Web/ViewModels/UserProfileViewModel.cs` | R6 |
| `Rezepte.Web/Components/Pages/` (2), `Components/Settings/UsageStats.razor`, `Components/Shared/` (3) | R12. `ScheduledRecipes.razor` hat keine Route; das CSS liegt daneben |
| `Rezepte.Tests/TestHelpers/` (7) | R20 |
| `Rezepte.Tests/Components/Layout/LoadingBarWiringTests.cs`, `Rezepte.Tests/Services/` (17) | R18; Quelle jeweils im gespiegelten Ordner vorhanden |
| `Rezepte.Tests/Controllers/` (10), `Health/` (1), `Security/` (2), `ViewModels/` (2) | R18; nach einem Thema benannte Tests liegen beim geprüften Verhalten |
| `Rezepte.Tests/Components/` (9 Dateien direkt im Ordner) | Ausnahme A9; alle neun sind dort namentlich genannt |
| `Rezepte.Tests.Browser/RegisterTests.cs`, `Infrastructure/LoginPage.cs`, `Infrastructure/RegisterPage.cs` | R21 |
| `AGENTS.md`, `CLAUDE.md`, `README.md`, `Docs/index.md`, `Docs/project-structure.md` | R26 |
| `changes.log` | R26, R27 |
| `.github/copilot-instructions.md` | R24 |
| `.gitignore` | R25, R29 |
| `Docs/features/<branch>/` und `Docs/features/<branch>-tasks.md` (22 Dateien) | R28 |

- **Parallelstrukturen:** `Rezepte.Web/Contracts/`, `Dto/`, `Models/`, `Rezepte.Tests/TestSupport/` und `Rezepte.Tests.Browser/Auth/` sind verschwunden. Es ist keine neue doppelte Ablagestelle entstanden.
- **Namespaces:** Unter allen versionierten C#-Dateien in `Rezepte.Web`, `Rezepte.Tests` und `Rezepte.Tests.Browser` weicht nur `Services/ApiClient.cs` vom Ordnerpfad ab (Ausnahme A6). `Program.cs` und `GlobalUsings.cs` brauchen nach R4 keinen Namespace.
- **Ausnahmen gegen den Bestand nachgezählt:** A1 (31 Records), A2 (19), A3 (12), A6 (35 Dateien), A9 (15 und 26), A12 (11), A14 (Snapshot und 6 Designer), A16 (20 Dateien, davon 12 Tests). Alle Angaben stimmen.

## Weitere Prüfungen

- **Keine Logikänderung:** 90 der geänderten C#-, Razor- und CSS-Dateien unterscheiden sich vom Fork-Punkt höchstens in `using`- und Namespace-Zeilen. Die übrigen sechs:
  - `IRecipeService.cs` und `RecipeService.cs`: Interface zeilengleich umgezogen (K4)
  - `AuthDtos.cs`: `LoginRequest` entfernt (K2)
  - `CalendarEventDialog.razor` und `ScheduledRecipes.razor`: nur voll qualifizierte Typnamen
  - `CalendarOccurrenceLocalTimeGuardTests.cs`: nur der Dateipfad
- **Alte Muster im ganzen Repository:** Gesucht wurde nach den entfallenen Namespaces, den alten Dateipfaden, `ScheduledRecipeDto` und `LoginRequest`, ohne `Docs/features/`. Treffer gibt es nur in historischen Projektartefakten unter `Docs/projects/` und im neuen Eintrag in `changes.log`. Es ist nichts nachzuziehen.
- **Namen als Text:** Job-Typen sind feste Zeichenketten und hängen nicht am Typnamen. `appsettings*.json` enthält keine Log-Kategorien der verschobenen Klassen. Die Projektdateien verweisen auf keinen verschobenen Pfad.
- **Dokumente:** Alle relativen Links in `README.md`, `Docs/index.md`, `Docs/project-structure.md` und `.github/copilot-instructions.md` führen zu vorhandenen Dateien.

## Nicht blockierende, auftragsfremde Hinweise

Keine.

## Geprüfte Dateien

**Prüftiefe:** Bei allen Quelltextdateien wurden der vollständige Diff und der maschinelle Vergleich mit dem Fork-Punkt geprüft. Mit (v) markierte Dateien wurden zusätzlich im Endstand ganz gelesen. Der unveränderte Inhalt der übrigen verschobenen Klassen wurde nicht neu bewertet. Bei den Arbeitsartefakten unter `Docs/features/` wurde nur die Ablage geprüft und nach lokalen Pfaden und Adressen gesucht; ganz gelesen wurden dort die mit (v) markierten.

- `.github/copilot-instructions.md`
- `.gitignore`
- `AGENTS.md` (v)
- `CLAUDE.md` (v)
- `Docs/features/task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu-tasks.md`
- In `Docs/features/task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu/`:
  - `analysebericht.md`
  - `approval.md` (v)
  - `inventory.md`
  - `inventory/artefakt-ablageorte.md`
  - `inventory/dokumentation.md`
  - `inventory/parallelstrukturen.md`
  - `inventory/skripte-konfiguration.md`
  - `inventory/tests.md`
  - `inventory/verzeichnislayout.md`
  - `inventory/vorab-analyse.md`
  - `plan-check.1.md`
  - `plan-check.2.md`
  - `plan-check.3.md`
  - `plan-check.4.md`
  - `plan-check.md`
  - `plan.md`
  - `requirement.md`
  - `review-usability.md` (v)
  - `review.md` (v)
  - `structure-check.md`
  - `todo.md` (v)
- `Docs/index.md`
- `Docs/project-structure.md` (v)
- `README.md`
- `Rezepte.Tests.Browser/Infrastructure/LoginPage.cs`
- `Rezepte.Tests.Browser/Infrastructure/RegisterPage.cs`
- `Rezepte.Tests.Browser/RegisterTests.cs`
- `Rezepte.Tests/Components/CalendarDeleteConfirmationTests.cs`
- `Rezepte.Tests/Components/CalendarEditOccurrenceSelectionTests.cs`
- `Rezepte.Tests/Components/CalendarEventDialogTests.cs`
- `Rezepte.Tests/Components/CalendarOccurrenceLocalTimeGuardTests.cs`
- `Rezepte.Tests/Components/CalendarPageDateTimeTests.cs`
- `Rezepte.Tests/Components/CreateRecipeDialogTests.cs`
- `Rezepte.Tests/Components/Layout/LoadingBarWiringTests.cs` (v)
- `Rezepte.Tests/Components/ScheduledRecipesDateTimeTests.cs`
- `Rezepte.Tests/Components/ShareLinkSettingsTests.cs`
- `Rezepte.Tests/Components/ShareRecipeDialogTests.cs`
- `Rezepte.Tests/Controllers/AdminExportCleanupControllerTests.cs`
- `Rezepte.Tests/Controllers/AdminExportsControllerTests.cs`
- `Rezepte.Tests/Controllers/CalendarControllerGetByIdTests.cs`
- `Rezepte.Tests/Controllers/CookbooksImportSessionFileTests.cs`
- `Rezepte.Tests/Controllers/CookieApiCsrfProtectionTests.cs`
- `Rezepte.Tests/Controllers/SecurityTxtControllerTests.cs`
- `Rezepte.Tests/Controllers/SecurityTxtControllerTests_Authentication.cs`
- `Rezepte.Tests/Controllers/SessionInvalidationTests.cs`
- `Rezepte.Tests/Controllers/SettingsControllerShareLinkValidityTests.cs`
- `Rezepte.Tests/Controllers/ShareEndpointAuthenticationTests.cs`
- `Rezepte.Tests/Health/HealthEndpointTests.cs`
- `Rezepte.Tests/Security/ApiMutationCsrfGuardTests.cs`
- `Rezepte.Tests/Security/DataProtectionKeyRingTests.cs`
- `Rezepte.Tests/Services/AiUsageServiceTests.cs`
- `Rezepte.Tests/Services/BackgroundJobs/ExportJobPayloadTests.cs`
- `Rezepte.Tests/Services/BackgroundJobs/Handlers/DemoDataSeedingJobHandlerTests.cs`
- `Rezepte.Tests/Services/DemoData/DemoDataSeederTests_Errors.cs`
- `Rezepte.Tests/Services/DemoData/DemoDataSeederTests_Sequence.cs`
- `Rezepte.Tests/Services/Export/ExportCleanupHostedServiceTests.cs`
- `Rezepte.Tests/Services/Export/ExportCleanupServiceTests.cs`
- `Rezepte.Tests/Services/Export/ExportServiceExportTests.cs`
- `Rezepte.Tests/Services/Export/ExportServiceRestoreTests.cs`
- `Rezepte.Tests/Services/Export/ExportServiceSystemBackupTests.cs`
- `Rezepte.Tests/Services/Export/PdfGeneratorTests.cs`
- `Rezepte.Tests/Services/RecipeShareServiceTests.cs`
- `Rezepte.Tests/Services/SecurityTxt/SecurityTxtRendererTests.cs`
- `Rezepte.Tests/Services/SettingsServiceTests.cs`
- `Rezepte.Tests/Services/Updates/ApplicationUpdatePreInstallHandlerTests.cs`
- `Rezepte.Tests/Services/Updates/ApplicationUpdateSettingsServiceTests.cs`
- `Rezepte.Tests/Services/Updates/UpdateBackupServiceTests.cs`
- `Rezepte.Tests/TestHelpers/ApiClientTestFactory.cs`
- `Rezepte.Tests/TestHelpers/DemoDataSeederMocks.cs`
- `Rezepte.Tests/TestHelpers/FixedTimeProvider.cs`
- `Rezepte.Tests/TestHelpers/PathBaseSqliteFileWebApplicationFactory.cs`
- `Rezepte.Tests/TestHelpers/SqliteFileWebApplicationFactory.cs`
- `Rezepte.Tests/TestHelpers/StubWorkspaceProvider.cs`
- `Rezepte.Tests/TestHelpers/ThrowingWorkspaceProvider.cs`
- `Rezepte.Tests/ViewModels/UserAdminViewModelTests.cs`
- `Rezepte.Tests/ViewModels/UserProfileViewModelTests.cs`
- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/RecipePage.razor`
- `Rezepte.Web/Components/Settings/UsageStats.razor`
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`
- `Rezepte.Web/Components/Shared/ScheduledRecipes.razor` (v)
- `Rezepte.Web/Components/Shared/ScheduledRecipes.razor.css`
- `Rezepte.Web/Controllers/AdminExportCleanupController.cs`
- `Rezepte.Web/Controllers/AdminExportsController.cs`
- `Rezepte.Web/Controllers/AuthController.cs`
- `Rezepte.Web/Controllers/JobsController.cs`
- `Rezepte.Web/Controllers/SecurityTxtController.cs`
- `Rezepte.Web/Controllers/UserExportFilesController.cs`
- `Rezepte.Web/Controllers/UserStatsController.cs` (v)
- `Rezepte.Web/Controllers/UsersController.cs`
- `Rezepte.Web/Dtos/AuthDtos.cs` (v)
- `Rezepte.Web/Dtos/CalendarEventDto.cs` (v)
- `Rezepte.Web/Dtos/UserDtos.cs` (v)
- `Rezepte.Web/Dtos/UserStatsDto.cs` (v)
- `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs`
- `Rezepte.Web/Services/BackgroundJobs/BackgroundJobHostedService.cs` (v)
- `Rezepte.Web/Services/BackgroundJobs/Handlers/DemoDataSeedingJobHandler.cs`
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportAllJobHandler.cs`
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportUserJobHandler.cs`
- `Rezepte.Web/Services/BackgroundJobs/Handlers/IBackgroundJobHandler.cs`
- `Rezepte.Web/Services/DemoData/DemoCookbook.cs`
- `Rezepte.Web/Services/DemoData/DemoDataSeeder.cs`
- `Rezepte.Web/Services/DemoData/DemoDataSource.cs`
- `Rezepte.Web/Services/DemoData/DemoRecipe.cs`
- `Rezepte.Web/Services/DemoData/IDemoDataSeeder.cs`
- `Rezepte.Web/Services/Export/ExportCleanupHostedService.cs` (v)
- `Rezepte.Web/Services/Export/ExportCleanupService.cs` (v)
- `Rezepte.Web/Services/Export/ExportJobFileStore.cs` (v)
- `Rezepte.Web/Services/Export/ExportService.cs`
- `Rezepte.Web/Services/Export/PdfGenerator.cs`
- `Rezepte.Web/Services/IRecipeService.cs`
- `Rezepte.Web/Services/RecipeService.cs`
- `Rezepte.Web/Services/SecurityTxt/ISecurityTxtRenderer.cs`
- `Rezepte.Web/Services/SecurityTxt/ISecurityTxtSettingsService.cs`
- `Rezepte.Web/Services/SecurityTxt/SecurityTxtRenderer.cs`
- `Rezepte.Web/Services/SecurityTxt/SecurityTxtSettingsService.cs`
- `Rezepte.Web/Services/SettingsService.cs`
- `Rezepte.Web/Services/Updates/UpdateBackupService.cs` (v)
- `Rezepte.Web/Services/UserService.cs`
- `Rezepte.Web/ViewModels/UserProfileViewModel.cs`
- `changes.log`

Gelöscht und deshalb nicht auf die Ablage geprüft: `Rezepte.Web/Dtos/ScheduledRecipeDto.cs`. Ein Verwender ist im Repository nicht mehr zu finden.
