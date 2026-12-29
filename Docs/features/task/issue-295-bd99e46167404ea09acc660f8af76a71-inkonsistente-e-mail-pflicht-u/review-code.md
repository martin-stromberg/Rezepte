# Code-Review

Geprüft: Arbeitskopie (nicht committet) auf Basis von Commit `c30c8b6`, am 2026-12-28 und 2026-12-29, Iteration 3. Basisbranch laut Reflog: `staging`, Merge-Base `9cc7651`. Die früheren Ergebnisse stehen in `review-code.1.md` und `review-code.2.md`.

## unbewiesen

- **Vollständiger `pre-commit` bei einem echten `git commit`:** Die Prüfskripte liefen einzeln in einem Klon mit vollständig gestagter Änderung, nicht über den Hook selbst.
- **Browser-Tests:** In dieser Iteration nicht ausgeführt. Den Gesamtlauf mit 67 Tests belegt nur `test-results.md`.
- **Verhalten bei abgelaufener Sitzung in `UserAdminViewModel.CreateAsync`:** Aus dem Code hergeleitet, nicht in der laufenden Anwendung nachgestellt.

## kaputt

- **`razor-l10n-check.py` blockiert korrekten Code.** Ein Teil der Fälle ist erst mit der dritten Nacharbeit entstanden (CR-21), ein Teil bestand schon in Iteration 2 (CR-22, CR-23).
- **`razor-l10n-check.py` übersieht neuen Text** hinter einem `@{ … }`-Block, wenn darin ein Kommentar mit Apostroph steht (CR-24).
- **Ein Hook-Test sichert seine Korrektur nicht ab**, und für mehrzeilige Zuweisungen fehlt ein Test ganz (CR-25).
- **`license-check.md` enthält lokale Pfade und Inhalt der Umgebungsbeschreibung**, obwohl das Repository öffentlich ist (CR-26).

## unbekannt

- Ob `scripts/screenshots/package-lock.json` bewusst versioniert werden soll. Weder `plan.md` noch `changes.log` erwähnt die Datei.

## Ergebnis

**Status:** Befunde vorhanden

Der Anwendungscode unter `Rezepte.Web/` hat keine blockierenden Befunde. Es gibt keine Strukturverstöße. Offen sind Punkte im Hook, in seinen Tests und in einem Lifecycle-Artefakt.

| ID | Schwere | Ort | Kurzfassung |
|---|---|---|---|
| CR-21 | hoch | `razor-l10n-check.py` | Neue falsche Blockaden: Zuweisung wird zu weit gelesen |
| CR-22 | hoch | `razor-l10n-check.py` | C#-Code zwischen Tags gilt als Text |
| CR-23 | mittel | `razor-l10n-check.py` | Einrücken mehrzeiliger Alttexte blockiert |
| CR-24 | mittel | `razor-l10n-check.py` | Apostroph im Kommentar eines `@{ }`-Blocks verdeckt neuen Text |
| CR-25 | mittel | `LocalizationHookScriptTests` | Wirkungsloser Test, fehlende Tests |
| CR-26 | mittel | `license-check.md` | Lokale Angaben im öffentlichen Repository |

**Für die Entscheidung über das weitere Vorgehen:** CR-21, CR-23 und CR-24 lassen sich mit wenigen Zeilen beheben. Eine Probefassung im Klon (Änderungen in den Empfehlungen) beseitigt die zugehörigen Fälle bis auf die Wirkung von `l10n-ignore` in Folgezeilen. Alle 54 Hook-Tests bleiben grün, und der `--all`-Bericht ändert sich nur in den Leerzeichen zweier Einträge. CR-22 braucht mehr Arbeit.

**Stand der Befunde aus Iteration 2:**

| Befund | Stand |
|---|---|
| CR-15 Falsche Blockaden | Gemeldete Tabellenfälle behoben. `else if` war in der Empfehlung genannt und fehlt weiter (CR-22). |
| CR-16 Übersehene Texte | Gemeldete Fälle behoben. In 44 Razor-Dateien stimmt das erkannte Ende jedes `@code`-Blocks; dort eingefügte Meldungen und `[Required]` werden überall gefunden. |
| CR-6 God-Methode, doppelter Code | `main()` ist aufgeteilt. Der Rest ist nicht mehr blockierend, siehe Hinweise. |
| CR-14 Doppelter Code in Tests | Token-Hilfe zusammengeführt. Der Rest ist nicht mehr blockierend, siehe Hinweise. |
| CR-17 Wirkungsloser Test | Behoben. Der gleiche Fehler steckt in einem neuen Test (CR-25). |
| CR-18 Falsche Angaben | Behoben. Nachgezählt: 7 Migrations-Designer, 54 Testfälle. |
| CR-19, CR-20 | Behoben |
| `.claude/.locks/` nicht ignoriert | Behoben |

## Befunde

### .githooks/razor-l10n-check.py

- **Neue falsche Blockaden durch zu weit gelesene Zuweisungen** (CR-21, hoch, neu in dieser Iteration) — Laut Plan lässt der Hook „im Zweifel durch, statt fälschlich zu blockieren“. Diese Zeilen enthalten keinen Anzeigetext, enden aber mit Exit 1. Mit der Fassung aus Iteration 2 und der aus `HEAD` war es jeweils Exit 0:

  | Eingefügt in vorhandenen Code | Gemeldet |
  |---|---|
  | `RecipeEdit.razor`: `CssClass = "step-card mt-3",` im Objektinitialisierer nach `Title = s.Title,` | Zeile 246, `step-card mt-3` |
  | `RecipeEdit.razor`: `contentType = "text/html",` im anonymen Objekt nach `title = …,` | Zeile 296, `text/html` |
  | `UserAdminViewModel.cs`: neue Methode mit `var uri = "api/admin/users/";` nach `Ok(string? message = null)` | Zeile 225, `api/admin/users/` |
  | `ShoppingList.razor`: `var rowClass = "list-group-item active";` in `DraftFor`, einer anderen Methode als der gemeldeten Zeile | Zeile 303, `list-group-item active` |
  | Mehrzeiliger Ausdruck mit `// l10n-ignore: <Grund>` neben dem Text in der Folgezeile | Zeile der Zuweisung |

  Ursachen:
  - `find_statement_end` (Zeile 183–205) endet nur noch am `;` auf oberster Ebene. Kommas und schließende Klammern, die nicht zur Zuweisung gehören, überliest es. In sechs vorhandenen Stellen reicht der erkannte Ausdruck deshalb zu weit: `RecipeEdit.razor:246`, `296` und `344`, `RecipeSearch.razor:236`, `ShoppingList.razor:303` (45 Zeilen) und `UserAdminViewModel.cs:225`.
  - `find_message_candidates` (Zeile 706–742) merkt sich die Zeile der Zuweisung, nicht die des Textes. Der Hook meldet daher die falsche Zeile, und `filter_candidates` (Zeile 783) sucht `l10n-ignore` nur dort. Der Kommentar wirkt also nur in der Zeile der Zuweisung.

  Empfehlung: In `find_statement_end` auch an einem `,` und an einer schließenden Klammer auf oberster Ebene enden. Mit der Probefassung enden die ersten vier Zeilen mit Exit 0; mehrzeilige Zuweisungen und Ternäre werden weiter erkannt. Zusätzlich die Zeile je Textfund bestimmen und `l10n-ignore` auch dort gelten lassen. Jede Tabellenzeile als Test mit Exit 0 aufnehmen.

- **C#-Code zwischen Tags gilt als Text** (CR-22, hoch) — In den Rümpfen von `@if`, `@foreach` und `@switch` behandelt `find_markup_text_matches` (Zeile 624–660) alles zwischen `>` und `<` als Text. Diese neuen Zeilen enden mit Exit 1, mit der `HEAD`-Fassung mit Exit 0:

  | Neue Zeile | Bemerkung |
  |---|---|
  | `else if (items.Count > 0 && items.Count < 3)` | In der Empfehlung zu CR-15 ausdrücklich genannt |
  | `var shortId = userId[..8];` zwischen zwei Tags | Auch mit `<` in einem Lambda |
  | `case …:` und `break;` zwischen Tags | |
  | `for (var i = 0; i < 3; i++)` ohne `@` nach einem Tag | |
  | `@onclick="() => ShowAsync<Dialog>()"` | Gemeldet wird `ShowAsync` |

  Im Projekt kommt derzeit keine dieser Formen in blockierender Weise vor, der Bericht von `--all` ist frei von solchen Einträgen. Es sind aber übliche Razor-Formen, die einen späteren Commit ohne sachlichen Grund aufhalten.

  Empfehlung: Attributwerte vor der Suche ausblenden. Köpfe von `else if`, `if`, `for`, `foreach`, `while` und `switch` auch ohne `@` ausnehmen. Knoten verwerfen, die wie C#-Anweisungen aussehen (Ende mit `;`, `case …:`, `=>`). Je Tabellenzeile ein Test mit Exit 0.

- **Einrücken mehrzeiliger Alttexte blockiert** (CR-23, mittel) — `find_markup_text_matches` vergleicht den Text samt Zeilenumbrüchen und Einrückung. Wird der vorhandene Text in `BackupRestore.razor:54` nur eingerückt, endet der Hook mit Exit 1. Betroffen ist auch `SecurityTxtSettings.razor:18`. Der Plan sagt dagegen „Verschieben innerhalb der Datei und Einrücken lösen nichts aus“, `troubleshooting.md` ebenso. Test 13a prüft nur einzeiligen Text.

  Empfehlung: Leerraum im Vergleichstext zu je einem Leerzeichen zusammenfassen und den Fall mit mehrzeiligem Text testen.

- **Apostroph im Kommentar verdeckt neuen Text** (CR-24, mittel) — `skip_balanced` (Zeile 161–180) überspringt keine Kommentare. Steht in einem `@{ … }`-Block etwa `// Don't show …`, hält es das Apostroph für den Beginn eines Zeichenliterals und blendet das folgende Markup aus. In `MainLayout.razor` wird ein neues Menüwort dann nicht mehr gemeldet (Exit 0), ohne den Kommentar schon (Exit 1). `@{`-Blöcke gibt es in `MainLayout.razor:47` und `Calendar.razor:61`. Einzeiligen Text aus mehreren Wörtern fängt weiterhin die alte Regel ab.

  Empfehlung: In `skip_balanced` `//` und `/* */` überspringen, wie es `find_code_block_range` schon tut. Test mit einem einzelnen neuen Wort hinter einem solchen Block.

### Rezepte.Tests/Scripts/LocalizationHookScriptTests.cs (LocalizationHookScriptTests)

- **Wirkungsloser Test und fehlende Tests** (CR-25, mittel) — `RazorHook_ShouldReportNewCodeBlockMessage_PastApostropheInComment` (Zeile 1095) soll die Korrektur für Apostrophe in Kommentaren absichern. Er ist aber auch mit dem Hook aus Iteration 2 grün, der diesen Fehler noch hatte. Von 54 Fällen schlagen mit dem alten Hook 9 fehl, dieser nicht. Für die in `changes.log` beschriebenen mehrzeiligen Zuweisungen und Ternäre gibt es keinen Test; genau dort sind die Fehler aus CR-21 entstanden.

  Empfehlung: In der Fixture eine öffnende Klammer zwischen zwei Apostrophe legen: `// doesn't matter`, `private void A() {`, `// can't happen`, `}`, danach die neue Meldung. Nachgeprüft: Der alte Hook übersieht sie, der aktuelle meldet sie. Dazu je einen Test für Text in der Folgezeile und für beide Zweige eines mehrzeiligen Ternärs (Exit 1) sowie die Gegenfälle aus CR-21 (Exit 0).

### Docs/features/task/issue-295-…/license-check.md

- **Lokale Angaben in einem öffentlichen Repository** (CR-26, mittel) — Zeile 28 nennt den Ablagepfad der lokalen Umgebungsbeschreibung, das lokale Arbeitsverzeichnis und Aussagen aus der Beschreibung. Die Datei ist noch nicht versioniert. In Iteration 2 war das bei der Suche nach Rechnerdaten nicht aufgefallen.

  Empfehlung: Vor dem Commit auf „Laut Umgebungsbeschreibung der Entwicklungsmaschine, r2, 2026-12-28“ kürzen, beide Pfade und die übernommenen Aussagen streichen.

## Strukturprüfung

- **Quellen:** `AGENTS.md` im Repository-Root, Abschnitt „Projektstruktur und Ablagekonventionen“ mit R1 bis R29 und „Dokumentierte Ausnahmen“, vollständig gelesen; gilt für das gesamte Repository. `CLAUDE.md` im Root für die Codesprache.
- **Ergebnis:** Keine Strukturverstöße, keine doppelte Ablagestelle, keine neue Parallelstruktur.
- **Abdeckung:**

| Artefakte | Vorgabe | Ergebnis |
|---|---|---|
| `Rezepte.Web/Services/UserErrorMessages.cs` (neu) | R4, R9: kein Themenordner und weniger als drei Dateien mit dem Stamm `User` | Erfüllt |
| `MessageTarget` in `ViewModels/UserProfileViewModel.cs` (neu) | R6: im ViewModel verschachtelt | Erfüllt |
| `ViewModels/UserAdminViewModel.cs`, `UserProfileViewModel.cs` | R6 | Erfüllt |
| `Rezepte.Tests/TestHelpers/AntiforgeryTokenHelper.cs`, `LegacyExportArchive.cs`, `LocalizerTestFactory.cs` (neu) | R20 | Erfüllt |
| `Rezepte.Web/Migrations/` (3 Dateien), `Data/RezepteDbContext.cs`, `Entities/User.cs` | R4, R7 | Erfüllt |
| `Rezepte.Web/Dtos/AuthDtos.cs`, `UserDtos.cs` | R5 | Erfüllt |
| `Rezepte.Web/Controllers/` (3 Dateien) | R8; verschachtelte Records nach Ausnahme A1, keine neuen | Erfüllt |
| `Services/UserService.cs`, `BaseService.cs`, `Export/ExportService.cs` | R9; Ausnahmen A2 und A3, Bestand | Erfüllt |
| `Components/Layout/`, `Pages/`, `Settings/` (6 Razor-Dateien) | R12, R16 | Erfüllt |
| `Resources/UiStrings.cs`, `UiStrings.resx` | R16 | Erfüllt |
| `Rezepte.Tests/Components/`, `Controllers/`, `Health/`, `Migrations/`, `Resources/`, `Services/`, `ViewModels/` | R4, R18 | Erfüllt |
| `Rezepte.Tests/Scripts/LocalizationHookScriptTests.cs` | R19 | Erfüllt |
| `Rezepte.Tests.Browser/` (3 Testklassen, Projektdatei), `Infrastructure/` (6 Dateien) | R21 | Erfüllt |
| `.githooks/` (2 Skripte), `scripts/screenshots/` (2 Dateien) | R23 | Erfüllt |
| `.gitignore` | R25, R29 | Erfüllt |
| `Docs/Anforderungskatalog.md`, `Docs/testing.md`, `Docs/help/`, `Docs/screenshots/`, `AGENTS.md` | R26 | Erfüllt |
| `changes.log`, `Docs/RELEASE_NOTES.md` | R27 | Erfüllt |
| `Docs/features/<branch>/`, `<branch>-tasks.md` | R28 | Ablage erfüllt; Inhalt siehe CR-26 |

## Nicht blockierende, auftragsfremde Hinweise

Fehlende Strukturkonvention: Keine, `AGENTS.md` deckt die berührten Artefakte ab.

**Ausdrücklich zu prüfende Punkte:**

- **Fehlende 401-Behandlung in `UserAdminViewModel.CreateAsync` (Zeile 136–139):** Eine echte, aber kleine Uneinheitlichkeit. Laden, Speichern und Löschen melden bei 401 „Nicht angemeldet.“. Beim Anlegen erscheint „Der Benutzer konnte nicht angelegt werden.“, weil eine 401-Antwort keine lesbare Meldung enthält. Auftreten kann das, solange eine widerrufene Sitzung noch geöffnet ist, etwa nach einer Passwortänderung. Es gibt keinen Absturz und kein Informationsleck, die Eingaben bleiben erhalten. `changes.log` beschreibt den Stand richtig. Eine Zeile und ein Test würden es angleichen.
- **`BackupRestorePageObject`:** Die Begründung in `changes.log` stimmt nur zum Teil.
  - Richtig: Jedes Page-Object aus `CreateAsync` hat einen eigenen Browser-Kontext, ein zweites wäre nicht angemeldet.
  - Nicht richtig: Eine Trennung verlangt keine Änderung an `BrowserPageObjectBase`. Der Konstruktor nimmt einen vorhandenen Kontext und eine vorhandene Seite an; möglich wäre auch eine einfache Klasse, die nur `IPage` erhält.
  - Die Zusammenlegung ist für diesen Umfang vertretbar. Die Begründung sollte berichtigt und die Abweichung in `plan.md` vermerkt werden.
- **`UserErrorMessages`:** In Ordnung. Übersetzt werden nur fest hinterlegte Servicemeldungen, alles andere fällt auf einen allgemeinen deutschen Text zurück. Roher Servertext gelangt nicht in die Oberfläche. „User not found.“ wird nicht gesondert angezeigt. Dass ein Benutzername vergeben ist, war schon vorher erkennbar. Code und Kommentare sind englisch.
- **`MessageTarget`:** In Ordnung. Beide Werte sind getestet, die Meldung erscheint an der richtigen Karte.

**Vor dem Commit beachten:**

- `scripts/screenshots/package-lock.json` ist weder versioniert noch ignoriert. Entweder bewusst aufnehmen und in `changes.log` nennen oder ignorieren.
- Die bereits lokal committeten Dateien `inventory/test-results/baseline-rezepte-tests.trx` und `dotnet-info.txt` enthalten das lokale Arbeitsverzeichnis. Rechner- und Benutzername sind durch Platzhalter ersetzt.

**Hook, Wartbarkeit und Grenzen:**

- Rest von CR-6: `staged_entries()` und `staged_name_status_entries()` lesen dieselbe Git-Ausgabe weiterhin in beiden Skripten ein. In `check_new_rules_for_razor` und `check_new_rules_for_viewmodel_cs` sind die Blöcke für Meldungen und Attribute gleich.
- Folgende Formen übersieht der Hook, ohne dass `Docs/help/git-hooks/` sie als Grenze nennt: Text direkt nach einer schließenden Klammer `}`, `@:Text`, switch-Ausdrücke, Ternäre in Klammern, Eigenschaften mit Anfangswert, ein zweiter `@code`-Block und Zeilen mit `Logout(`. Letztere trifft das Muster für Log-Aufrufe.

**Tests und Wartbarkeit:**

- Rest von CR-14: `TranslationHook_Regression_ShouldStillEnforceOriginalRules` prüft fünf Fälle nacheinander. Die Klasse deckt zwei Skripte mit 1189 Zeilen ab. In `UserProfileTests` sind zwei Erfolgstests zum Profil fast gleich.
- Die Mindestlänge 6 des Passworts steht in `AuthController`, `UserAdminViewModel`, `UserErrorMessages`, `UserService`, `AdminUsersController` und den DTOs. Die Übersetzung von `NewPasswordTooShortMessage` prüft kein Test.
- `ReadErrorAsync` ist in beiden ViewModels fast gleich.
- Kommentare in Tests und Hook verweisen auf Plan- und Befundnummern („E2E 3–8 of the issue-295 plan“, „CR-4“). Ohne die Lifecycle-Artefakte sind sie nicht verständlich.

**Schon vor dem Branch vorhanden:**

- `UserProfile.razor` und `UserAdmin.razor` haben eine `Dispose`-Methode ohne `@implements IDisposable`. Blazor ruft sie deshalb nicht auf. Folge-Issue empfohlen.
- `AuthController.RegisterRequestForm` wird nirgends verwendet.
- `/register?error=…` zeigt den übergebenen Text an, kodiert und damit ohne Skriptausführung.

## Geprüfte Dateien

Im Endstand vollständig gelesen:

- `AGENTS.md`, `CLAUDE.md`
- `.githooks/razor-l10n-check.py`
- `Docs/features/task/issue-295-…/review-code.2.md`, `todo.md`
- `Rezepte.Tests/Components/Layout/MainLayoutErrorBarTests.cs`
- `Rezepte.Tests/Components/Pages/ErrorPageTests.cs`
- `Rezepte.Tests/Components/Settings/UserAdminTests.cs`, `UserProfileTests.cs`
- `Rezepte.Tests/Controllers/LegacyEmailFieldApiTests.cs`
- `Rezepte.Tests/Migrations/RemoveUserEmailMigrationTests.cs`
- `Rezepte.Tests/Resources/UiStringsTests.cs`
- `Rezepte.Tests/Scripts/LocalizationHookScriptTests.cs`
- `Rezepte.Tests/TestHelpers/AntiforgeryTokenHelper.cs`, `LegacyExportArchive.cs`, `LocalizerTestFactory.cs`
- `Rezepte.Tests/ViewModels/UserAdminViewModelTests.cs`, `UserProfileViewModelTests.cs`
- `Rezepte.Tests.Browser/LegacyExportRestoreBrowserTests.cs`, `UserAccountBrowserTests.cs`
- `Rezepte.Tests.Browser/Infrastructure/BrowserPageObjectBase.cs`, `RestoreTestCollection.cs`, `RestoreTestsAppFixture.cs`, `UserAccountPageObject.cs`
- `Rezepte.Web/Components/Pages/Register.razor`, `Settings.razor`
- `Rezepte.Web/Components/Settings/UserAdmin.razor`, `UserProfile.razor`
- `Rezepte.Web/Migrations/20261228174039_RemoveUserEmail.cs`
- `Rezepte.Web/Services/UserErrorMessages.cs`
- `Rezepte.Web/ViewModels/UserProfileViewModel.cs`

Nur die Änderungen mit ihrem Umfeld gelesen:

- `.githooks/translation-check.py`, `.gitignore`, `changes.log`
- `Docs/Anforderungskatalog.md`, `Docs/RELEASE_NOTES.md`, `Docs/testing.md`, `Docs/help/user-accounts.md`
- `Docs/help/git-hooks/ablauf-technisch.md`, `beschreibung.md`, `troubleshooting.md`
- `Docs/features/task/issue-295-…/plan.md` (Hook, Page-Objects, Tests), `test-results.md`, `license-check.md` (Fundstelle)
- `Rezepte.Tests/Controllers/AuthControllerTests.cs`, `CookieApiCsrfProtectionTests.cs`, `SessionInvalidationTests.cs`
- `Rezepte.Tests/Health/HealthEndpointTests.cs`
- `Rezepte.Tests/Services/BackgroundJobs/Handlers/DemoDataSeedingJobHandlerTests.cs`
- `Rezepte.Tests/Services/Export/ExportServiceExportTests.cs`, `ExportServiceRestoreTests.cs`, `ExportServiceSystemBackupTests.cs`
- `Rezepte.Tests/Services/UserServiceTests.cs`
- `Rezepte.Tests.Browser/RegisterTests.cs`, `Rezepte.Tests.Browser.csproj`, `Infrastructure/RegisterPage.cs`, `Infrastructure/RezepteAppFixture.cs`
- `Rezepte.Web/Components/Layout/MainLayout.razor`, `Components/Pages/Error.razor`
- `Rezepte.Web/Controllers/AdminUsersController.cs`, `AuthController.cs`, `UsersController.cs`
- `Rezepte.Web/Data/RezepteDbContext.cs`, `Dtos/AuthDtos.cs`, `Dtos/UserDtos.cs`, `Entities/User.cs`
- `Rezepte.Web/Migrations/RezepteDbContextModelSnapshot.cs`
- `Rezepte.Web/Resources/UiStrings.cs`, `UiStrings.resx`
- `Rezepte.Web/Services/BaseService.cs`, `UserService.cs`, `Export/ExportService.cs`
- `Rezepte.Web/ViewModels/UserAdminViewModel.cs`
- `scripts/screenshots/generate-screenshots.js`

Nicht inhaltlich gelesen:

- `Rezepte.Web/Migrations/20261228174039_RemoveUserEmail.Designer.cs`
- `scripts/screenshots/package-lock.json`
- `Docs/screenshots/` (4 Bilder)
- Übrige Lifecycle-Artefakte unter `Docs/features/task/issue-295-…/` und `…-tasks.md`: nur Suche nach lokalen Pfaden und Rechnernamen

## Nachweisumgebung

Pflichtstufe 3 (nicht dienstförmig, wie im Plan). Kettenmatrix, Fehler-Injektionen und Kalenderzeit-Gatter sind nicht anwendbar.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | Relevante Konfiguration | Externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | Lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Klon auf `c30c8b6` mit allen Änderungen der Arbeitskopie; am Ende byteweise verglichen, Abweichungen nur in `todo.md` und `review-usability.md` | Windows 11, .NET SDK 11.0.101 | Debug-Build | Keine | Von den Tests erzeugte SQLite-Datenbanken und Archive | Entwicklerkonto; Testbenutzer mit und ohne Admin-Rolle | Debug statt Release, keine Bestandsdaten | Laut Umgebungsbeschreibung der Entwicklungsmaschine, r2, 2026-12-28 (aus Iteration 2 übernommen, nicht erneut gelesen) |
| S2 | Wie S1, alles gestagt (85 Dateien) | Python 3.13.14, Git Bash | Prüfskripte einzeln aufgerufen, ohne `pre-commit` | Keine | Keine | Entwicklerkonto | Kein echter Commit | Wie S1 |
| S3 | Wie S1, Änderung im Klon als Vergleichsstand committet; Hook in den Fassungen Arbeitskopie, Iteration 2, `HEAD` und Probefassung | Wie S2 | Je Fall eine gestagte Änderung an einer vorhandenen Datei oder direkter Aufruf der Prüffunktionen | Keine | Veränderte Kopien vorhandener Komponenten | Entwicklerkonto | Kein echter Commit | Wie S1 |

**Ergebnisse:**

| Prüfung | Snapshot | Ergebnis |
|---|---|---|
| `dotnet build Rezepte.sln` | S1 | 0 Warnungen, 0 Fehler |
| `Rezepte.Tests` | S1 | 1300 gesamt, 1298 bestanden, 0 fehlgeschlagen, 2 übersprungen (`PluginIntegrityVerifierTests`) |
| `dotnet format --verify-no-changes` | S1 | Exit 0 |
| Sechs Python-Prüfungen aus `pre-commit` | S2 | Exit 0 |
| `razor-l10n-check.py --all` | S2 | Exit 0, 47 Dateien; die falschen Einträge aus Iteration 2 sind verschwunden |
| `LocalizationHookScriptTests` mit dem Hook aus Iteration 2 | S3 | 54 gesamt, 45 bestanden, 9 fehlgeschlagen; der Test aus CR-25 besteht |
| `LocalizationHookScriptTests` mit der Probefassung | S3 | 54 bestanden |
| Fälle aus CR-21 bis CR-25 | S3 | Wie in den Befunden beschrieben |
