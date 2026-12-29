# Code-Review

Geprüft: Arbeitskopie (nicht committet) auf Basis von `06adf46`, am 2026-12-28, Iteration 1. Basisbranch ist `origin/staging` (laut Reflog), Merge-Base `9cc7651`. Alle Nachweise beziehen sich auf Snapshot S1 oder S2 (siehe „Nachweisumgebung“).

## unbewiesen

- **Browser-Tests:** `Rezepte.Tests.Browser` kompiliert, wurde hier aber nicht ausgeführt.
- **Gesamtlauf von `Rezepte.Tests`:** Ausgeführt wurden 136 ausgewählte Tests, nicht die ganze Suite.
- **Vollständiger `pre-commit`-Lauf:** Geprüft wurden die Einzelskripte und `dotnet format` für die Projekte `Rezepte.Web` und `Rezepte.Tests`, kein echter `git commit`.
- **Migration mit echten Bestandsdaten:** Geprüft wurde eine dateibasierte Datenbank mit 300 künstlichen Benutzern, keine Datenbank des Stands `9cc7651` aus dem Betrieb.

## kaputt

- Der Commit scheitert derzeit am eigenen Hook: Die neue Migration hat CRLF-Zeilenenden, `dotnet format --verify-no-changes` endet mit Exit 2 (CR-2).
- `translation-check.py` stürzt bei bestimmten Sonderzeichen in gestagten Pfaden ab und überspringt Dateien mit Umlauten im Pfad ohne Hinweis (CR-3).
- `razor-l10n-check.py` blockiert korrekten Code, zum Beispiel `@string.Join(", ", items.Select(i => i.Name))` oder `&nbsp;` (CR-4).
- Zwei neue Tests bleiben grün, wenn der geprüfte Text fehlt oder englisch ist (CR-8, durch Mutation belegt).
- Der Planungscommit enthält Rechnername, Windows-Benutzername und lokale Pfade (CR-1).

## unbekannt

- Ob der Plan mit „zusammengesetzte Zeichenketten“ (bekannte Grenzen des Hooks) auch interpolierte Zeichenketten `$"…"` meint (CR-5).

## Ergebnis

**Status:** Befunde vorhanden

14 Befunde: 4 mit hoher, 6 mit mittlerer und 4 mit niedriger Priorität. Der Anwendungscode zur E-Mail-Entfernung ist technisch sauber; die Befunde betreffen vor allem die Hook-Skripte, die Tests und Artefakte rund um den Commit.

Ohne Befund geprüft:

- **Migration:** `has-pending-model-changes` meldet keine Abweichung. Designer und Modell-Snapshot stimmen im Modell überein. Das SQL kopiert alle übrigen Spalten, behält `DEFAULT 0` für `IsAdmin` und legt `IX_Users_Username` wieder eindeutig an. Kein Fremdschlüssel verweist auf `Users`. Lauf mit 300 Benutzern: alle Zeilen erhalten, `integrity_check` und `foreign_key_check` ohne Fehler.
- **E-Mail-Entfernung:** Suche mit `git grep -i "e-?mail"` außerhalb von Tests, alten Migrationen, `Docs/features`, `Docs/projects` und `wwwroot/lib`. In `Rezepte.Web` bleibt nur der `security.txt`-Kontakt. Es gibt keine wirkungslose `[EmailAddress]`-Validierung und kein ungenutztes E-Mail-Feld in API-Verträgen.
- **Sicherheit der Hook-Skripte:** Git wird immer mit Argumentliste und ohne Shell aufgerufen. `eval`, `exec` und das Ausführen gelesener Inhalte kommen nicht vor. Pfade gelangen nur mit Präfix (`:pfad`, `HEAD:pfad`) an `git show`. Die regulären Ausdrücke blieben bei Eingaben mit 40.000 Zeichen unter 0,1 Sekunden.
- **Codesprache in C#:** Keine neuen deutschen Bezeichner, Kommentare, Log- oder Exception-Texte. In den Hook-Skripten gibt es neue deutsche Ausgaben (CR-11).

## Befunde

### Docs/features/task/issue-295-…/inventory/test-results/baseline-rezepte-tests.trx und inventory/tests.md

- **Sicherheit / Vertraulichkeit** (CR-1, hoch) — Das Repository ist öffentlich. Die TRX-Datei enthält den Rechnernamen 1.202-mal, dazu `runUser` mit dem Windows-Benutzernamen und lokale Pfade. `inventory/tests.md` nennt in Zeile 15 den Rechnernamen und in Zeile 43 einen Pfad mit Benutzernamen. Der Betriebsvertrag untersagt reale Hostnamen in Repo-Artefakten. Beide Dateien sind in `06adf46` committet. Nach den lokalen Remote-Refs ist der Branch noch nicht gepusht. Das spätere Löschen des Feature-Verzeichnisses entfernt sie nicht aus der Historie.

  Empfehlung: Vor dem ersten Push die TRX-Datei entfernen (die Ergebnisse stehen bereits in `tests.md`), die beiden Zeilen bereinigen und `06adf46` ersetzen, damit die Daten nicht in die Historie gelangen. Das Umschreiben des Commits muss der Koordinator oder der Anwender entscheiden.

### Rezepte.Web/Migrations/20261228174039_RemoveUserEmail.cs, .Designer.cs, RezepteDbContextModelSnapshot.cs

- **Commit-Gate** (CR-2, hoch) — Alle drei Dateien haben in der Arbeitskopie CRLF, `.gitattributes` und `.editorconfig` verlangen LF. `dotnet format Rezepte.Web/Rezepte.Web.csproj --verify-no-changes` meldet `ENDOFLINE` in `20261228174039_RemoveUserEmail.cs` und endet mit Exit 2. `pre-commit` bricht deshalb ab. Alle übrigen geänderten Quelldateien haben LF.

  Empfehlung: Die drei Dateien auf LF umstellen und `dotnet format Rezepte.sln --verify-no-changes --no-restore` erneut ausführen.

- **Namenskonvention** (CR-12, niedrig) — Die Klasse heißt `_20261228174039_RemoveUserEmail`. Alle anderen Migrationen heißen wie ihr Name ohne Zeitstempel, zum Beispiel `AddUserSecurityVersion`. Die Funktion ist nicht betroffen, weil die Id im Attribut `[Migration]` steht.

  Empfehlung: Klasse in beiden Dateien in `RemoveUserEmail` umbenennen. Dateinamen und Attribut bleiben unverändert. Tests verweisen nur auf die Id.

### .githooks/translation-check.py

- **Fehlerbehandlung / Kodierung** (CR-3, hoch) — `run()` (Zeile 38) liest die Git-Ausgabe ohne `encoding`. Unter Windows dekodiert Python sie als cp1252. Seit der Umstellung auf `-z` liefert Git Pfade als rohes UTF-8. Nachgestellt:

  | Gestagter Pfad | Ergebnis |
  |---|---|
  | `Rezepte.Web/Components/Übersicht.razor` mit fehlendem Schlüssel | Exit 0, „0 staged localization key(s) found“; die Datei wird übersprungen |
  | Dieselbe Datei mit ASCII-Namen | Exit 1, Schlüssel gemeldet |
  | Pfad mit `Á` | `UnicodeDecodeError`, danach `AttributeError`; Exit 1 mit Traceback |

  Der Absturz ist neu, das Skript aus `HEAD` läuft in diesem Fall durch. Er trifft jede gestagte Datei, auch außerhalb von `Rezepte.Web/`, weil `staged_resx_touched()` alle Einträge liest. Der Plan verlangt ausdrücklich, dass Pfade mit Umlauten stimmen.

  Empfehlung: `encoding='utf-8', errors='replace'` wie in `razor-l10n-check.py` setzen und `stdout`/`stderr` ebenso umstellen. Test mit einem Umlaut im Pfad ergänzen.

### .githooks/razor-l10n-check.py

- **Falsche Blockaden** (CR-4, hoch) — Laut Plan lässt der Hook „im Zweifel durch, statt fälschlich zu blockieren“. Folgende neue Zeilen enthalten keinen festen Text, enden aber mit Exit 1:

  | Neue Zeile | Gemeldeter „Text“ |
  |---|---|
  | `<td>@string.Join(", ", items.Select(i => i.Name))</td>` | `i.Name))` |
  | `<td>@user!.Name</td>` | `!.Name` |
  | `<td>@await GetAsync()</td>` | `GetAsync()` |
  | `<td>@Format(Get(Convert(x)))</td>` | `(Get(Convert(x)))` |
  | `<span>&nbsp;</span>`, `<button>&times;</button>` | `&nbsp;`, `&times;` |
  | `alertStatus = "alert-danger"` im ViewModel | `alert-danger` |
  | `[RegularExpression("^[a-z]+$", ErrorMessageResourceType = …, ErrorMessageResourceName = "…")]` | Attribut trotz Ressourcenverweis |

  Ursachen: `RAZOR_EXPR_RE` kennt nur zwei Klammerebenen und weder `!.` noch `?[` oder `@await`. `TEXT_NODE_RE` läuft vor dem Entfernen der Ausdrücke und hält das `>` aus `=>` für ein Tag-Ende. `find_message_candidates` ruft `is_code_like` nicht auf, obwohl der Plan CSS-Klassen, Pfade und URLs ausnimmt. `VALIDATION_ATTR_RE` endet am ersten `]`, auch innerhalb einer Zeichenkette. Im heutigen Bestand kommt keine dieser Formen in der Meldungsliste vor; sie treffen künftige Änderungen.

  Empfehlung: Razor-Ausdrücke vor der Suche nach Textknoten mit einem kleinen Scanner ausblenden, der Klammern und Zeichenketten zählt. HTML-Entities ausnehmen. `is_code_like` auch auf Meldungstexte anwenden. Jede Tabellenzeile als Gegenfall mit Exit 0 testen.

- **Übersehene Texte** (CR-5, mittel) — Zusätzlich zu den Lücken in `review.md` bleiben unbemerkt:
  - Interpolierte Zeichenketten wie `statusMessage = $"Fehler beim Laden von {name}"` und `Fail($"…")`. Im Bestand gibt es 39 Zuweisungen dieser Form in Razor-Dateien und ViewModels.
  - Beide Zweige von `ok ? "Gespeichert" : "Fehlgeschlagen"`.
  - Ein Attribut an zweiter Stelle (`[DataType(…), Required]`) und `MinLength(6)` ohne Verweis hinter einem `Required` mit Verweis.
  - Alles nach einer Klammer in einer Zeichenkette: `find_code_block_range` zählt `"}"` mit und beendet den `@code`-Block zu früh.

  Empfehlung: Beim Schließen der Lücken aus `review.md` das optionale Präfix `$`/`@` vor Anführungszeichen zulassen, Attribute einer Liste einzeln prüfen und Zeichenketten beim Klammerzählen überspringen. Was bewusst offen bleibt, unter „Bekannte Grenzen“ in der Hook-Dokumentation nennen.

- **God-Methode / doppelter Code** (CR-6, mittel) — `main()` hat 106 Zeilen. Die Schleifen für Razor-Dateien und ViewModels sind bis auf den Prüfaufruf nahezu gleich (Inhalt laden, `HEAD` lesen, Bericht oder Fehler ausgeben). Außerdem gibt es den Leser für `git diff --name-status -z` doppelt: `staged_entries()` hier und `staged_name_status_entries()` in `translation-check.py`. CR-3 ist die direkte Folge, denn die Kodierung wurde nur in einem der beiden Skripte gesetzt.

  Empfehlung: Eine Funktion je Datei (`load_versions`, `report_findings`) für beide Dateiarten verwenden. Git-Aufruf und Eintragsleser in ein gemeinsames Modul in `.githooks/` verschieben, zum Beispiel `git_staged.py` (R23).

- **Codesprache** (CR-11, niedrig) — Neue Ausgaben sind fest auf Deutsch eingetragen: „neuer nicht lokalisierter Text in …“, „BERICHT: Altbestand der neuen Regeln …“, „Meldung …“, „Attribut …“ und der Lösungshinweis. `CLAUDE.md` erlaubt Deutsch nur über einen Lokalisierungsmechanismus. Einige Ausgaben dieses Skripts waren schon vorher deutsch; `translation-check.py` ist durchgehend englisch.

  Empfehlung: Alle Ausgaben des Skripts auf Englisch umstellen und die Zitate in `Docs/help/git-hooks/troubleshooting.md` angleichen. Kein Test prüft die deutschen Meldungen.

### Rezepte.Web/Controllers/AuthController.cs (AuthController)

- **Umgangene Schlüsselprüfung** (CR-7, mittel) — `TranslateRegistrationError` übergibt den Schlüssel über eine Variable (`_localizer[key]`, Zeile 131). Die sieben Schlüssel sind für `translation-check.py` unsichtbar. Belegt: `UsernameTaken` aus `UiStrings.resx` gelöscht und gestagt, der Hook endet mit Exit 0. Damit fällt neuer Code dieses Branches aus der Absicherung heraus, die derselbe Branch einführt.

  Empfehlung: Den Localizer in jedem Zweig direkt aufrufen, zum Beispiel `UsernameValidator.LengthMessage => _localizer["UsernameLengthInvalid"]`.

- **Fehlende Testabdeckung** (CR-13, niedrig) — Die lokalisierten Formularfehler `UsernameAndPasswordRequired` und `PasswordTooShort` (Zeilen 79 und 88) prüft kein Test. Beim zweiten ist auch der Platzhalter `{0}` ungeprüft.

  Empfehlung: Zwei Fälle in `AuthControllerTests` ergänzen: leeres Passwort und Passwort mit fünf Zeichen, jeweils mit vollständigem deutschem Text.

### Rezepte.Tests/Resources/UiStringsTests.cs, Components/Pages/ErrorPageTests.cs, Controllers/LegacyEmailFieldApiTests.cs, Scripts/LocalizationHookScriptTests.cs

- **Wirkungslose oder schwache Prüfungen** (CR-8, mittel)
  - `UiStringsTests.ValidationTexts_ShouldComeFromResource`: `ConfirmPasswordRequired` aus der `.resx` gelöscht, Test bleibt grün. Beide Seiten liefern dann den Schlüsselnamen.
  - `ErrorPageTests.ErrorPage_ShouldRenderGermanTexts`: Titel und Überschrift auf das feste Wort `Error` geändert, Test bleibt grün. `Contain("Fehler")` trifft bereits die Fehlerleiste des Layouts.
  - `LegacyEmailFieldApiTests`: Alle Anfragen senden gültige Adressen. Der Test bliebe grün, wenn `[EmailAddress]` oder die alte Serviceprüfung im Request-Pfad noch vorhanden wäre.
  - `RazorHook_ShouldNotReportLogOrExceptionOrNameofLines`: Die Zeilen enthalten echte feste Meldungen, die nur wegen eines Kommentars wie `// see LogError(...)` durchgehen. Der Test schreibt damit eine Lücke als Sollverhalten fest. Dieselbe Regel verschluckt auch `catch (Exception ex) { _logger.LogError(ex, "…"); loadError = "Konnte nicht laden"; }` in einer Zeile (nachgestellt, Exit 0).

  Empfehlung: In `UiStringsTests` gegen den deutschen Text vergleichen. In `ErrorPageTests` gezielt `<title>` und `<h1>` prüfen. In `LegacyEmailFieldApiTests` eine ungültige Adresse wie `not-an-address` senden. Im Hook-Test echte Log- und `throw`-Zeilen verwenden und die Ausnahme auf die Anweisung statt auf die ganze Zeile beziehen. Der Plan formuliert die Ausnahme zeilenweise; bleibt es dabei, die Grenze dokumentieren.

- **Doppelter Code und Testzuschnitt** (CR-14, niedrig)
  - `LocalizationHookScriptTests.RepoRoot` bildet `RepositoryPaths.FindRepositoryRoot()` aus `TestHelpers/` nach.
  - `CreateLocalizer()` steht wortgleich in `AuthControllerTests`, `UserAdminViewModelTests` und `UserProfileViewModelTests`, dazu inline in `UiStringsTests`.
  - `GetAntiforgeryTokenAsync` samt regulärem Ausdruck kommt mit diesem Branch zweimal hinzu und existiert nun viermal.
  - `TranslationHook_Regression_ShouldStillEnforceOriginalRules` prüft fünf Fälle nacheinander in einem Test. `LocalizationHookScriptTests` deckt mit 23 Fällen und 656 Zeilen zwei verschiedene Skripte ab.

  Empfehlung: `RepositoryPaths` verwenden, Localizer- und Anmeldehilfe nach `Rezepte.Tests/TestHelpers/` auslagern (R20), die Klasse je Skript teilen und den Regressionstest je Fall aufteilen.

### Docs/RELEASE_NOTES.md

- **Unzutreffende Aussage zum Datenschutz** (CR-9, mittel) — Die Hinweise sagen zu, dass die Migration jede Adresse „unwiderruflich“ löscht. Nach der Migration einer Datenbankdatei mit 300 künstlichen Adressen fanden sich in der Datei noch 343 Fundstellen, weil SQLite freie Seiten nicht überschreibt. Scope-Ausschluss 4 im Plan verlangt genau dafür einen Hinweis in den Release Notes, ebenso für vorhandene Sicherungen und Exportdateien. Beides fehlt in der deutschen und der englischen Fassung.

  Empfehlung: Ergänzen, dass die Adressen über die Anwendung nicht mehr erreichbar sind, in alten Sicherungen, Exportdateien und bis zu einem manuellen `VACUUM` auch in `rezepte.db` aber noch enthalten sein können.

### Rezepte.Web/Components/Pages/Error.razor und Resources/UiStrings.resx

- **Toter Code / verlorener Warnhinweis** (CR-10, mittel) — `DevEnvironmentWarning` wird nirgends mehr verwendet. Damit fehlt auf der Fehlerseite der sicherheitsrelevante Satz, dass die Entwicklungsumgebung für bereitgestellte Anwendungen nicht aktiviert sein sollte. Der Plan sah eine sinngemäße Übersetzung der bisherigen Absätze vor, nicht das Streichen dieses Satzes.

  Empfehlung: Den Satz an den Anfang von `DevEnvironmentDetails` übernehmen und `DevEnvironmentWarning` entfernen. `ErrorPageTests` um den Satz ergänzen.

## Strukturprüfung

- **Quellen:** `AGENTS.md` im Repository-Root, Abschnitt „Projektstruktur und Ablagekonventionen“ mit R1 bis R29 und „Dokumentierte Ausnahmen“, vollständig gelesen; gilt für das gesamte Repository. Weitere `AGENTS.md` gibt es in den Zielverzeichnissen nicht. `CLAUDE.md` im Root für Codesprache.
- **Ergebnis:** Keine Strukturverstöße. Keine doppelte Ablagestelle und keine neue Parallelstruktur.
- **Abdeckung:**

| Artefakte | Vorgabe | Ergebnis |
|---|---|---|
| `Rezepte.Web/Migrations/` (3 Dateien), `Data/RezepteDbContext.cs`, `Entities/User.cs` | R4, R7 | Erfüllt |
| `Rezepte.Web/Dtos/AuthDtos.cs`, `UserDtos.cs` | R5 | Erfüllt |
| `Rezepte.Web/Controllers/` (3 Dateien) | R8; verschachtelte Records nach Ausnahme A1, keine neuen | Erfüllt |
| `Services/UserService.cs`, `BaseService.cs`, `Export/ExportService.cs` | R9; Ausnahmen A2 und A3, Bestand | Erfüllt |
| `ViewModels/UserAdminViewModel.cs`, `UserProfileViewModel.cs` | R6 | Erfüllt |
| `Components/Layout/`, `Pages/`, `Settings/` (5 Razor-Dateien) | R12, R16 | Erfüllt |
| `Resources/UiStrings.cs`, `UiStrings.resx` | R16 | Erfüllt |
| `Rezepte.Tests/Components/Layout/`, `Pages/`, `Settings/`, `Controllers/`, `Migrations/`, `Resources/`, `Health/`, `Services/`, `ViewModels/` | R4, R18 | Erfüllt; neue Ordner spiegeln vorhandene Quellordner |
| `Rezepte.Tests/Scripts/LocalizationHookScriptTests.cs` | R19 | Erfüllt |
| `Rezepte.Tests.Browser/RegisterTests.cs`, `Infrastructure/` (3 Dateien) | R21 | Erfüllt |
| `.githooks/` (2 Skripte), `scripts/screenshots/generate-screenshots.js` | R23 | Erfüllt |
| `Docs/` (`Anforderungskatalog.md`, `testing.md`, `help/git-hooks/`), `AGENTS.md` | R26 | Erfüllt |
| `changes.log`, `Docs/RELEASE_NOTES.md` | R27 | Erfüllt |
| `Docs/features/<branch>/`, `<branch>-tasks.md` | R28 | Ablage erfüllt; Inhalt siehe CR-1 |

## Nicht blockierende, auftragsfremde Hinweise

Fehlende Strukturkonvention: Keine, `AGENTS.md` deckt alle berührten Artefakte ab.

Weitere Hinweise ohne Einfluss auf den Status:

- **`ReadErrorAsync` in beiden ViewModels:** Der Fehler ist bestätigt und steht als Befund 1 bis 3 in `review-usability.md`. Für die Behebung wichtig:
  - Für „The current password is incorrect.“ und „The new password must be at least 6 characters long.“ gibt es in `UserService` noch keine Konstanten.
  - `UsersController` liefert als Rückfall deutsche Texte.
  - Bei ungültigem Model State kommt `ValidationProblemDetails` ohne Feld `message`.
  - Die Zuordnung sollte aus `AuthController` in einen gemeinsamen Baustein wandern, statt ein drittes Mal zu entstehen.
- **Migration in mehreren Transaktionen:** EF schreibt den Verlaufseintrag nach dem Tabellenneubau separat. Bricht der Prozess genau dazwischen ab, scheitert der nächste Start an `DROP INDEX`. Das ist übliches EF-Verhalten unter SQLite; die empfohlene Datenbanksicherung deckt den Fall ab.
- **`RegisterRequestForm`:** Der Record wird nirgends verwendet. Das war schon vor dem Branch so.
- **TRX- und Testausgaben früherer Aufgaben:** Unter `Docs/features/` liegen bereits auf `staging` ähnliche Dateien mit Rechnerdaten (Issues 177 und 212). Folge-Issue empfohlen.
- **`.claude/.locks/`:** Der Ordner entsteht zeitweise durch ein lokales Werkzeug und steht nicht in `.gitignore`. Beim Commit nicht mit aufnehmen.

Bereits in `review.md` geführt, hier nachvollzogen und nicht erneut als Befund gezählt: Ausnahme A14 (richtig sind 7 Designer), nicht erkannte Zuweisungen an `message` und `error` sowie Fallbacks nach `??` in `Fail(…)`, Text vor einem öffnenden Tag, `[Required]` im `@code`-Block, falsche Aussagen der Dokumentation zu `translation-check.py`, der wirkungslose Test 14a und die unvollständigen Tests 4, 9, 10 und 17.

## Geprüfte Dateien

Im Endstand vollständig gelesen:

- `.githooks/razor-l10n-check.py`
- `.githooks/translation-check.py`
- `Docs/help/git-hooks/ablauf-technisch.md`
- `Docs/features/task/issue-295-…/plan.md`, `review.md`, `review-usability.md`, `todo.md`
- `Rezepte.Tests/Components/Layout/MainLayoutErrorBarTests.cs`
- `Rezepte.Tests/Components/Pages/ErrorPageTests.cs`
- `Rezepte.Tests/Components/Settings/UserAdminTests.cs`
- `Rezepte.Tests/Components/Settings/UserProfileTests.cs`
- `Rezepte.Tests/Controllers/LegacyEmailFieldApiTests.cs`
- `Rezepte.Tests/Migrations/RemoveUserEmailMigrationTests.cs`
- `Rezepte.Tests/Resources/UiStringsTests.cs`
- `Rezepte.Tests/Scripts/LocalizationHookScriptTests.cs`
- `Rezepte.Web/Components/Layout/MainLayout.razor`
- `Rezepte.Web/Components/Pages/Error.razor`
- `Rezepte.Web/Components/Pages/Register.razor`
- `Rezepte.Web/Components/Settings/UserAdmin.razor`
- `Rezepte.Web/Components/Settings/UserProfile.razor`
- `Rezepte.Web/Controllers/AdminUsersController.cs`
- `Rezepte.Web/Controllers/AuthController.cs`
- `Rezepte.Web/Controllers/UsersController.cs`
- `Rezepte.Web/Dtos/AuthDtos.cs`
- `Rezepte.Web/Dtos/UserDtos.cs`
- `Rezepte.Web/Entities/User.cs`
- `Rezepte.Web/Migrations/20261228174039_RemoveUserEmail.cs`
- `Rezepte.Web/Resources/UiStrings.cs`
- `Rezepte.Web/Services/BaseService.cs`
- `Rezepte.Web/Services/UserService.cs`
- `Rezepte.Web/ViewModels/UserAdminViewModel.cs`
- `Rezepte.Web/ViewModels/UserProfileViewModel.cs`

Nur die Änderungen mit ihrem Umfeld gelesen:

- `AGENTS.md` (Regeln zusätzlich vollständig), `changes.log`
- `Docs/Anforderungskatalog.md`, `Docs/RELEASE_NOTES.md`, `Docs/testing.md`
- `Docs/help/git-hooks/beschreibung.md`, `Docs/help/git-hooks/troubleshooting.md`
- `Rezepte.Tests.Browser/RegisterTests.cs`, `Infrastructure/BrowserPageObjectBase.cs`, `Infrastructure/RegisterPage.cs`, `Infrastructure/RezepteAppFixture.cs`
- `Rezepte.Tests/Controllers/AuthControllerTests.cs`, `SessionInvalidationTests.cs`
- `Rezepte.Tests/Health/HealthEndpointTests.cs`
- `Rezepte.Tests/Services/BackgroundJobs/Handlers/DemoDataSeedingJobHandlerTests.cs`
- `Rezepte.Tests/Services/Export/ExportServiceExportTests.cs`, `ExportServiceRestoreTests.cs`, `ExportServiceSystemBackupTests.cs`
- `Rezepte.Tests/Services/UserServiceTests.cs`
- `Rezepte.Tests/ViewModels/UserAdminViewModelTests.cs`, `UserProfileViewModelTests.cs`
- `Rezepte.Web/Data/RezepteDbContext.cs`, `Rezepte.Web/Resources/UiStrings.resx`, `Rezepte.Web/Services/Export/ExportService.cs`
- `Rezepte.Web/Migrations/RezepteDbContextModelSnapshot.cs` und `20261228174039_RemoveUserEmail.Designer.cs` (zusätzlich gegeneinander verglichen)
- `scripts/screenshots/generate-screenshots.js`

Nur stichprobenweise oder per Suche auf Rechnerdaten geprüft, ohne inhaltliche Bewertung: `Docs/features/task/issue-295-…-tasks.md`, `requirement.md`, `plan-check*.md`, `inventory.md` und `inventory/`.

## Nachweisumgebung

Pflichtstufe 3 (nicht dienstförmig, wie im Plan). Kettenmatrix, Fehler-Injektionen und Kalenderzeit-Gatter sind nicht anwendbar.

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | Relevante Konfiguration | Externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | Lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Kopie der Arbeitskopie auf `06adf46` außerhalb des Repositorys; Produktivcode, Tests und Hook-Skripte identisch | Windows 11, .NET SDK 11.0.101, `dotnet-ef` 11.0.1 | Debug-Build, Standardwerte der Tests | Keine | SQLite-Datenbanken der Tests; eigene Datenbankdatei mit 300 künstlichen Benutzern | Entwicklerkonto; Testbenutzer | Keine veröffentlichte Anwendung, kein Browser, keine Bestandsdaten | Laut Umgebungsbeschreibung der Entwicklungsmaschine, r2, 2026-12-28 |
| S2 | Hook-Skripte der Arbeitskopie in Wegwerf-Repositorys und in einem Klon mit vollständig gestagter Änderung | Python 3.13.14 (Standardkodierung cp1252), Git Bash | `core.autocrlf` aus, im Klon an | Keine | Künstliche Razor-, C#- und RESX-Dateien | Entwicklerkonto | Kein echter `git commit` im Projekt-Repository | Wie S1 |

Ergebnisse in S1: 136 ausgewählte Tests bestanden, 0 fehlgeschlagen, 0 übersprungen. Für CR-8 wurden in S1 vorübergehend ein Schlüssel gelöscht und `Error.razor` verändert. In S2 enden mit der gestagten Gesamtänderung alle Python-Prüfungen aus `pre-commit` und `pre-push` sowie die Kodierungsprüfung mit Exit 0.
