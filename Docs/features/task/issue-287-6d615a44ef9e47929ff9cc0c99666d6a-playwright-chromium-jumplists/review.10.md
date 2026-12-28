# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurde der gesamte Branch (`956353d..d6cb103`, 44 Commits) gegen `plan.md` und die sechs Scope-Erweiterungen in `requirement.md` (Iteration 10). Schwerpunkt waren die sechs Commits seit `bec85b3`.

1. **Gemeldete Korrekturen:** Alle sechs wirken in den angegebenen Fällen.
2. **Neu offen, mittel:** `f8d6485` nimmt beim Neuanlegen eine Validierung zurück, die `requirement.md` verlangt (Aufgabe 1).
3. **Neu offen, mittel, Entscheidung nötig:** Wer eine Serie beendet, löscht ohne Warnung alle übrigen Termine (Aufgabe 2).
4. **Weiter offen, niedrig:** das geleerte Datumsfeld aus dem letzten Review (Aufgabe 3).
5. **Jumplist-Kernanforderung (Issue #287):** unberührt und erfüllt. Hohe Befunde gibt es nicht.

Eigene Läufe mit einem Export von `d6cb103` außerhalb des Repositories (Release, Windows, deutsche Zeitzone und Kultur):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes | 1191 bestanden, 2 übersprungen, 0 fehlgeschlagen; kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 übersprungen, 0 fehlgeschlagen, einschließlich `ChromiumJumpListTests` |
| `CustomDestinations` vor und nach der Browser-Suite | identisch (69 Einträge; Name, Größe, Zeit und Hash) |
| 62 Kalendertests mit elf simulierten Tagesdaten, darunter sechs Monatsletzte | jeweils alle bestanden |
| Kalenderabläufe im echten Chromium gegen die veröffentlichte Anwendung | wie unten beschrieben |

Nicht wiederholt wurden das Screenshot-Skript und die Starts mit `PWDEBUG=1`; Skripte und Launcher sind seit den letzten Nachweisen unverändert.

## Offene Aufgaben

- [ ] **1. Wochentage ohne „Wöchentlich wiederholen“ ergeben beim Neuanlegen wieder stillschweigend einen Einzeltermin (mittel)**
  - Wer unter „Wöchentlich an“ einen Wochentag anhakt und den Schalter übersieht, bekommt ohne Meldung nur einen Termin.
  - Die fünfte Scope-Erweiterung nennt die fehlende Validierung „Wochentag ohne wöchentlich“ ausdrücklich als zu behebenden Fehler. `db70744` hatte sie ergänzt, `f8d6485` entfernt sie für alle Fälle statt nur für das Beenden einer Serie. Der angepasste Test schreibt das Verhalten für einen neuen Termin fest.
  - Fundstelle: `Rezepte.Web/Components/Shared/CalendarEventDialog.razor` Zeilen 442–450, Kontrollkästchen Zeilen 129–141; `Rezepte.Tests/Components/CalendarEventDialogTests.cs` Zeile 129.
  - Empfehlung: Wochentage ausblenden oder deaktivieren, solange der Schalter aus ist (so auch `review-usability.3.md`, Befund 3). Alternativ die Meldung nur dann unterdrücken, wenn der Termin beim Öffnen wöchentlich war (`wasWeeklyAtLoad`).

- [ ] **2. Beenden einer Serie entfernt alle übrigen Termine ohne Warnung (mittel, Entscheidung des Anwenders nötig)**
  - Nachgestellt, auch im echten Browser: Serie ab 27.12.2026, späteren Termin geöffnet, „Wöchentlich wiederholen“ abgewählt, gespeichert. Übrig bleibt nur der geöffnete Termin; auch alle früheren sind weg. Es erscheint keine Rückfrage.
  - Der Datenverlust ist derselbe wie beim Löschen und beim Verschieben des Beginns. Für beide hat der Anwender einen Warnhinweis verlangt. Dieser dritte Weg war bisher nicht Gegenstand einer Entscheidung.
  - Fundstelle: `CalendarEventDialog.razor` Zeile 456; die Bedingung `isWeeklyRecurrence` schließt den Fall aus.
  - Empfehlung: ebenfalls vor dem Speichern warnen, mit eigenem Text.

- [ ] **3. Geleertes Datumsfeld wird als 01.01.0001 gespeichert (niedrig, aus dem letzten Review)**
  - Bei einer Serie erscheint jetzt der Warnhinweis zur Datumsänderung. Er passt hier nicht: Nach dem Bestätigen beginnt die Serie im Jahr 1, und in der Vergangenheit entstehen neue Termine (521 in den zehn Jahren vor dem alten Beginn).
  - Bei Einzelterminen und beim Beenden einer Serie wird weiterhin ohne Meldung gespeichert, und der Termin verschwindet aus dem Kalender.
  - Fundstelle: `CalendarEventDialog.razor` Zeilen 433–450 (Prüfung fehlt). Vorbestehend.

## Antworten auf die Prüffragen

### Verschiebt noch ein Weg den Serienbeginn ungewollt?

**Ohne Warnung: keiner, solange der Termin eine Serie bleibt.** Offen ist nur das Beenden der Serie (Aufgabe 2).

| Fall | Ergebnis |
|---|---|
| Datum unverändert, weiterhin wöchentlich | Serienbeginn bleibt, keine Rückfrage |
| Datum geändert, abgelehnt | nichts gespeichert, Dialog und Eingabe bleiben |
| Datum geändert, bestätigt | neuer Beginn, wie angekündigt |
| Datum geändert und wieder zurückgestellt | Serienbeginn bleibt, keine Rückfrage |
| Datum geändert, Schalter aus- und wieder eingeschaltet | Rückfrage erscheint |
| Datum geleert | Rückfrage mit unpassendem Text (Aufgabe 3) |
| Wöchentlich abgeschaltet, Datum unverändert oder geändert | alle übrigen Termine weg, keine Rückfrage (Aufgabe 2) |
| `GET api/calendar/{id}` scheitert | Meldung, der Dialog bleibt zu |
| Zwei schnelle Klicks auf „Bearbeiten“ | die erste Antwort wird verworfen, Eingaben im zweiten Dialog bleiben erhalten |

### Ist die Confirm-Bedingung vollständig?

**Für die Datumsänderung ja.** Neue Termine lösen nie eine Rückfrage aus, auch nicht aus der Rezeptseite. Das gilt ebenso, wenn ein Einzeltermin mit geändertem Datum zur Serie wird. Eine unnötige Rückfrage gibt es nur, wenn jemand bei einem späteren Termin genau den bestehenden Serienbeginn einträgt; gespeichert wird dann nichts Falsches.

### Gibt es noch hohe oder mittlere Befunde?

**Keine hohen, zwei mittlere:** Aufgaben 1 und 2.

## Stand der sechs gemeldeten Korrekturen

| Punkt | Stand |
|---|---|
| Warnhinweis vor dem Verschieben des Serienbeginns | **Behoben** (`f427cd6`) — `CalendarEventDialog.razor` Zeilen 456–473 |
| Serie beenden trotz angehakter Wochentage | **Behoben** (`f8d6485`) — Zeilen 442–444; mit Nebenwirkung (Aufgabe 1) und ohne Warnung (Aufgabe 2) |
| Position und Lebensdauer der Fehlermeldung | **Behoben** (`99a38a7`) — `Calendar.razor` Zeilen 39 und 202, `Calendar.razor.css` Zeilen 9–13; im echten Browser bis zum Monatsende gescrollt: Meldung sichtbar, nach Monatswechsel weg |
| Monatsendabhängiger Test | **Behoben** (`66de7e5`) — `CalendarEditOccurrenceSelectionTests.cs` Zeile 258 |
| Test für den Erhalt des Serienbeginns | **Behoben** (`d6cb103`) — ebenda, Zeile 177; schlägt ohne die Korrektur fehl (selbst geprüft) |
| Verspätete Antworten überschreiben Eingaben oder Vorschau | **Behoben** (`6349c50`) — `CalendarEventDialog.razor` Zeilen 339–348 und 381–387 |

## Prüfung der Scope-Erweiterungen

| Erweiterung | Umsetzung |
|---|---|
| (1) Testfehler T1 und T2 | **Umgesetzt** |
| (2) Demo-Termine im laufenden Monat | **Umgesetzt** — `DemoDataSeeder.cs` ab Zeile 241 |
| (3) Rohtext `:t` | **Umgesetzt** — `Calendar.razor` Zeilen 111 und 128 |
| (4) Doppelte `ToLocalTime()`-Umrechnung | **Umgesetzt** — kein Aufruf in `Calendar.razor`, `ScheduledRecipes.razor` und `CalendarEventDialog.razor`; Monatsgrenzen in `Calendar.razor` Zeilen 210–211 |
| (5) Termindialog, Serien und `ScheduledRecipes.razor` | **Teilweise** — Aufgaben 1 bis 3; alles Übrige ist umgesetzt |
| (5) Warnhinweis vor dem Löschen einer Serie | **Umgesetzt** — `Calendar.razor` Zeilen 364–388; Einzellöschung in Issue #291 (offen) |
| (6) „Heute“ in Ortszeit | **Umgesetzt** — `Calendar.razor` Zeilen 180 und 182, `ScheduledRecipes.razor` Zeilen 104 und 221, `CalendarEventDialog.razor` Zeile 726, `CalendarController.cs` Zeilen 38–39, `RecipePage.razor` Zeile 292 |

## Testabdeckung der neuen Änderungen

Geprüft durch einzeln eingebaute Fehler in einer Kopie außerhalb des Repositories; ausgeführt wurden jeweils die 62 Kalendertests:

| Eingebauter Fehler | Erkannt? |
|---|---|
| `Calendar.razor` übergibt das angezeigte Datum als Serienbeginn | ja |
| Abgelehnte Rückfrage wird ignoriert | ja |
| Rückfrage erscheint nie | ja |
| Rückfrage erscheint auch bei unverändertem Datum | ja |
| Dialog setzt Eingaben beim erneuten Rendern zurück | ja |
| Verspätete Rezept-Vorschau wird übernommen | ja |
| Verspätete Bearbeiten-Antwort wird übernommen | ja |
| Fehlermeldung bleibt nach Monatswechsel stehen | ja |
| Wochentage werden bei abgeschaltetem Schalter gesendet | ja |
| `wasWeeklyAtLoad` fehlt in der Bedingung | **nein** |
| „Termin erstellen“ verwirft eine laufende Abfrage nicht | **nein** |
| Text `ConfirmMoveSeriesStart` oder `EditEventLoadFailed` fehlt in `UiStrings.resx` | **nein** |
| „Heute“ in `Calendar.razor` wieder über UTC | **nein** |

Die Prüfung auf `EditingId != null` lässt sich ohne Wirkung entfernen, weil `wasWeeklyAtLoad` neue Termine bereits ausschließt.

## Umgesetzte Planelemente

### Launch-Standard

Seit `bec85b3` ist nichts in `Rezepte.Tests.Browser`, `scripts`, `Rezepte.Tests/Deployment`, `Rezepte.Tests/TestHelpers`, `.github`, `Docs/testing.md` oder den Projektdateien geändert.

- [x] `ChromiumLauncher` (statische Klasse, `internal`) — `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs` Zeile 27; `Args` mit `--test-type` Zeile 33
- [x] Methoden `LaunchAsync` und `LaunchPersistentContextAsync` — ebenda, Zeilen 40 und 59
- [x] `PlaywrightBrowserFixture.InitializeAsync` nutzt den Launcher — `PlaywrightBrowserFixture.cs` Zeile 38
- [x] `chromium-launcher.js` mit `launchChromium` — `scripts/screenshots/chromium-launcher.js`
- [x] `generate-screenshots.js` umgestellt — Zeilen 2 und 112

### Guard- und Regressionstests

- [x] `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` — `Rezepte.Tests.Browser/ChromiumJumpListTests.cs` Zeile 32
- [x] Hilfsmethode für den Bestandsvergleich — `CaptureCustomDestinations` ebenda, Zeile 133
- [x] `ChromiumLaunchScanner` mit den Regeln R1 bis R3 und R5 — `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs` Zeilen 62, 100 und 123
- [x] `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` — `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs` Zeile 53
- [x] `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` (R4) — Zeile 85
- [x] `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` — Zeile 158
- [x] `FindViolations_UnprotectedLaunch_IsReported` — Zeilen 192 und 235
- [x] `FindViolations_CentralLauncherUsage_IsNotReported` — Zeilen 253 und 267

### Testfehler T1 und T2

- [x] `PluginManager` mit optionalem `applicationDirectory` — `PluginManager.cs` Zeilen 33, 40 und 413
- [x] Tests aus H2 und H5 auf eigene Verzeichnisse umgestellt — `PluginManagerTests.cs`; Health-Tests bestehen
- [x] Erweiterungspunkt `PrepareApplicationDirectory` — `RezepteAppFixture.cs` Zeile 502, überschrieben in `PluginWorkspaceAppFixture.cs` Zeile 66
- [x] `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` und `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` — `PluginWorkspaceBrowserTests.cs` Zeilen 49 und 116
- [x] Analyseergebnisse zu T1 und T2 — `plan.md` Zeilen 95 und 131

### Abnahme, Dokumentation und Ausschlüsse

- [x] Browser-Suite mit Bestandsvergleich — eigener Lauf; Screenshot-Skript zuletzt in `review.3.md`, `PWDEBUG=1` je Stack in `review.4.md`
- [x] `Docs/testing.md`, `Docs/screenshot-generation.md` und `Docs/help/os-interface-tests.md` — unverändert seit dem letzten Review
- [x] Scope-Erweiterungen und die geänderte `PUT`-Schnittstelle in `plan.md` ergänzt — Zeilen 392 und 394–402
- [x] Ausschlüsse 1, 2, 3, 6 und 7 eingehalten — `.github`, `package.json` und die Fixtures aus Ausschluss 7 sind im Diff unverändert

## Hinweise

- **Einmaliger, ungeklärter Testfehler:** `Delete_OfRecurringOccurrence_WhenDeclined_ShouldKeepTheSeries` lief bei einer Gegenprobe, die ihn nicht betrifft, in ein Zeitlimit. In 13 weiteren Läufen, sechs davon unter Volllast, trat das nicht wieder auf. Möglicher Grund, nicht belegt: `CalendarDeleteConfirmationTests.cs` wartet in den Zeilen 60, 90 und 110 nur mit dem Standardlimit von einer Sekunde auf die echte API, vergleichbare Tests mit zehn Sekunden.
- **Monatswechsel während des Ladens (niedrig):** Trifft die Antwort zu „Bearbeiten“ erst nach einem Monatswechsel ein, öffnet sich der Dialog oder erscheint die Fehlermeldung trotzdem (nachgestellt). `PrevMonth` und `NextMonth` erhöhen `editRequestVersion` nicht (`Calendar.razor` Zeilen 266–276).
- **Fehlgeschlagene Rückfrage (niedrig):** Kann der Browser die Rückfrage nicht anzeigen, wird richtigerweise nicht gespeichert, aber der Nutzer erfährt nichts davon (`CalendarEventDialog.razor` Zeilen 467–472).
- **Beenden einer Serie ohne eigenen Test:** Kein Test beendet eine Serie mit noch angehakten Wochentagen. Bei der Behebung von Aufgabe 1 sollte er ergänzt werden.
- **Entscheidung nicht festgehalten:** Der vom Anwender gewünschte Warnhinweis bei Datumsänderung steht weder in `requirement.md` noch in `plan.md`.
- **`requirement.md` nicht eingecheckt:** Die Erweiterungen drei bis sechs stehen nur in der Arbeitskopie. Der eingecheckte `plan.md` verweist bereits darauf.
- **Release Notes und PR-Angaben:** Die geänderte `PUT`-Schnittstelle fehlt noch in `Docs/RELEASE_NOTES.md`. `plan.md` Zeilen 384–392 nennen weder die übrigen Scope-Erweiterungen noch Issue #291.
- **Veraltete Aussagen in `plan.md`:** Zeile 402 nennt vier statt fünf UTC-Stellen (`RecipePage.razor` fehlt). Dazu kommen Zeile 435 („ändert keinen Benutzerfluss“) sowie Zeilen 326 und 377 (Screenshots zurücksetzen; `calendar.png` wurde bewusst neu eingecheckt).
- **Bekannte Lücken:** Die Aufgaben 1, 2, 4, 24 und 44 der Tabelle bleiben offen. Ihre Bewertung als vertretbar steht unverändert in `review.6.md`.
