# Code-Review

Geprüft: Arbeitskopie (nicht committet) auf Basis von Commit `c30c8b6`, am 2026-12-28, Iteration 2. Basisbranch laut Reflog: `staging`, Merge-Base `9cc7651`. Das Ergebnis der ersten Iteration steht in `review-code.1.md`.

## unbewiesen

- **Vollständiger `pre-commit` bei einem echten `git commit`:** Die Prüfskripte liefen einzeln in einem Klon mit vollständig gestagter Änderung, nicht über den Hook selbst.
- **Vollständiger Browser-Testlauf:** Hier liefen nur die neun Tests aus `RegisterTests`, `UserAccountBrowserTests` und `LegacyExportRestoreBrowserTests`. Den Gesamtlauf mit 67 Tests belegt nur `review.md`.
- **Migration und Wiederherstellung mit echten Bestandsdaten:** Belegt sind nur künstliche Datenbanken und Archive.

## kaputt

- **`razor-l10n-check.py` blockiert korrekten Code**, zum Beispiel `@for (var i = 0; i < n; i++)`, `@if (a > 0 && a < 5)`, `$"{Localizer["SaveFailed"]} {body}"` und auskommentierte Zeilen (CR-15).
- **`razor-l10n-check.py` übersieht neuen festen Text** hinter einem Razor-Ausdruck, hinter Apostrophen in Kommentaren und in mehrzeiligen Zuweisungen. Neue Meldungen am Ende von `Calendar.razor` und `CalendarEventDialog.razor` bleiben unbemerkt (CR-16).
- **Ein Hook-Test prüft nicht, was sein Name sagt.** Er bleibt grün, wenn man die zugehörige Korrektur zurücknimmt (CR-17).
- **`AGENTS.md` und `changes.log` nennen falsche Zahlen** (CR-18).

## unbekannt

- Ob `scripts/screenshots/package-lock.json` bewusst versioniert werden soll. Weder `plan.md` noch `changes.log` erwähnt die Datei.

## Ergebnis

**Status:** Befunde vorhanden

Der Anwendungscode unter `Rezepte.Web/` hat keine blockierenden Befunde. Alle blockierenden Punkte betreffen `razor-l10n-check.py`, Tests und Dokumentation. Es gibt keine Strukturverstöße.

| ID | Schwere | Ort | Kurzfassung |
|---|---|---|---|
| CR-15 | hoch | `razor-l10n-check.py` | Falsche Blockaden |
| CR-16 | hoch | `razor-l10n-check.py` | Übersehene Texte |
| CR-6 | mittel | `razor-l10n-check.py`, `translation-check.py` | God-Methode, doppelter Code (unverändert offen) |
| CR-17 | mittel | `LocalizationHookScriptTests` | Wirkungsloser Test |
| CR-18 | mittel | `AGENTS.md`, `changes.log` | Falsche und fehlende Angaben |
| CR-19 | niedrig | `troubleshooting.md` | Falsch zitierte Meldung |
| CR-14 | niedrig | `Rezepte.Tests` | Doppelter Code, Testzuschnitt (Rest) |
| CR-20 | niedrig | `LegacyExportArchive`, `UserAccountPageObject` | Toter Code |

**Stand der Befunde aus Iteration 1:**

| Befund | Stand |
|---|---|
| CR-1 Rechnerdaten in Artefakten | Behoben. TRX-Datei und `inventory/tests.md` enthalten nur noch Platzhalter; die Suche in allen zu committenden Dateien ergab keine echten Rechner- oder Benutzernamen. |
| CR-2 Zeilenenden, Migrationsklasse | Behoben. Alle Textdateien der Änderung haben LF. |
| CR-3 Kodierung in `translation-check.py` | Behoben, mit Umlaut im Pfad nachgestellt |
| CR-4 Falsche Blockaden | Gemeldete Fälle behoben, neue Fälle in CR-15 |
| CR-5 Übersehene Texte | Gemeldete Fälle behoben, neue Fälle in CR-16 |
| CR-6 God-Methode, doppelter Code | **Offen** |
| CR-7 Umgangene Schlüsselprüfung | Behoben. Gelöschtes `UsernameTaken` wird jetzt gemeldet. |
| CR-8, CR-9, CR-10, CR-12, CR-13 | Behoben |
| CR-11 Codesprache | Behoben. Deutsch sind nur noch die schon vorher vorhandenen Ausgaben von `check_file`. |
| CR-14 Doppelter Code in Tests | **Teilweise offen**, siehe unten |

Die offenen Punkte aus `review.md` zu Hook, A14, `changes.log`, `troubleshooting.md` und den nicht ignorierten Dateien sind am Code nachgeprüft und bestätigt.

## Befunde

### .githooks/razor-l10n-check.py

- **Falsche Blockaden** (CR-15, hoch) — Laut Plan lässt der Hook „im Zweifel durch, statt fälschlich zu blockieren“; Kommentare meldet er nie. Diese neuen Zeilen enthalten keinen festen Anzeigetext, werden aber gemeldet (Exit 1):

  | Neue Zeile | Gemeldet als |
  |---|---|
  | `@for (var i = 0; i < items.Count; i++)`, sobald davor ein Tag steht | `(var i = 0; i` |
  | `@if (count > 0 && count < 5)` | `0 && count` |
  | `@foreach (var wd in Enum.GetValues(typeof(WeekDays)).Cast<WeekDays>())` | Schleifenkopf |
  | `statusMessage = $"{Localizer["SaveFailed"]} {body}"` | `{Localizer[` und `]} {body}` |
  | `statusMessage = $"{first} {second}"` | `{first} {second}` |
  | `// message = "Alter Text" was used before` | `Alter Text` |

  Der Hook aus `HEAD` lässt die `@for`-Zeile durch, die Blockade ist also neu. Die Formen sind im Projekt üblich: Der Bericht von `--all` führt acht vorhandene Schleifen (z. B. `RecipeEdit.razor:114`, `RecipePage.razor:147`) sowie `PluginSettings.razor:395` und `ShareLinkSettings.razor:96` als angeblichen Altbestand. Damit taugt er auch nur eingeschränkt als Grundlage für das Folge-Issue.

  Ursachen:
  - `scan_razor_expression` (Zeile 167–217) nimmt nach `@if`, `@for` und `@foreach` die Klammer hinter dem Leerzeichen nicht mit.
  - `find_message_candidates` (Zeile 564–600) blendet Kommentare nicht aus.
  - `_literal_values` (ab Zeile 528) beendet eine interpolierte Zeichenkette am ersten inneren Anführungszeichen und behandelt reine Platzhalter als Text.

  Empfehlung: Bei Kontrollstrukturen (`if`, `for`, `foreach`, `while`, `switch`, `using`, `lock`, `else if`) den Klammerausdruck nach Leerraum mit ausblenden. C#-Kommentare vor allen Regeln durch Leerzeichen gleicher Länge ersetzen. Bei `$"…"` die Platzhalter samt innerer Zeichenketten entfernen und nur den Rest prüfen. Jede Tabellenzeile als Test mit Exit 0 aufnehmen.

- **Übersehene Texte** (CR-16, hoch) — Diese neuen Texte enden mit Exit 0:

  | Neue Zeile | Ursache |
  |---|---|
  | `<p>@count Rezepte gefunden</p>`, `<p>@Localizer["Greeting"] Anmelden</p>` | `scan_razor_expression`, Zeile 191–200: Leerraum plus Wort setzt jeden Ausdruck fort, nicht nur `@await` |
  | `submitError = "Neuer fester Text"` am Ende von `CalendarEventDialog.razor` | `find_code_block_range` (Zeile 429–452) hält Apostrophe in Kommentaren für Zeichenliterale |
  | `[Required]` nach einem Kommentar wie `/// The user's name.`, auch in ViewModels | `find_bracket_attribute_lists` (Zeile 603–621), gleiche Ursache |
  | `message =` mit dem Text in der Folgezeile | `find_statement_end` (Zeile 126–139) endet am Zeilenumbruch |
  | `message = ok` mit `? "…"` und `: "…"` in den Folgezeilen | wie zuvor; der Docstring verspricht beide Zweige |

  Der Plan verlangt ausdrücklich, dass neben einem Razor-Ausdruck der übrige Text geprüft wird. Das falsche Blockende betrifft zwei Dateien deutlich: In `CalendarEventDialog.razor` endet der erkannte `@code`-Block in Zeile 352 statt 771, in `Calendar.razor` in Zeile 362 statt 416. Ein testweise am Blockende eingefügtes `[Required]` blieb in sechs vorhandenen Komponenten unbemerkt: `MainLayout`, `Calendar`, `RecipePage`, `RecipeSearch`, `AssignToCookbooksOverlay` und `CalendarEventDialog`. Die mehrzeilige Form gibt es bereits in `BackupRestore.razor:273`, `ExportData.razor:154` und `CalendarEventDialog.razor:540`.

  Empfehlung: Die Fortsetzung nach Leerraum auf `await` beschränken. Kommentare wie in CR-15 vorab ausblenden und Zeichenliterale nur in gültiger Form (`'x'`, `'\''`) überspringen. Zuweisungen bis zum `;` auf oberster Ebene lesen. Je Tabellenzeile einen Test mit Exit 1 ergänzen, dazu einen mit Apostroph im Kommentar und nachfolgendem `}`.

- **God-Methode / doppelter Code** (CR-6, mittel, unverändert offen) — `main()` (Zeile 717–822) hat 106 Zeilen. Die Schleifen für Razor-Dateien (740–777) und ViewModels (779–808) unterscheiden sich nur im Prüfaufruf und in der alten Regel. `staged_entries()` hier und `staged_name_status_entries()` in `translation-check.py:52` lesen dieselbe Git-Ausgabe doppelt ein.

  Empfehlung: Laden der beiden Fassungen und Ausgabe der Treffer in je eine Funktion auslagern und für beide Dateiarten verwenden. Den Eintragsleser in ein gemeinsames Modul in `.githooks/` verschieben (R23). `run` und `repo_root` stehen schon länger in allen sechs Prüfskripten und müssen hier nicht mitgezogen werden.

### Rezepte.Tests/Scripts/LocalizationHookScriptTests.cs (LocalizationHookScriptTests)

- **Wirkungsloser Test** (CR-17, mittel) — `RazorHook_ShouldReportNewText_WhenFollowedByAnOpeningTagInsteadOfAClosingTag` (Zeile 891) soll Text vor einem öffnenden Tag absichern. „Baseline“ steht aber schon in `HEAD`, und geprüft wird nur „Link“, das vor `</a>` steht. Nachgewiesen: Mit dem alten Muster `>([^<>{}]+)</` in `TEXT_NODE_RE` meldet der Hook weiterhin „Link“, der Test bliebe grün. Bei `<div>Neu<a href="/x">@x</a></div>` erkennt nur das neue Muster den Text.

  Empfehlung: Neuen Text direkt vor das öffnende Tag setzen und auf diesen Text prüfen.

- **Doppelter Code und Testzuschnitt** (CR-14, niedrig, Rest)
  - `TranslationHook_Regression_ShouldStillEnforceOriginalRules` (Zeile 598) prüft weiterhin fünf Fälle nacheinander.
  - Die Klasse ist auf 1007 Zeilen und 43 Fälle gewachsen und deckt zwei Skripte ab.
  - `GetAntiforgeryTokenAsync` samt regulärem Ausdruck steht neu in `ErrorPageTests.cs:70` und `LegacyEmailFieldApiTests.cs:174` und existiert damit viermal.

  Empfehlung: Klasse je Skript teilen, den Regressionstest je Fall aufteilen, die Token-Hilfe nach `Rezepte.Tests/TestHelpers/` verschieben (R20).

### AGENTS.md und changes.log

- **Falsche und fehlende Angaben** (CR-18, mittel)
  - Ausnahme A14 nennt 8 Migrations-Designer. Tatsächlich enthalten 7 Dateien den Typnamen `Services.BackgroundJobs.BackgroundJob`: die 6 bisher dokumentierten und `RemoveUserEmail`.
  - `changes.log` begründet die 8 mit einem „tatsächlichen Bestand vor diesem Issue bereits 7“. Das stimmt nicht, die frühere Angabe 6 war richtig.
  - `changes.log` nennt 23 Fälle für `LocalizationHookScriptTests`, es sind 43.
  - Im Eintrag fehlen `UserErrorMessages` mit der geänderten Fehleranzeige in beiden ViewModels, die neuen Browser-Tests samt Infrastruktur, `LegacyExportArchive` und die erneuerten Screenshots (R27).

  Empfehlung: In A14 auf 7 korrigieren, die Begründung in `changes.log` streichen, Testzahl berichtigen und die fehlenden Punkte ergänzen.

### Docs/help/git-hooks/troubleshooting.md

- **Falsch zitierte Meldung** (CR-19, niedrig) — Zeile 20 nennt als Symptom „neuer nicht lokalisierter Text“. Das Skript gibt inzwischen `new unlocalized text in …` aus, die Suche nach der Meldung führt also nicht zum Abschnitt. Laut Zeile 28 bleibt der Exit-Code mit `--all` bei 0; das gilt nur für die neuen Regeln, Treffer der bisherigen Regeln enden mit Exit 1.

  Empfehlung: Den englischen Wortlaut zitieren und die Einschränkung beim Exit-Code ergänzen.

### Rezepte.Tests/TestHelpers/LegacyExportArchive.cs und Rezepte.Tests.Browser/Infrastructure/UserAccountPageObject.cs

- **Toter Code** (CR-20, niedrig) — `LegacyExportArchive.WriteZipFile` (Zeile 68) hat keinen Aufrufer. Die Konstante `UserAccountPageObject.WaitTimeoutMilliseconds` (Zeile 20) wird nicht verwendet.

  Empfehlung: Beide entfernen.

## Strukturprüfung

- **Quellen:** `AGENTS.md` im Repository-Root, Abschnitt „Projektstruktur und Ablagekonventionen“ mit R1 bis R29 und „Dokumentierte Ausnahmen“, vollständig gelesen; gilt für das gesamte Repository. Weitere `AGENTS.md` gibt es nicht. `CLAUDE.md` im Root für die Codesprache.
- **Ergebnis:** Keine Strukturverstöße, keine doppelte Ablagestelle, keine neue Parallelstruktur.
- **Abdeckung:**

| Artefakte | Vorgabe | Ergebnis |
|---|---|---|
| `Rezepte.Web/Services/UserErrorMessages.cs` (neu) | R4, R9: kein Themenordner und weniger als drei Dateien mit dem Stamm `User` | Erfüllt |
| `Rezepte.Web/Migrations/` (3 Dateien), `Data/RezepteDbContext.cs`, `Entities/User.cs` | R4, R7 | Erfüllt |
| `Rezepte.Web/Dtos/AuthDtos.cs`, `UserDtos.cs` | R5 | Erfüllt |
| `Rezepte.Web/Controllers/` (3 Dateien) | R8; verschachtelte Records nach Ausnahme A1, keine neuen | Erfüllt |
| `Services/UserService.cs`, `BaseService.cs`, `Export/ExportService.cs` | R9; Ausnahmen A2 und A3, Bestand | Erfüllt |
| `ViewModels/UserAdminViewModel.cs`, `UserProfileViewModel.cs` | R6 | Erfüllt |
| `Components/Layout/`, `Pages/`, `Settings/` (6 Razor-Dateien) | R12, R16 | Erfüllt |
| `Resources/UiStrings.cs`, `UiStrings.resx` | R16 | Erfüllt; jeder neue Schlüssel wird verwendet |
| `Rezepte.Tests/Components/`, `Controllers/`, `Health/`, `Migrations/`, `Resources/`, `Services/`, `ViewModels/` | R4, R18 | Erfüllt |
| `Rezepte.Tests/Scripts/LocalizationHookScriptTests.cs` | R19 | Erfüllt |
| `Rezepte.Tests/TestHelpers/LegacyExportArchive.cs`, `LocalizerTestFactory.cs` | R20 | Erfüllt |
| `Rezepte.Tests.Browser/` (3 Testklassen, Projektdatei), `Infrastructure/` (6 Dateien) | R21 | Erfüllt |
| `.githooks/` (2 Skripte), `scripts/screenshots/` (2 Dateien) | R23 | Erfüllt |
| `Docs/Anforderungskatalog.md`, `Docs/testing.md`, `Docs/help/`, `Docs/screenshots/`, `AGENTS.md` | R26 | Erfüllt |
| `changes.log`, `Docs/RELEASE_NOTES.md` | R27 | Ablage erfüllt; Inhalt siehe CR-18 |
| `Docs/features/<branch>/`, `<branch>-tasks.md` | R28 | Erfüllt |
| `.claude/.locks/` | Keine anwendbare Ablageaussage (Datei eines lokalen Werkzeugs) | Nicht committen, siehe Hinweise |

## Nicht blockierende, auftragsfremde Hinweise

Fehlende Strukturkonvention: Keine, `AGENTS.md` deckt die berührten Artefakte ab.

**Vor dem Commit beachten:**

- **`.claude/.locks/` ist nicht ignoriert.** Die Sperrdatei `dotnet-build.lock/owner.txt` existiert, solange ein lokales Werkzeug baut. Ein `git add -A` in diesem Moment nimmt sie auf. Sie enthält Prozessnummer und Token des Werkzeugs, aber keine Zugangsdaten. Empfehlung: `/.claude/.locks/` in `.gitignore` eintragen oder gezielt stagen.
- **`scripts/screenshots/package-lock.json` ist nicht versioniert und nicht ignoriert.** Sie entsteht bei jedem `npm install` nach `Docs/screenshot-generation.md`. Entweder bewusst aufnehmen und in `changes.log` nennen oder ignorieren.

**Wartbarkeit:**

- **`ReadErrorAsync`** ist in beiden ViewModels bis auf Variablennamen gleich. Die Kopie gab es schon vorher, die Korrektur musste aber zweimal erfolgen.
- **Mindestlänge 6 des Passworts** steht als neue Konstante in `AuthController` und `UserAdminViewModel`, dazu als Zahl in `UserErrorMessages.cs:29`. `UserService`, `AdminUsersController` und die DTOs enthielten die Zahl schon vorher. Eine gemeinsame Konstante würde verhindern, dass Prüfung und Meldung auseinanderlaufen.
- **`NewPasswordTooShortMessage`:** Die Übersetzung in `UserErrorMessages` prüft kein Test.
- **`UserAccountPageObject`** bedient drei Bereiche (Profil, Benutzer, Sicherung). Der Plan sah für die Sicherung ein eigenes `BackupRestorePageObject` vor.
- **Verweise auf den Plan im Code:** `UserAccountBrowserTests`, `LegacyExportRestoreBrowserTests` und `UserAccountPageObject` verweisen auf „E2E 3–8 of the issue-295 plan“, `LocalizationHookScriptTests` auf „Test 12“ bis „Test 22“ und CR-Nummern, `razor-l10n-check.py:355` auf CR-4. Ohne die Lifecycle-Artefakte sind sie nicht verständlich.

**Dokumentation:**

- Die bekannten Grenzen des Hooks stehen nur in `plan.md`, nicht in `Docs/help/git-hooks/`. Dazu gehören auch zusammengesetzte Texte wie `Fail(string.Format("…"))`.
- `beschreibung.md:25` schreibt, `translation-check.py --all` prüfe das gesamte Repository. Quelldateien prüft es nur unter `Rezepte.Web/`.

**Schon vor dem Branch vorhanden:**

- Die alte Regel in `check_file` meldet Ausdrücke wie `@(alpha > beta ? alpha : beta)` und Lambdas mit Leerzeichen als Text. Der Hook aus `HEAD` verhält sich gleich. Der Scanner aus CR-15 könnte das mit beheben.
- `UserProfile.razor` und `UserAdmin.razor` haben eine `Dispose`-Methode, aber kein `@implements IDisposable`. Blazor ruft sie deshalb nicht auf, und die Anmeldung an `Vm.OnChange` bleibt bestehen. Folge-Issue empfohlen.
- `AuthController.RegisterRequestForm` wird nirgends verwendet.

**Geprüft und in Ordnung:**

- **`UserErrorMessages` und `ReadErrorAsync`:** Bekannte Servicemeldungen werden übersetzt, alles andere fällt auf den allgemeinen deutschen Text zurück. Roher Servertext gelangt nicht in die Oberfläche. Code und Kommentare sind englisch.
- **Browser-Infrastruktur:** Die Fixture für die Wiederherstellung nutzt einen eigenen Prozess, freien Port, eigene Datenbank und eigenen Browser. Die parallele Ausführung mit den übrigen Collections ist damit unkritisch.
- **`LegacyExportRestoreBrowserTests`:** Die Prüfung, dass das alte Rezept fehlt, wirkt. Mit einem vorhandenen Rezept als Suchziel schlug der Test in drei von drei Läufen fehl.

## Geprüfte Dateien

Im Endstand vollständig gelesen:

- `AGENTS.md`
- `.githooks/razor-l10n-check.py`
- `.githooks/translation-check.py`
- `Docs/help/git-hooks/ablauf-technisch.md`, `beschreibung.md`, `troubleshooting.md`
- `Docs/features/task/issue-295-…/review.md`, `review-code.1.md`, `todo.md`
- `Rezepte.Tests/Components/Layout/MainLayoutErrorBarTests.cs`
- `Rezepte.Tests/Components/Pages/ErrorPageTests.cs`
- `Rezepte.Tests/Components/Settings/UserAdminTests.cs`, `UserProfileTests.cs`
- `Rezepte.Tests/Controllers/LegacyEmailFieldApiTests.cs`
- `Rezepte.Tests/Migrations/RemoveUserEmailMigrationTests.cs`
- `Rezepte.Tests/Resources/UiStringsTests.cs`
- `Rezepte.Tests/Scripts/LocalizationHookScriptTests.cs`
- `Rezepte.Tests/TestHelpers/LegacyExportArchive.cs`, `LocalizerTestFactory.cs`
- `Rezepte.Tests.Browser/LegacyExportRestoreBrowserTests.cs`, `UserAccountBrowserTests.cs`
- `Rezepte.Tests.Browser/Infrastructure/BrowserPageObjectBase.cs`, `RestoreTestCollection.cs`, `RestoreTestsAppFixture.cs`, `RezepteAppFixture.cs`, `UserAccountPageObject.cs`
- `Rezepte.Web/Components/Pages/Register.razor`
- `Rezepte.Web/Components/Settings/UserAdmin.razor`, `UserProfile.razor`
- `Rezepte.Web/Migrations/20261228174039_RemoveUserEmail.cs`
- `Rezepte.Web/Services/UserErrorMessages.cs`

Nur die Änderungen mit ihrem Umfeld gelesen:

- `changes.log`, `Docs/Anforderungskatalog.md`, `Docs/RELEASE_NOTES.md`, `Docs/testing.md`, `Docs/help/user-accounts.md`
- `Docs/features/task/issue-295-…/plan.md` (Abschnitte zu Hook, neuen Klassen und Tests)
- `Rezepte.Tests/Controllers/AuthControllerTests.cs`, `CookieApiCsrfProtectionTests.cs`, `SessionInvalidationTests.cs`
- `Rezepte.Tests/Health/HealthEndpointTests.cs`
- `Rezepte.Tests/Services/BackgroundJobs/Handlers/DemoDataSeedingJobHandlerTests.cs`
- `Rezepte.Tests/Services/Export/ExportServiceExportTests.cs`, `ExportServiceRestoreTests.cs`, `ExportServiceSystemBackupTests.cs`
- `Rezepte.Tests/Services/UserServiceTests.cs`
- `Rezepte.Tests/ViewModels/UserAdminViewModelTests.cs`, `UserProfileViewModelTests.cs`
- `Rezepte.Tests.Browser/RegisterTests.cs`, `Rezepte.Tests.Browser.csproj`, `Infrastructure/RegisterPage.cs`
- `Rezepte.Web/Components/Layout/MainLayout.razor`, `Components/Pages/Error.razor`, `Components/Pages/Settings.razor`
- `Rezepte.Web/Controllers/AdminUsersController.cs`, `AuthController.cs`, `UsersController.cs`
- `Rezepte.Web/Data/RezepteDbContext.cs`, `Dtos/AuthDtos.cs`, `Dtos/UserDtos.cs`, `Entities/User.cs`
- `Rezepte.Web/Migrations/RezepteDbContextModelSnapshot.cs`
- `Rezepte.Web/Resources/UiStrings.cs`, `UiStrings.resx`
- `Rezepte.Web/Services/BaseService.cs`, `UserService.cs`, `Export/ExportService.cs`
- `Rezepte.Web/ViewModels/UserAdminViewModel.cs`, `UserProfileViewModel.cs`
- `scripts/screenshots/generate-screenshots.js`

Nur mit Werkzeugen geprüft, ohne inhaltliche Bewertung:

- `Rezepte.Web/Migrations/20261228174039_RemoveUserEmail.Designer.cs`: Das Modell ist mit dem Snapshot identisch.
- `scripts/screenshots/package-lock.json`: nur Git-Status und Verweise.
- `Docs/features/task/issue-295-…-tasks.md`, `requirement.md`, `plan-check*.md`, `inventory.md`, `inventory/`, `license-check.md`, `review.1.md`, `review-usability*.md`, `test-results.md`: Suche nach Rechnerdaten.
- `Docs/screenshots/` (4 Bilder): nicht geöffnet.

## Nachweisumgebung

Pflichtstufe 3 (nicht dienstförmig, wie im Plan). Kettenmatrix, Fehler-Injektionen und Kalenderzeit-Gatter sind nicht anwendbar.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | Relevante Konfiguration | Externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | Lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Klon auf `c30c8b6` mit allen Änderungen der Arbeitskopie; Dateien während des Testlaufs byteweise verglichen, keine Abweichung | Windows 11, .NET SDK 11.0.101, Playwright-Chromium | Debug-Build | Keine | Von den Tests erzeugte SQLite-Datenbanken und Archive | Entwicklerkonto; Testbenutzer mit und ohne Admin-Rolle | Debug statt Release, keine Bestandsdaten | Laut Umgebungsbeschreibung der Entwicklungsmaschine, r2, 2026-12-28 |
| S2 | Wie S1, alles gestagt | Python 3.13.14, Git Bash | Prüfskripte einzeln aufgerufen, ohne `pre-commit` | Keine | Keine | Entwicklerkonto | Kein echter Commit | Wie S1 |
| S3 | Zweiter Klon mit den Hook-Skripten der Arbeitskopie, dazu die Fassung aus `HEAD` zum Vergleich | Wie S2 | Je Fall eine gestagte Änderung oder direkter Aufruf der Prüffunktionen | Keine | Künstliche Razor- und C#-Dateien, veränderte Kopien vorhandener Komponenten | Entwicklerkonto | Kein echter Commit | Wie S1 |

**Ergebnisse:**

| Prüfung | Snapshot | Ergebnis |
|---|---|---|
| `Rezepte.Tests` | S1 | 1278 gesamt, 1276 bestanden, 0 fehlgeschlagen, 2 übersprungen (`PluginIntegrityVerifierTests`) |
| Ausgewählte Browser-Tests | S1 | 9 bestanden, 0 fehlgeschlagen, 0 übersprungen |
| `dotnet format Rezepte.sln --verify-no-changes` | S1 | Exit 0 |
| Python-Prüfungen aus `pre-commit` und `pre-push`, Kodierungsprüfung | S2 | Exit 0 |
| Fälle aus CR-15 und CR-16 | S3 | Wie in den Tabellen beschrieben |
