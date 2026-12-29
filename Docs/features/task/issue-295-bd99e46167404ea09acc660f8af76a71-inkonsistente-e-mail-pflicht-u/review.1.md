# Plan-Review

Geprüft: Arbeitskopie (nicht committet) auf Basis von Commit `06adf46` gegen `plan.md`, am 2026-12-28, Iteration 1. Alle Nachweise beziehen sich auf Snapshot S1 oder S2 (siehe „Nachweisumgebung“).

## unbewiesen

- **Bedienung in der echten Oberfläche:** Sieben der acht Pflicht-E2E-Szenarien (2 bis 8) existieren nicht. Damit ist nicht belegt, dass Profil, Passwortwechsel, Validierung, Benutzerverwaltung, Fehlermeldung der Registrierung und Alt-Export-Wiederherstellung in der veröffentlichten Anwendung funktionieren. Die vorhandenen Komponenten- und API-Tests ersetzen diesen Nachweis nicht.
- **E2E 1 (Registrierung):** Der Test ist angepasst und kompiliert, wurde in diesem Review aber nicht ausgeführt.
- **Update einer realen Bestandsdatenbank und Wiederherstellung eines realen Alt-Exports** (Akzeptanzszenarien 5 und 6): Die im Plan verlangte Abnahme mit Daten des Stands `9cc7651` steht aus.
- **Realer Hook-Lauf bei `git commit`** (Akzeptanzszenario 7): steht aus. Geprüft wurden nur die Skripte einzeln.
- **Gesamtlauf beider Testprojekte:** steht aus. Ausgeführt wurden 129 ausgewählte Tests aus `Rezepte.Tests`.

## kaputt

- **Hook übersieht den häufigsten Fall.** `razor-l10n-check.py` meldet `message = "…"` und `error = "…"` nicht, weil der reguläre Ausdruck vor dem Namensende mindestens ein weiteres Zeichen verlangt. Ebenfalls nicht gemeldet werden `Fail(… ?? "…")` und `InvokeAsync<bool>("confirm", "…")`.
- **`AGENTS.md`, Ausnahme A14, nennt eine falsche Zahl:** Es sind 7 Migrations-Designer, nicht 8. Der Plan war richtig.
- **Die Dokumentation beschreibt `translation-check.py` falsch** (Details unter „Offene Aufgaben“).
- **Der Test zu 14a prüft nichts:** Er bleibt auch mit dem alten Skript grün.

## unbekannt

- Ob der Implementierer die Tests 1 bis 3 vor dem Fix ausgeführt hat. Der Fehlschlag wurde in diesem Review nachgeholt (siehe „Selbst gemeldete Abweichungen“, Punkt 1).
- Ob außerhalb des Repositorys API-Aufrufer das Feld `email` auswerten (unverändert aus dem Plan).

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Der Produktivcode zur E-Mail-Entfernung, die Migration und die Lokalisierung sind vollständig umgesetzt. Offen sind vor allem die Browser-Tests, Lücken in den Hook-Regeln, mehrere unvollständige Tests und Fehler in der Dokumentation.

Die Pflichtstufe bleibt Stufe 3 (nicht dienstförmig); der Umfang hat sich nicht geändert.

## Umgesetzte Planelemente

### E-Mail entfernt

Suche mit `git grep -i "e-?mail"` über alle versionierten Dateien außer `Docs/features`, `Docs/projects`, alten Migrationen, `*.log` und `wwwroot/lib`: Im Produktivcode bleibt nur der `security.txt`-Kontakt, den der Plan ausdrücklich zulässt.

- [x] `User` (Entity) — `Email` entfernt, `Rezepte.Web/Entities/User.cs`
- [x] `RezepteDbContext` — Längenbegrenzung und Index entfernt, Block `Entity<User>` ab Zeile 125
- [x] `User` (Record), `IUserService`, `UserService` — Feld, Parameter und Prüfungen entfernt, `Rezepte.Web/Services/UserService.cs`
- [x] `UserService.UsernameTakenMessage` — öffentliche Konstante, `UserService.cs:129`
- [x] `BaseService.MatchUser` — angepasst, `BaseService.cs:13`
- [x] `RegisterRequest`, `AuthResponse` — `Rezepte.Web/Dtos/AuthDtos.cs`
- [x] `UserProfileDto`, `UpdateProfileRequest` — `Rezepte.Web/Dtos/UserDtos.cs`
- [x] `CreateUserRequest`, `UpdateUserRequest` — `AdminUsersController.cs:98` und `:106`; Prüfungen und Antworten ohne E-Mail
- [x] `RegisterRequestForm`, `AuthController.Register` — `AuthController.cs:117`; E-Mail wird nicht mehr gelesen
- [x] `UsersController` — `GetMe` und `UpdateMe` ohne E-Mail
- [x] `ExportUserDto`, Export und Wiederherstellung — `ExportService.cs:269`, `:643`, `:1390`
- [x] `UserProfileViewModel`, `UserAdminViewModel` — Modelle, Nutzdaten und Suche (`Filtered`) ohne E-Mail
- [x] `Register.razor`, `UserProfile.razor`, `UserAdmin.razor` — Feld bzw. Spalte entfernt

### Migration

- [x] `RemoveUserEmail` — `Rezepte.Web/Migrations/20261228174039_RemoveUserEmail.cs`: `Up` entfernt erst `IX_Users_Email`, dann `Users.Email`; `Down` legt die Spalte (nicht null, Standard `""`) und den Index wieder an. Designer und Modell-Snapshot sind vorhanden. Abweichung beim Klassennamen: siehe „Hinweise“.
- [x] SQL gesichtet (in diesem Review per `dotnet ef migrations script` erzeugt) — Tabellenneubau über `ef_temp_Users`; `Id`, `CreatedAt`, `IsAdmin`, `PasswordHash`, `SecurityVersion` und `Username` werden kopiert, `IsAdmin` behält `DEFAULT 0`, `IX_Users_Username` wird eindeutig neu angelegt.

### Lokalisierung

- [x] 39 neue Schlüssel in `UiStrings.resx` — alle im Plan genannten vorhanden und in `Rezepte.Web` verwendet (jeder Schlüssel einzeln gesucht); `EmailOptional` entfernt, keine doppelten Schlüssel
- [x] Fünf statische Eigenschaften mit `ResourceManager` — `Rezepte.Web/Resources/UiStrings.cs`
- [x] `ProfileModel`, `PasswordModel` — Attribute mit Ressourcenverweis, `UserProfileViewModel.cs:226` bis `:251`
- [x] Alle Meldungen beider ViewModels über `IStringLocalizer<UiStrings>`
- [x] `UserProfile.razor`, `UserAdmin.razor`, `Register.razor`, `Error.razor` vollständig, Fehlerleiste in `MainLayout.razor`
- [x] `AuthController.TranslateRegistrationError` — `AuthController.cs:119`; JSON-Antworten bleiben englisch

### Git-Hook

- [x] `razor-l10n-check.py` — Vergleich der gestagten Fassung mit `HEAD`, Umbenennungen (`staged_entries`, `-M`, `ACMR`, `-z`), `l10n-ignore` nur mit Doppelpunkt und Grund, Bericht mit `--all`
- [x] `translation-check.py` — `nameof(UiStrings.…)`, Umbenennungen, Vollprüfung bei hinzugefügter, geänderter, gelöschter oder umbenannter `.resx`, Prüfbereich `Rezepte.Web/`
- [x] Drei `l10n-ignore`-Kennzeichnungen — `UserAdminViewModel.cs:225`, `:240`, `:245`
- [x] `--all`-Läufe — beide Skripte enden mit Exit 0. Von den bearbeiteten Dateien erscheint nur `MainLayout.razor`, mit genau den Texten der Erwartungstabelle.

### Tests

Gezielter Lauf in S1: 129 bestanden, 0 fehlgeschlagen, 0 übersprungen. Er umfasste die neuen und angepassten Testklassen aus `Rezepte.Tests` außer `HealthEndpointTests` und `DemoDataSeedingJobHandlerTests`.

- [x] Tests 1 bis 3 und 5 — `UserProfileTests`, `UserAdminTests`
- [x] Test 6 — `UiStringsTests` (Einschränkung unter „Hinweise“)
- [x] Tests 7 und 8 — `AuthControllerTests`
- [x] Test 11 — `ExportServiceExportTests.ExportAllAsync_ShouldNotContainEmail`
- [x] Tests 12, 13, 13a, 14, 15, 16 und 18 — `LocalizationHookScriptTests`
- [x] Tests 19 und 20 — `ErrorPageTests`, `MainLayoutErrorBarTests`
- [x] Test 21 — `LegacyEmailFieldApiTests`
- [x] Angepasste Bestandstests: `UserProfileViewModelTests`, `UserAdminViewModelTests`, `UserServiceTests`, `SessionInvalidationTests`, `AuthControllerTests`, `DemoDataSeedingJobHandlerTests`, `HealthEndpointTests`, `ExportServiceRestoreTests`, `ExportServiceSystemBackupTests`
- [x] E2E 1 — `RegisterTests`, einschließlich Prüfung, dass `#register-email` fehlt (Zeile 109); `RegisterPage`, `RezepteAppFixture` und `BrowserPageObjectBase` ohne E-Mail; das Projekt kompiliert

### Werkzeuge und Dokumentation

- [x] `generate-screenshots.js` — `#register-email` entfernt
- [x] `AGENTS.md`, A17 — beide ViewModels gestrichen, „rund 25 Razor-Dateien“ stimmt mit den 25 Dateien im `--all`-Bericht überein, Stichtag unverändert
- [x] FR-010 in `Docs/Anforderungskatalog.md`
- [x] Update-Hinweise in `Docs/RELEASE_NOTES.md`, deutsch und englisch (Datenverlust, Sicherung, kein Downgrade, API)

## Offene Aufgaben

### Browser-Tests (Umsetzungsschritt 8)

Suchraum: alle Dateien in `Rezepte.Tests.Browser/`, gesucht nach den Klassennamen, Testnamen und deutschen Meldungen des Plans.

- [ ] E2E 2 `Register_WithReservedUsername_ShowsGermanError` — fehlt vollständig. **Der Abschlussbericht führt Szenario 2 als vorhanden; das trifft nicht zu.** `RegisterTests` enthält nur die zwei angepassten Bestandstests. Auch kein anderer Test rendert `Register.razor` mit `?error=…`; `AuthControllerTests` prüft nur die Weiterleitungsadresse.
- [ ] `UserAccountPageObject` — fehlt vollständig
- [ ] `UserAccountBrowserTests` mit E2E 3 bis 7 (`SaveProfile_ShowsGermanSuccessAndPersists`, `ChangePassword_ShowsGermanSuccess`, `ProfileForms_WithInvalidInput_ShowGermanValidation`, `AdminCreatesAndDeletesUser_WithoutEmail`, `AdminChangesUserRole_ShowsGermanSuccessAndPersists`) — fehlt vollständig
- [ ] `RestoreTestsAppFixture`, `RestoreTestCollection`, `BackupRestorePageObject` — fehlen vollständig
- [ ] `LegacyExportRestoreBrowserTests` mit E2E 8 — fehlt vollständig
- [ ] `LegacyExportArchive` in `Rezepte.Tests/TestHelpers/` und Einbindung in `Rezepte.Tests.Browser.csproj` — fehlt; ersetzt durch die private Methode `CreateRestoreZipFromRawJson` in `ExportServiceRestoreTests.cs`. E2E 8 kann sie so nicht nutzen.
- [ ] `Docs/screenshots/register.png` und `demo.gif` — nicht neu erzeugt. `register.png` zeigt weiterhin „E-Mail (optional)“; `demo.gif` ist in `README.md` eingebunden.

### Git-Hook

- [ ] Regel 2 in `razor-l10n-check.py` — teilweise umgesetzt. In einem Wegwerf-Repository nachgestellt:

  | Neuer Text | Erwartet laut Plan | Tatsächlich |
  |---|---|---|
  | `message = "…"`, `error = "…"` in `@code` | Exit 1 (Name endet auf `message`/`error`) | Exit 0 |
  | `Fail(await ReadErrorAsync(res) ?? "…")` im ViewModel | Exit 1 („Fallbacks nach `??` zählen mit“) | Exit 0 |
  | `JS.InvokeAsync<bool>("confirm", "…")` | Exit 1 (Argument von `confirm`) | Exit 0 |
  | `statusMessage = "…"`, `Fail("…")` | Exit 1 | Exit 1 |

  Ursache: `MESSAGE_ASSIGN_RE` (Zeile 65) und `MESSAGE_CALL_RE` (Zeile 64). Das betrifft auch den `--all`-Bericht: Nach grober Auszählung fehlen dort rund 49 einfache Zuweisungen, z. B. `CookbookDetails.razor:74` und `:82`. Die Tests verwenden nur `loadError` und `statusMessage` und bemerken das nicht.
- [ ] Regel 1 in `razor-l10n-check.py` — teilweise umgesetzt: Text vor einem öffnenden Tag wird nicht erkannt (`TEXT_NODE_RE` verlangt direkt danach `</`). Der gerade behobene Text „An unhandled error has occurred.“ vor `<a …>` würde deshalb erneut durchgelassen. Unter „Bekannte Grenzen“ steht das nicht.
- [ ] Regel 3 in `razor-l10n-check.py` — teilweise umgesetzt: gilt nur für `ViewModels/*.cs`. Ein `[Required]` in einem Formularmodell im `@code`-Block bleibt unbemerkt. Heute gibt es dort keine solchen Attribute; `ablauf-technisch.md` beschreibt die Regel aber auch für `.razor`.

### Unit- und Integrationstests

- [ ] Test 4 `Submit_ShouldShowLocalizedValidationMessages` — teilweise: Das leere neue Passwort (`NewPasswordRequired`) wird nicht geprüft, weil der Test dort `short` einträgt.
- [ ] Test 9 `Migration_ShouldRemoveEmailAndKeepUserData` — teilweise: `CreatedAt` beider Benutzer und `SecurityVersion` des Benutzers ohne E-Mail werden nicht geprüft, der Plan verlangt „alle übrigen Werte“.
- [ ] Test 9 `Migration_Down_ShouldRestoreEmptyColumn` — teilweise: Der Test legt keinen Benutzer an und prüft nur, dass Spalte und Index existieren, nicht dass die Spalte leer ist.
- [ ] Test 10 `RestoreFromZipAsync_ShouldIgnoreEmail_WhenArchiveIsFromOlderVersion` — teilweise: Das Archiv enthält `"recipes": []` und nur einen Benutzer. Die Wiederherstellung von Rezepten aus einem Alt-Export ist damit nicht belegt.
- [ ] Test 14a `TranslationHook_ShouldNotReportMissingKey_InRezepteTestsFile` — wirkungslos: Die Fixture enthält `Localizer[\"NotARealKey\"]` mit Backslash, und darauf passt kein Suchmuster. Das alte Skript liefert mit dieser Fixture ebenfalls Exit 0. Mit `Localizer["NotARealKey"]` liefert das alte Skript Exit 1 und das neue Exit 0; die Funktion selbst ist also richtig.
- [ ] Test 17 `RazorHook_Regression_ShouldStillEnforceOriginalRules` — teilweise: `placeholder` und `aria-label` fehlen, ebenso der Fall „unveränderter Text in einer gestagten Datei“ und die Gegenfälle mit Exit 0.
- [ ] `LocalizationHookScriptTests` ohne Python überspringen — fehlt: Es gibt keinen Skip, der Test würde beim Prozessstart scheitern.
- [ ] `CookieApiCsrfProtectionTests` — nicht angepasst: Zeile 53 sendet weiterhin `email` statt `username`.

### Dokumentation

- [ ] `AGENTS.md`, A14 — falsche Zahl: 7 statt 8. Gezählt wurden offenbar 7 Designer plus Modell-Snapshot. In `HEAD` sind es 6 Designer, die bisherige Angabe war also richtig. Dieselbe falsche Begründung steht in `changes.log`.
- [ ] `Docs/help/user-accounts.md` — nicht geändert, obwohl der Plan die Anpassung vorsieht. Inhaltlich ist kein E-Mail-Bezug enthalten, und die zugesagte deutsche Meldung trifft für die Registrierung jetzt zu. Für Profil und Benutzerverwaltung erscheint weiterhin nur die allgemeine Meldung.
- [ ] Hook-Beschreibung — sachlich falsch:
  - `beschreibung.md` und `Docs/testing.md` sagen, beide Skripte verglichen die gestagte Fassung mit `HEAD`. `translation-check.py` liest die Arbeitskopie und vergleicht nicht.
  - `ablauf-technisch.md`, `beschreibung.md`, `Docs/testing.md`, `Docs/RELEASE_NOTES.md` und `changes.log` nennen `--all` bei beiden Skripten nicht blockierend. `translation-check.py --all` endet bei fehlenden Schlüsseln mit Exit 1.
  - `Docs/RELEASE_NOTES.md` und `changes.log` versprechen, dass ungenutzte Schlüssel erkannt werden. Das tut kein Skript: `DevEnvironmentWarning` ist ungenutzt, und die Prüfung meldet „OK“.

### Abnahme

- [ ] Start mit einer Datenbank des Stands `9cc7651` (Akzeptanzszenario 5)
- [ ] Wiederherstellung eines Exports des Stands `9cc7651` (Akzeptanzszenario 6)
- [ ] Realer Hook-Lauf (Akzeptanzszenario 7)
- [ ] Gesamtlauf beider Testprojekte und PR gegen `staging` (Umsetzungsschritt 10, beim Orchestrator)

## Akzeptanzszenarien

| # | Szenario | Geforderter Nachweis | Vorhanden | Bewertung |
|---|---|---|---|---|
| 1 | Registrieren und Profil speichern | E2E 1 und 3 | E2E 1; für das Profil nur `UserProfileTests` | **Echte Lücke:** E2E 3 fehlt |
| 2 | Passwort ändern, mit Fehleingaben | E2E 4 und 5 | Nur `UserProfileTests` und `UserServiceTests` | **Echte Lücke:** E2E 4 und 5 fehlen |
| 3 | Benutzer verwalten | E2E 6, E2E 7, `UserAdminViewModelTests` | `UserAdminViewModelTests`, `LegacyEmailFieldApiTests` | **Echte Lücke:** E2E 6 und 7 fehlen |
| 4 | Abgelehnte Registrierung | E2E 2 | Nur `AuthControllerTests` | **Echte Lücke:** Die Anzeige auf der Seite prüft kein Test |
| 5 | Update einer Bestandsinstallation | Test 9 und reale Abnahme | Test 9 mit kleinen Lücken | Abnahme offen |
| 6 | Alten Export wiederherstellen | Test 10, E2E 8 und reale Abnahme | Test 10 ohne Rezepte | **Echte Lücke:** E2E 8 fehlt, Rezepte ungeprüft |
| 7 | Neuer fester Text | Tests 12 bis 18, realer Hook-Lauf | Tests 12 bis 18 mit Lücken bei 14a und 17 | Hook-Regeln lückenhaft, realer Lauf offen |

## Selbst gemeldete Abweichungen

| # | Meldung | Ergebnis der Nachprüfung |
|---|---|---|
| 1 | „Test vor Fix“ nicht getrennt nachweisbar | Nachgeholt: `UserProfileTests` gegen den unveränderten Stand `06adf46` ausgeführt (S2), alle 5 Tests schlagen fehl. Test 1 scheitert, weil nur die GET- und keine PUT-Anfrage gesendet wird. Er reproduziert den Fehler also tatsächlich. |
| 2 | `LegacyExportArchive` nur als private Methode | Bestätigt; bleibt offen, weil E2E 8 die Klasse braucht |
| 3 | Hook nicht testgetrieben, Ergebnis deckungsgleich mit dem Plan | Die Deckungsgleichheit trifft nicht zu: Regeln 1 bis 3 sind unvollständig |
| 4 | A14 auf 8 „korrigiert“ | Falsch: richtig ist 7 |
| 5 | Schritt 8 größtenteils offen, E2E 1 und 2 vorhanden | Die Lücke ist größer: Auch E2E 2 fehlt |

**Commits:** Seit `06adf46` gibt es keinen neuen Commit, und nichts ist gestagt.

## Hinweise

- **Reihenfolge:** Zuerst `LegacyExportArchive` anlegen, da Test 10 und E2E 8 sie brauchen. Danach die Hook-Regeln korrigieren und anschließend `--all` erneut mit der Erwartungstabelle und der Dateizahl in A17 abgleichen, weil der Bericht dann länger wird.
- **Klassenname der Migration:** Die Klasse heißt `_20261228174039_RemoveUserEmail` statt `RemoveUserEmail`; keine andere Migration trägt einen solchen Präfix. Die Migrations-Id stimmt, die Funktion ist nicht betroffen. Eine Umbenennung ist vor der Auslieferung am einfachsten.
- **Ungenutzter Schlüssel:** `DevEnvironmentWarning` wird seit der Umstellung von `Error.razor` nicht mehr verwendet. Der Warnsatz „Die Entwicklungsumgebung sollte für bereitgestellte Anwendungen nicht aktiviert sein.“ erscheint dadurch nicht mehr auf der Fehlerseite.
- **`UiStringsTests`:** Fehlt ein Schlüssel, geben beide verglichenen Seiten den Schlüsselnamen zurück, und der Test bleibt grün. Ein Vergleich mit dem deutschen Text wäre belastbar.
- **Hook-Tests 12, 15 und 16:** Sie prüfen Datei und Text, aber nicht die Zeilennummer, die der Plan ebenfalls nennt.
- **Schlüssel in `TranslateRegistrationError`:** `translation-check.py` erkennt sie nicht, weil sie über eine Variable an den Localizer gehen. Ein gelöschter Schlüssel fiele nur in `AuthControllerTests` auf.

## Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | Relevante Konfiguration | Externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | Lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 | Arbeitskopie auf `06adf46`, nicht committet | Windows 11, .NET SDK 11.0.101, Python 3.13.14, Git 2.53.0 | Debug-Build, Standardwerte der Tests | Keine | Von den Tests erzeugte SQLite-Datenbanken; Wegwerf-Git-Repository für die Hook-Prüfungen | Entwicklerkonto; Testbenutzer mit und ohne Admin-Rolle | Keine veröffentlichte Anwendung, kein Browser, keine Bestandsdaten | Laut Umgebungsbeschreibung der Entwicklungsmaschine, r2, 2026-12-28 |
| S2 | Export von `06adf46` außerhalb des Repositorys, ergänzt um `UserProfileTests.cs` | Wie S1 | Wie S1 | Keine | Simulierte API-Antworten | Simulierter Benutzer | Wie S1 | Wie S1 |
