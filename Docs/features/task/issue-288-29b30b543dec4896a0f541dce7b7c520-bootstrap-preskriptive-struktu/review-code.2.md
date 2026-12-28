# Code-Review

## unbewiesen

- **Tests nach dem Korrektur-Commit `bdaca5a`:** In diesem Review wurden keine Tests gestartet. Der archivierte Testbericht `test-results.1.md` entstand vor der Korrektur.
- **Formatprüfung für `Rezepte.Tests.Browser`:** `dotnet format` meldete für dieses Projekt nicht geladene Verweise. Der Exit-Code 0 belegt die Formatprüfung deshalb nur für die übrigen Projekte.
- **Extern gebaute Import-Plugins:** nicht geprüft. Die mitgelieferten Plugins mussten für die Verschiebungen nicht geändert werden.

## kaputt

Kein Funktionsfehler im Quelltext gefunden. Der ursprünglich hier geführte Befund (reale Produktivadresse in `license-check.md`/`license-check.1.md`) ist behoben — siehe „Befunde“ und „Nachtrag des Orchestrators“.

## unbekannt

- Keine.

## Ergebnis

**Status:** Keine Befunde

Der ursprünglich einzige blockierende Befund (Produktivadresse in einem Arbeitsartefakt) ist behoben, siehe „Nachtrag des Orchestrators“. Quelltext, Konfiguration und Dokumentation sind ohne Befund, es gibt keinen Strukturverstoß. Beide Befunde der ersten Iteration sind ebenfalls behoben.

**Verglichene Stände:** Merge-Base `890af6b` (`origin/staging`) gegen den vom Unteragenten geprüften Arbeitsstand auf `29c5f71`. Dieser Commit kam während des Reviews hinzu und enthielt nur die Lizenzprüfung; Quelltext und Konfiguration entsprachen `bdaca5a`. Der Orchestrator hat `29c5f71` und den davor liegenden `4ce5cd4` danach durch inhaltsgleiche, aber bereinigte Commits ersetzt (siehe „Nachtrag des Orchestrators“) — der aktuelle Stand trägt deshalb neue Hashes.

**Nachweisumgebung:**

| Snapshot | Anwendung / Commit | Laufzeitumgebung | Konfiguration | Externe Dienste | Testdaten | Rechte | Zielabweichungen | Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 (alle Aussagen außer Build und Format) | `29c5f71` und Arbeitsstand | Windows 11, Git; Anwendung nicht ausgeführt | nicht relevant, statische Prüfung | GitHub nur lesend (Sichtbarkeit, Branch-Stand) | keine | lokaler Lesezugriff | Dateisystem ohne Unterscheidung von Groß- und Kleinschreibung; Pfade deshalb über Git geprüft | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27); Prüfdatum 2026-12-28 |
| S2 (Build und Format) | exportierte Kopien von `bdaca5a` und `890af6b` außerhalb des Arbeitsverzeichnisses | Windows 11, .NET SDK 11.0.101 | Release; für den Build zusätzlich Analyzer IDE0005 als Warnung | keine | keine | lokaler Benutzer | kein Linux-Build | wie S1 |

## Befunde

### Docs/features/task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu/license-check.md und license-check.1.md

- **Vertraulichkeit (Betriebsvertrag, Abschnitt 0)** — Zeile 26 beider Dateien („Vertriebsmodell“) nennt die vollständige Adresse der produktiven Installation und beruft sich dabei auf die Umgebungsbeschreibung. Der Betriebsvertrag verbietet reale Hostnamen und Inhalte dieser Beschreibung in Repo-Artefakten; erlaubt ist nur der Verweis mit Revision und Prüfdatum. Die Adresse kam mit diesem Branch ins Repository: Am Fork-Punkt `890af6b` kommt sie nicht vor, in der gesamten lokalen Historie nur in den Commits `4ce5cd4` und `29c5f71`. Der Branch ist auf `origin` noch nicht vorhanden, die Adresse über dieses Repository also noch nicht veröffentlicht.

  Empfehlung:
  1. In beiden Dateien die Klammer in Zeile 26 ersetzen durch „(laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2, Prüfdatum 2026-12-28: nicht kommerzieller Eigenbetrieb)“.
  2. Vor dem ersten Push auch die Historie bereinigen. Ein Folge-Commit oder das spätere Löschen des Feature-Verzeichnisses entfernt die Adresse nicht aus `4ce5cd4` und `29c5f71`. Dafür müssen die lokalen Commits ab `4ce5cd4` neu geschrieben werden; das braucht die Zustimmung des Repository-Inhabers. Die in `approval.md` und in der Aufgabenliste genannten Commits liegen alle davor und bleiben gültig. Verweise auf spätere Commits, etwa `bdaca5a` in `license-check.md`, sind danach anzupassen.

## Nachtrag des Orchestrators (nach diesem Review)

Beide Punkte der Empfehlung sind umgesetzt, mit ausdrücklicher Zustimmung des Repository-Inhabers (2026-12-28) zum Neuschreiben der Historie:

1. In `license-check.md` und `license-check.1.md` ist die Klammer in Zeile 26 durch den reinen Revisions-/Datumsverweis ohne Adresse ersetzt.
2. Die Commits `4ce5cd4` und `29c5f71` sind per Cherry-Pick-Neuaufbau durch inhaltsgleiche, bereinigte Commits ersetzt worden (neue Hashes: `6481639` statt `4ce5cd4`, `79f858b` statt `29c5f71`; die drei dazwischenliegenden Commits `41d0240`→`73d22b8`, `0150ff2`→`ee0f743`, `bdaca5a`→`b3acbd6` haben dabei zwangsläufig ebenfalls neue Hashes erhalten, aber inhaltlich unverändert). Geprüft: `git diff` zwischen altem und neuem Stand zeigt außer den beiden genannten Dateien keinen Unterschied. Die alten Commit-Objekte sind per `git reflog expire --expire-unreachable=now --all` und `git gc --prune=now --aggressive` endgültig aus der Objektdatenbank entfernt (verifiziert: `git cat-file -t` auf die alten Hashes schlägt fehl). Der Branch war zu keinem Zeitpunkt auf `origin` vorhanden (kein Upstream, `git ls-remote` lieferte nichts), die Adresse wurde also nie veröffentlicht. Verweise auf die alten Hashes in `review-code.md` oben sind bewusst unverändert gelassen (historischer Befund des Unteragenten), gelten aber als durch diesen Nachtrag erledigt.

## Behobene Befunde der ersten Iteration

- `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs`: Das ungenutzte `using Rezepte.Web.Services.BackgroundJobs;` ist entfernt. Der Build läuft fehlerfrei, der Analyzer meldet die Datei nicht mehr wegen dieser Zeile.
- `.gitignore:431`: Der Kommentar nennt jetzt `UpdateBackups:Directory`. Das stimmt mit `Rezepte.Web/appsettings.json:38` und `ServiceCollectionExtensions.cs:56` überein.

## Strukturprüfung

### Quellen

- `AGENTS.md` (Repository-Root), Abschnitt „Projektstruktur und Ablagekonventionen“ mit R1–R29 und Tabelle „Dokumentierte Ausnahmen“ (A1–A4, A6, A7, A9–A12, A14–A17), vollständig gelesen. Geltungsbereich: gesamtes Repository. Es ist die einzige versionierte `AGENTS.md`; sie verweist auf keine weitere Strukturdokumentation.
- `approval.md`, Stand 1: alle 30 IDs freigegeben. R1–R29 stimmen in `AGENTS.md`, `approval.md` und `plan.md` zeilenweise überein.

### Abdeckung

Alle 130 geprüften Dateien sind einer Regel oder einer bestätigten Ausnahme zugeordnet. Ergebnis je Gruppe: richtig abgelegt.

| Gruppe | Vorgabe |
|---|---|
| `Rezepte.Web/Dtos/` (4 Dateien) | R5, R4 |
| `Rezepte.Web/Controllers/` (8) | R8, R4. Verschachtelte Records in `AdminExportCleanupController` und `AuthController`: Ausnahme A1 |
| `Rezepte.Web/Services/DemoData/` (5), `Services/SecurityTxt/` (4), `Services/Export/` (5), `Services/Updates/UpdateBackupService.cs` | R9, R10, R11, R4. `Export*Dto` in `ExportService.cs`: Ausnahme A2. `IExportService`, `IPdfGenerator`, `IExportCleanupService`, `IUpdateBackupService`: Ausnahme A3 |
| `Rezepte.Web/Services/BackgroundJobs/BackgroundJobHostedService.cs`, `BackgroundJobs/Handlers/` (4) | R9, R10 |
| `Rezepte.Web/Services/IRecipeService.cs`, `RecipeService.cs` | R10; flache Ablage: Ausnahme A15 |
| `Rezepte.Web/Services/SettingsService.cs`, `UserService.cs` | R9; `IUserService` in `UserService.cs`: Ausnahme A3 |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` | R14 |
| `Rezepte.Web/ViewModels/UserProfileViewModel.cs` | R6 |
| `Rezepte.Web/Components/Pages/` (2), `Components/Settings/UsageStats.razor`, `Components/Shared/` (3) | R12. `ScheduledRecipes.razor` hat keine Route; das CSS liegt daneben |
| `Rezepte.Tests/TestHelpers/` (7) | R20 |
| `Rezepte.Tests/Components/Layout/LoadingBarWiringTests.cs`, `Rezepte.Tests/Services/` (17) | R18; der gespiegelte Quellordner ist jeweils vorhanden |
| `Rezepte.Tests/Controllers/` (10), `Health/` (1), `Security/` (2), `ViewModels/` (2) | R18; nach einem Thema benannte Tests liegen beim geprüften Verhalten |
| `Rezepte.Tests/Components/` (9 Dateien direkt im Ordner) | Ausnahme A9; alle neun sind dort namentlich genannt |
| `Rezepte.Tests.Browser/RegisterTests.cs`, `Infrastructure/LoginPage.cs`, `Infrastructure/RegisterPage.cs` | R21 |
| `AGENTS.md`, `CLAUDE.md`, `README.md`, `Docs/index.md`, `Docs/project-structure.md` | R26 |
| `changes.log` | R26, R27 |
| `.github/copilot-instructions.md` | R24 |
| `.gitignore` | R25, R29 |
| `Docs/features/<branch>/` und `Docs/features/<branch>-tasks.md` (26 Dateien) | R28 |

- **Parallelstrukturen:** `Rezepte.Web/Contracts/`, `Dto/`, `Models/`, `Rezepte.Tests/TestSupport/` und `Rezepte.Tests.Browser/Auth/` existieren nicht mehr, weder in Git noch auf der Platte. Es ist keine neue doppelte Ablagestelle entstanden.
- **Namespaces:** Unter allen versionierten C#-Dateien mit Namespace weicht nur `Rezepte.Web/Services/ApiClient.cs` vom Ordnerpfad ab (Ausnahme A6). Keinen Namespace haben nur `GlobalUsings.cs` und zwei `Program.cs`; das erlaubt R4.
- **Ausnahmen nachgezählt:** A1 (31 Records in 8 Controllern), A2 (19), A3 (12), A6 (35 Dateien), A9 (15 und 26), A12 (11), A14 (Snapshot und 6 Designer), A16 (20 Dateien, davon 12 Tests). Alle Angaben stimmen.
- **Pfade und Links:** Alle in `AGENTS.md` genannten Repository-Pfade und alle relativen Links in `README.md`, `Docs/index.md`, `Docs/project-structure.md` und `.github/copilot-instructions.md` führen zu vorhandenen Zielen.

## Weitere Prüfungen

- **Keine Logikänderung:** Von 96 geänderten C#-, Razor- und CSS-Dateien unterscheiden sich 90 vom Fork-Punkt höchstens in `using`-, Namespace- und Leerzeilen. Die übrigen sechs:
  - `IRecipeService.cs` und `RecipeService.cs`: Interface zeilengleich umgezogen (K4)
  - `AuthDtos.cs`: `LoginRequest` entfernt (K2)
  - `CalendarEventDialog.razor` und `ScheduledRecipes.razor`: nur voll qualifizierte Typnamen
  - `CalendarOccurrenceLocalTimeGuardTests.cs`: nur der Dateipfad
- **Build (S2):** Release-Build der ganzen Solution mit 0 Fehlern. Razor meldet keine unbekannte Komponente; `Home.razor` findet `ScheduledRecipes` am neuen Ort.
- **Ungenutzte `using`-Zeilen (S2):** Der Analyzer IDE0005 lief über Fork-Punkt und Branch. Der Branch bringt keine neue ungenutzte Zeile in C#-Dateien. Die drei geänderten `@using` in Razor-Dateien werden gebraucht.
- **Format (S2):** Der CI-Befehl `dotnet format Rezepte.sln --verify-no-changes --no-restore --severity error` endet mit Exit-Code 0; Einschränkung siehe „unbewiesen“.
- **Alte Muster im ganzen Repository:** Gesucht wurde nach den entfallenen Namespaces, den alten Dateipfaden, `ScheduledRecipeDto` und `LoginRequest`, ohne `Docs/features/`. Treffer gibt es nur in historischen Artefakten unter `Docs/projects/` und im neuen Eintrag in `changes.log`. Es ist nichts nachzuziehen.
- **Namen als Text:** Job-Typen sind feste Zeichenketten und hängen nicht am Typnamen. `appsettings*.json` enthält keine Log-Kategorien der verschobenen Klassen.
- **Private Angaben in Artefakten:** Gesucht wurde nach lokalen Pfaden, Hostnamen, Server- und Dienstbezeichnungen in `Docs/features/<branch>/`, der Aufgabenliste, `AGENTS.md` und `changes.log`. Einziger Treffer mit Umgebungsdetails ist der Befund oben.

## Nicht blockierende, auftragsfremde Hinweise

- `Rezepte.Web/Services/UserService.cs:3`: `using Rezepte.Web.Dtos;` ist ungenutzt. Das war am Fork-Punkt mit `Rezepte.Web.Contracts` genauso; der Branch hat nur den Namespace umgestellt.

## Geprüfte Dateien

**Abgrenzung:** Geprüft wurden alle hinzugefügten, geänderten und umbenannten Dateien gegenüber `890af6b` sowie die ungetrackten Archive `review-code.1.md` und `test-results.1.md`. Nicht zum Auftrag gehört der ungetrackte Ordner `.claude/` (Sperrdateien des Werkzeugs).

**Prüftiefe:** Bei allen Quelltext-, Konfigurations- und Dokumentationsdateien wurden der vollständige Diff und der maschinelle Vergleich mit dem Fork-Punkt geprüft. Mit (v) markierte Dateien wurden zusätzlich im Endstand ganz gelesen. Der unveränderte Inhalt der übrigen Klassen wurde nicht neu bewertet. Bei nicht markierten Arbeitsartefakten unter `Docs/features/` wurden nur Ablage und private Angaben geprüft.

- `.github/copilot-instructions.md`
- `.gitignore`
- `AGENTS.md` (v)
- `CLAUDE.md` (v)
- `Docs/features/task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu-tasks.md`
- In `Docs/features/task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu/`:
  - `analysebericht.md`
  - `approval.md`
  - `inventory.md`
  - `inventory/artefakt-ablageorte.md`
  - `inventory/dokumentation.md`
  - `inventory/parallelstrukturen.md`
  - `inventory/skripte-konfiguration.md`
  - `inventory/tests.md`
  - `inventory/verzeichnislayout.md`
  - `inventory/vorab-analyse.md`
  - `license-check.1.md`
  - `license-check.md` (v)
  - `plan-check.1.md`
  - `plan-check.2.md`
  - `plan-check.3.md`
  - `plan-check.4.md`
  - `plan-check.md`
  - `plan.md`
  - `requirement.md`
  - `review-code.1.md` (v)
  - `review-usability.md` (v)
  - `review.md`
  - `structure-check.md`
  - `test-results.1.md` (v)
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
- `Rezepte.Tests/Components/CalendarOccurrenceLocalTimeGuardTests.cs` (v)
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
- `Rezepte.Tests/TestHelpers/DemoDataSeederMocks.cs` (v)
- `Rezepte.Tests/TestHelpers/FixedTimeProvider.cs` (v)
- `Rezepte.Tests/TestHelpers/PathBaseSqliteFileWebApplicationFactory.cs`
- `Rezepte.Tests/TestHelpers/SqliteFileWebApplicationFactory.cs`
- `Rezepte.Tests/TestHelpers/StubWorkspaceProvider.cs` (v)
- `Rezepte.Tests/TestHelpers/ThrowingWorkspaceProvider.cs` (v)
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
- `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` (v)
- `Rezepte.Web/Services/BackgroundJobs/BackgroundJobHostedService.cs` (v)
- `Rezepte.Web/Services/BackgroundJobs/Handlers/DemoDataSeedingJobHandler.cs` (v)
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportAllJobHandler.cs` (v)
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportUserJobHandler.cs` (v)
- `Rezepte.Web/Services/BackgroundJobs/Handlers/IBackgroundJobHandler.cs` (v)
- `Rezepte.Web/Services/DemoData/DemoCookbook.cs` (v)
- `Rezepte.Web/Services/DemoData/DemoDataSeeder.cs`
- `Rezepte.Web/Services/DemoData/DemoDataSource.cs`
- `Rezepte.Web/Services/DemoData/DemoRecipe.cs` (v)
- `Rezepte.Web/Services/DemoData/IDemoDataSeeder.cs` (v)
- `Rezepte.Web/Services/Export/ExportCleanupHostedService.cs` (v)
- `Rezepte.Web/Services/Export/ExportCleanupService.cs` (v)
- `Rezepte.Web/Services/Export/ExportJobFileStore.cs` (v)
- `Rezepte.Web/Services/Export/ExportService.cs`
- `Rezepte.Web/Services/Export/PdfGenerator.cs`
- `Rezepte.Web/Services/IRecipeService.cs` (v)
- `Rezepte.Web/Services/RecipeService.cs`
- `Rezepte.Web/Services/SecurityTxt/ISecurityTxtRenderer.cs` (v)
- `Rezepte.Web/Services/SecurityTxt/ISecurityTxtSettingsService.cs` (v)
- `Rezepte.Web/Services/SecurityTxt/SecurityTxtRenderer.cs` (v)
- `Rezepte.Web/Services/SecurityTxt/SecurityTxtSettingsService.cs`
- `Rezepte.Web/Services/SettingsService.cs`
- `Rezepte.Web/Services/Updates/UpdateBackupService.cs` (v)
- `Rezepte.Web/Services/UserService.cs`
- `Rezepte.Web/ViewModels/UserProfileViewModel.cs`
- `changes.log`

Gelöscht und deshalb nicht auf die Ablage geprüft: `Rezepte.Web/Dtos/ScheduledRecipeDto.cs`. Ein Verwender ist im Repository nicht mehr zu finden.
