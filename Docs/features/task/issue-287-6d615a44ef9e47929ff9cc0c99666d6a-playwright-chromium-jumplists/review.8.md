# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurde der Gesamtstand `956353d..0404c68` gegen `plan.md` und die sechs Scope-Erweiterungen in `requirement.md` (Iteration 8), mit Schwerpunkt auf den acht Commits seit `33ae28b`.

1. **Offene Punkte aus dem letzten Review:** Vier von fünf sind geschlossen. Die Serienverschiebung beim Bearbeiten ist nur für den Normalfall behoben (Aufgaben 2 bis 4).
2. **Sechste Scope-Erweiterung („Heute“ in Ortszeit):** Alle vier genannten Stellen sind umgestellt. In „Geplante Rezepte“ ist dabei aber ein neuer Fehler entstanden (Aufgabe 1).
3. **Warnhinweis vor dem Löschen einer Serie:** funktioniert. Der Test für das Ablehnen ist aber wirkungslos (Aufgabe 5).
4. **Jumplist-Kernanforderung (Issue #287):** unberührt, Nachweise erneut bestanden.

Eigene Läufe mit einem Export von `0404c68` außerhalb des Repositories (Release, Windows, deutsche Zeitzone und Kultur):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes | 1170 bestanden, 2 übersprungen, 0 fehlgeschlagen; kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 übersprungen, 0 fehlgeschlagen, einschließlich `ChromiumJumpListTests` |
| `CustomDestinations` vor und nach der Browser-Suite | identisch (69 Einträge; Name, Größe, Zeit und Hash) |

Nicht wiederholt wurden das Screenshot-Skript und die Starts mit `PWDEBUG=1`; Skripte und Launcher sind seit den letzten Nachweisen unverändert.

## Offene Aufgaben

Alle fünf Aufgaben wurden mit temporären Tests nachgestellt (nicht eingecheckt), die Aufgaben 1 bis 4 über die echte API. Beispiel für 2 bis 4: wöchentliche Serie ab So, 27.12.2026, geöffnet im Januar 2027.

- [ ] **1. „Geplante Rezepte“ fragt einen verschobenen Zeitraum ab** — Regression durch `12f515e`. `DateTime.Now.Date` wird mit Zeitzone gesendet (`from=2026-12-27T00:00:00+01:00`). Der Server rechnet das in UTC um und sucht ab 23:00 Uhr des Vortags, in der Sommerzeit ab 22:00 Uhr. „Nachts“ speichert der Dialog als 22:00 Uhr: **Im Sommer steht der Nachttermin von gestern damit den ganzen Tag auf der Startseite.**
  - Nachgestellt: Eine API-Anfrage mit `+02:00` liefert den Termin vom Vortag 22:00 Uhr mit, dieselbe Anfrage mit `Z` nicht. Mit dem Code vor `12f515e` tritt der Fehler nicht auf.
  - Fundstelle: `Rezepte.Web/Components/Pages/ScheduledRecipes.razor` Zeilen 100–102. `Calendar.razor` Zeilen 193–198 vermeidet das Problem bereits (`DateTimeKind.Unspecified`).

- [ ] **2. Serienbeginn verschiebt sich, wenn die neue Abfrage scheitert** — Schlägt `GET api/calendar/{id}` fehl, öffnet sich der Dialog trotzdem, ohne Hinweis und ohne den echten Serienbeginn. Unverändertes Speichern verschiebt die Serie dann wie vor der Behebung.
  - Nachgestellt: Serienbeginn danach 03.01.2027, der Dezembertermin ist weg.
  - Fundstelle: `Rezepte.Web/Components/Pages/Calendar.razor` Zeilen 292–295 und 309–319.

- [ ] **3. Dialog zeigt nicht das Datum des angeklickten Termins** — `Edit` nimmt immer den ersten Termin der Serie im angezeigten Monat. Wer das falsche Datum korrigiert, verschiebt damit den Serienbeginn, und alle früheren Termine verschwinden.
  - Nachgestellt: „Bearbeiten“ beim 10.01. zeigt den 03.01. Nach der Korrektur auf den 10.01. beginnt die Serie am 10.01.2027.
  - Die Auswahl selbst ist vorbestehend. Die Behebung in `787432c` setzt aber voraus, dass das Datum des angeklickten Termins angezeigt wird (Kommentare in `CalendarEventDto.cs` Zeilen 14–17 und `CalendarEventDialog.razor` Zeilen 300–302).
  - Fundstelle: `Calendar.razor` Zeilen 109, 126 und 281.

- [ ] **4. Abschalten der Wiederholung speichert ein anderes Datum als angezeigt** — neu durch `787432c`. Der Dialog zeigt den 03.01.2027, gespeichert wird der Einzeltermin am 27.12.2026. Aus dem Januar verschwindet er ohne Hinweis.
  - Fundstelle: `Rezepte.Web/Components/Shared/CalendarEventDialog.razor` Zeile 440.

- [ ] **5. Test für abgelehntes Löschen ist wirkungslos** — `Delete_OfRecurringOccurrence_WhenDeclined_ShouldKeepTheSeries` wartet nicht, bis der Klick verarbeitet ist.
  - Nachgestellt: Ohne die Abbruchprüfung (`Calendar.razor` Zeile 347) wird die Serie trotz Ablehnung gelöscht, der Test besteht aber in drei von drei Läufen. Mit `await …ClickAsync(…)` schlägt er wie gewünscht fehl; mit dem richtigen Code besteht er.
  - Fundstelle: `Rezepte.Tests/Components/CalendarDeleteConfirmationTests.cs` Zeile 62.

## Antworten auf die Prüffragen

| Frage | Ergebnis |
|---|---|
| Serienverschiebung wasserdicht? | **Nein**, siehe Aufgaben 2 bis 4. Im Normalfall (öffnen, nichts am Datum ändern, speichern) bleibt der Beginn erhalten. |
| Datum bewusst auf den angezeigten Wert gesetzt? | Gilt als unverändert, der Serienbeginn bleibt. **Kein Datenverlust.** Einschränkung: Eine Serie lässt sich nicht auf genau das angezeigte Datum als neuen Beginn setzen, und der Dialog weist nicht darauf hin. |
| `GET api/calendar/{id}` abgesichert? | **Ja.** Über HTTP geprüft: eigener Termin 200, fremder und unbekannter Termin 404, ohne Token 401. `CalendarController.cs` Zeilen 18 und 59–74, Filter auf den Besitzer in `CalendarService.cs` Zeile 40. |
| Dedup korrekt, wenn `from` nach dem Starttag liegt? | **Ja.** Die Schleife beginnt dann bei `from` und erreicht den Starttag nicht; spätere Termine am selben Wochentag bleiben erhalten. Verglichen mit einem Referenzmodell: 2.304 Kombinationen, keine Abweichung. `CalendarService.cs` Zeilen 190–210. |
| Akzeptanzkriterien aus `plan.md`? | **Erfüllt** für die ursprüngliche Anforderung; Nachweise unten. Die offenen Aufgaben betreffen nur die Scope-Erweiterungen fünf und sechs. |
| Issue #291 korrekt? | **Ja.** Das Issue ist offen und beschreibt Datenmodell, API, UI, Migration und Tests. Verwiesen wird darauf in `plan.md` Zeile 401, `requirement.md` Zeile 77 und Commit `14d4d03`. Der Ausschluss ist dort klar benannt, fehlt aber in der Tabelle „Scope-Ausschlüsse“ (`plan.md` Zeilen 49–55). |

## Stand der offenen Punkte aus dem letzten Review

| Punkt | Stand |
|---|---|
| 1. Wochentag ohne Schalter oder umgekehrt | **Behoben** — `CalendarEventDialog.razor` Zeilen 397–407; je ein Test (Zeilen 107 und 125) |
| 2. Starttag doppelt | **Behoben** — `CalendarService.cs` Zeilen 195–199; `GetOccurrencesAsync_ShouldExpandWeeklyRecurrenceOrderedByDate` |
| 3. Bearbeiten verschiebt den Serienbeginn | **Teilweise** — Aufgaben 2 bis 4 |
| 4. Test hängt vom Tagesdatum ab | **Behoben** — `CalendarPageDateTimeTests.cs` Zeile 107 |
| 5. Test hängt von der Systemkultur ab | **Behoben** für die CI — `CalendarEventDialogTests.cs` Zeilen 142–170 setzen die Kultur fest. Unter `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` schlägt der Test weiterhin fehl, weil es `de-DE` dort nicht gibt. Der Kommentar im Test legt das Gegenteil nahe. Im Repository setzt nichts diesen Modus. |

## Prüfung der Scope-Erweiterungen

| Erweiterung | Umsetzung |
|---|---|
| (1) Testfehler T1 und T2 | **Umgesetzt** |
| (2) Demo-Termine im laufenden Monat | **Umgesetzt** — `DemoDataSeeder.cs` Zeilen 241–246 |
| (3) Rohtext `:t` | **Umgesetzt** — `Calendar.razor` Zeilen 106 und 123 |
| (4) Doppelte `ToLocalTime()`-Umrechnung | **Umgesetzt** — in `Calendar.razor` kein Aufruf mehr; Monatsgrenzen Zeilen 193–198 |
| (5) Termindialog und `ScheduledRecipes.razor` | **Teilweise** — Aufgaben 2 bis 4. Rezept-Zuordnung, Wiederholung, Wochentagsnamen und alle Beschriftungen sind umgesetzt. |
| (5) Warnhinweis vor dem Löschen einer Serie | **Umgesetzt** — `Calendar.razor` Zeilen 328–352; Testlücke siehe Aufgabe 5 |
| (6) „Heute“ in Ortszeit | **Teilweise** — umgestellt sind `Calendar.razor` Zeilen 168 und 170, `ScheduledRecipes.razor` Zeile 100, `CalendarEventDialog.razor` Zeile 656 und `CalendarController.cs` Zeilen 38–39; siehe Aufgabe 1 |

## Testabdeckung der neuen Änderungen

Geprüft durch einzeln eingebaute Fehler; ausgeführt wurden jeweils die Tests zu Kalender und „Geplante Rezepte“:

| Eingebauter Fehler | Erkannt? |
|---|---|
| Starttag wieder doppelt | ja |
| `ToLocalTime()` wieder in `Calendar.razor` | ja, durch den neuen Guard-Test (unabhängig von der Zeitzone) |
| `Calendar.razor` übergibt wieder das angezeigte Datum als Serienbeginn | **nein** |
| Endpunkt `GET api/calendar/{id}` fehlt | **nein** — der Ersatzweg aus Aufgabe 2 verdeckt es |
| Abbruchprüfung beim Löschen fehlt | **nein** — Aufgabe 5 |
| „Heute“ wieder in UTC (`Calendar.razor`, Dialog und Controller je einzeln) | **nein** |

Die Behebung der Serienverschiebung ist also nur im Dialog abgesichert, nicht im Zusammenspiel von Seite, API und Dialog.

## Umgesetzte Planelemente

### Launch-Standard

- [x] `ChromiumLauncher` (statische Klasse, `internal`) — `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs` Zeile 27; `Args` mit `--test-type` Zeile 33
- [x] Methoden `LaunchAsync` und `LaunchPersistentContextAsync` — ebenda, Zeilen 40 und 59
- [x] `PlaywrightBrowserFixture.InitializeAsync` nutzt den Launcher — `PlaywrightBrowserFixture.cs` Zeile 38
- [x] `chromium-launcher.js` mit `launchChromium` — `scripts/screenshots/chromium-launcher.js` Zeilen 19–27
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
- [x] Tests aus H2 und H5 auf eigene Verzeichnisse umgestellt — `PluginManagerTests.cs` Zeilen 65 und 943; Health-Tests bestehen
- [x] Erweiterungspunkt `PrepareApplicationDirectory` — `RezepteAppFixture.cs` Zeile 502, überschrieben in `PluginWorkspaceAppFixture.cs` Zeile 66
- [x] `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` und `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` — `PluginWorkspaceBrowserTests.cs` Zeilen 49 und 116
- [x] Analyseergebnisse zu T1 und T2 — `plan.md` Zeilen 95 und 131

### Abnahme, Dokumentation und Ausschlüsse

- [x] Browser-Suite mit Bestandsvergleich — eigener Lauf; Screenshot-Skript zuletzt in `review.3.md`, `PWDEBUG=1` je Stack in `review.4.md`
- [x] `Docs/testing.md` Zeilen 37 und 55, `Docs/screenshot-generation.md` Zeilen 17 und 73, `Docs/help/os-interface-tests.md` Zeilen 66 und 261
- [x] Scope-Erweiterungen und die geänderte `PUT`-Schnittstelle in `plan.md` ergänzt — Zeilen 392 und 394–402
- [x] Ausschlüsse 1, 2, 3, 6 und 7 eingehalten — `.github`, `package.json` und die Fixtures aus Ausschluss 7 sind im Diff unverändert

**Kernanforderung unberührt:** Die acht Commits ändern keine Datei in `Rezepte.Tests.Browser`, `scripts`, `Rezepte.Tests/Deployment`, `Rezepte.Tests/TestHelpers`, `Docs/testing.md` oder den Projektdateien.

## Hinweise

- **Entscheidung nötig, fünfte Stelle mit UTC-Datum:** `Rezepte.Web/Components/Pages/RecipePage.razor` Zeile 292 schlägt beim Einplanen eines Rezepts weiterhin `DateTime.UtcNow.Date` vor. Kurz nach Mitternacht ist das der Vortag. Der Fehler ist derselbe wie in der sechsten Erweiterung, die Stelle steht aber nicht in der Liste, die der Anwender bestätigt hat.
- **Release Notes:** Die geänderte `PUT`-Schnittstelle (`recipeId` fehlt → Zuordnung wird gelöscht) muss laut `plan.md` Zeile 392 in die Release Notes. In `Docs/RELEASE_NOTES.md` steht sie noch nicht.
- **Pflichtangaben im PR unvollständig:** `plan.md` Zeilen 384–392 nennen weder die übrigen Scope-Erweiterungen noch Issue #291.
- **`requirement.md` nicht eingecheckt:** Die Erweiterungen drei bis sechs stehen nur in der Arbeitskopie. Der eingecheckte `plan.md` verweist bereits darauf.
- **Veraltete Aussagen in `plan.md`:** Zeile 435 („ändert keinen Benutzerfluss“) sowie Zeilen 326 und 377 (Screenshots zurücksetzen; `calendar.png` wurde bewusst neu eingecheckt).
- **Bekannte Lücken:** Die Aufgaben 1, 2, 4, 24 und 44 der Tabelle bleiben offen. Ihre Bewertung als vertretbar steht unverändert in `review.6.md`.
- **Mögliche Störung des parallelen Code-Reviews:** Eigene Läufe mit eingebauten Fehlern fanden anfangs (21:28 bis 21:30 Uhr) versehentlich in einem Export statt, den ein anderer Prüflauf gleichzeitig nutzte. Der Quellstand dort ist wiederhergestellt. Alle Ergebnisse in diesem Bericht stammen aus einem eigenen Export oder wurden dort wiederholt.
