# Plan-Review

## Ergebnis

**Status:** Vollständig umgesetzt

Geprüft wurde der gesamte Branch (`956353d..916a841`, 45 Commits) gegen `plan.md` und die sechs Scope-Erweiterungen in `requirement.md` (Iteration 11). Schwerpunkt war Commit `916a841`.

1. **Verschwindende Termine:** Die neue Prüfung ist vollständig. Beim Speichern eines Serientermins verschwindet kein Vorkommen mehr ohne Rückfrage. Auch das Löschen einer Serie ist abgesichert.
2. **Scope-Erweiterungen:** Alle sechs sind umgesetzt. Die Aufgaben 1 und 2 des letzten Reviews sind erledigt.
3. **Jumplist-Kernanforderung (Issue #287):** unberührt und erfüllt.
4. **Außerhalb des Plans, Entscheidung des Anwenders nötig (mittel):** Rezept, Tageszeit und Portionen eines Serientermins gelten ohne Hinweis für die ganze Serie, auch rückwirkend (Punkt A unter „Hinweise“). Es verschwindet dabei kein Termin, aber der Inhalt früherer Termine wird überschrieben.
5. **Außerhalb des Plans, niedrig:** Ein geleertes Datumsfeld wird weiter als 01.01.0001 gespeichert (Punkt B).

Der Status bezieht sich auf Plan und Scope-Erweiterungen. Die Punkte A und B stehen in keinem der beiden Dokumente. Punkt B war im letzten Review noch als offene Aufgabe geführt; er ist nicht behoben.

Eigene Läufe mit einem Export von `916a841` außerhalb des Repositories (Release, Windows, deutsche Zeitzone und Kultur):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes | 1198 bestanden, 2 übersprungen, 0 fehlgeschlagen; kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 übersprungen, 0 fehlgeschlagen, einschließlich `ChromiumJumpListTests` |
| `CustomDestinations` vor und nach der Browser-Suite | identisch (69 Einträge; Name, Größe, Zeit und Hash) |
| 1280 Endzustände des Dialogs gegen die echte Terminberechnung | kein Fall mit veränderten Terminen ohne Rückfrage |
| Serienabläufe im echten Chromium gegen die veröffentlichte Anwendung | wie unten beschrieben |

Nicht wiederholt wurden das Screenshot-Skript und die Starts mit `PWDEBUG=1`; Skripte und Launcher sind seit den letzten Nachweisen unverändert.

## Offene Aufgaben

Keine statusrelevanten. Die Aufgaben 1, 2, 4, 24 und 44 der Tabelle bleiben auf „Offen“; `review.6.md` bewertet sie als vertretbar beziehungsweise als planmäßig letzten Schritt (PR). Die Aufgaben 72 und 79 entsprechen den Punkten B und A.

## Antworten auf die Prüffragen

### Ist die konsolidierte Prüfung vollständig?

**Ja.** `GetOccurrencesAsync` bestimmt die Tage einer Serie allein aus Beginn, Wiederholungsart und Wochentagen (`CalendarService.cs` Zeilen 173–216). Genau diese drei Werte vergleicht der Dialog mit dem geladenen Zustand (`CalendarEventDialog.razor` Zeilen 470–473).

Zur Probe wurde eine Serie (Dienstag und Freitag) aus einem späteren Vorkommen geöffnet und mit jeder Kombination aus fünf Datumswerten, Schalter an oder aus und allen 128 Wochentagsauswahlen gespeichert. Die Termine vorher und nachher wurden über den echten `CalendarService` verglichen:

| Ergebnis | Anzahl |
|---|---|
| Rückfrage erschien | 1274 |
| Validierung lehnte ab (wöchentlich ohne Wochentag) | 5 |
| Ohne Rückfrage gespeichert, Termine unverändert | 1 (der Ausgangszustand) |
| Ohne Rückfrage gespeichert, Termine verändert | **0** |

### Was passiert, wenn mehrere Felder geändert und wieder zurückgestellt werden?

**Richtigerweise keine Rückfrage, und der Serienbeginn bleibt erhalten.** Verglichen wird der Endzustand, nicht der Weg dorthin.

| Fall | Rückfrage | Ergebnis |
|---|---|---|
| Datum geändert und zurückgestellt | nein | Serie unverändert |
| Schalter aus- und wieder eingeschaltet | nein | Serie unverändert, Wochentage bleiben erhalten |
| Wochentage geändert und zurückgestellt | nein | Serie unverändert |
| Alle drei geändert und zurückgestellt | nein | Serie unverändert (auch im echten Browser) |
| Rückfrage abgelehnt, dann alles zurückgestellt | nur beim ersten Speichern | Serie unverändert |
| Rückfrage abgelehnt | ja | nichts gespeichert, Dialog bleibt offen |
| Einzeltermin wird zur Serie, auch mit neuem Datum | nein | richtig, es gab noch keine Serie |

Eine überflüssige Rückfrage gibt es in einem Fall: Der Nutzer trägt bei einem späteren Vorkommen genau den bestehenden Serienbeginn ein. Gespeichert wird dabei nichts Falsches.

### Gibt es beim Löschen eine Lücke oder Überschneidung?

**Nein.** Die Rückfrage beim Löschen liegt getrennt davon in `Calendar.razor` Zeilen 364–388 und hat einen eigenen Text. Der Dialog enthält keine Löschfunktion, deshalb erscheinen nie beide Rückfragen. Im echten Browser geprüft: Ablehnen lässt alle Termine stehen, Bestätigen löscht die Serie, ein Einzeltermin wird ohne Rückfrage gelöscht.

Einzige theoretische Lücke, aus dem Code abgeleitet und nicht nachgestellt: Wird ein Einzeltermin in einem zweiten Browser-Tab zur Serie gemacht, kennt der erste Tab das bis zum nächsten Laden nicht und löscht ohne Rückfrage.

### Ist die Jumplist-Kernanforderung unberührt?

**Ja.** `916a841` ändert nur den Dialog, seine Tests, einen Text und benennt ein Review-Dokument um. Seit `bec85b3` ist nichts in `Rezepte.Tests.Browser`, `scripts`, `Rezepte.Tests/Deployment`, `Rezepte.Tests/TestHelpers`, `.github`, `Docs/testing.md` oder den Projektdateien geändert.

### Bleibt im gesamten Branch ein hoher oder mittlerer Befund?

**Kein hoher. Ein mittlerer außerhalb des Plans:** Punkt A. Er wurde in `review-usability.3.md` Zeile 36 angesprochen, aber weder behoben noch vom Anwender zurückgestellt.

## Stand der Aufgaben aus dem letzten Review

| Punkt | Stand |
|---|---|
| 1. Wochentage ohne „Wöchentlich wiederholen“ ergeben stillschweigend einen Einzeltermin | **Behoben** — Kontrollkästchen gesperrt, solange der Schalter aus ist (`CalendarEventDialog.razor` Zeile 136); im echten Browser bestätigt |
| 2. Beenden einer Serie ohne Warnung | **Behoben** — Zeilen 470–492; im echten Browser bestätigt |
| 3. Geleertes Datumsfeld | **Nicht behoben** — siehe Punkt B |

## Prüfung der Scope-Erweiterungen

| Erweiterung | Umsetzung |
|---|---|
| (1) Testfehler T1 und T2 | **Umgesetzt** — siehe „Testfehler T1 und T2“ |
| (2) Demo-Termine im laufenden Monat | **Umgesetzt** — `DemoDataSeeder.cs` Zeilen 235–265 |
| (3) Rohtext `:t` | **Umgesetzt** — `Calendar.razor` Zeilen 111 und 128 |
| (4) Doppelte `ToLocalTime()`-Umrechnung | **Umgesetzt** — Suche nach `ToLocalTime`, `ToUniversalTime` und `UtcNow` in `Calendar.razor`, `ScheduledRecipes.razor`, `RecipePage.razor`, `CalendarEventDialog.razor` und `CalendarController.cs`: ein Treffer, und der ist ein Kommentar; Monatsgrenzen in `Calendar.razor` Zeilen 210–211 |
| (5) Rezept-Zuordnung wird gespeichert | **Umgesetzt** — `CalendarEventDialog.razor` Zeile 530, `CalendarController.cs` Zeile 102, `CalendarService.cs` Zeile 132 |
| (5) Wöchentliche Serie, Validierung, Serienstart nicht doppelt | **Umgesetzt** — `CalendarEventDialog.razor` Zeilen 125, 136 und 456–460, `CalendarService.cs` Zeilen 195–199 |
| (5) Serienbeginn bleibt beim Bearbeiten erhalten | **Umgesetzt** — `Calendar.razor` Zeilen 293–362, `CalendarEventDialog.razor` Zeilen 527–529 |
| (5) Wochentagsnamen und klickbare Beschriftungen | **Umgesetzt** — `CalendarEventDialog.razor` Zeilen 77–90, 137 und 565–578 |
| (5) `ScheduledRecipes.razor` | **Umgesetzt** — Zeilen 216–226 |
| (5) Warnhinweis vor dem Löschen einer Serie | **Umgesetzt** — `Calendar.razor` Zeilen 364–388; Einzellöschung in Issue #291 (offen) |
| (6) „Heute“ in Ortszeit | **Umgesetzt** — `Calendar.razor` Zeilen 180 und 182, `ScheduledRecipes.razor` Zeilen 104 und 221, `CalendarEventDialog.razor` Zeile 745, `CalendarController.cs` Zeilen 38–39, `RecipePage.razor` Zeile 292 |

## Testabdeckung der neuen Änderungen

Geprüft durch einzeln eingebaute Fehler in einer Kopie außerhalb des Repositories; ausgeführt wurden jeweils die 74 Kalendertests:

| Eingebauter Fehler | Erkannt? |
|---|---|
| Datumsvergleich fehlt | ja |
| Wochentagsvergleich fehlt | ja |
| `wasWeeklyAtLoad` fehlt in der Bedingung | ja (im letzten Review noch nicht) |
| Abgelehnte Rückfrage wird ignoriert | ja |
| Geladene Wochentage werden nicht gemerkt | ja |
| Wochentage sind nie gesperrt | ja |
| Beim Beenden wird der Serienbeginn gesendet | ja |
| Rückfrage beim Löschen fehlt | ja |
| Vergleich des Schalters fehlt | nein, aber fast wirkungslos: Bei ausgeschaltetem Schalter weicht schon die Wochentagsauswahl ab |
| `EditingId != null` fehlt | nein, aber wirkungslos: `wasWeeklyAtLoad` schließt neue Termine bereits aus |
| Angehakte Wochentage werden beim Beenden mitgesendet | **nein** |
| Text `ConfirmSeriesAffectingChange` fehlt in `UiStrings.resx` | **nein** |

## Umgesetzte Planelemente

### Launch-Standard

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
- [x] Ausschlüsse 1, 2, 3, 6 und 7 eingehalten — `.github` und `package.json` sind im Diff unverändert, ebenso die Fixtures aus Ausschluss 7

## Hinweise

### Außerhalb des Plans, noch zu entscheiden

- **A. Inhaltliche Änderungen gelten ohne Hinweis für die ganze Serie (mittel)**
  - Im echten Browser nachgestellt: Dienstagsserie „Pizza“ ab 29.12.2026, Termin am 12.01.2027 geöffnet, Rezept auf „Suppe“, Tageszeit auf „Mittags“ und Portionen auf 4 geändert, gespeichert. Danach stehen alle fünf Termine auf „Suppe“, 12:00 Uhr, 4 Portionen, auch die am 29.12. und 05.01. Es erschien keine Rückfrage.
  - Der Dialog zeigt nur das Datum des angeklickten Termins und sagt nicht, dass die Serie gemeint ist.
  - `CalendarEventDialogTests.cs` Zeile 497 legt fest, dass hier nicht gefragt wird. Eine Entscheidung des Anwenders dazu ist nicht dokumentiert.
  - Fundstelle: `CalendarEventDialog.razor` Zeilen 470–473 und 530.
  - Empfehlung: im Dialog bei Serien einen festen Hinweis zeigen, etwa „Änderungen gelten für die gesamte Serie“. Eine weitere Rückfrage ist dafür nicht nötig. Alternativ ausdrücklich auf Issue #291 verschieben.

- **B. Geleertes Datumsfeld wird als 01.01.0001 gespeichert (niedrig, vorbestehend)**
  - Bei einer Serie erscheint vorher der allgemeine Warnhinweis. Bei Einzelterminen und beim Neuanlegen wird ohne Meldung gespeichert, und der Termin ist im Kalender nicht mehr auffindbar.
  - Fundstelle: `CalendarEventDialog.razor` Zeilen 443–460 (Prüfung fehlt), Eingabefeld Zeile 70.

### Weitere Beobachtungen (niedrig)

- **Warntext beim Beenden einer Serie:** Er nennt nur frühere Termine („kann frühere Termine der Serie entfernen“). Tatsächlich entfallen auch alle späteren (`UiStrings.resx` Zeile 299).
- **Fehlgeschlagene Rückfrage:** Kann der Browser sie nicht anzeigen, wird richtigerweise nicht gespeichert, aber der Nutzer erfährt nichts davon (`CalendarEventDialog.razor` Zeilen 486–491).
- **Unverändert aus früheren Reviews:** Eine späte Rezept-Vorschau überschreibt die Anzeige nach eigener Rezeptwahl (Zeilen 680 und 697 erhöhen `dialogParamsVersion` nicht). Ein Monatswechsel verwirft eine laufende Abfrage zum Bearbeiten nicht (`Calendar.razor` Zeilen 266–276).

### Dokumentation

- **Entscheidungen nicht festgehalten:** Die Warnhinweise bei geändertem Datum und beim Beenden einer Serie stehen weder in `requirement.md` noch in `plan.md`.
- **`requirement.md` nicht eingecheckt:** Die Erweiterungen drei bis sechs stehen nur in der Arbeitskopie. Der eingecheckte `plan.md` verweist bereits darauf.
- **Release Notes und PR-Angaben:** Die geänderte `PUT`-Schnittstelle fehlt noch in `Docs/RELEASE_NOTES.md`. `plan.md` Zeilen 384–392 nennen weder die übrigen Scope-Erweiterungen noch Issue #291.
- **Veraltete Aussagen in `plan.md`:** Zeile 402 nennt vier statt fünf UTC-Stellen (`RecipePage.razor` fehlt). Dazu kommen Zeile 435 („ändert keinen Benutzerfluss“) sowie Zeilen 326 und 377 (Screenshots zurücksetzen; `calendar.png` wurde bewusst neu eingecheckt).
- **Review-Dokument im Code-Commit:** `916a841` benennt nebenbei `review-usability.md` in `review-usability.4.md` um.
