# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurde der gesamte Branch (`956353d..bec85b3`, 38 Commits) gegen `plan.md` und die sechs Scope-Erweiterungen in `requirement.md` (Iteration 9). Schwerpunkt waren die sieben Commits seit `0404c68`.

1. **Offene Punkte aus dem letzten Review:** alle fünf geschlossen, ebenso die übersehene fünfte UTC-Stelle.
2. **Neu offen:** Ein neuer Test schlägt am letzten Tag jedes Monats fehl, das nächste Mal am 31.12.2026 (Aufgabe 1).
3. **Serienbeginn:** Ein geleertes Datumsfeld verschiebt ihn weiterhin ungewollt (Aufgabe 2). Auch ein bewusst geändertes Datum verschiebt ihn; dazu fehlt eine Entscheidung des Anwenders (siehe Hinweise).
4. **Jumplist-Kernanforderung (Issue #287):** unberührt und erfüllt, Nachweise erneut bestanden.

Eigene Läufe mit einem Export von `bec85b3` außerhalb des Repositories (Release, Windows, deutsche Zeitzone und Kultur):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes | 1185 bestanden, 2 übersprungen, 0 fehlgeschlagen; kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 übersprungen, 0 fehlgeschlagen, einschließlich `ChromiumJumpListTests` |
| `CustomDestinations` vor und nach der Browser-Suite | identisch (69 Einträge; Name, Größe, Zeit und Hash) |

Nicht wiederholt wurden das Screenshot-Skript und die Starts mit `PWDEBUG=1`; Skripte und Launcher sind seit den letzten Nachweisen unverändert. Der Kalender wurde mit bUnit gegen die echte API geprüft, nicht in einem echten Browser.

## Offene Aufgaben

- [ ] **1. Neuer Test schlägt am Monatsletzten fehl** — `Edit_CalledAgainForADifferentEvent_WhileTheFirstRequestIsStillPending_ShouldKeepTheSecondEventsData` legt Termine für heute und morgen an und erwartet zwei Bearbeiten-Schaltflächen. Am Monatsletzten liegt „morgen“ im Folgemonat, und der Kalender zeigt nur eine.
  - Nachgestellt: Mit dem Monatsletzten als „heute“ schlägt der Test fehl („Count to be 2, but found 1“). Die übrigen 32 Kalendertests bestehen dabei.
  - Folge: Der Test läuft in der blockierenden CI-Lane (Filter `Category!=OsInterface`) und sperrt sie an diesem Tag.
  - Bezug: Die fünfte Scope-Erweiterung verlangt ausdrücklich, einen monatsendabhängigen Test zu beheben. `300edea` führt denselben Fehlertyp neu ein.
  - Fundstelle: `Rezepte.Tests/Components/CalendarEditOccurrenceSelectionTests.cs` Zeilen 193, 201 und 232. Zwei Termine am selben Tag genügen, wenn die Prüfung sie anders als über das Datum unterscheidet, zum Beispiel über die Portionen.

- [ ] **2. Geleertes Datumsfeld verschiebt den Serienbeginn auf den 01.01.0001** — Blazor setzt bei leerem Feld `DateTime.MinValue`. Der Dialog wertet das als bewusste Änderung und speichert es ohne Meldung.
  - Nachgestellt: Serie ab 27.12.2026, Termin am 10.01.2027 geöffnet, Datum geleert, gespeichert. In der Datenbank steht danach 01.01.0001 als Beginn.
  - Vorbestehend und im Code-Review als Befund 12 (niedrig) genannt. Es ist aber ein verbliebener Weg, den Serienbeginn ungewollt zu verschieben.
  - Fundstelle: `Rezepte.Web/Components/Shared/CalendarEventDialog.razor` Zeilen 397–407 (Prüfung fehlt) und 442–444.

## Antworten auf die Prüffragen

| Frage | Ergebnis |
|---|---|
| Ist die `Edit()`-Korrektur lückenlos? | **Fast.** Die vier gemeldeten Fehler sind behoben (Tabelle unten). Den Serienbeginn verschieben noch das geleerte Datumsfeld (Aufgabe 2) und ein bewusst geändertes Datum (Hinweise). |
| Ist `ScheduledRecipes` konsistent mit `Calendar.razor`? | **Ja.** Beide senden Ortszeit ohne Zeitzonenangabe (`ScheduledRecipes.razor` Zeilen 104–106, `Calendar.razor` Zeilen 209–214). Mit simulierten Zeitzonen UTC+2, UTC+13 und UTC−8 liefert die API genau die Termine von heute bis übermorgen. |
| Sind die neuen Tests aussagekräftig? | **Überwiegend ja**, auch der Lösch-Test und die Tests der Validierungsmeldungen. Ausnahmen: Aufgabe 1 und drei Lücken unter „Testabdeckung“. |
| Ist die Jumplist-Kernanforderung unberührt? | **Ja.** Die sieben Commits ändern nichts in `Rezepte.Tests.Browser`, `scripts`, `Rezepte.Tests/Deployment`, `Rezepte.Tests/TestHelpers`, `.github`, `Docs/testing.md` oder den Projektdateien. |
| Gibt es weitere Lücken gegenüber Plan und Scope? | Im Code **keine** außer den Aufgaben 1 und 2. Offen sind noch Dokumentation und PR-Angaben (Hinweise). |

## Stand der offenen Punkte aus dem letzten Review

| Punkt | Stand |
|---|---|
| 1. „Geplante Rezepte“ fragt verschobenen Zeitraum ab | **Behoben** (`edadde9`) — `ScheduledRecipes.razor` Zeile 104 |
| 2. Serienbeginn verschiebt sich bei gescheiterter Abfrage | **Behoben** (`300edea`) — `Calendar.razor` Zeilen 337–358: Bei einer Serie erscheint eine Meldung, der Dialog bleibt zu. Nur Einzeltermine nutzen den Ersatzweg. |
| 3. Dialog zeigt nicht das angeklickte Datum | **Behoben** (`300edea`) — `Calendar.razor` Zeilen 114, 131 und 300 |
| 4. Abschalten der Wiederholung speichert anderes Datum | **Behoben** (`300edea`) — `CalendarEventDialog.razor` Zeile 442; auch über die echte API bestätigt |
| 5. Test für abgelehntes Löschen wirkungslos | **Behoben** (`567df2c`) — `CalendarDeleteConfirmationTests.cs` Zeile 67; schlägt ohne die Abbruchprüfung jetzt fehl |
| Hinweis: fünfte UTC-Stelle | **Behoben** (`eea212e`) — `RecipePage.razor` Zeile 292 |

Zusätzlich verwirft `Edit` veraltete Antworten, wenn zwei Termine schnell nacheinander geöffnet werden (`Calendar.razor` Zeilen 294 und 316–321). Die Daten zweier Termine vermischen sich damit nicht mehr.

## Prüfung der Scope-Erweiterungen

| Erweiterung | Umsetzung |
|---|---|
| (1) Testfehler T1 und T2 | **Umgesetzt** |
| (2) Demo-Termine im laufenden Monat | **Umgesetzt** — `DemoDataSeeder.cs` Zeilen 241–246 |
| (3) Rohtext `:t` | **Umgesetzt** — `Calendar.razor` Zeilen 111 und 128 |
| (4) Doppelte `ToLocalTime()`-Umrechnung | **Umgesetzt** — kein Aufruf in `Calendar.razor`, `ScheduledRecipes.razor` und `CalendarEventDialog.razor`, durch den Guard-Test abgesichert; Monatsgrenzen in `Calendar.razor` Zeilen 209–210 |
| (5) Termindialog, Serien und `ScheduledRecipes.razor` | **Teilweise** — Aufgaben 1 und 2; alles Übrige ist umgesetzt |
| (5) Warnhinweis vor dem Löschen einer Serie | **Umgesetzt** — `Calendar.razor` Zeilen 363–387; Einzellöschung ausgelagert in Issue #291 (offen) |
| (6) „Heute“ in Ortszeit | **Umgesetzt** — `Calendar.razor` Zeilen 180 und 182, `ScheduledRecipes.razor` Zeilen 104 und 221, `CalendarEventDialog.razor` Zeile 660, `CalendarController.cs` Zeilen 38–39, `RecipePage.razor` Zeile 292 |

Zu (6) wurden alle `.razor`- und `.cs`-Dateien in `Rezepte.Web` nach `UtcNow`, `DateTime.Now` und `DateTime.Today` durchsucht. Die verbleibenden `UtcNow`-Stellen sind Zeitstempel, Ablaufzeiten und Dateinamen, keine Tagesbestimmung.

## Testabdeckung der neuen Änderungen

Geprüft durch einzeln eingebaute Fehler in einer Kopie außerhalb des Repositories; ausgeführt wurden jeweils die 56 Tests zu Kalender und „Geplante Rezepte“:

| Eingebauter Fehler | Erkannt? |
|---|---|
| `Edit` sucht wieder nur nach der Termin-Id | ja |
| Veraltete Antwort wird nicht verworfen | ja |
| Serie öffnet den Dialog trotz gescheiterter Abfrage | ja |
| Abbruchprüfung beim Löschen fehlt | ja |
| Abschalten der Wiederholung sendet wieder den Serienbeginn | ja |
| Validierungsmeldungen vertauscht | ja, beide Tests |
| Eintrag einer Validierungsmeldung fehlt in `UiStrings.resx` | ja |
| `ScheduledRecipes` sendet wieder einen Zeitzonenversatz | ja |
| `GET api/calendar/{id}` ohne Besitzerfilter | ja |
| Endpunkt `GET api/calendar/{id}` fehlt | ja |
| `ToLocalTime()` im Termindialog | ja |
| `Calendar.razor` übergibt wieder das angezeigte Datum als Serienbeginn | **nein** |
| „Termin erstellen“ verwirft eine laufende Bearbeiten-Abfrage nicht | **nein** |
| Eintrag `EditEventLoadFailed` fehlt in `UiStrings.resx` | **nein** |

**Die erste Lücke wiegt am schwersten:** Sie ist genau der ursprüngliche Fehler aus `787432c`. Mit diesem eingebauten Fehler verschiebt eine reine Portionsänderung den Serienbeginn vom 27.12.2026 auf den 10.01.2027, und alle Tests im Repository bestehen. Es fehlt ein Test, der ein späteres Vorkommen öffnet, unverändert speichert und danach den Serienbeginn prüft (Code-Review, Befund 8).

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
- [x] Tests aus H2 und H5 auf eigene Verzeichnisse umgestellt — `PluginManagerTests.cs`; Health-Tests bestehen
- [x] Erweiterungspunkt `PrepareApplicationDirectory` — `RezepteAppFixture.cs` Zeile 502, überschrieben in `PluginWorkspaceAppFixture.cs` Zeile 66
- [x] `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` und `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` — `PluginWorkspaceBrowserTests.cs` Zeilen 49 und 116
- [x] Analyseergebnisse zu T1 und T2 — `plan.md` Zeilen 95 und 131

### Abnahme, Dokumentation und Ausschlüsse

- [x] Browser-Suite mit Bestandsvergleich — eigener Lauf; Screenshot-Skript zuletzt in `review.3.md`, `PWDEBUG=1` je Stack in `review.4.md`
- [x] `Docs/testing.md` Zeilen 37–53, `Docs/screenshot-generation.md` Zeilen 17 und 73, `Docs/help/os-interface-tests.md` Zeilen 66 und 261
- [x] Scope-Erweiterungen und die geänderte `PUT`-Schnittstelle in `plan.md` ergänzt — Zeilen 392 und 394–402
- [x] Ausschlüsse 1, 2, 3, 6 und 7 eingehalten — `.github`, `package.json` und die Fixtures aus Ausschluss 7 sind im Diff unverändert

## Hinweise

- **Entscheidung nötig, bewusst geändertes Datum bei einer Serie:** Wer bei einem späteren Termin das Datum ändert, verschiebt den Beginn der ganzen Serie, und alle früheren Termine verschwinden ohne Warnung. Nachgestellt: 10.01. auf 11.01.2027 geändert, die drei Termine bis dahin sind weg. Der Code und ein Test legen dieses Verhalten fest, `requirement.md` regelt den Fall nicht, und Issue #291 schließt das Verschieben einzelner Termine aus. **Empfehlung:** vor dem Speichern warnen, wie beim Löschen.
- **Eingaben können verloren gehen:** Trifft die verspätete Antwort zu Termin A ein, während Dialog B offen ist, werden bereits geänderte Eingaben in B auf die Ausgangswerte zurückgesetzt (nachgestellt). Grund ist das erneute Rendern, das `OnParametersSetAsync` im Dialog auslöst (Zeilen 318–338). Gespeicherte Daten sind nicht betroffen; es braucht zwei schnelle Klicks und eine langsame Antwort.
- **Release Notes:** Die geänderte `PUT`-Schnittstelle (`recipeId` fehlt → Zuordnung wird gelöscht) muss laut `plan.md` Zeile 392 in die Release Notes. In `Docs/RELEASE_NOTES.md` steht sie noch nicht.
- **Pflichtangaben im PR unvollständig:** `plan.md` Zeilen 384–392 nennen weder die übrigen Scope-Erweiterungen noch Issue #291.
- **`requirement.md` nicht eingecheckt:** Die Erweiterungen drei bis sechs stehen nur in der Arbeitskopie. Der eingecheckte `plan.md` verweist bereits darauf.
- **Veraltete Aussagen in `plan.md`:** Zeile 402 nennt vier statt fünf UTC-Stellen (`RecipePage.razor` fehlt). Dazu kommen Zeile 435 („ändert keinen Benutzerfluss“) sowie Zeilen 326 und 377 (Screenshots zurücksetzen; `calendar.png` wurde bewusst neu eingecheckt).
- **Bekannte Lücken:** Die Aufgaben 1, 2, 4, 24 und 44 der Tabelle bleiben offen. Ihre Bewertung als vertretbar steht unverändert in `review.6.md`.
