# Plan-Review

## unbewiesen

- **Build und Testergebnisse nach der Umsetzung:** Im Repository liegt kein Protokoll vor. In diesem Review wurden weder Build noch Tests gestartet, weil auf der Maschine gleichzeitig eine lange E2E-Testreihe eines anderen Projekts lief. Indiz für einen erfolgreichen Build: Die Debug-Assemblies von `Rezepte.Web`, `Rezepte.Tests` und `Rezepte.Tests.Browser` sind jünger als die letzte Quelltextänderung.
- **Build und Tests vor jedem Commit (Plan, „Umsetzungsreihenfolge“):** Die Artefakte unter `playwright-traces/` zeigen mehrere vollständige Browser-Läufe während der Umsetzung, zuletzt nach dem letzten Code-Commit. Sie enthalten keine Ergebnisse. Für K15 gibt es zwischen dem Commit zu K4 und dem Commit zu K15 keine Spur eines eigenen Laufs.
- **Verhalten der verschobenen Bausteine zur Laufzeit** (Export, Exportliste, Profil, Nutzungsstatistik, Startseite): Der manuelle Aufruf gehört zu Schritt 20 und steht aus.
- **Extern gepflegte Import-Plugins:** nicht geprüft, wie im Plan vermerkt.

## kaputt

Keine Befunde im Prüfumfang.

## unbekannt

Keine.

## Ergebnis

**Status:** Vollständig umgesetzt

**Prüfumfang:** Phase A, Gate und Schritte 4 bis 19 der Umsetzungsreihenfolge. Schritt 20 „Gesamtprüfung“ ist laut Auftrag nicht Gegenstand dieses Reviews und noch nicht ausgeführt (Aufgaben 62 bis 68). Offene Punkte im Prüfumfang: 0.

**Verglichene Stände:** `a9b625c~1` (`246e43a`) gegen `7f5c215`. Zur Umsetzung gehören die 18 Commits `a9b625c` bis `735c8a5`: ein Regel-Commit, 16 Commits zu K1–K16 und ein Dokumentations-Commit. `c890472` und `7f5c215` betreffen nur den Freigabenachweis.

**Nachweisumgebung** (gilt für alle Befunde unten):

| Snapshot | Anwendung / Commit | Laufzeitumgebung | Konfiguration | Externe Dienste | Testdaten | Rechte | Zielabweichungen | Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | `7f5c215`, Quelltexte ohne lokale Änderungen | Windows 11, Git, .NET SDK 11.0.101 (nicht ausgeführt) | nicht relevant, statische Prüfung | keine | keine | lokaler Lesezugriff | Dateisystem ohne Unterscheidung von Groß- und Kleinschreibung; Pfade deshalb über `git ls-files` geprüft | Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2 (2026-12-27), geprüft am 2026-12-28 |

## Umgesetzte Planelemente

### Freigabe und Regel-Commit (Schritte 4 und 5)

- [x] Freigabe vor der Umsetzung — `approval.md` mit Status `vollständig`, Stand 1, committet in `43a05f0`; `246e43a` liegt vor `a9b625c`
- [x] `AGENTS.md` (neue Datei) — angelegt, versioniert. Regeltext in Zeile 3 bis 37: R1–R29 zeilenweise wortgleich mit `plan.md` (Teil 1) und `approval.md`
- [x] Tabelle „Dokumentierte Ausnahmen“ — `AGENTS.md:39-56`, genau die 14 IDs A1–A4, A6, A7, A9–A12, A14–A17. Geltungsbereich, Regel und Begründung entsprechen dem Plan; Pfade sind gegenüber dem Plan ausgeschrieben. Alle genannten Pfade existieren. Nachgezählt: 31 Records (A1), 19 `Export*Dto` (A2), 15 und 26 Testdateien (A9), 11 Aufgabenlisten (A12)
- [x] `/AGENTS.md` aus `.gitignore` entfernt — `git check-ignore AGENTS.md` ohne Treffer
- [x] Verweise — `CLAUDE.md:3` (`@AGENTS.md`), `README.md:87`, `Docs/index.md:9`

### Konsolidierungen (Schritte 6 bis 18)

Alle 46 verschobenen Dateien wurden geprüft. Bei allen 44 C#-Dateien entspricht der Namespace dem Ordnerpfad, und zwar schon im jeweiligen Verschiebungs-Commit. Die beiden übrigen gehören zu K12.

- [x] K1 (`e7e21c3`) — `AuthDtos.cs`, `UserDtos.cs`, `UserStatsDto.cs`, `CalendarEventDto.cs` in `Rezepte.Web/Dtos/`, Namespace `Rezepte.Web.Dtos`. 10 Verwender angepasst; `Contracts/`, `Dto/` und `Models/` existieren nicht mehr
- [x] K2 (`df03158`) — `ScheduledRecipeDto.cs` gelöscht, `LoginRequest` aus `Dtos/AuthDtos.cs` entfernt, `@using` in `ScheduledRecipes.razor` entfernt
- [x] K3 (`c381355`) — 5 Quelldateien in `Rezepte.Web/Services/DemoData/`, `DemoDataSeederTests_Errors.cs` und `DemoDataSeederTests_Sequence.cs` in `Rezepte.Tests/Services/DemoData/`, 4 Verwender angepasst
- [x] K4 (`ee3a608`) — `IRecipeService` in `Rezepte.Web/Services/IRecipeService.cs:9`, Inhalt unverändert übernommen, Namespace `Rezepte.Web.Services` beibehalten
- [x] K5 (`ae6891e`) — `FixedTimeProvider.cs`, `SqliteFileWebApplicationFactory.cs`, `PathBaseSqliteFileWebApplicationFactory.cs` in `Rezepte.Tests/TestHelpers/`, 19 Testdateien angepasst
- [x] K6 (`f6015ea`) — `LoginPage.cs` und `RegisterPage.cs` in `Rezepte.Tests.Browser/Infrastructure/`, `RegisterTests.cs` in der Projektwurzel, Namespace `Rezepte.Tests.Browser`
- [x] K7 (`331f9ea`) — `.gitignore:429` (`/Rezepte.Web/exports/`) und `.gitignore:432` (`/Rezepte.Web/update-backups/`), beide mit `git check-ignore` bestätigt; keine getrackten Dateien darin
- [x] K8 (`b17efa5`) — `Rezepte.Web/Controllers/UserStatsController.cs:7`, Namespace `Rezepte.Web.Controllers`, überflüssiges `using` entfernt
- [x] K9 (`75da899`) — 4 Dateien in `Rezepte.Web/Services/SecurityTxt/`, `SecurityTxtRendererTests.cs` in `Rezepte.Tests/Services/SecurityTxt/`, 7 Verwender angepasst
- [x] K10 (`47ad6ac`) — `UpdateBackupService.cs` in `Rezepte.Web/Services/Updates/`, `UpdateBackupServiceTests.cs` in `Rezepte.Tests/Services/Updates/`, Pfad in A3 im selben Commit nachgeführt. `ServiceCollectionExtensions` und `ApplicationUpdatePreInstallHandler` brauchten keine Änderung, weil sie den Zielnamespace schon kannten
- [x] K11 (`2127876`) — `ExportService.cs`, `ExportCleanupService.cs`, `ExportCleanupHostedService.cs`, `PdfGenerator.cs` und `ExportJobFileStore.cs` in `Rezepte.Web/Services/Export/`, 6 Testklassen in `Rezepte.Tests/Services/Export/`, 12 Verwender angepasst, Pfade in A2 und A3 im selben Commit nachgeführt
- [x] K12 (`1f9f04d`) — `ScheduledRecipes.razor` und `.razor.css` in `Rezepte.Web/Components/Shared/`, `ILogger`-Typ angepasst (Zeile 5), Pfad in `CalendarOccurrenceLocalTimeGuardTests.cs:24` und `ScheduledRecipesDateTimeTests` angepasst
- [x] K13 (`752dd0b`) — `ApplicationUpdatePreInstallHandlerTests.cs` und `ApplicationUpdateSettingsServiceTests.cs` in `Rezepte.Tests/Services/Updates/`, `DemoDataSeedingJobHandlerTests.cs` in `Rezepte.Tests/Services/BackgroundJobs/Handlers/`
- [x] K14 (`f3e3eea`) — `ApiClientTestFactory.cs`, `StubWorkspaceProvider.cs`, `ThrowingWorkspaceProvider.cs`, `DemoDataSeederMocks.cs` in `Rezepte.Tests/TestHelpers/`. Alle 14 Verwender binden den Namespace ein; 5 davon brauchten keine Änderung, weil sie ihn schon einbanden
- [x] K15 (`df82f89`) — `IBackgroundJobHandler.cs` in `Rezepte.Web/Services/BackgroundJobs/Handlers/`, `using` in `BackgroundJobHostedService.cs:5` ergänzt
- [x] K16 (`3ef501a`) — `LoadingBarWiringTests.cs` in `Rezepte.Tests/Components/Layout/`

### Namespace-Vorgabe und Scope

- [x] Entfallene Namespaces — `git grep -w` nach `Rezepte.Web.Contracts`, `Rezepte.Web.Dto`, `Rezepte.Web.Models`, `Rezepte.Tests.TestSupport` und `Rezepte.Tests.Browser.Auth` in allen getrackten Dateien außer `Docs/features/`: kein Treffer
- [x] Verbleibende Abweichungen vom Ordnerpfad — unter allen getrackten `*.cs` nur `Services/ApiClient.cs` (A6) sowie `Program.cs` und `GlobalUsings.cs` ohne Namespace (nach R4 erlaubt)
- [x] Keine Logikänderung — außerhalb von K2 und K4 ändern sich im C#- und Razor-Code nur `using`-, `@using`- und Namespace-Zeilen, voll qualifizierte Typnamen und der Pfad im Wächtertest. Keine Zeile mit einer Prüfaussage geändert; Anzahl der Testattribute unverändert (1246)
- [x] Keine automatische Strukturprüfung, keine Änderung an Workflows, Hooks oder Projektdateien

### Strukturdokumente (Schritt 19, `735c8a5`)

- [x] `Docs/project-structure.md` — Verweis auf `AGENTS.md` als verbindliche Quelle (Zeile 3), alle 11 Projekte, alle 7 weiteren Root-Ordner, alle 19 Ordner von `Rezepte.Web` und alle Themenordner von `Services`. Alle genannten Ordner existieren; `Docs/` richtig geschrieben; keine eigenen Ablageregeln
- [x] `.github/copilot-instructions.md`, Abschnitte 4.1 und 4.2 — Ordnerlisten durch Verweise ersetzt (Zeilen 130 und 139)
- [x] `.github/copilot-instructions.md`, Abschnitt 4.3 — Ordnerzeile entfernt, übrige MAUI-Richtlinien erhalten
- [x] `.github/copilot-instructions.md`, Abschnitt 7 — Ressourcenpfad an R16 angeglichen (Zeile 162). Suche nach `/Views`, `/Mappings`, `/Infrastructure`, `/Pages`, `/Shared`: kein Treffer
- [x] `changes.log` — deutscher Eintrag oben (Zeilen 1 bis 8), inhaltlich passend zum Diff

## Offene Aufgaben

Keine im Prüfumfang.

## Hinweise

- **Schritt 20 steht noch aus:** Release-Build, Formatprüfung, drei Testreihen, manueller Aufruf, Regelabgleich durch einen anderen Agenten, Abgleich mit `approval.md` und Prüfpunkt F2. Die Aufgaben 62 bis 68 bleiben deshalb `Offen`. Die Namespace- und Pfadprüfungen dieses Reviews ersetzen den Regelabgleich nicht.
- **Prüfpunkt F3:** Die Aufgabenliste wurde aktualisiert. Die Abschnitte „Freigabe“ und „Abschlussprüfung“ sind wortgleich zum Stand in `7f5c215`. Die geänderte Aufgabenliste und diese Datei sind noch nicht committet.
- **`approval.md`, kleine Formabweichungen ohne Wirkung:** Überschriftenebene und ein schließendes Anführungszeichen im Einleitungssatz weichen von `AGENTS.md` ab. Die Korrektur zu R18 (`c890472`) steht mit Begründung in der Datei und im Abschnitt „Freigabe“.
