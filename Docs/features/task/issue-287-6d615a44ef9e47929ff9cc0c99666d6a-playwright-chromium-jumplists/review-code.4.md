# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurden auftragsgemäß die drei Commits `3b245a3`, `d31eec3` und `33ae28b`, Iteration 4. 12 Befunde: 3 hoch, 4 mittel, 5 niedrig.

- **Zeitzonenkorrektur:** Das Entfernen von `ToLocalTime()` ist richtig. Es gibt keinen Fall, in dem die alte Umrechnung nötig war. An anderen Stellen wird der aktuelle Tag aber weiterhin in UTC bestimmt (Befund 7).
- **Wöchentliche Wiederholung:** Die neue Checkbox macht Wochenserien erstmals über die Oberfläche nutzbar. Dadurch werden zwei ältere Fehler wirksam: Das Bearbeiten einer Serie kann frühere Termine löschen (Befund 1), und der erste Termin erscheint doppelt (Befund 4).
- **Tests:** Zwei Tests hängen von der Umgebung oder vom Datum ab und werden fehlschlagen (Befunde 2 und 3). Ohne Zeitzonenversatz erkennen die Regressionstests den alten Fehler nicht (Befund 6).
- **Rezept-Zuordnung beim Update:** Korrekt und mit dem Anlegen konsistent. Kein Aufrufer wurde übersehen.

Ausgeführt mit einem Export von `33ae28b` außerhalb des Repositories (Release):

| Lauf | Ergebnis |
|------|----------|
| Die fünf betroffenen Testklassen, unverändert (deutsches Windows, UTC+1) | 32 bestanden |
| Dieselben Tests mit invarianter Kultur | 31 bestanden, 1 fehlgeschlagen (Befund 2) |
| Zeitzonentests gegen den alten, fehlerhaften Code, UTC+1 | 4 fehlgeschlagen, 2 bestanden: der Fehler wird erkannt |
| Zeitzonentests gegen den alten, fehlerhaften Code, Versatz 0 | 5 bestanden, 1 übersprungen: der Fehler bleibt unbemerkt (Befund 6) |
| Zeitzonentests gegen den neuen Code, America/New_York | 3 fehlgeschlagen (Befund 7) |

Die Zeitzonen wurden im Testprozess simuliert, die invariante Kultur über `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`. Ein Lauf unter Linux war hier nicht möglich. Nicht ausgeführt wurden die übrigen Unit-Tests und die Browsertests.

## Antworten auf die Prüffragen

### Ist das Entfernen von `ToLocalTime()` in allen Fällen richtig?

**Ja.** Der Dialog speichert Datum und Tageszeit so, wie sie eingegeben wurden, ohne Zeitzone. Der Server liefert sie ebenso zurück.

- **Nutzer in anderer Zeitzone als der Server:** Der Code läuft auf dem Server (`InteractiveServer`). `ToLocalTime()` kannte daher nie die Zeitzone des Nutzers, sondern nur die des Servers. Jetzt erscheint immer die eingegebene Uhrzeit.
- **Sommer-/Winterzeit oder andere Serverzeitzone:** Ohne Umrechnung bleibt 18:00 immer 18:00.
- **Andere Schreibwege:** Der Demo-Seeder nutzt `CreateEventAsync`. Der Backup-Import übernimmt die Werte unverändert (`ExportService.cs:1062`). Beide speichern keine UTC-Uhrzeiten.
- **Monatsgrenzen:** Sie werden jetzt ohne Zeitzonenangabe übertragen und passen damit zum Vergleich in `CalendarService`.

Termine, die der alte Fehler beim Speichern bereits verschoben hat, bleiben verschoben. Sie lassen sich nicht automatisch erkennen.

### Ist die Rezeptprüfung beim Update konsistent mit dem Anlegen?

**Ja.** Beide Methoden prüfen mit `GetByIdAsync(userId, recipeId)`, also nur gegen eigene Rezepte, und melden „Recipe not found“. Leere Werte werden in beiden Fällen zu `null`. Beim Update wird vor jeder Änderung geprüft, ein Fehler hinterlässt also keinen Teilstand. Wird ein Rezept gelöscht, setzt die Datenbank die Zuordnung auf `null`; der Termin bleibt bearbeitbar. Ein Unterschied besteht nur bei den Portionen (Befund 10).

### Gibt es Regressionen für bestehende Aufrufer?

**Nein.** `UpdateEventAsync` wird nur von `CalendarController.cs:79` und den Tests aufgerufen, `PUT api/calendar/{id}` nur von `CalendarEventDialog.razor:413` (Suche in `.cs`, `.razor`, `.js`, `.ts`, `.mjs`). Ein externer Client, der `recipeId` nicht mitsendet, würde die Zuordnung jetzt entfernen. Ein solcher Client ist im Repository nicht vorhanden.

### Fehlt die Checkbox im Inline-Zweig?

**Ja, aber ohne Auswirkung.** Beide Verwendungen des Dialogs setzen `Modal="true"` (`Calendar.razor:147`, `RecipePage.razor:230`). Der Inline-Zweig wird nie angezeigt und enthielt auch vorher keine Wochentage. Beim Speichern bliebe eine vorhandene Wiederholung dort erhalten. Siehe Befund 12.

## Befunde

### Calendar.razor (Calendar)

- **1. Datenverlust beim Bearbeiten einer Serie (hoch)** — `Edit` (Zeilen 279–289) übergibt als Startdatum den ersten Termin der Serie im angezeigten Monat, nicht den Beginn der Serie. Beim Speichern wird dieses Datum zum neuen Serienbeginn, und alle früheren Termine verschwinden.

  Nachgestellt: Serie ab 28.12.2026 angelegt, zum Januar gewechselt, Termin geöffnet und ohne Änderung gespeichert. Danach beginnt die Serie am 04.01.2027. Der Fehler ist älter, war bisher aber nicht erreichbar, weil die Oberfläche keine Serien anlegen konnte.

  Empfehlung: Das gespeicherte `StartDate` in `CalendarController.Get` mitliefern und in `Edit` statt `Occurrence.Date` verwenden. Test: Serie im Folgemonat ohne Änderung speichern, Startdatum bleibt gleich.

- **7. Aktueller Tag weiterhin in UTC (mittel)** — Der Commit stellt Termine auf Ortszeit um, der Vergleichstag stammt aber an mehreren Stellen noch aus `DateTime.UtcNow`:
  - `Calendar.razor:166`: angezeigter Monat, hier steht auch noch ein `ToLocalTime()`
  - `Calendar.razor:168`: Grenze für vergangene Tage
  - `ScheduledRecipes.razor:100`: Abfragezeitraum, während `GetDayLabel` in Zeile 217 `DateTime.Now` verwendet
  - `CalendarEventDialog.razor:627`: Vorgabedatum neuer Termine
  - `CalendarController.cs:38–39`: Standardzeitraum ohne Parameter

  Folge in Deutschland: Zwischen 0 und 1 Uhr (Sommer: 2 Uhr) gilt noch der Vortag. Am Monatsersten öffnet der Kalender den Vormonat, neue Termine erhalten das Datum von gestern, und „Geplante Rezepte“ zeigt den Vortag statt des übernächsten Tages. Auf einem Server westlich von UTC öffnet der Kalender immer den Vormonat (nachgestellt mit America/New_York: „November 2026“ statt „Dezember 2026“).

  Empfehlung: Überall den bereits registrierten `TimeProvider` verwenden und den Tag mit `GetLocalNow().Date` bestimmen, wie in `DemoDataSeeder.cs:241`. Damit werden auch die Tests vom echten Datum unabhängig (Befund 3).

### CalendarEventDialogTests.cs (CalendarEventDialogTests)

- **2. Test hängt von der Kultur der Maschine ab (hoch)** — `Render_ShouldShowLocalizedWeekdayNames_NotRawEnglishEnumNames` (Zeilen 107–114) erwartet „Montag“, setzt aber keine Kultur. Mit invarianter Kultur schlägt er fehl: Der Dialog zeigt „Monday“. Die CI läuft auf `ubuntu-latest`, und kein Workflow setzt eine deutsche Kultur. Der Test wird dort sehr wahrscheinlich fehlschlagen und den Testschritt blockieren.

  Das betrifft auch die Anwendung: `GetWeekDayName` (`CalendarEventDialog.razor:459`) nutzt `CurrentCulture`, und die Anwendung legt nirgends eine Kultur fest. Auf einem Server ohne deutsche Kultur bleiben die Wochentage englisch.

  Empfehlung: Im Test `CultureInfo.CurrentCulture` auf `de-DE` setzen und danach zurücksetzen. Für die Anwendung entscheiden, ob `Program.cs` die Kultur fest auf `de-DE` setzt.

- **11. Lücken in den Dialogtests (niedrig)**
  - Der Rezepttest (Zeile 70) schreibt in das visuell verborgene Eingabefeld. Die sichtbaren Wege „Ändern“ und „Entfernen“ sind ungetestet.
  - `"recurrenceDays":1` (Zeile 99) träfe auch auf 16 oder 127 zu.
  - Es fehlt ein Test, dass das Bearbeiten einer Wochenserie die Wiederholung erhält.

  Empfehlung: Über die Schaltflächen testen, das gesendete JSON auswerten statt Text zu suchen und den fehlenden Fall ergänzen.

### CalendarPageDateTimeTests.cs (CalendarPageDateTimeTests)

- **3. Test schlägt an den letzten beiden Tagen jedes Monats fehl (hoch)** — `Calendar_Edit_ShouldPrefillTheSavedLocalDateAndTime` legt den Termin zwei Tage vor Monatsende an (Zeile 106). Ab dem vorletzten Tag liegt er in der Vergangenheit, und der Kalender blendet ihn aus. Das nächste Mal tritt das am 30.12.2026 auf. Nachgestellt mit einem Termin am Vortag: Zeile 111 schlägt nach 10 Sekunden fehl.

  Zusätzlich sind alle drei Tests kurz nach Mitternacht am Monatsersten unzuverlässig, weil sie `DateTime.Today` verwenden, die Komponente aber UTC. Der Testname nennt außerdem die Uhrzeit, geprüft wird nur das Datum.

  Empfehlung: Feste Daten über `TimeProvider` verwenden (Befund 7). Als Sofortmaßnahme den Termin im Folgemonat anlegen, wie im Test ab Zeile 75. Die Tageszeit mitprüfen.

- **6. Kein Schutz in der CI (mittel)** — Die Tests hier und in `ScheduledRecipesDateTimeTests.cs` erkennen den alten Fehler nur auf Maschinen mit Zeitzonenversatz. Bei Versatz 0 besteht jeder ausgeführte Test auch mit dem alten Code (siehe Tabelle). Kein Workflow setzt `TZ`, und GitHub-Runner laufen üblicherweise in UTC. Eine Rückkehr des Fehlers bliebe dort unbemerkt.

  Empfehlung: Im Testschritt der Workflows `TZ: Europe/Berlin` setzen. Für die Monatsgrenzen zusätzlich mit `ApiClientTestFactory` prüfen, dass `from` und `to` ohne „Z“ gesendet werden. Das funktioniert in jeder Zeitzone.

### CalendarService.cs (CalendarService)

- **4. Erster Termin einer Serie erscheint doppelt (mittel)** — `GetOccurrencesAsync` fügt den Starttermin immer als Einzeltermin hinzu (Zeilen 181–185) und bei passendem Wochentag noch einmal über die Serie (Zeilen 187–205). Nachgestellt über den Dialog: Eine Montagsserie ab Montag, 28.12.2026, zeigt an diesem Tag zwei Termine. Das betrifft den Normalfall und auch „Geplante Rezepte“.

  `CalendarServiceTests.cs:347–350` schreibt dieses Verhalten als erwartet fest (eingefrorener Fehler).

  Empfehlung: Den Einzeltermin nur hinzufügen, wenn die Serie den Starttag nicht selbst erzeugt. Die Erwartung im Test auf einen Eintrag korrigieren.

- **10. Fehlende Validierung beim Update (niedrig, vorbestehend)** — `CreateEventAsync` lehnt Portionen ≤ 0 ab (Zeile 78), `UpdateEventAsync` (Zeilen 121–141) nicht. Das Eingabefeld begrenzt den Wert nur über `min="1"`, geprüft wird das beim Speichern nicht.

  Empfehlung: Portionen- und Rezeptprüfung in eine gemeinsame private Methode auslagern und in beiden Methoden verwenden.

### CalendarEventDialog.razor (CalendarEventDialog)

- **5. Wochentage ohne Checkbox bleiben wirkungslos (mittel)** — Die Wochentage sind auch dann auswählbar, wenn „Wöchentlich wiederholen“ nicht angehakt ist (Zeilen 122–138). Beim Speichern entscheidet nur die Checkbox (Zeile 385). Nachgestellt: „Montag“ ohne Checkbox speichert die Auswahl, erzeugt aber keine Serie und keinen Hinweis. Genau diesen Ablauf hatte die Usability-Review bemängelt. Umgekehrt ergibt die Checkbox ohne Wochentag ebenfalls nur einen Einzeltermin.

  Empfehlung: Die Wochentage nur bei aktivierter Checkbox anzeigen, den Wochentag des Startdatums vorbelegen und das Speichern ohne Wochentag mit einer Meldung ablehnen.

- **9. Wochentage nicht mit ihren Feldern verknüpft (niedrig)** — Die Beschriftungen der Wochentage (Zeilen 133–134) haben weder `id` noch `for`. Ein Klick auf „Montag“ wählt den Tag nicht aus. Bei den Tageszeiten wurde derselbe Fehler behoben.

  Empfehlung: `id` und `for` je Wochentag ergänzen, zum Beispiel `weekday-@wd`.

- **12. Toter Code (niedrig, vorbestehend)** — Der Inline-Zweig (Zeilen 150–203) wird nirgends verwendet. Der Commit pflegt ihn mit vier neuen `id`-Werten weiter, die neue Checkbox fehlt dort aber.

  Empfehlung: Den Zweig und den Parameter `Modal` entfernen.

### CalendarDateTimeWireFormatTests.cs (CalendarDateTimeWireFormatTests)

- **8. Tests prüfen nur .NET (niedrig)** — Beide Tests (Zeilen 23 und 39) rufen keinen Code der Anwendung auf, sondern nur `DateTime.ToString("o")` und `ToUniversalTime()`. Sie bestehen auch mit dem alten, fehlerhaften Code.

  Empfehlung: Die Klasse löschen und durch den Test der gesendeten Monatsgrenzen aus Befund 6 ersetzen.

## Ohne Befund

- `CalendarController.cs`, `ICalendarService.cs`: Der neue Parameter wird korrekt durchgereicht.
- `CalendarServiceTests.cs`, neue Update-Tests (Zeilen 240–292): Sie prüfen Ändern, Entfernen und unbekanntes Rezept sinnvoll und unabhängig von Zeit und Zeitzone.
- `CalendarEventDialogTests.cs`: Der Test zur Verknüpfung der Tageszeiten ist aussagekräftig.
- `UiStrings.resx`: Der neue Text ist vorhanden.
- `Docs/screenshots/calendar.png`: Die Demo-Termine erscheinen mit 18:00 Uhr.

## Hinweis

Die Befunde der vorigen Iteration stehen in `review-code.3.md` und wurden hier nicht erneut geprüft.

## Geprüfte Dateien

Vollständig gelesen:

- `Rezepte.Tests/Components/CalendarEventDialogTests.cs`
- `Rezepte.Tests/Components/CalendarPageDateTimeTests.cs`
- `Rezepte.Tests/Components/ScheduledRecipesDateTimeTests.cs`
- `Rezepte.Tests/Services/CalendarDateTimeWireFormatTests.cs`
- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/ScheduledRecipes.razor`
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`
- `Rezepte.Web/Controllers/CalendarController.cs`
- `Rezepte.Web/Services/CalendarService.cs`
- `Docs/screenshots/calendar.png`

Nur die geänderten Abschnitte und ihr Umfeld gelesen:

- `Rezepte.Tests/Services/CalendarServiceTests.cs`
- `Rezepte.Web/Resources/UiStrings.resx`
- `Rezepte.Web/Services/ICalendarService.cs`
