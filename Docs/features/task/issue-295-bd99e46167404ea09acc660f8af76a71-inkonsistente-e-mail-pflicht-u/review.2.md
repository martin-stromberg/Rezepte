# Plan-Review

Geprüft: Arbeitskopie (nicht committet) auf Basis von Commit `c30c8b6` gegen `plan.md`, am 2026-12-28, Iteration 2. Die Nachweise beziehen sich auf die Snapshots S1 bis S3 (siehe „Nachweisumgebung“). Das Ergebnis der ersten Iteration steht in `review.1.md`.

## unbewiesen

- **Update einer realen Bestandsdatenbank** (Akzeptanzszenario 5): Die im Plan verlangte Abnahme mit einer Datenbank des Stands `9cc7651` steht aus. Belegt ist nur der Migrationstest mit künstlichen Daten.
- **Wiederherstellung eines realen Alt-Exports** (Akzeptanzszenario 6): steht aus. `LegacyExportArchive` ist ein von Hand gebautes Archiv mit wenigen Feldern, keine echte Exportdatei des Stands `9cc7651`.
- **Realer Hook-Lauf bei `git commit`** (Akzeptanzszenario 7): steht aus. Geprüft wurden die Skripte einzeln, nicht der vollständige `pre-commit`.

## kaputt

- **Hook übersieht Text hinter einem Razor-Ausdruck.** `<p>@count Rezepte gefunden</p>` wird nicht gemeldet.
- **Hook prüft `CalendarEventDialog.razor` und `Calendar.razor` nur teilweise.** Apostrophe in Kommentaren (`doesn't`, `user's`) lassen ihn das Ende des `@code`-Blocks falsch bestimmen. Neue feste Meldungen dahinter bleiben unbemerkt.
- **Hook blockiert korrekt lokalisierten Code**, zum Beispiel `@for (var i = 0; i < n; i++)` oder `$"{Localizer["SaveFailed"]} {body}"`.
- **`AGENTS.md`, Ausnahme A14, nennt weiterhin 8 Migrations-Designer, richtig sind 7.** Das stand schon in `review.1.md`.

## unbekannt

- Ob außerhalb des Repositorys API-Aufrufer das Feld `email` auswerten (unverändert aus dem Plan).
- Ob das fehlende `BackupRestorePageObject` eine bewusste Abweichung ist. Weder `plan.md` noch `changes.log` nennt sie.

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Die Anwendung selbst ist fertig: E-Mail-Entfernung, Migration, Lokalisierung und alle acht E2E-Szenarien sind umgesetzt, und beide Testprojekte laufen vollständig grün. Offen sind Fehler in `razor-l10n-check.py`, die Abnahme der Szenarien 5 bis 7, der PR und kleinere Punkte in Tests und Dokumentation. In der Aufgabenliste sind 95 von 109 Aufgaben erledigt, 14 offen.

Die Pflichtstufe bleibt Stufe 3 (nicht dienstförmig); der Umfang hat sich nicht geändert.

**Testlauf in S1:**

| Projekt | Gesamt | Bestanden | Fehlgeschlagen | Übersprungen |
|---|---|---|---|---|
| `Rezepte.Tests` | 1278 | 1276 | 0 | 2 (`PluginIntegrityVerifierTests`, Dateirechte) |
| `Rezepte.Tests.Browser` | 67 | 67 | 0 | 0 |

`dotnet format Rezepte.sln --verify-no-changes` endet mit Exit 0, `dotnet ef migrations has-pending-model-changes` meldet keine Abweichung.

**Commits:** Seit `c30c8b6` gibt es keinen neuen Commit, und nichts ist gestagt.

## Umgesetzte Planelemente

### E-Mail entfernt

Suche mit `git grep -i "e-?mail"` über alle versionierten Dateien außer `Docs/features`, `Docs/projects`, alten Migrationen, `RELEASE_NOTES.md`, `*.log`, `contract-baselines` und `wwwroot/lib`: Im Produktivcode bleibt nur der `security.txt`-Kontakt, den der Plan zulässt. Die übrigen Treffer sind Tests, die das Fehlen prüfen, und der Attributname `EmailAddress` im Hook.

- [x] `User` (Entity) — `Rezepte.Web/Entities/User.cs`
- [x] `RezepteDbContext` — Längenbegrenzung und Index entfernt, Block `Entity<User>` ab Zeile 125
- [x] `User` (Record), `UpdateProfileAsync`, `UpdateUserAsync` — `Rezepte.Web/Services/UserService.cs:21`, `:224`, `:276`
- [x] `UserService.UsernameTakenMessage` — `UserService.cs:129`
- [x] `BaseService.MatchUser` — `BaseService.cs:13`
- [x] `RegisterRequest`, `AuthResponse` — `Rezepte.Web/Dtos/AuthDtos.cs:12`, `:24`
- [x] `UserProfileDto`, `UpdateProfileRequest` — `Rezepte.Web/Dtos/UserDtos.cs:11`, `:21`
- [x] `CreateUserRequest`, `UpdateUserRequest` — `AdminUsersController.cs:98`, `:106`
- [x] `RegisterRequestForm`, `AuthController.Register`, `UsersController` — E-Mail wird weder gelesen noch ausgegeben
- [x] `ExportUserDto`, Export und Wiederherstellung — `ExportService.cs:269`, `:1390`
- [x] `UserProfileViewModel`, `UserAdminViewModel`, `Register.razor`, `UserProfile.razor`, `UserAdmin.razor` — Felder, Spalte und Suche ohne E-Mail

### Migration

- [x] `RemoveUserEmail` — `Rezepte.Web/Migrations/20261228174039_RemoveUserEmail.cs`. Die Klasse heißt jetzt in Migration und Designer `RemoveUserEmail`, die Id im Attribut ist unverändert. `Up` entfernt Index und Spalte, `Down` legt beide wieder an. Modell-Snapshot ist aktualisiert.

### Lokalisierung

- [x] Neue Schlüssel in `UiStrings.resx` — 394 Schlüssel, keiner doppelt, keiner ungenutzt; `EmailOptional` und `DevEnvironmentWarning` entfernt. Die im Plan mit Text genannten Schlüssel stimmen wörtlich überein, ausgenommen `UsernameCharactersInvalid` (siehe „Hinweise“).
- [x] Fünf statische Eigenschaften — `Rezepte.Web/Resources/UiStrings.cs`
- [x] `ProfileModel`, `PasswordModel` — Attribute mit Ressourcenverweis, `UserProfileViewModel.cs:223`, `:240`
- [x] Meldungen beider ViewModels, `UserProfile.razor`, `UserAdmin.razor`, `Register.razor`, `Error.razor`, Fehlerleiste in `MainLayout.razor:103`
- [x] `AuthController.TranslateRegistrationError` — `AuthController.cs:118`; JSON-Antworten bleiben englisch

### Git-Hook

- [x] `razor-l10n-check.py` — Vergleich mit `HEAD`, Umbenennungen, `l10n-ignore: <Grund>`, `--all`-Bericht mit Exit 0
- [x] Regel 3 (Validierungsattribute) — greift in ViewModels und in `@code`-Blöcken, `find_validation_attr_candidates`; Einschränkung durch den Apostroph-Fehler siehe unten
- [x] Aus `review.1.md` behoben und nachgestellt: `message = "…"`, `error = "…"`, `Fail(await … ?? "…")`, `InvokeAsync<bool>("confirm", "…")` und Text vor einem öffnenden Tag werden gemeldet
- [x] `translation-check.py` — `nameof(UiStrings.…)`, Umbenennungen, Vollprüfung bei gestagter `.resx`, Prüfbereich `Rezepte.Web/`
- [x] Drei `l10n-ignore`-Kennzeichnungen — `UserAdminViewModel.cs:229`, `:244`, `:249`

### Tests

- [x] Tests 1 bis 5 — `UserProfileTests`, `UserAdminTests`; das leere neue Passwort ist jetzt abgedeckt
- [x] Test 6 — `UiStringsTests`, vergleicht mit festen deutschen Texten
- [x] Tests 7 und 8 — `AuthControllerTests`
- [x] Test 9 — `RemoveUserEmailMigrationTests`; `CreatedAt` und `SecurityVersion` beider Benutzer sowie die leere Spalte nach `Down` werden geprüft
- [x] Test 10 — `ExportServiceRestoreTests`; Archiv mit zwei Benutzern und einem Rezept
- [x] Test 11 — `ExportServiceExportTests.ExportAllAsync_ShouldNotContainEmail`
- [x] Tests 13, 13a, 14, 14a, 17 und 18 — `LocalizationHookScriptTests`. Test 14a ist jetzt wirksam: Mit den alten Skripten schlägt er fehl. Die Regressionstests 17 und 18 bestehen auch mit den alten Skripten, sie bilden also das frühere Verhalten ab.
- [x] Überspringen ohne Python — nachgestellt: ohne Python im Suchpfad 43 übersprungen, 0 fehlgeschlagen
- [x] Tests 19 bis 21 — `ErrorPageTests`, `MainLayoutErrorBarTests`, `LegacyEmailFieldApiTests`
- [x] Angepasste Bestandstests — einschließlich `CookieApiCsrfProtectionTests`, das jetzt `username` sendet

### Browser-Tests

Alle genannten Klassen existieren, und ihre Schritte entsprechen dem Plan.

- [x] E2E 1 und 2 — `RegisterTests.cs:97`, `:135`
- [x] `UserAccountPageObject` — `Infrastructure/UserAccountPageObject.cs`
- [x] E2E 3 bis 7 — `UserAccountBrowserTests.cs:40`, `:70`, `:101`, `:138`, `:183`
- [x] `RestoreTestsAppFixture`, `RestoreTestCollection` — `Infrastructure/`
- [x] `LegacyExportArchive` — `Rezepte.Tests/TestHelpers/`, eingebunden in `Rezepte.Tests.Browser.csproj:45`
- [x] E2E 8 — `LegacyExportRestoreBrowserTests.cs:44`

### Werkzeuge und Dokumentation

- [x] `generate-screenshots.js` — `#register-email` entfernt
- [x] `register.png` und `demo.gif` — neu erzeugt und angesehen: Das Bild und das erste Einzelbild der Animation zeigen das Formular ohne E-Mail-Feld
- [x] `AGENTS.md`, A17; FR-010; `Docs/help/user-accounts.md`
- [x] `Docs/RELEASE_NOTES.md`, deutsch und englisch — mit Datenverlust, Sicherung, Downgrade, API und Resten in alten Sicherungen

## Offene Aufgaben

### Git-Hook

- [ ] **Regel 1, Text neben Razor-Ausdrücken** — teilweise umgesetzt. Der Plan verlangt, dass nur der Ausdruck ausgenommen und der übrige Text geprüft wird. `scan_razor_expression` zählt aber ein folgendes Wort zum Ausdruck.

  | Neue Zeile | Erwartet | Tatsächlich |
  |---|---|---|
  | `<p>@count Rezepte gefunden</p>` | Exit 1 | Exit 0 |
  | `@Localizer["Greeting"] Anmelden` | Exit 1 | Exit 0 |
  | `@GetCount() Treffer in Kochbüchern` | Exit 1 | Exit 0 |
  | `@(count) Rezepte gefunden`, `Gefunden: @count` | Exit 1 | Exit 1 |

- [ ] **Regel 1, falsche Meldungen** — teilweise umgesetzt. Razor-Ausdrücke sind laut Plan ausgenommen, und der Hook soll „im Zweifel durchlassen“. Folgende vollständig lokalisierte Blöcke enden mit Exit 1: `@for (var i = 0; i < n; i++)`, `@foreach (… .Cast<WeekDays>())`, `@if (count > 0 && count < 5)`. Das alte Skript ließ den `@for`-Fall durch.
- [ ] **Regel 2, Ende des `@code`-Blocks** — teilweise umgesetzt. `find_code_block_range` hält Apostrophe in Kommentaren für Zeichenliterale und verrechnet sich bei den Klammern:

  | Datei | `@code`-Block | Als `@code` geprüft |
  |---|---|---|
  | `CalendarEventDialog.razor` | Zeilen 265–771 | Zeilen 265–352 |
  | `Calendar.razor` | Zeilen 161–416 | Zeilen 161–362 |

  Neue feste Meldungen im übrigen Teil bleiben unbemerkt (in Kopien beider Dateien nachgestellt, Exit 0). In `CalendarEventDialog.razor` gilt der Rest als Markup, daher die unsinnigen Berichtszeilen 559 bis 561 (`= 5 && hour`). Eine Minimaldatei bestätigt die Ursache: Mit Apostrophen kommt keine Meldung, ohne sie wird derselbe Text gemeldet.
- [ ] **Regel 2, falsche Meldungen** — teilweise umgesetzt. Lokalisierte interpolierte Texte wie `statusMessage = $"{Localizer["SaveFailed"]} {body}"` werden gemeldet. Im Bestand betrifft das `PluginSettings.razor:395` und `ShareLinkSettings.razor:96`; dort blockiert der Hook erst, wenn eine solche Zeile neu hinzukommt.
- [ ] **Abgleich von `--all` mit der Erwartungstabelle** — weicht ab. In der Fußzeile von `MainLayout.razor` fehlt „Rezepte“, eine Folge des ersten Punkts. Die übrigen Dateien der Tabelle stimmen.

### Tests

- [ ] **`BackupRestorePageObject`** — fehlt als Klasse (Suche nach dem Namen in allen `*.cs`). Seine Funktion ist vorhanden: `UserAccountPageObject` enthält `OpenBackupPanelAsync`, `StartRestoreAsync` und `WaitForRestoreResultAsync`. Entweder auslagern oder als Abweichung festhalten.
- [ ] **Tests 12, 15 und 16** — teilweise: Der Plan verlangt Datei, Zeile und Text; die Tests prüfen nur Datei und Text. Die Skriptausgabe nennt die Zeile. `review.1.md` führte das nur als Hinweis.

### Dokumentation

- [ ] **`AGENTS.md`, A14** — falsche Zahl: 7 statt 8. Der Typname `Services.BackgroundJobs.BackgroundJob` steht in 7 Dateien `*.Designer.cs`. `20260706090000_AddBackgroundJobsTable.Designer.cs` enthält nur den Migrationsnamen, nicht den Typ.
- [ ] **`changes.log`** — unvollständig: wiederholt die falsche Begründung zu A14 und nennt 23 statt 43 Hook-Testfälle. Es fehlen `UserErrorMessages` mit der Korrektur von `ReadErrorAsync`, die Browser-Tests E2E 2 bis 8, `LegacyExportArchive` und die neuen Screenshots.
- [ ] **`Docs/help/git-hooks/troubleshooting.md:20`** — zitiert die Meldung „neuer nicht lokalisierter Text“. Das Skript gibt `new unlocalized text in …` aus.

### Abnahme

- [ ] Start mit einer Datenbank des Stands `9cc7651` (Akzeptanzszenario 5)
- [ ] Wiederherstellung eines Exports des Stands `9cc7651` (Akzeptanzszenario 6)
- [ ] Realer Hook-Lauf (Akzeptanzszenario 7)
- [ ] PR gegen `staging` (Umsetzungsschritt 10). Der Gesamtlauf beider Testprojekte ist in S1 grün und nach den Korrekturen zu wiederholen.

## Akzeptanzszenarien

| # | Szenario | Geforderter Nachweis | Bewertung |
|---|---|---|---|
| 1 | Registrieren und Profil speichern | E2E 1 und 3 | Belegt |
| 2 | Passwort ändern, mit Fehleingaben | E2E 4 und 5 | Belegt |
| 3 | Benutzer verwalten | E2E 6 und 7, `UserAdminViewModelTests` | Belegt |
| 4 | Abgelehnte Registrierung | E2E 2 | Belegt |
| 5 | Update einer Bestandsinstallation | Test 9 und reale Abnahme | Test 9 belegt, reale Abnahme offen |
| 6 | Alten Export wiederherstellen | Test 10, E2E 8 und reale Abnahme | Tests belegt, reale Abnahme offen |
| 7 | Neuer fester Text | Tests 12 bis 18 und realer Hook-Lauf | Tests grün, aber Regeln 1 und 2 fehlerhaft; realer Lauf offen |

## Korrektur von `ReadErrorAsync`

`plan.md` führt den Fehler als Fund außerhalb des Umfangs; die Korrektur ist also kein Planelement. Sie ist vorhanden und wirksam:

- `UserProfileViewModel.cs:194` und `UserAdminViewModel.cs:196` lesen die Antwort als `JsonElement` und übersetzen bekannte Servermeldungen.
- `Rezepte.Web/Services/UserErrorMessages.cs` enthält die Zuordnung an einer Stelle. `AuthController.TranslateRegistrationError` ruft sie auf und dupliziert nichts.
- Fünf Tests `…_ForKnownServerMessage` in `UserProfileViewModelTests` und `UserAdminViewModelTests` belegen Profil, Passwortwechsel, Anlegen und Speichern.

## Hinweise

- **Reihenfolge:** Zuerst den Hook korrigieren, dann `--all` erneut mit der Erwartungstabelle abgleichen. Je Fehler lohnt ein Testfall in `LocalizationHookScriptTests`, denn die 43 vorhandenen Fälle bemerken keinen davon.
- **A17, „rund 25 Razor-Dateien“:** Der Bericht nennt 30 Dateien. Vier davon enthalten nach Durchsicht nur Falschmeldungen (`SharedRecipePage`, `LatestRecipes`, `PluginSettings`, `ShareLinkSettings`). Die Angabe bleibt vertretbar.
- **E2E 8:** Dass das frühere Rezept fehlt, prüft der Test sofort nach dem Laden der Seite; das kann zutreffen, bevor die Treffer erscheinen. „Keine E-Mail sichtbar“ prüft er nur an den Tabellenköpfen.
- **`UsernameCharactersInvalid`:** Der Text weicht bewusst vom Plan ab und nennt jetzt Umlaute und „ß“ (Befund 6 in `review-usability.md`).
- **Über den Plan hinaus geändert:** Anmeldelink in `Settings.razor`, Hinweis `PasswordChangeSignOutHint`, Zurücksetzen alter Meldungen bei ungültigem Absenden, Prüfung der Passwortlänge in `UserAdminViewModel.CreateAsync`, neu erzeugte `home.png` und `recipe-detail.png`.
- **Vor dem Commit prüfen:** `scripts/screenshots/package-lock.json` und `.claude/.locks/dotnet-build.lock/owner.txt` sind weder versioniert noch ignoriert. `git add -A` würde beide aufnehmen.

## Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | Relevante Konfiguration | Externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | Lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Isolierte Kopie der Arbeitskopie auf `c30c8b6`; danach keine Abweichung bei Quelldateien, Skripten und Dokumentation | Windows 11, .NET SDK 11.0.101, Playwright-Chromium ohne Oberfläche | Debug-Build, Browser-Tests gegen die veröffentlichte Debug-Ausgabe | Keine | Von den Tests erzeugte SQLite-Datenbanken und Archive | Entwicklerkonto; Testbenutzer mit und ohne Admin-Rolle | Debug statt Release, keine Bestandsdaten | Laut Umgebungsbeschreibung der Entwicklungsmaschine, r2, 2026-12-28 |
| S2 | Hook-Skripte der Arbeitskopie in einem Wegwerf-Git-Repository | Python 3.13.14, Git 2.53.0 | Aufruf der Skripte einzeln, ohne `pre-commit` | Keine | Künstliche Dateien und Kopien vorhandener Komponenten | Entwicklerkonto | Kein realer Commit im Projekt | Wie S1 |
| S3 | Wie S1, Hook-Skripte durch die Fassung aus `c30c8b6` ersetzt | Wie S1 und S2 | Nur `LocalizationHookScriptTests`: 23 von 43 schlagen erwartungsgemäß fehl | Keine | Wie S1 | Wie S1 | Wie S1 | Wie S1 |
