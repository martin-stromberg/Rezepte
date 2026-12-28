# Code-Review (Abschlussprüfung)

## unbewiesen

- **Manuelle Abnahme:** nicht wiederholt. Die fünf Szenarien hat der Repository-Inhaber am 2026-12-28 selbst ausgeführt; Nachweis ist `test-results.1.md`. Der einzige spätere Commit an Quelltext oder Konfiguration (`b3acbd6`) entfernt ein ungenutztes `using` und ändert einen Kommentar.
- **Linux-Build und CI:** nicht ausgeführt. Build und Tests liefen nur unter Windows.
- **Extern gebaute Import-Plugins:** nicht geprüft. Die Projekte `Rezepte.Import.*` sind gegenüber `890af6b` unverändert.

## kaputt

Kein Fehler im Quelltext gefunden. Der ursprünglich hier geführte Befund (toter Commit-Verweis in `license-check.md`) ist behoben — siehe „Nachtrag des Orchestrators”.

## unbekannt

- Keine.

## Ergebnis

**Status:** Keine Befunde

Der einzige blockierende Befund (toter Verweis auf den ersetzten Commit `bdaca5a` in `license-check.md`) ist behoben, siehe „Nachtrag des Orchestrators”. Quelltext, Konfiguration, `AGENTS.md` und Dokumentation sind ohne Befund, und es gibt keinen Strukturverstoß. Release-Build und alle drei Testreihen sind erfolgreich.

**Verglichene Stände:** Merge-Base `890af6b` (`origin/staging`) gegen `9d180d8` einschließlich der noch nicht committeten Änderungen an `todo.md` und `review-code.2.md`.

**Nachweisumgebung:**

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 (Diff, Regelabgleich, Suchen) | `9d180d8` und Arbeitsstand; Vergleich mit einem Export von `890af6b` | Windows 11, Git; Anwendung nicht ausgeführt | nicht relevant, statische Prüfung | keine | keine | lokaler Lesezugriff | Dateisystem ohne Unterscheidung von Groß- und Kleinschreibung; Pfade deshalb über Git geprüft | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27); Prüfdatum 2026-12-28 |
| S2 (Build, Format, Tests) | `9d180d8`, Arbeitsverzeichnis | Windows 11, .NET SDK 11.0.101 | Release | keine | Testdaten der Testprojekte | lokaler Benutzer | kein Linux, keine produktionsnahe Umgebung | wie S1 |

## Befunde

### Docs/features/task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu/license-check.md

- **Toter Verweis** — Zeile 28 und Zeile 32 nennen den Korrektur-Commit als `bdaca5a`. Dieser Commit wurde beim Neuaufbau der Historie durch `b3acbd6` ersetzt und ist kein gültiges Objekt mehr. `review-code.2.md` hatte in Empfehlung 2 verlangt, diesen Verweis anzupassen. Der Nachtrag dort meldet beide Punkte als umgesetzt, dieser Teil fehlt aber.

  Empfehlung: In beiden Zeilen `bdaca5a` durch `b3acbd6` ersetzen. Build und Tests müssen danach nicht wiederholt werden. Zur Kontrolle nach `bdaca5a` suchen: Treffer dürfen nur noch in `review-code.1.md`, `review-code.2.md` (dort bewusst mit Zuordnung alt → neu) und in diesem Bericht stehen.

## Nachtrag des Orchestrators (nach diesem Review)

Der Verweis ist korrigiert: `license-check.md`, Zeile 28 und 32, nennt jetzt `b3acbd6` statt `bdaca5a`. Build und Tests wurden wie empfohlen nicht wiederholt, da die Korrektur nur Text in einem Arbeitsartefakt ändert. Kontrollsuche nach `bdaca5a` im Arbeitsbaum: Treffer nur noch in `review-code.1.md`, `review-code.2.md` und diesem Bericht (alle drei bewusst, als historischer Befund).

## Prüfung der Adresskorrektur

| Prüfung | Ergebnis |
|---|---|
| Adresse der produktiven Installation in versionierten und ungetrackten Dateien | kein Treffer, auch nicht in `license-check.md` und `license-check.1.md` |
| Adresse in den Commits `890af6b..HEAD` | kein Treffer |
| Adresse in allen 5123 Commit- und Dateiobjekten der Objektdatenbank | kein Treffer; Gegenprobe mit einem bekannten Wort liefert Treffer |
| Alte Commits `4ce5cd4`, `41d0240`, `0150ff2`, `bdaca5a`, `29c5f71` | keiner ist noch ein gültiges Objekt |
| Verweise auf alte Hashes in versionierten Dateien | nur `bdaca5a` in `license-check.md`, siehe Befund |
| Übrige Commit-Hashes in Artefakten, `AGENTS.md` und `changes.log` | alle auflösbar |
| Lokale Pfade, IP-Adressen, Hostnamen, Mailadressen in den Artefakten dieses Branches | kein Treffer |

## Gesamtprüfung (Schritt 20 des Plans)

### Build und Tests

| Prüfung | Ergebnis |
|---|---|
| `dotnet build Rezepte.sln --configuration Release --no-incremental -p:TreatWarningsAsErrors=true` | 0 Warnungen, 0 Fehler |
| `dotnet format Rezepte.sln --verify-no-changes --no-restore --severity error` | Exit-Code 0, keine Ausgabe |
| `Rezepte.Tests`, `Category!=OsInterface` | 1173 erfolgreich, 0 fehlgeschlagen, 2 übersprungen, gesamt 1175 |
| `Rezepte.Tests`, `Category=OsInterface` | 25 von 25 erfolgreich |
| `Rezepte.Tests.Browser` | 60 von 60 erfolgreich |

Die Testanzahl entspricht in allen drei Reihen dem Ausgangszustand in `plan.md`. Übersprungen wurden `PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable` und `VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive`.

### Abgleich mit der Freigabe

- **Regeltext:** R1–R29 stimmen in `AGENTS.md`, `approval.md` und `plan.md` zeichengenau überein. Im Einleitungssatz unterscheidet sich `approval.md` nur in einem schließenden Anführungszeichen.
- **IDs:** Alle 30 IDs sind freigegeben (K1–K16 und A1–A4, A6, A7, A9–A12, A14–A17). `AGENTS.md` führt genau diese 14 Ausnahmen. Die verletzte Regel ist je Ausnahme gleich, fünf Begründungen (A2, A3, A4, A10, A11) sind sprachlich geglättet und inhaltlich gleich.
- **Commits:** Zu jeder K-ID gibt es genau einen Commit, alle nach der Freigabe (`43a05f0`) und dem Regel-Commit (`a9b625c`). `AGENTS.md` wurde danach nur in den Pfaden zu A2 und A3 geändert, passend zu K10 und K11.
- **Prüfpunkt F2:** erfüllt. `approval.md` hat keine offenen Änderungen. Der letzte Commit ist `c890472`; die Aufgabenliste nennt ihn und `43a05f0`.
- **Abschnitte „Freigabe“ und „Abschlussprüfung“ der Aufgabenliste:** seit `7f5c215` unverändert.

### Entfallene Namen und Pfade

Gesucht wurde im ganzen versionierten Bestand, ohne die Artefakte dieses Branches:

- `Rezepte.Web.Contracts`, `Rezepte.Web.Dto`, `Rezepte.Web.Models`, `Rezepte.Tests.TestSupport`, `Rezepte.Tests.Browser.Auth` als ganze Wörter: kein Treffer.
- `ScheduledRecipeDto`, `LoginRequest`: nur der Eintrag in `changes.log`, der die Entfernung beschreibt.
- 47 alte Dateipfade, auch mit `\` und ohne Projektordner: Treffer nur in Artefakten früherer Aufgaben unter `Docs/features/` und `Docs/projects/`. Sie beschreiben den damaligen Stand; nichts ist nachzuziehen.
- Die fünf Altordner enthalten keine versionierten Dateien und existieren auch auf der Platte nicht mehr.

### Regelabgleich R1–R29

Der Abgleich lief in drei Durchgängen über den ganzen Bestand, jeweils auf `890af6b` und `9d180d8`.

- **Datei → Regel:** Auf `9d180d8` haben alle 869 Dateien eine Regel. Auf `890af6b` blieben 7 von 841 ohne Regel; das sind genau die Dateien aus K1 (4) und K6 (3).
- **Inhalt → Ablageort und Ablageort → Inhalt:** siehe Tabelle. Kein Treffer ist ohne Zuordnung.
- **Probe:** Auf `890af6b` finden die Prüfwege alle 16 K-IDs, alle 14 A-IDs und alle Einträge aus „Geprüft, keine Abweichung“ wieder. Der Prüfweg zu R5 war zunächst zu eng und wurde um `Ok(…)`, `ReadFromJsonAsync` und `JsonElement` erweitert.
- **Gegenprobe:** Jeder Pfad und jeder Typname der Ausnahmetabelle existiert. Die Anzahlen stimmen: A1 (31 Records, 8 Controller), A2 (19), A3 (12), A6 (35 Dateien), A9 (15 und 26), A12 (11), A14 (Snapshot und 6 Designer), A16 (20 Dateien, davon 12 Tests).

„Geprüft“ verweist auf den Abschnitt „Geprüft, keine Abweichung“ in `plan.md`.

| Regel | Suchweg | Treffer auf `9d180d8` | Zuordnung |
|---|---|---|---|
| R1 | Projekte gegen `Rezepte.sln`, Wurzel von `Rezepte.Web/` | 11 von 11 Projekten, 6 Dateien in der Wurzel | regelkonform |
| R2 | Gleichnamige Dateien in Host und SDK, Host-Typen in Plugins | 2 doppelte Dateien | A4; Host-Typen „Geprüft“ |
| R3 | Implementierungen von `IImportPlugin` | 5 | regelkonform |
| R4 | Namespace je `*.cs` gegen Ordner, `@namespace` in Razor | 1 Abweichung; 3 Dateien ohne Namespace; 1 `@namespace`, passt zum Ordner | A6; `GlobalUsings.cs` und zwei `Program.cs` erlaubt |
| R5 | Rückgaben und Request-Körper aller Controller, Client-Aufrufe, `JsonSerializer`; alle Typen in `Dtos/` | 31 Records in Controllern, 19 `Export*Dto`, 8 Typen in `Dtos/` | A1, A2; übrige „Geprüft“ |
| R6 | Klassen in `ViewModels/`, `ViewModel` außerhalb | 3, außerhalb keine | regelkonform |
| R7 | `DbSet<T>` gegen Ablageort, alle Enums, DbContext, Migrationen | 20 `DbSet`, davon 1 außerhalb; 7 Enums in C#, 3 private in Razor | A14; 3 Enums „Geprüft“ |
| R8 | Ableitungen von `ControllerBase` | 20 Dateien, außerhalb keine | regelkonform |
| R9 | Dateien direkt in `Services/` nach Namensstamm, Inhalt der Themenordner | 25 flache Dateien, ein Stamm mit mindestens drei Dateien (`Recipe`, 4) | A15 |
| R10 | 40 Interfaces gegen Dateiname und Ordner der Implementierung | 12 abweichende Dateinamen, kein abweichender Ordner | A3 |
| R11 | Verwender aller Service-Typen | `RecipeCreateIngredient` wird von anderen Themen genutzt, liegt aber bei seinem Service | regelkonform, A15 |
| R12 | `@page`, Verwender, `*.razor.css`, C#-Dateien in `Components/` | 15 CSS-Dateien neben ihrer Komponente; keine Seite ohne Route in `Pages/`, keine mit Route außerhalb | regelkonform |
| R13 | Bindungen, `*Options` und `*Settings`, statische Bibliothekseinstellungen | 4 Typen außerhalb von `Configuration/` | „Geprüft“ |
| R14 | Erweiterungsmethoden, DI-Registrierungen, Dateien in `Extensions/` | 3 abweichende Dateien; 2 `Use…`-Methoden bei ihrer Middleware | A7; `DataProtectionKeyRing` „Geprüft“ |
| R15 | Anmeldung, Passwörter, Schlüssel, Rate Limits, Adressprüfung, Enricher, Prozessoren, Middleware, Health Checks | eigene Bausteine außerhalb: `TokenService`, `LogRedaction`, `TraceContextEnricher` | A16, A7; übrige nur Nutzung oder „Geprüft“ |
| R16 | Alle `*.resx`; neue Zeichenketten in C# und Razor seit `890af6b` | 1 Ressourcendatei, keine neue Zeichenkette | Bestand A17 |
| R17 | CSS, JavaScript, HTML, Bilder, Schriften, Archive im ganzen Repository | keine Datei am falschen Ort | regelkonform; `release.config.js` R25, `status.html` R28 |
| R18 | Testklasse gegen Ordner der Quelle | 67 passend, 40 mit anderem Ordner, 13 ohne namensgleiche Quelle | 38 Dateien A9; übrige „Geprüft“ (nach Thema benannt, Wächtertests) |
| R19 | Tests mit Zugriff auf Repository-Dateien; Inhalt von `Deployment/`, `Scripts/`, `ContractExport/` | 4, 1 und 1 Datei | A10; übrige regelkonform |
| R20 | Dateien ohne Testmethode außerhalb von `TestHelpers/` | 3 Testbasisklassen | regelkonform |
| R21 | Browser-Projekt je Ordner | keine Abweichung | regelkonform |
| R22 | Projekte nur für Tests | `Rezepte.Updater.TestHost` | A11 |
| R23 | Alle Skripte außerhalb von `wwwroot/` und `site/` | nur `scripts/`, `.githooks/` und `release.config.js` | regelkonform; letzte R25 |
| R24 | Alle Dateien in `.github/` | 19 | regelkonform |
| R25 | Root-Dateien, `lib/`, `contract-baselines/`, `*.dll`, `*.nupkg` | 4 DLL, 1 Paket am vorgesehenen Ort | regelkonform |
| R26 | Alle `*.md`, Ordner und Dateien in `Docs/` | 15 Dateien direkt in `Docs/`, 29 in `Docs/help/`, jeder Unterordner mit `index.md` | regelkonform |
| R27 | Änderungsprotokolle | 2 | regelkonform |
| R28 | `Docs/features/`, `Docs/projects/` | 11 Aufgabenlisten am alten Ort | A12 |
| R29 | Laufzeitordner mit `git check-ignore` | `exports/`, `update-backups/`, `updates/`, `plugins/`, `logs/`, `data-protection-keys/` ignoriert; `AGENTS.md` nicht mehr ignoriert | regelkonform |

**Grenzen der Suche:** Die Suchen arbeiten mit Textmustern, nicht mit einem Syntaxbaum. Bei R16 wurden nur neue Texte gesucht; der Bestand ist mit A17 ausgenommen und wurde nicht neu gezählt.

## Strukturprüfung

### Quellen

- `AGENTS.md` (Repository-Root), Abschnitt „Projektstruktur und Ablagekonventionen“ mit R1–R29 und Tabelle „Dokumentierte Ausnahmen“, vollständig gelesen. Geltungsbereich: gesamtes Repository.
- `approval.md`, Stand 1.

### Abdeckung

Alle 132 geprüften Dateien sind einer Regel oder einer bestätigten Ausnahme zugeordnet und liegen richtig. Gegenüber der Zuordnung in `review-code.2.md` kamen nur `test-results.md` und `review-code.2.md` hinzu, beide nach R28. Es gibt keine neue doppelte Ablagestelle und keine neue Parallelstruktur.

## Weitere Prüfungen

- **Keine Logikänderung:** Der Diff außerhalb der Artefakte enthält nur `using`- und Namespace-Zeilen, voll qualifizierte Typnamen, einen Dateipfad in einem Wächtertest und die Entfernung von `ScheduledRecipeDto` und `LoginRequest` (K2). `IRecipeService` ist zeilengleich umgezogen (K4).
- **README:** Der neue Link auf `AGENTS.md` stimmt. Weitere Angaben sind durch die Umstellung nicht veraltet.
- **Release Notes:** `Docs/RELEASE_NOTES.md` ist zu Recht unverändert, weil es keine Änderung für Anwender gibt (R27). Der technische Eintrag steht in `changes.log` und stimmt mit dem Diff überein.
- **`Docs/help/`:** unverändert; keine Seite nennt einen alten Pfad oder Typ.
- **`Docs/project-structure.md`:** Projekte, Ordner in `Rezepte.Web` und Themenordner in `Services` stimmen mit dem Bestand überein.
- **Links:** Alle 43 relativen Links in `README.md`, `AGENTS.md`, `CLAUDE.md`, `Docs/index.md`, `Docs/project-structure.md` und `.github/copilot-instructions.md` führen zu vorhandenen Zielen.

## Offen für den Abschluss

Diese Punkte sind keine Befunde am Diff, gehören aber laut Plan oder Aufgabenliste zum Abschluss:

1. **Aufgabenliste:** Nr. 62 bis 68 stehen noch auf „Offen“, und die Einleitung sagt, es liege noch kein protokollierter Testlauf vor. Die Datei bleibt nach dem Löschen des Feature-Verzeichnisses bestehen und sollte vorher aktualisiert werden. Die Abschnitte „Freigabe“ und „Abschlussprüfung“ bleiben dabei wörtlich erhalten.
2. **`structure-check.md`:** Aufgabe 65 verlangt, das Ergebnis des Regelabgleichs dort festzuhalten und zu committen. Es steht nur in diesem Bericht. `structure-check.md` enthält noch den Stand vor der Freigabe, darunter drei falsche Angaben: 19 statt 20 `DbSet`, 0 statt 6 Dateien in der Wurzel von `Rezepte.Web/` und `IRecipeShareService` als Interface ohne eigene Datei.
3. **`.claude/`:** Der ungetrackte Ordner enthält nur Sperrdateien des Werkzeugs und gehört nicht in den Commit.

## Nicht blockierende, auftragsfremde Hinweise

- `Rezepte.Web/Services/UserService.cs:3`: `using Rezepte.Web.Dtos;` ist ungenutzt. Das war am Fork-Punkt mit dem alten Namespace genauso.
- Die in `test-results.1.md` gesammelten Punkte F1 bis F3 (Pflicht zur E-Mail-Adresse beim Speichern des Profils, nicht übersetzte Meldungen „Password changed.“ und „Profile saved“) bestanden schon vor diesem Branch. Mit dem Feature-Verzeichnis entfällt auch diese Liste; für die Punkte ist deshalb vorher ein Folge-Issue sinnvoll.

## Geprüfte Dateien

**Abgrenzung:** Geprüft wurden alle gegenüber `890af6b` hinzugefügten, geänderten und umbenannten Dateien sowie das ungetrackte `review-code.2.md`. Nicht dazu gehören der Ordner `.claude/` und dieser Bericht.

**Prüftiefe:** Bei Quelltext, Konfiguration und Dokumentation wurde der vollständige Diff gelesen; bei `RecipeService.cs` und `IRecipeService.cs` wurde er maschinell auf Zeilengleichheit verglichen. Mit (v) markierte Dateien wurden im Endstand ganz gelesen. Bei den übrigen Arbeitsartefakten wurden nur Ablage, private Angaben und Commit-Hashes geprüft.

- `.github/copilot-instructions.md`
- `.gitignore`
- `AGENTS.md` (v)
- `CLAUDE.md` (v)
- `Docs/features/task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu-tasks.md` (v)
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
  - `license-check.1.md` (v)
  - `license-check.md` (v)
  - `plan-check.1.md`
  - `plan-check.2.md`
  - `plan-check.3.md`
  - `plan-check.4.md`
  - `plan-check.md`
  - `plan.md` (v)
  - `requirement.md`
  - `review-code.1.md`
  - `review-code.2.md` (v)
  - `review-usability.md` (v)
  - `review.md` (v)
  - `structure-check.md` (v)
  - `test-results.1.md` (v)
  - `test-results.md` (v)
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
- `Rezepte.Tests/Components/Layout/LoadingBarWiringTests.cs`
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
- `Rezepte.Web/Components/Shared/ScheduledRecipes.razor`
- `Rezepte.Web/Components/Shared/ScheduledRecipes.razor.css`
- `Rezepte.Web/Controllers/AdminExportCleanupController.cs`
- `Rezepte.Web/Controllers/AdminExportsController.cs`
- `Rezepte.Web/Controllers/AuthController.cs`
- `Rezepte.Web/Controllers/JobsController.cs`
- `Rezepte.Web/Controllers/SecurityTxtController.cs`
- `Rezepte.Web/Controllers/UserExportFilesController.cs`
- `Rezepte.Web/Controllers/UserStatsController.cs`
- `Rezepte.Web/Controllers/UsersController.cs`
- `Rezepte.Web/Dtos/AuthDtos.cs`
- `Rezepte.Web/Dtos/CalendarEventDto.cs`
- `Rezepte.Web/Dtos/UserDtos.cs`
- `Rezepte.Web/Dtos/UserStatsDto.cs`
- `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs`
- `Rezepte.Web/Services/BackgroundJobs/BackgroundJobHostedService.cs`
- `Rezepte.Web/Services/BackgroundJobs/Handlers/DemoDataSeedingJobHandler.cs`
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportAllJobHandler.cs`
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportUserJobHandler.cs`
- `Rezepte.Web/Services/BackgroundJobs/Handlers/IBackgroundJobHandler.cs`
- `Rezepte.Web/Services/DemoData/DemoCookbook.cs`
- `Rezepte.Web/Services/DemoData/DemoDataSeeder.cs`
- `Rezepte.Web/Services/DemoData/DemoDataSource.cs`
- `Rezepte.Web/Services/DemoData/DemoRecipe.cs`
- `Rezepte.Web/Services/DemoData/IDemoDataSeeder.cs`
- `Rezepte.Web/Services/Export/ExportCleanupHostedService.cs`
- `Rezepte.Web/Services/Export/ExportCleanupService.cs`
- `Rezepte.Web/Services/Export/ExportJobFileStore.cs`
- `Rezepte.Web/Services/Export/ExportService.cs`
- `Rezepte.Web/Services/Export/PdfGenerator.cs`
- `Rezepte.Web/Services/IRecipeService.cs`
- `Rezepte.Web/Services/RecipeService.cs`
- `Rezepte.Web/Services/SecurityTxt/ISecurityTxtRenderer.cs`
- `Rezepte.Web/Services/SecurityTxt/ISecurityTxtSettingsService.cs`
- `Rezepte.Web/Services/SecurityTxt/SecurityTxtRenderer.cs`
- `Rezepte.Web/Services/SecurityTxt/SecurityTxtSettingsService.cs`
- `Rezepte.Web/Services/SettingsService.cs`
- `Rezepte.Web/Services/Updates/UpdateBackupService.cs`
- `Rezepte.Web/Services/UserService.cs`
- `Rezepte.Web/ViewModels/UserProfileViewModel.cs`
- `changes.log`

Gelöscht und deshalb nicht auf die Ablage geprüft: `Rezepte.Web/Dtos/ScheduledRecipeDto.cs`. Im Repository gibt es keinen Verwender mehr.
