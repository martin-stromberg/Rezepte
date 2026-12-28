# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurde der Gesamtstand `956353d..33ae28b` gegen `plan.md` und die fünf Scope-Erweiterungen in `requirement.md` (Iteration 7), mit Schwerpunkt auf den Commits `3b245a3`, `d31eec3` und `33ae28b`.

1. **Vierte Scope-Erweiterung (Zeitzone im Kalender):** vollständig umgesetzt.
2. **Fünfte Scope-Erweiterung (Termindialog, `ScheduledRecipes.razor`):** bis auf die wöchentliche Wiederholung umgesetzt. Dort sind drei Punkte offen: Eingaben ohne Wirkung, ein doppelter Starttermin und verlorene Termine beim Bearbeiten.
3. **Neue Tests:** Zwei davon hängen von Datum oder Systemkultur ab und können die blockierende CI-Lane brechen, einer davon ab dem 30.12.2026.
4. **Jumplist-Kernanforderung (Issue #287):** nicht berührt, Nachweise erneut bestanden.
5. **`plan.md`:** enthält die Scope-Erweiterungen zwei bis fünf nicht. Das ist eine Dokumentationslücke und nicht statusrelevant.

Eigene Läufe mit einem Export von `33ae28b` außerhalb des Repositories (Release, Windows, deutsche Zeitzone und Kultur):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes | 1161 bestanden, 2 übersprungen, 0 fehlgeschlagen; kein Plugin-Verzeichnis im Test-Output |
| Kalendertests mit invarianter Kultur (`DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`) | 36 bestanden, **1 fehlgeschlagen** (Aufgabe 5) |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 übersprungen, 0 fehlgeschlagen, einschließlich `ChromiumJumpListTests` |
| `CustomDestinations` vor und nach der Browser-Suite | identisch (69 Einträge; Name, Größe, Zeit und Hash) |

Nicht wiederholt wurden das Screenshot-Skript und die Starts mit `PWDEBUG=1`; Skripte und Launcher sind seit den letzten Nachweisen unverändert.

## Offene Aufgaben

Die Aufgaben 1 bis 3 wurden mit temporären Tests über die echte API und die Kalenderseite nachgestellt (nicht eingecheckt). Das parallel erstellte `review-usability.md` kommt in der laufenden Anwendung zum selben Ergebnis (Befunde 1, 2 und 4).

- [ ] **1. Wöchentliche Wiederholung: Eingaben ohne Wirkung** — teilweise umgesetzt. Eine Serie entsteht nur, wenn der neue Schalter **und** mindestens ein Wochentag gewählt sind. Sonst wird ohne Hinweis ein Einzeltermin gespeichert:

  | „Wöchentlich wiederholen“ | Wochentage | Ergebnis |
  |---|---|---|
  | aus | alle sieben | **ein** Termin (`recurrence=0`, `recurrenceDays=127`) |
  | an | keiner | **ein** Termin (`recurrence=1`, `recurrenceDays=0`) |
  | an | alle sieben | Serie |

  Die erste Zeile ist genau der ursprünglich gemeldete Fall („Termin mit allen sieben angehakten Wochentagen erschien nur einmal“). Fundstelle: `Rezepte.Web/Components/Shared/CalendarEventDialog.razor` Zeilen 122–138 und 384–385.

- [ ] **2. Wöchentliche Wiederholung: Starttag erscheint doppelt** — Fällt das Startdatum auf einen gewählten Wochentag, liefert die API diesen Tag zweimal. Der Kalender zeigt zwei gleiche Einträge und „2 Termine“. Fundstelle: `Rezepte.Web/Services/CalendarService.cs` Zeilen 181–185 und 193–204. Das Verhalten ist vorbestehend, über die Oberfläche aber erst seit `33ae28b` erreichbar. `CalendarServiceTests.cs` Zeilen 347–353 schreiben es ausdrücklich fest und müssen mit angepasst werden.

- [ ] **3. Wöchentliche Wiederholung: Bearbeiten verschiebt den Serienbeginn** — `Edit` übernimmt den ersten Termin des angezeigten Monats als Startdatum. Nachgestellt: Serie ab 27.12.2026, im Januar geöffnet und unverändert gespeichert. Danach beginnt sie am 03.01.2027, der Dezembertermin ist weg. Das ist dieselbe Fehlerklasse, die die vierte Scope-Erweiterung beheben sollte. Fundstelle: `Rezepte.Web/Components/Pages/Calendar.razor` Zeilen 279 und 285. Die API liefert das Startdatum der Serie bisher nicht mit (`CalendarController.cs` Zeilen 41–49).

- [ ] **4. Test hängt vom Tagesdatum ab** — `CalendarPageDateTimeTests.Calendar_Edit_ShouldPrefillTheSavedLocalDateAndTime` legt den Termin auf den drittletzten Tag des laufenden Monats (Zeile 106). An den letzten beiden Tagen jedes Monats liegt dieser in der Vergangenheit, und der Kalender blendet ihn aus (`Calendar.razor` Zeilen 38–42). Der Test schlägt dann fehl, erstmals am 30.12.2026. Nachgestellt mit einem Termin von gestern: Fehlschlag. Der Test läuft in der blockierenden Lane.

- [ ] **5. Test hängt von der Systemkultur ab** — `CalendarEventDialogTests.Render_ShouldShowLocalizedWeekdayNames_NotRawEnglishEnumNames` erwartet „Montag“ (Zeile 112), setzt aber keine Kultur. Mit invarianter Kultur steht dort „Monday“, und der Test schlägt fehl. Die blockierende Lane läuft auf `ubuntu-latest` (`pr-staging-ci.yml` Zeilen 111 und 136–138) und setzt keine Sprache. Ein Fehlschlag dort ist sehr wahrscheinlich, in der CI selbst aber nicht geprüft.

## Prüfung der vierten und fünften Scope-Erweiterung

| Punkt aus `requirement.md` | Umsetzung | Absicherung durch Tests |
|---|---|---|
| (4) Kein `ToLocalTime()` auf `Occurrence` | **Umgesetzt** — `Calendar.razor` Zeilen 57, 58, 73, 104, 121, 285, 286, 319 | Teilweise: Zeilen 57, 121 und 285 abgesichert; 73, 104, 286 und 319 nicht; 58 nicht einzeln geprüft |
| (4) Monatsgrenzen ohne UTC-Umrechnung | **Umgesetzt** — Zeilen 195–200 | `Calendar_ShouldDisplayEvent_OnTheLastDayOfTheDisplayedMonth` |
| (5) Rezept-Zuordnung speichern | **Umgesetzt** — `CalendarEventDialog.razor` Zeilen 304 und 412, `CalendarController.cs` Zeilen 79 und 119, `CalendarService.cs` Zeilen 126–132 | Dialog (Ändern) und Service abgesichert; Weitergabe im Controller und „Entfernen“ im Dialog nicht |
| (5) Option „Wöchentlich“ erzeugt eine Serie | **Teilweise** — Aufgaben 1 bis 3 | Nur Schalter plus Wochentag beim Anlegen |
| (5) Wochentagsnamen lokalisiert | **Umgesetzt** — Zeilen 134 und 447–460; folgt wie die übrige Seite der Serverkultur | Vorhanden, aber kulturabhängig (Aufgabe 5) |
| (5) Klick auf den Tageszeit-Text | **Umgesetzt** — Zeilen 75–88 und 180–193 | `Render_ShouldLinkTageszeitLabelToItsRadioButton` (vier Fälle, modale Ansicht) |
| (5) `ScheduledRecipes.razor` | **Umgesetzt** — Zeilen 212–222 | `ScheduledRecipes_ShouldLabelLateNightEvent_AsToday` |

Die Testabdeckung wurde mit 14 einzeln eingebauten Fehlern geprüft: 7 wurden erkannt, 7 blieben unbemerkt (Zeilen 73, 104, 286 und 319 in `Calendar.razor`, „Entfernen“, Weitergabe im Controller, Vorbelegung des Schalters beim Bearbeiten).

**Grenze der Zeitzonentests:** Auf einem Rechner in UTC ändert `ToLocalTime()` nichts. Die Tests können einen Rückfall dort nicht erkennen. GitHub-Runner laufen üblicherweise in UTC, der Schutz wirkt also nur lokal. `CalendarDateTimeWireFormatTests` prüft nur .NET-Verhalten und keinen Produktcode.

## Prüfung der `RecipeId`-Änderung an der API

- **Intern sauber durchgezogen:** Die Suche nach `api/calendar`, `UpdateEventAsync` und `UpdateCalendarEventDto` im Repository ergab als einzigen Aufrufer von `PUT /api/calendar/{id}` den Termindialog. Er ist angepasst. Dialog und API werden bei Blazor Server gemeinsam ausgeliefert, ein veralteter interner Client ist damit ausgeschlossen.
- **Verhaltensänderung für externe Clients:** Das Feld ist optional, alte Anfragen werden weiter angenommen. Fehlt `recipeId`, **entfernt** der Aufruf jetzt aber die Zuordnung (nachgestellt: Antwort 204, Rezept danach leer). Vorher blieb sie erhalten. Für einen vollständigen `PUT` ist das vertretbar, gehört aber in den PR und die Release Notes. Externe Clients sind nicht bekannt.
- **Fremde Rezepte:** Unbekannte oder fremde Rezepte lehnt der Service wie beim Anlegen ab.

## Auswirkung auf die Jumplist-Kernanforderung

**Keine.** Die drei Commits ändern keine Datei in `Rezepte.Tests.Browser`, `scripts`, `Rezepte.Tests/Deployment`, `Rezepte.Tests/TestHelpers`, `Docs/testing.md` oder den Projektdateien. Keine der geänderten Dateien enthält `chromium`, `playwright`, `jumplist`, `LaunchAsync` oder `puppeteer`. Guard-Tests, `ChromiumJumpListTests` und der Bestandsvergleich bestehen.

## Bewertung von `plan.md`

**Veraltet, aber nicht statusrelevant.** Verbindlich ist die Anwenderentscheidung in `requirement.md`. Auch die zweite und dritte Scope-Erweiterung standen nie im Plan. Eine kurze Ergänzung ist trotzdem sinnvoll, weil diese Stellen nicht mehr stimmen:

| Stelle | Problem |
|---|---|
| `plan.md` Zeilen 384–391 (Pflichtangaben im PR) | Nennt die Scope-Erweiterungen zwei bis fünf nicht. Aufgabe 24 stützt sich auf diese Liste. |
| `plan.md` Zeile 424 | „Die Anforderung ändert keinen Benutzerfluss der Anwendung“ trifft nicht mehr zu. |
| `plan.md` Zeilen 326 und 377 | Screenshots sollen zurückgesetzt werden; `calendar.png` wurde mit `3b245a3` bewusst neu eingecheckt. |
| `requirement.md`, „Betroffene Klassen und Komponenten“ | „UI-Komponenten / Controller: keine“ trifft nicht mehr zu. |

## Umgesetzte Planelemente

### Launch-Standard

- [x] `ChromiumLauncher` (statische Klasse, `internal`) — `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs` Zeile 27; `Args` mit `--test-type` Zeile 33
- [x] Methoden `LaunchAsync` und `LaunchPersistentContextAsync` — ebenda, Zeilen 40 und 59
- [x] `PlaywrightBrowserFixture.InitializeAsync` nutzt den Launcher — `PlaywrightBrowserFixture.cs` Zeile 38
- [x] `chromium-launcher.js` mit `launchChromium` — `scripts/screenshots/chromium-launcher.js` Zeilen 19–27
- [x] `generate-screenshots.js` umgestellt — Zeilen 2 und 112

### Guard- und Regressionstests

- [x] `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` — `Rezepte.Tests.Browser/ChromiumJumpListTests.cs` Zeile 32
- [x] Hilfsmethode für den Bestandsvergleich — `CaptureCustomDestinations` ebenda, Zeile 133; Zuordnung in `Rezepte.Tests/TestHelpers/CustomDestinationsAttribution.cs` Zeile 100 und `CustomDestinationsProfileMatcher.cs` Zeile 23
- [x] `ChromiumLaunchScanner` mit den Regeln R1 bis R3 und R5 — `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs` Zeilen 62, 100 und 123
- [x] `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` — `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs` Zeile 53
- [x] `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` (R4) — Zeile 85
- [x] `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` — Zeile 158
- [x] `FindViolations_UnprotectedLaunch_IsReported` — Zeilen 192 und 235
- [x] `FindViolations_CentralLauncherUsage_IsNotReported` — Zeilen 253 und 267

### Testfehler T1 und T2

- [x] `PluginManager` mit optionalem `applicationDirectory` — `PluginManager.cs` Zeilen 33, 40 und 413
- [x] Tests aus H2 und H5 auf eigene Verzeichnisse umgestellt — `PluginManagerTests.cs` Zeilen 65 und 943, `CreateServices` Zeile 1092; Health-Tests bestehen
- [x] Erweiterungspunkt `PrepareApplicationDirectory` — `RezepteAppFixture.cs` Zeile 502, überschrieben in `PluginWorkspaceAppFixture.cs` Zeile 66
- [x] `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` und `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` — `PluginWorkspaceBrowserTests.cs` Zeilen 49 und 116
- [x] Analyseergebnisse zu T1 und T2 — `plan.md` Zeilen 95 und 131

### Zweite und dritte Scope-Erweiterung

- [x] Demo-Termine bleiben im laufenden Monat — `Rezepte.Web/Services/DemoDataSeeder.cs` Zeilen 241–246
- [x] Rohtext `:t` entfernt — `Calendar.razor` Zeilen 104 und 121; `Docs/screenshots/calendar.png` zeigt „18:00 · Portionen: 4“

### Abnahme, Dokumentation und Ausschlüsse

- [x] Browser-Suite mit Bestandsvergleich — eigener Lauf; Screenshot-Skript zuletzt in `review.3.md`, `PWDEBUG=1` je Stack in `review.4.md`
- [x] `Docs/testing.md` Zeilen 35 und 55, `Docs/screenshot-generation.md` Zeilen 17 und 73, `Docs/help/os-interface-tests.md` Zeilen 66 und 261
- [x] Ausschlüsse 1, 2, 3, 6 und 7 eingehalten — `.github`, `package.json` und die drei Fixtures aus Ausschluss 7 sind im Diff unverändert; vorbestehende Jumplist-Dateien werden nicht gelöscht

## Hinweise

- **Bekannte Lücken:** Die Aufgaben 1, 2, 4, 24 und 44 der Tabelle bleiben offen. Ihre Bewertung als vertretbar steht unverändert in `review.6.md`.
- **„Heute“ in UTC (vorbestehend, nicht Teil der Entscheidung):** `Calendar.razor` Zeilen 166 und 168, `ScheduledRecipes.razor` Zeile 100 und `CalendarEventDialog.razor` Zeile 627 bestimmen das aktuelle Datum in UTC. In Deutschland gilt damit kurz nach Mitternacht noch der Vortag. Zeile 166 enthält zudem ein weiteres `ToLocalTime()`: Westlich von UTC öffnet der Kalender dadurch den Vormonat.
- **Wochentagstexte nicht anklickbar:** `CalendarEventDialog.razor` Zeilen 133–134 fehlt die Verknüpfung, die bei der Tageszeit ergänzt wurde. `requirement.md` nennt nur die Tageszeit.
- **Veraltete Bilder:** `site/screenshots/calendar.webp` zeigt weiter „20:00:00:t“. `Docs/screenshots/demo.gif` stammt ebenfalls vom 09.09.2026 (Inhalt nicht geprüft).
- **Nicht eingecheckt:** Die Scope-Erweiterungen drei bis fünf stehen bisher nur in der Arbeitskopie von `requirement.md`.
- **Aufgabentabelle:** um Nr. 46 bis 56 ergänzt; 46 Aufgaben erledigt, 10 offen (Nr. 1, 2, 4, 24, 44, 49, 50, 51, 55, 56).
