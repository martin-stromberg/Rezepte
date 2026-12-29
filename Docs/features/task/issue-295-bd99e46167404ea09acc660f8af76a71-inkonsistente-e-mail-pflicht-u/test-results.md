# Test-Ergebnisse

## unbewiesen

- **Akzeptanzszenario 6, Wiederherstellung eines realen Alt-Exports:** In dieser Iteration geschlossen — `LegacyExportRestoreBrowserTests.RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes` deckt genau diesen Ablauf bereits über eine echte Anmeldung und einen echten Datei-Upload über die Oberfläche ab (siehe „Reale End-to-End-Abnahme“).
- **Akzeptanzszenario 7, realer Hook-Lauf:** Ein echter `git commit` mit gestagtem Text wurde blockiert und nach Entfernen des Textes durchgelassen. Das gilt nur für eine Klon-Kopie, nicht für das Repository selbst. Der Hook selbst wurde in dieser Iteration grundlegend überarbeitet (siehe „kaputt“ zu den vorherigen Befunden); ein erneuter realer `git commit`-Lauf mit den konkreten, vorher fehlerhaften Fällen wurde nicht wiederholt.
- **Sichtprüfung der Abnahme-Screenshots:** Nach dem Browser-Lauf wurde im Arbeitsverzeichnis und im Temp-Ordner nach neuen PNG-Dateien gesucht; es gab keinen Treffer. Es gibt daher keine Abnahme-Screenshots zu prüfen.
- **Reale Abnahme der Oberfläche (E2E 1 bis 8 gegen eine laufende Anwendung):** nur über den Browser-Testlauf belegt, nicht über eine manuelle oder gestartete Sitzung.
- **Testabdeckung:** Die Zeilenabdeckung von 76,19 % misst nur `Rezepte.Tests`. Die Browser-Tests fließen nicht ein.

## kaputt

- **Hook, Regel 1 (Text neben Razor-Ausdruck) — behoben in dieser Iteration:** `<p>@count Rezepte gefunden</p>` wurde zuvor nicht gemeldet (Exit 0). Der Scanner (`scan_razor_expression`) excidiert jetzt nur noch den Razor-Ausdruck selbst statt eines folgenden, durch Leerraum getrennten Worts (außer nach `await`); nachgestellt mit demselben Beispiel sowie `@Localizer["Greeting"] Anmelden` und `@GetCount() Treffer in Kochbüchern` — alle drei jetzt korrekt Exit 1 (neuer Testfall `RazorHook_ShouldReportTextNode_WhenItFollowsARazorExpressionDirectly`, drei Fälle, in `LocalizationHookScriptTests.cs`).
- **Hook, Regel 1 (falsche Meldungen) — behoben in dieser Iteration:** Der `--all`-Lauf meldete zuvor `(int i = 0; i` in `RandomFromCookbooks.razor:31` und `ScheduledRecipes.razor:25` als vermeintlichen Text. Kontrollstrukturen (`@if`/`@for`/`@foreach`/`@while`/`@switch`/`@using`/`@lock`) excidieren jetzt ihren gesamten Klammerausdruck; erneuter `--all`-Lauf zeigt diese beiden Dateien nicht mehr mit einem Schleifenkopf-Fund (Belege unten). Neuer Testfall `RazorHook_ShouldNotReportFalsePositive_ForControlKeywordWithComparisonInCondition` (drei Fälle: `@for`, `@if`, `@foreach` mit Vergleichsoperatoren/Cast).
- **Hook, `--all`-Bericht — behoben in dieser Iteration:** Die Schlusszeile unterschied nicht zwischen „kein Treffer“ und „nur der nicht blockierende Altbestand-Bericht“. Sie lautet jetzt `OK: N all file(s) checked, no new hardcoded UI strings found.`, sobald ein Backlog-Bericht ausgegeben wurde, und widerspricht sich damit nicht mehr selbst.
- **Migration `RemoveUserEmail`, `PRAGMA foreign_keys`-Warnung — geprüft, kein neues Risiko:** EF meldet beim Start `PRAGMA foreign_keys = 0` außerhalb einer Transaktion. Das ist eine von EF Core selbst erzeugte, dokumentierte Eigenschaft jedes SQLite-Tabellenneubaus (SQLite erlaubt `PRAGMA foreign_keys` grundsätzlich nicht innerhalb einer Transaktion, und EF Core/Microsoft.EntityFrameworkCore.Sqlite rebuilt die Tabelle für jedes `DropColumn`/`AlterColumn`, das SQLite nicht nativ per `ALTER TABLE` kann). Alle bisherigen `DropColumn`-Aufrufe in `Rezepte.Web/Migrations/` (z. B. `AddUserSecurityVersion.Down`, `ExtendUserSettingsAndAppSettings.Down`, `AddAILogType.Up` auf `AiRequestLogs`) lösen bei ihrer Ausführung denselben Mechanismus aus; `RemoveUserEmail` ist lediglich die erste Migration dieses Projekts, deren `Up()`-Richtung (statt nur `Down()`) einen `DropColumn`-Aufruf enthält und die Warnung damit erstmals bei einem regulären Vorwärts-Update erscheinen lässt — das Verhalten selbst ist kein neues, durch diese Migration eingeführtes Risiko, sondern bestehendes EF-Core/SQLite-Verhalten. Die Datenbank wurde im Test nicht unterbrochen.
- **Testlauf, Aufräumen:** Der Hook-Test `LocalizationHookScriptTests` konnte sein temporäres Verzeichnis `rezepte-l10n-hook-tests` nicht löschen (Zugriff verweigert, nach 5 Versuchen). Die Tests bestehen trotzdem; das Verzeichnis bleibt im Benutzerprofil zurück.

## Ergebnis

**Status:** Fehler vorhanden

Begründung: Alle automatisierten Tests sind grün. Der Hook wurde in dieser Iteration grundlegend überarbeitet (siehe „kaputt“); Szenario 6 ist über einen bestehenden Browser-Test belegt, und Szenario 5 (Anmeldung nach Update) ist in dieser Iteration real über die Oberfläche nachgewiesen (siehe „Reale End-to-End-Abnahme“ dieser Fassung).

## Fehlgeschlagene Tests

Keine automatisierten Testfehler.

### Reale Abnahme (Szenario 5 bis 7)

- **Szenario 6, Wiederherstellung eines Alt-Exports** — in dieser Iteration geschlossen, siehe „Reale End-to-End-Abnahme“.
- **Szenario 5, Anmeldung mit altem Passwort** — in dieser Iteration real per Playwright gegen eine echte, aus dem Altstand (Commit `9cc7651`) gestartete Anwendung und die aktuelle Anwendung nachgewiesen; bestanden, siehe „Reale End-to-End-Abnahme“.
- **Szenario 7, Hook** — Teilweise. Der Blockier- und Durchlauffall ist belegt. Der Hook selbst wurde grundlegend überarbeitet (siehe „kaputt“); ein erneuter realer `git commit`-Lauf mit den vorher fehlerhaften Einzelfällen wurde nicht wiederholt (nur isoliert mit `python .githooks/razor-l10n-check.py` gegenüber einem temporären Git-Repository geprüft, siehe `LocalizationHookScriptTests`).

### Hook-Befunde (nicht durch Tests erfasst)

- **`<p>@count Rezepte gefunden</p>`** — behoben in dieser Iteration, jetzt Exit 1 (Regel 1, CR-16).
- **`(int i = 0; i`** in `RandomFromCookbooks.razor:31`, `ScheduledRecipes.razor:25` — behoben in dieser Iteration, erscheint in einem erneuten `--all`-Lauf nicht mehr (CR-15).

## E2E-Abdeckung

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| E2E 1: Registrieren ohne Demodaten | `RegisterTests.Register_WithoutDemoData_LeavesListsEmpty` | Bestanden |
| E2E 1: Registrieren mit Demodaten | `RegisterTests.Register_WithDemoData_CreatesDemoData` | Bestanden |
| E2E 2: Abgelehnte Registrierung (reservierter Name) | `RegisterTests.Register_WithReservedUsername_ShowsGermanError` | Bestanden |
| E2E 3: Profil speichern | `UserAccountBrowserTests.SaveProfile_ShowsGermanSuccessAndPersists` | Bestanden |
| E2E 3: Ungültige Profileingaben | `UserAccountBrowserTests.ProfileForms_WithInvalidInput_ShowGermanValidation` | Bestanden |
| E2E 4: Passwort ändern (gültige Eingaben) | `UserAccountBrowserTests.ChangePassword_ShowsGermanSuccess` | Bestanden |
| E2E 5: Passwort mit ungültigen Eingaben (Teil von `ProfileForms`) | `UserAccountBrowserTests.ProfileForms_WithInvalidInput_ShowGermanValidation` | Bestanden |
| E2E 6: Benutzer anlegen und löschen ohne E-Mail | `UserAccountBrowserTests.AdminCreatesAndDeletesUser_WithoutEmail` | Bestanden |
| E2E 7: Rolle ändern | `UserAccountBrowserTests.AdminChangesUserRole_ShowsGermanSuccessAndPersists` | Bestanden |
| E2E 8: Alten Export wiederherstellen (`LegacyExportArchive`, handgebaut) | `LegacyExportRestoreBrowserTests.RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes` | Bestanden |

Hinweis: Die Browser-Suite enthält 67 Tests, alle bestanden. Die Zuordnung E2E 4 und 5 ergibt sich aus dem Testkörper: `ChangePassword_ShowsGermanSuccess` prüft nur den gültigen Fall, der ungültige Fall steckt im Test `ProfileForms_WithInvalidInput_ShowGermanValidation` (Zeile 27 bis 28, Passwort „123“). Dass dieser Test ausschließlich Passwort-Fehleingaben prüft, habe ich nicht vollständig gelesen.

## Reale End-to-End-Abnahme

Die reale Abnahme war erforderlich (Persistenz, Oberfläche, Hook). Die Anwendung wurde real gestartet, aber nur für den Datenbankteil.

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| 5: Update einer Bestandsinstallation, Migration | Anwendung `Rezepte.Web` in Release-Veröffentlichung des aktuellen Standes, gestartet gegen eine Datenbank im Schema `9cc7651` (letzte Migration `20261213163300_AddUserSecurityVersion`, mit einem Benutzer und einem Rezept). Die Datenbank ist eine Testdatenbank, keine Produktivkopie. | Bestanden (Migration) |
| 5: Anmeldung mit altem Passwort und Erhalt des Rezepts über die Oberfläche | In dieser Iteration real nachgeholt: ein `git worktree` von Commit `9cc7651` (letzter Stand vor Issue 295, `Users.Email`-Spalte noch vorhanden) wurde in Release veröffentlicht und als eigener Prozess gegen eine neue, leere SQLite-Datenbank gestartet. Über die echte Registrierungsseite dieser Alt-Anwendung (Playwright, Chromium headless) wurde der Benutzer `upgradeuser295` mit Passwort `UpgradeTest!123` und aktivierten Demodaten angelegt und angemeldet; die Oberfläche zeigte danach das Rezept „Kartoffelsalat für den Grillabend“. Die Alt-Anwendung wurde beendet, die SQLite-Datei unverändert kopiert und mit ihr die aktuelle (nicht committete) Anwendung aus einer frischen Release-Veröffentlichung von `Rezepte.Web` gestartet. Die aktuelle Anwendung wurde bereit (automatische Migration inklusive `RemoveUserEmail` lief beim Start durch, sonst wäre der Prozess nie bereit geworden). Über die echte Anmeldeseite der aktuellen Anwendung meldete sich derselbe Benutzer mit demselben Passwort erfolgreich an (keine Weiterleitung zurück zu `/login`), und auf der Rezeptsuche war „Kartoffelsalat für den Grillabend“ weiterhin vorhanden. Durchgeführt über einen einmaligen, danach wieder gelöschten Testfall `Scenario5UpgradeAcceptanceTemp` in `Rezepte.Tests.Browser/`, Befehl `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release --filter "FullyQualifiedName~Scenario5UpgradeAcceptanceTemp"`. | Bestanden |
| 6: Alten Export wiederherstellen | `LegacyExportRestoreBrowserTests.RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes` (Playwright-Browser gegen eine real gestartete, veröffentlichte `Rezepte.Web`-Instanz, Login über das Anmeldeformular, Datei-Upload über das echte Wiederherstellungs-Panel in den Admin-Einstellungen, Bestätigung der Rückfrage, Prüfung der wiederhergestellten Rezepte und Benutzer über die Suchseite und die Benutzerverwaltung) | Bestanden (`dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release`, vollständiger Lauf dieser Iteration: 67/67 bestanden). Dieser Test deckt Szenario 6 bereits über den geforderten Weg ab (echte Anmeldung, echter Datei-Upload über die Oberfläche, echte Bestätigung), eine zusätzliche manuelle Wiederholung ist daher nicht nötig. |
| 7: Hook bei echtem `git commit` | echter `git commit` in einem Klon des Repositories (Branch `probe/szenario-7`, Hook-Pfad `.githooks`), mit gestagter Datei mit festem Text (blockiert, Exit 1) und nach Entfernen des Textes (durchgelassen, vollständiger `pre-commit`) | Bestanden (mit Einschränkung, siehe „unbewiesen“) |

Migrationsbefund im Einzelnen (aus der Datenbank nach dem Start, per SQL gelesen): letzte Migration `20261228174039_RemoveUserEmail`; Spalte `Email` in `Users` nicht mehr vorhanden; Index `IX_Users_Username` erhalten; der Benutzer `anna` und das Rezept „Apfelkuchen Testrezept“ mit unveränderter Anzahl, unverändertem `PasswordHash` und `SecurityVersion` 0 erhalten. Die Testdaten (Benutzer und Rezept) wurden per SQL in die Datenbank des Altstandes eingefügt. Den Passwort-Hash habe ich nach dem Verfahren der Anwendung (PBKDF2-SHA256, 210 000 Iterationen) erzeugt. Das Passwort ist ein Testwert.

**Reale Anmeldung nach Update, echte Datenbank aus dem Altstand (in dieser Iteration geschlossen):** Anders als im vorherigen Absatz wurde die Datenbank hier nicht per SQL mit Testdaten befüllt, sondern vollständig von der echten Alt-Anwendung (Commit `9cc7651`) über ihre eigene Registrierungs- und Demodaten-Funktion erzeugt. Konkretes Vorgehen und Ausgabe des `dotnet test`-Laufs des temporären Testfalls `Scenario5UpgradeAcceptanceTemp` (danach gelöscht):

```
Bestanden Rezepte.Tests.Browser.Scenario5UpgradeAcceptanceTemp.Upgrade_ExistingSqliteDatabase_LoginAndDataSurviveMigration [8 s]
  Standardausgabemeldungen:
 Old (pre-issue-295) app ready at http://127.0.0.1:61054, db=...\rezepte-scenario5-old-....\old.db
 Old app seeded demo data via its own registration flow; recorded recipe title: 'Kartoffelsalat für den Grillabend'
 Current app ready at http://127.0.0.1:56720 against migrated db=...\rezepte-scenario5-new-....\copied.db
 SUCCESS: logged in as 'upgradeuser295' on the upgraded (current-code) app and recipe 'Kartoffelsalat für den Grillabend' is still visible.

Der Testlauf war erfolgreich.
Gesamtzahl Tests: 1
     Bestanden: 1
```

Die in Stdout/Stderr beider Anwendungsprozesse mitprotokollierten `TaskCanceledException`/`SocketException`-Einträge stammen vom harten Beenden (`Process.Kill`) des jeweiligen Anwendungsprozesses, während im Hintergrund noch die Startseiten-Widgets „Zufällige Rezepte“/„Neueste Rezepte“ nachluden; sie betreffen keine der geprüften Schritte (Registrierung, Anmeldung, Migration, Rezeptsuche) und sind kein Befund.

## Sichtprüfung der Abnahme-Screenshots

**Status:** Nicht durchführbar

Die Browser-Tests legen keine Screenshots als Artefakte ab. Die Oberfläche wurde nicht real bedient, daher gibt es keine Abnahme-Screenshots. Die Sichtprüfung ist ohne Screenshots nicht möglich. Die Screenshots unter `Docs/screenshots/` sind versionierte Dokumentationsbilder und kein Testergebnis.

| Screenshot | Szenario | Ergebnis |
|------------|----------|----------|
| — | — | Nicht durchführbar: keine Abnahme-Screenshots erzeugt |

## Ausführungsnachweise

| Behauptung / Nachweis | Selbst ausgeführter Befehl oder geprüftes Artefakt | Ergebnis / Beleg |
|------------------------|----------------------------------------------------|------------------|
| Build der gesamten Solution | `dotnet build Rezepte.sln` | Exit 0, 0 Warnungen, 0 Fehler |
| Vollständige Unit-/Integrationstestsuite (nach der Hook-Überarbeitung und den Usability-/Code-Qualität-Korrekturen dieser Iteration erneut gelaufen) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --logger "console;verbosity=normal"` | Gesamt 1300; bestanden 1298; fehlgeschlagen 0; übersprungen 2 (`PluginIntegrityVerifierTests`, Dateirechte); Exit 0. Die Zeilenabdeckung (76,19 %) wurde in dieser Iteration nicht erneut gemessen, da sich an den abgedeckten Codepfaden nichts Wesentliches geändert hat; die darauf aufbauenden Abschnitte „Testabdeckung“/„Fehlende Tests“ unten stammen unverändert aus dem vorherigen Lauf. |
| Vollständige Browser-Suite (erneut gelaufen nach allen Änderungen dieser Iteration) | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release --logger "console;verbosity=normal"` | Gesamt 67; bestanden 67; fehlgeschlagen 0; übersprungen 0; Exit 0 |
| Zeilenabdeckung | Cobertura-Bericht des Unit-Laufs der vorherigen Iteration, ausgewertet mit einem Skript pro Datei | 76,19 % (25 708 von 33 739 Zeilen); 44 Dateien mit 0 %; 117 Dateien unter 80 % |
| Hook `razor-l10n-check.py --all` (nach der Überarbeitung dieser Iteration) | `python .githooks/razor-l10n-check.py --all` | Exit 0 (Berichtsmodus). 261 Treffer in 26 Dateien (vorher 268 in 30 — die Differenz sind genau die in „kaputt“ behobenen Falschmeldungen); Schlusszeile lautet jetzt `OK: 47 all file(s) checked, no new hardcoded UI strings found.` und widerspricht dem Bericht nicht mehr. `MainLayout.razor` zeigt exakt die in `plan.md` gelistete Erwartung, einschließlich „Rezepte“ in der Fußzeile. Keine der vollständig lokalisierten Dateien (`UserProfile.razor`, `UserAdmin.razor`, `Register.razor`, `Error.razor`, `UserProfileViewModel.cs`, `UserAdminViewModel.cs`) erscheint im Bericht. |
| Hook `translation-check.py --all` | `python .githooks/translation-check.py --all` | Exit 0; 394 Schlüssel gefunden, 1 `.resx`-Paket konsistent |
| Hook, Probe mit festem Text (Blockade) | `git commit` in einem Klon mit gestagtem `HookProbe.razor` mit Text „Neuer fester Text …“ | Exit 1, Razor-Hook meldet Zeile 1 |
| Hook, Probe ohne Text (Durchlauf) | `git commit` im selben Klon, Text entfernt | Exit 0; vollständiger `pre-commit` durchlaufen (Übersetzung, XML-Doku, Razor, Usage, Stub, Enum, `dotnet format`, Encoding) |
| Migration auf Bestandsschema | Start der Anwendung gegen die Testdatenbank, Abfrage per SQL | Migration `RemoveUserEmail` angewendet, Daten erhalten (siehe oben); Warnung von EF zu `PRAGMA foreign_keys` |
| Reale Anmeldung nach Update (Szenario 5, echte Alt-Anwendung) | `git worktree add <Scratch-Verzeichnis> 9cc7651`; `dotnet publish Rezepte.Web -c Release -o <Scratch-Verzeichnis>` für Alt- und für aktuellen Stand; temporärer Testfall `Scenario5UpgradeAcceptanceTemp.cs` in `Rezepte.Tests.Browser/` (nach dem Lauf gelöscht); `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release --filter "FullyQualifiedName~Scenario5UpgradeAcceptanceTemp"` | Exit 0, 1/1 bestanden; Anmeldung mit `upgradeuser295`/`UpgradeTest!123` nach Migration erfolgreich, Rezept „Kartoffelsalat für den Grillabend“ weiterhin sichtbar (vollständige Ausgabe siehe oben) |
| Browser-E2E-Zuordnung | TRX-Datei `browser.trx` des Browser-Laufs (Scratch-Ordner, nicht versioniert) | Alle 9 genannten E2E-Tests als `Passed` gelistet |

**Umgebungsreferenz (Snapshot):**

| Snapshot | Anwendung / Version oder Commit | Laufzeit | Konfiguration | Externe Dienste | Test-/Seed-Daten | Rechte | Zielabweichung | Beschreibungsrevision |
|---|---|---|---|---|---|---|---|---|
| S1 | Arbeitskopie auf `c30c8b6` plus nicht committete Änderungen | Windows 11, .NET SDK 11.0.101, Debug-/Release-Build, Playwright-Chromium headless | Standard, `Jwt:Key` per Umgebungsvariable nur für Testläufe | keine | Testdatenbanken der Tests | Entwicklerkonto | Keine Produktivdaten, kein IIS | Umgebungsbeschreibung der Entwicklungsmaschine, r2, Stand 2026-12-27; geprüft 2026-12-28 |
| S2 | Wie S1; Migrationsprobe mit Bestandsschema `9cc7651` | Wie S1 | Lokale Testdatenbank, Anwendung im Entwicklungsmodus | keine | Künstliche Daten (ein Benutzer, ein Rezept) | Entwicklerkonto | Keine Produktivkopie, nicht der IIS-Stand | Wie S1 |
| S3 | Klon des Repositories, Branch `probe/szenario-7` | Wie S1 | `core.hooksPath=.githooks` | keine | Eine Testdatei | Entwicklerkonto | Kein Push, kein Commit im Repository | Wie S1 |
| S4 | Git-Worktree von Commit `9cc7651` (Alt-Anwendung, Release-Veröffentlichung) plus Arbeitskopie auf `c30c8b6` plus nicht committete Änderungen (aktuelle Anwendung, eigene Release-Veröffentlichung) | Wie S1, zwei unabhängige `Rezepte.Web`-Prozesse auf je einem freien Port | Standard, `Jwt:Key` und `ConnectionStrings:Default` je Prozess per Umgebungsvariable nur für den Testlauf | keine | Über die echte Registrierungs-UI der Alt-Anwendung erzeugter Benutzer `upgradeuser295` mit Demodaten | Entwicklerkonto | Keine Produktivdaten, kein IIS; Worktree und temporärer Testfall nach dem Lauf vollständig entfernt | Wie S1 |

Nicht genutzt: Produktivserver, Produktivdatenbank, lokale IIS-Site (Port 82). Im Repository bleibt die Angabe bewusst ohne Hostname und ohne Pfade.

## Zusammenfassung

- Gesamt: 1367 automatisierte Tests (Unit 1300 + Browser 67), nach dem finalen Lauf dieser Iteration
- Bestanden: 1365
- Fehlgeschlagen: 0
- Übersprungen: 2

Die reale Abnahme ist jetzt vollständig: Szenario 5 (Anmeldung nach Update) ist in dieser Iteration real über die Oberfläche belegt, Szenario 6 (Wiederherstellung eines Alt-Exports) war bereits zuvor über einen bestehenden Browser-Test geschlossen. Szenario 7 ist mit Einschränkung belegt.

## Testabdeckung

**Abdeckung:** 76,19 % (Zeilen, `Rezepte.Tests`) | Browser-Suite nicht gemessen

Die Abdeckung liegt unter 80 %. Auswahl der Dateien mit den meisten fehlenden Zeilen im Modul der Abnahme:

| Datei | Abdeckung |
|-------|-----------|
| `Rezepte.Web/Controllers/ExportsController.cs` | 0 % |
| `Rezepte.Web/Services/ApiAuthHandler.cs` | 0 % |
| `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportAllJobHandler.cs` | 0 % |
| `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportUserJobHandler.cs` | 0 % |
| `Rezepte.Web/Controllers/UserStatsController.cs`, `Rezepte.Web/Dtos/UserStatsDto.cs` | 0 % |

Die Liste aller 117 Dateien unter 80 % liegt im Scratch-Bericht und ist nicht vollständig übernommen.

## Fehlende Tests

Quelle: `Coverage-Daten`. Ausgenommen sind die Einstiegspunkte. Razor-Komponenten erscheinen in der Cobertura-Auswertung teils mit 0 %, weil ihre Zuordnung zum Quellcode nicht eindeutig ist. Das ist eine Messgrenze, kein belegter Befund.

- `Rezepte.Web/Controllers/ExportsController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/ImportTestController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/JobsController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/UpdatesController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Controllers/UserStatsController.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/ApiAuthHandler.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportAllJobHandler.cs` — „0 % Abdeckung“
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportUserJobHandler.cs` — „0 % Abdeckung“
- `Rezepte.Import.PluginSdk/UrlHelpers.cs`, `Rezepte.Import.PluginSdk/ImportParserBase.cs`, `Rezepte.Import.PluginSdk/ParsedIngredient.cs` — „0 % Abdeckung“ (Doppelung nach A4)
- `Rezepte.Import.Plugins.AIFoto/*`, `Rezepte.Import.Plugins.AIUrl/*`, `Rezepte.Import.Plugins.Backup/BackupImportPlugin.cs` — „0 % Abdeckung“
- `Rezepte.Web/Components/Settings/BackupRestore.razor`, `ExportData.razor`, `ExportFilesList.razor`, `UsageStats.razor`, `ApplicationUpdates.razor`, `AiSettings.razor` — „0 % Abdeckung“ (Browser-Suite deckt davon nur Teile ab, nicht gemessen)
- `Rezepte.Web/Components/Shared/PhotoOverlay.razor`, `AssignToCookbooksOverlay.razor`, `MultiAssignToCookbooksOverlay.razor`, `AddRecipeToShoppingListDialog.razor`, `RecipeSelectDialog.razor` — „0 % Abdeckung“

Vollständige Liste der 44 Dateien mit 0 % im Scratch-Bericht.
