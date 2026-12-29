# Plan-Review

Geprüft: Arbeitskopie (nicht committet) auf Basis von Commit `c30c8b6` gegen `plan.md`, am 2026-12-28/29, Iteration 3 (letzte erlaubte). Die Nachweise beziehen sich auf die Snapshots S1 bis S4 (siehe „Nachweisumgebung“). Frühere Ergebnisse stehen in `review.1.md` und `review.2.md`.

## unbewiesen

- **Migration auf einer großen oder echten Produktivdatenbank:** Die Abnahme lief mit einer kleinen Datenbank, die der Stand `9cc7651` selbst erzeugt hat. Dauer und Platzbedarf bei großem Bestand sind nicht gemessen.
- **Alt-Export mit Bildern, Kochbüchern oder Plugin-Daten:** Der wiederhergestellte echte Export enthielt drei Benutzer und ein Rezept ohne Bild.

## kaputt

- **Der Hook blockiert weiterhin manchen korrekten Code** und verfehlt damit die Planvorgabe „lässt im Zweifel durch, statt fälschlich zu blockieren“. Einige dieser Falschmeldungen sind erst in Iteration 3 entstanden. Betroffen ist nur `git commit`, nicht die ausgelieferte Anwendung. Ein `l10n-ignore: <Grund>` in der gemeldeten Zeile hebt die Blockade auf.

## unbekannt

- Ob außerhalb des Repositorys API-Aufrufer das Feld `email` auswerten (unverändert aus dem Plan).

## Ergebnis

**Status:** Offene Aufgaben vorhanden

**Kein offener Punkt ist blockierend.** Es gibt keinen Funktionsfehler in der Anwendung, kein Sicherheitsrisiko und kein Datenverlustrisiko, das über den bestätigten Verlust der E-Mail-Adressen hinausgeht. In der Aufgabenliste sind 102 von 109 Aufgaben erledigt, 7 offen.

Von den 14 offenen Aufgaben aus Iteration 2 sind 7 geschlossen. Die Akzeptanzszenarien 5, 6 und 7 sind jetzt real belegt. Die Pflichtstufe bleibt Stufe 3 (nicht dienstförmig); der Umfang hat sich nicht geändert.

**Testläufe in S1:**

| Projekt | Gesamt | Bestanden | Fehlgeschlagen | Übersprungen |
|---|---|---|---|---|
| `Rezepte.Tests`, erster Lauf | 1300 | 1297 | 1 | 2 |
| `Rezepte.Tests`, zweiter Lauf | 1300 | 1298 | 0 | 2 |
| `Rezepte.Tests.Browser` | 67 | 67 | 0 | 0 |

Der eine Fehlschlag war `CalendarDeleteConfirmationTests.Delete_OfRecurringOccurrence_WhenDeclined_ShouldKeepTheSeries` (`UnknownEventHandlerIdException` von bUnit, ein Zeitproblem im Test). Drei gezielte Wiederholungen der Klasse und der zweite Gesamtlauf waren grün. Dieser Branch ändert weder den Test noch `Calendar.razor`. Übersprungen werden zwei Tests in `PluginIntegrityVerifierTests` (Dateirechte).

`dotnet format Rezepte.sln --verify-no-changes` endet mit Exit 0, `dotnet ef migrations has-pending-model-changes` meldet keine Abweichung.

## Offene Aufgaben

### Blockierend

Keine.

### Nicht blockierend

- [ ] **Hook, Regel 2 (Meldungen in `@code` und ViewModels)** — teilweise umgesetzt. Alle im Plan geforderten Fälle werden erkannt, aber einzelne korrekte Zeilen werden gemeldet. Ursache: `find_statement_end` liest seit Iteration 3 über das Ende eines Parameters oder einer Objekteigenschaft hinaus bis zum nächsten `;`.

  | Neuer Code | Ergebnis |
  |---|---|
  | Methode mit `var css = "btn btn-primary";` in `UserAdminViewModel.cs`, hinter `Ok(string? message = null)` | Exit 1, gemeldet wird die unbeteiligte Zeile 225 |
  | Mehrzeiliger Objektinitialisierer `title = x,` gefolgt von `css = "btn btn-primary"` | Exit 1 |

  Außerdem nennt der Hook bei mehrzeiligen Anweisungen die erste Zeile, nicht die Zeile des Textes. `l10n-ignore` wirkt dann nur dort.
- [ ] **Hook, Regel 1 (Text in Markup)** — teilweise umgesetzt. Alle geforderten Fälle werden erkannt, aber C#-Code zwischen zwei Tags gilt als Text:

  | Neuer Code | Ergebnis |
  |---|---|
  | `else if (n > 0 && n < 5)` | Exit 1 |
  | `@switch` mit mehreren Zweigen, die Markup enthalten | Exit 1 |
  | `var total = …;` zwischen zwei Elementen in einem `@if`-Block | Exit 1 |

  Im heutigen Bestand kommt keines dieser Muster vor; `--all` zeigt dazu keinen Treffer.
- [ ] **Tests 12, 15 und 16** (Aufgaben 58, 92, 93) — teilweise umgesetzt. Der Plan verlangt Datei, Zeile und Text; die Tests prüfen nur Datei und Text. Suche nach `Line`/`Zeile` in den Erwartungen von `LocalizationHookScriptTests.cs`: kein Treffer. Die Ausgabe selbst nennt die Zeile.
- [ ] **`BackupRestorePageObject`** — fehlt als Klasse, die Funktion ist vorhanden (`UserAccountPageObject.cs:79`, `:309`, `:326`). `changes.log` hält das als bewusste Abweichung fest. Das ist angemessen, die Begründung trägt aber nur teilweise: Ein zweites Page-Object könnte sich selbst anmelden, wie es `UserAccountBrowserTests` an mehreren Stellen tut. Die angekündigte Empfehlung für ein Folge-Issue steht nicht in `changes.log`.
- [ ] **PR gegen `staging`** (Umsetzungsschritt 10) — steht aus. Seit `c30c8b6` gibt es keinen Commit. Das ist ein späterer Schritt im Ablauf, keine Lücke der Implementierung.

## Umgesetzte Planelemente

### E-Mail entfernt

Suche mit `git grep -i "e-?mail"` über alle versionierten Dateien außer `Docs/features`, `Docs/projects`, Migrationen, `RELEASE_NOTES.md`, `*.log`, `contract-baselines`, `.github` und `wwwroot/lib`: Es bleiben nur der `security.txt`-Kontakt, der Attributname `EmailAddress` im Hook und Tests, die das Fehlen prüfen.

- [x] `User` (Entity), `RezepteDbContext` — `Entities/User.cs`, `Data/RezepteDbContext.cs:125`
- [x] `User` (Record), `UpdateProfileAsync`, `UpdateUserAsync`, Konstante `UsernameTakenMessage` — `Services/UserService.cs:21`, `:224`, `:276`, `:129`
- [x] `BaseService.MatchUser` — `Services/BaseService.cs:13`
- [x] `RegisterRequest`, `AuthResponse`, `UserProfileDto`, `UpdateProfileRequest` — `Dtos/AuthDtos.cs`, `Dtos/UserDtos.cs`
- [x] `RegisterRequestForm`, `CreateUserRequest`, `UpdateUserRequest`, `UsersController` — `Controllers/`
- [x] `ExportUserDto`, Export und Wiederherstellung — `Services/Export/ExportService.cs:269`, `:1390`
- [x] ViewModels, `Register.razor`, `UserProfile.razor`, `UserAdmin.razor` — Felder, Spalte und Suche ohne E-Mail

### Migration

- [x] `RemoveUserEmail` — `Migrations/20261228174039_RemoveUserEmail.cs`; `Up` entfernt Index und Spalte, `Down` legt beide leer wieder an; Snapshot aktualisiert

### Lokalisierung

- [x] Ressourcenschlüssel — 394 Schlüssel, keiner doppelt, keiner ungenutzt; `EmailOptional` entfernt. Alle im Plan mit Text genannten Schlüssel stimmen wörtlich überein, ausgenommen `UsernameCharactersInvalid` (bewusst ergänzt um Umlaute und „ß“).
- [x] Fünf statische Eigenschaften — `Resources/UiStrings.cs:19` bis `:43`
- [x] Attribute mit Ressourcenverweis — `UserProfileViewModel.cs:260`, `:272` bis `:285`
- [x] Meldungen beider ViewModels, `UserProfile.razor`, `UserAdmin.razor`, `Register.razor`, `Error.razor`, Fehlerleiste in `MainLayout.razor:103`
- [x] `AuthController.TranslateRegistrationError` — JSON-Antworten bleiben englisch

### Git-Hook

- [x] Regel 3, Vergleich mit `HEAD`, Umbenennungen, `l10n-ignore: <Grund>` — `.githooks/razor-l10n-check.py`
- [x] **`--all` entspricht der Erwartungstabelle vollständig.** Exit 0, 47 Dateien, 261 Treffer in 26 Dateien. `MainLayout.razor` zeigt genau die zehn erwarteten Texte einschließlich „Rezepte“ in der Fußzeile. Die sechs vollständig lokalisierten Dateien erscheinen nicht.
- [x] Fehler aus `review.2.md` behoben und nachgestellt: Text hinter `@count`, `@Localizer["…"]` und `@GetCount()` wird gemeldet. `@for`, `@foreach`, `@if` mit Vergleichen und lokalisierte interpolierte Texte blockieren nicht mehr.
- [x] `@code`-Block in `CalendarEventDialog.razor` (Zeilen 265–771) und `Calendar.razor` (161–416) wird vollständig geprüft; eine neue Meldung am Blockende wird in beiden Dateien gefunden
- [x] `translation-check.py` — `nameof(UiStrings.…)`, Umbenennungen, Vollprüfung bei gestagter `.resx`, Prüfbereich `Rezepte.Web/`; `--all` endet mit Exit 0
- [x] Drei `l10n-ignore`-Kennzeichnungen — `UserAdminViewModel.cs:242`, `:257`, `:262`

### Tests

- [x] Tests 1 bis 11, 13, 13a, 14, 14a und 17 bis 22 — vorhanden und bestanden
- [x] Tests 17 und 18 bestehen auch mit den ursprünglichen Skripten, bilden also das frühere Verhalten ab; 29 der 54 Hook-Testfälle schlagen dort erwartungsgemäß fehl
- [x] E2E 1 bis 8 — `RegisterTests.cs:97`, `:135`; `UserAccountBrowserTests.cs:40`, `:70`, `:101`, `:138`, `:183`; `LegacyExportRestoreBrowserTests.cs:44`
- [x] `UserAccountPageObject`, `RestoreTestsAppFixture`, `RestoreTestCollection`, `LegacyExportArchive` samt Einbindung in `Rezepte.Tests.Browser.csproj:45`

### Werkzeuge und Dokumentation

- [x] `generate-screenshots.js`, `register.png` (angesehen, ohne E-Mail-Feld), `demo.gif` (seit der Sichtung in Iteration 2 unverändert)
- [x] `AGENTS.md`, A14 — selbst nachgezählt: Der Typname steht in 7 Designern und im Snapshot. A17 ist angepasst.
- [x] `changes.log` — A14, 54 Testfälle, `UserErrorMessages`, Browser-Tests und Screenshots stimmen jetzt
- [x] `Docs/RELEASE_NOTES.md` (deutsch und englisch), FR-010, `Docs/help/user-accounts.md`, `Docs/help/git-hooks/`, `Docs/testing.md`; die Hook-Meldung in `troubleshooting.md` ist richtig zitiert

## Akzeptanzszenarien

| # | Szenario | Beleg | Bewertung |
|---|---|---|---|
| 1 bis 4 | Registrierung, Profil, Passwort, Benutzerverwaltung, abgelehnte Registrierung | E2E 1 bis 7 | Belegt |
| 5 | Update einer Bestandsinstallation | Test 9 und eigene reale Abnahme in S4 | Belegt |
| 6 | Alten Export wiederherstellen | Test 10, E2E 8 und eigene reale Abnahme in S4 | Belegt |
| 7 | Neuer fester Text | Tests 12 bis 18 und eigene reale Commits in S2 | Belegt |

**Szenario 5.** Die Anwendung des Stands `9cc7651` hat die Datenbank selbst erzeugt: drei Benutzer, davon zwei mit E-Mail, und ein Rezept. Nach dem Start der aktuellen Fassung auf einer Kopie:

- Alle drei Benutzer melden sich mit ihrem alten Passwort an; Passwort-Hashes, Rollen und Rezept sind unverändert.
- Spalte `Email` und Index `IX_Users_Email` fehlen, `IX_Users_Username` ist erhalten, `integrity_check` meldet `ok`.
- Das Profil lässt sich speichern, die Meldung lautet „Profil gespeichert.“

**Szenario 6.** `test-results.md` erklärt dieses Szenario allein durch E2E 8 für erledigt. Der Plan verlangt zusätzlich eine Exportdatei des Stands `9cc7651`, denn E2E 8 nutzt ein handgebautes Archiv. Das ist hier nachgeholt: Die Alt-Anwendung hat einen Gesamtexport mit beiden Adressen in `recipes.json` erstellt, die aktuelle Fassung hat ihn über die Oberfläche wiederhergestellt. Rezept und Benutzer sind vorhanden, das vorherige Rezept ist entfernt, keine Adresse ist sichtbar.

**Szenario 7.** Reale `git commit`-Aufrufe mit vollständigem `pre-commit` und der überarbeiteten Hook-Fassung, in einer Datei mit Altbestand (`Cookbooks.razor`):

| Gestagte Änderung | Ergebnis |
|---|---|
| Mehrwortiger fester Text | Commit abgebrochen, mit Datei, Zeile, Text und Lösungshinweis |
| Einzelnes Wort | Commit abgebrochen |
| Text hinter einem Razor-Ausdruck | Commit abgebrochen |
| Durch `@Localizer["Save"]` ersetzt | Commit gelungen, Altbestand nicht gemeldet |

## Stabilitätsbilanz

| Berührte Funktion | Ausgeführter Nachweis | Restlücke |
|---|---|---|
| Bestandsdatenbank und Anmeldung | Test 9, Szenario 5 | Große Datenbank nicht geprüft |
| Registrierung und Demo-Daten | `AuthControllerTests`, E2E 1 und 2 | Keine |
| Profil, Passwort, Sitzungen | `UserProfileViewModelTests`, `SessionInvalidationTests`, E2E 3 bis 5 | Keine |
| Admin-Verwaltung | `UserAdminViewModelTests`, `LegacyEmailFieldApiTests`, E2E 6 und 7 | Keine |
| Export und Wiederherstellung | Tests 10 und 11, E2E 8, Szenario 6 | Alt-Export mit Bildern nicht geprüft |
| Bisherige Hook-Prüfungen | Tests 17 und 18 mit alten und neuen Skripten, `--all` beider Skripte | Keine |
| Fehlerseite und Fehlerleiste | Tests 19 und 20 | Keine |

## Hinweise

- **Empfehlung zu Regel 2:** Die Korrektur ist klein. `find_statement_end` sollte auch an einem Komma und an einer schließenden Klammer auf oberster Ebene enden. In einer Kopie erprobt: Beide Beispiele oben laufen durch, der `--all`-Bericht ist unverändert, und alle 54 Hook-Tests bestehen. Wird sie nicht übernommen, gehört das Verhalten als bekannte Einschränkung nach `Docs/help/git-hooks/troubleshooting.md`.
- **Empfehlung zu Regel 1:** als bekannte Einschränkung dokumentieren und in das Folge-Issue aufnehmen.
- **`UserAdminViewModel.CreateAsync` ohne eigene 401-Meldung:** kein Planelement. Bei abgelaufener Sitzung erscheint „Der Benutzer konnte nicht angelegt werden.“ statt „Nicht angemeldet.“ Es wird nichts angelegt, die Eingaben bleiben stehen. Das Offenlassen ist vertretbar, der Punkt ist kosmetisch.
- **E2E 8:** Dass das vorherige Rezept fehlt, prüft der Test sofort nach dem Laden der Seite, also möglicherweise vor dem Erscheinen der Treffer. Die Datenbank aus Szenario 6 belegt das Verhalten unabhängig davon.
- **Vor dem Commit entscheiden:** `scripts/screenshots/package-lock.json` ist weder versioniert noch ignoriert; `git add -A` nähme die Datei auf.

## Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | Relevante Konfiguration | Externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | Lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Isolierter Klon mit der Arbeitskopie auf `c30c8b6`; am Ende der Prüfung keine Abweichung zu den Quelldateien im Projekt | Windows 11, .NET SDK 11.0.101, Playwright-Chromium ohne Oberfläche | Debug-Build; weitere Prozesse liefen gleichzeitig auf der Maschine | Keine | Von den Tests erzeugte Datenbanken und Archive | Entwicklerkonto; Testbenutzer mit und ohne Admin-Rolle | Debug statt Release | Laut Umgebungsbeschreibung der Entwicklungsmaschine, r2, geprüft 2026-12-28 |
| S2 | Zweiter Klon, Arbeitskopie als Ausgangs-Commit | Python 3.13, Git, .NET SDK wie S1 | `core.hooksPath=.githooks`, vollständiger `pre-commit` | Keine | Änderungen an vorhandenen Komponenten | Entwicklerkonto | Kein Commit im Projekt, kein Push | Wie S1 |
| S3 | Wie S1, Hook-Skripte vorübergehend durch die Fassung aus `c30c8b6` bzw. die erprobte Korrektur ersetzt | Wie S1 | Nur `LocalizationHookScriptTests` | Keine | Wie S1 | Wie S1 | Wie S1 | Wie S1 |
| S4 | Alt-Anwendung aus `9cc7651` und aktuelle Arbeitskopie, beide als Release veröffentlicht | Wie S1, je ein eigener Prozess | Umgebung `Production`, eigene SQLite-Datenbank je Lauf | Keine | Über Oberfläche und API der Alt-Anwendung angelegt: drei Benutzer, ein Rezept, ein Gesamtexport | Ein Administrator, zwei Benutzer | Keine Produktivdaten, kein Reverse-Proxy | Wie S1, geprüft 2026-12-29 |
