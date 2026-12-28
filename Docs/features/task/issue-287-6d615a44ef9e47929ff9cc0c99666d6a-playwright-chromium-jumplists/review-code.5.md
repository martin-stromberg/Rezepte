# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurden auftragsgemäß die acht Commits `787432c`, `28fa7de`, `7a24097`, `db70744`, `14d4d03`, `12f515e`, `a0c273e` und `0404c68`, Iteration 5. 14 Befunde: 1 hoch, 7 mittel, 6 niedrig.

- **In Ordnung:** der neue Endpunkt, die Dedup-Logik, die Wochentagsprüfung, die Label-Verknüpfung und die Kompatibilität von `SeriesStartDate`.
- **Serie bearbeiten:** Im Normalfall bleibt der Serienbeginn erhalten. In vier Fällen speichert der Dialog weiterhin falsche Daten (Befunde 1 bis 4).
- **Ortszeit statt UTC:** Die Umstellung hat in „Geplante Rezepte“ einen neuen Fehler erzeugt (Befund 5), und eine fünfte Stelle wurde übersehen (Befund 6).
- **Tests:** Der Test für das abgelehnte Löschen besteht auch dann, wenn trotzdem gelöscht wird (Befund 7).

Ausgeführt mit einem Export von `0404c68` außerhalb des Repositories (Release, deutsches Windows, UTC+1). Andere Zeitzonen wurden im Testprozess simuliert.

| Lauf | Ergebnis |
|------|----------|
| Die sieben Kalender-Testklassen, UTC+1 und UTC−5 | je 41 bestanden |
| Dieselben Tests, UTC+0 | 40 bestanden, 1 übersprungen |
| Dieselben Tests mit invarianter Kultur | 40 bestanden, 1 fehlgeschlagen (Befund 11) |
| Dedup gegen ein Referenzmodell, 85.248 Kombinationen | keine Abweichung |
| Eigene Tests zu den Befunden 1 bis 5, 9 und 12 | Fehler jeweils nachgestellt |

Nicht ausgeführt wurden die übrigen Unit-Tests und die Browsertests. Das Verhalten von `confirm()` in einem echten Browser wurde nicht getestet.

## Antworten auf die Prüffragen

### Ist `GET api/calendar/{id}` sicher?

**Ja.** `[Authorize]` gilt für den ganzen Controller, und `GetEventAsync` filtert nach `Id` und `UserId`. Über HTTP geprüft:

- eigener Termin: 200
- fremder und unbekannter Termin: beide 404 und damit nicht unterscheidbar
- ohne Token: 401

`PUT` und `DELETE` antworten bei fremden Terminen weiterhin mit 400 statt 404. Das ist älter und verrät ebenfalls nichts.

### Ist die Erkennung „Datum unverändert“ zuverlässig?

**Der Vergleich selbst ja, die Folgerung daraus nicht immer.**

- **Datum geändert und wieder zurückgestellt:** Gilt als unverändert, der Serienbeginn bleibt. Das ist richtig.
- **Zwei Vorkommen mit gleichem Datum:** Innerhalb einer Serie gibt es das nach der Dedup-Korrektur nicht mehr. Verschiedene Termine haben eigene Ids.
- **Uhrzeit oder `Kind`:** Kein Problem, beide Werte sind reine Tagesdaten.
- **Einschränkung:** Eine Serie lässt sich nicht auf das gerade angezeigte Datum als neuen Beginn setzen, weil das als unverändert gilt.
- **Falsches Ergebnis:** beim Abschalten der Wiederholung (Befund 3), bei fehlgeschlagener Abfrage (Befund 1) und wenn das angezeigte Datum nicht zum angeklickten Termin gehört (Befund 2).

### Ist die Dedup-Logik für alle `from`/`to` korrekt?

**Ja.** Liegt `from` nach dem Starttag, beginnt die Schleife danach und erreicht ihn nie. Liegt `from` am Starttag, aber nach der Uhrzeit, fehlt der Termin zu Recht in beiden Zweigen. Das Referenzmodell deckte alle 128 Wochentagskombinationen, drei Uhrzeiten und Zeiträume vor, auf und nach dem Starttag ab.

### Ist der Source-Scan-Guard robust?

**Teilweise.** Den ursprünglichen Fehler hätte er gefunden: Im alten Stand gab es 11 Zeilen mit einem solchen Aufruf in `Calendar.razor` und eine in `ScheduledRecipes.razor`. Zeilenumbrüche, `?.` und String-Interpolation erkennt er. Die Lektion aus `ChromiumLaunchScanner` zu `//` in Strings fehlt (Befund 9).

### Ist `confirm()` zuverlässig?

**Im Normalfall ja.** Der Aufruf entspricht den drei vorhandenen Stellen (`RecipeEdit.razor:385`, `BackupRestore.razor:303`, `ExportFilesList.razor:116`). `@onclick:stopPropagation` wirkt im Browser, bevor der Server den Klick verarbeitet; eine Race Condition gibt es dort nicht. Bei Ablehnung, Abbruch oder Fehler wird nicht gelöscht. Eine Lücke bleibt bei langer Wartezeit (Befund 10).

### Ist die Änderung rückwärtskompatibel?

- **`SeriesStartDate`:** Ja. Das Feld ist optional und steht am Ende. `RecipePage.razor:289` verwendet benannte Argumente, und kein Aufrufer zerlegt den Record.
- **`RecipeId` in `UpdateCalendarEventDto`:** Im Repository ist nur der Dialog Aufrufer, und er sendet das Feld. Für externe Clients ist es eine brechende Änderung. `plan.md` beschreibt das zutreffend.

## Befunde

### Calendar.razor (Calendar)

- **1. Serie wird bei fehlgeschlagener Abfrage weiterhin verschoben (hoch)** — Schlägt `GET api/calendar/{id}` fehl, öffnet `Edit` den Dialog trotzdem mit den Daten des Vorkommens, aber ohne `SeriesStartDate` (Zeilen 309–319). Der Dialog setzt dann das angezeigte Datum als Serienbeginn ein (`CalendarEventDialog.razor:326`). Beim Speichern verschwinden alle früheren Termine ohne Hinweis, also genau der Datenverlust, den `787432c` beheben soll. Nachgestellt mit Antwort 500: Das `PUT` enthält das angezeigte Datum.

  Empfehlung: Den Ersatzweg entfernen. Bei einem Fehler den Dialog nicht öffnen und eine lokalisierte Meldung anzeigen.

- **2. Der Dialog zeigt nicht den angeklickten Termin (mittel)** — `Edit` erhält nur die `EventId` und nimmt das erste Vorkommen des Monats (Zeile 281). Nachgestellt: Klick auf den Termin am 28.12. zeigt den 27.12. Die Kommentare in `CalendarEventDialog.razor:300` und `CalendarEventDto.cs` sprechen dagegen vom angeklickten Vorkommen.

  Korrigiert der Nutzer das Datum auf den angeklickten Tag, gilt das als bewusste Änderung: Der Serienbeginn wandert dorthin, und frühere Termine gehen verloren. Die Zeile ist älter, die neue Logik baut aber auf ihr auf.

  Empfehlung: In den Zeilen 109 und 126 das Vorkommen `it` übergeben und dessen Datum verwenden.

- **4. Schnelles Bearbeiten zweier Termine vermischt die Daten (mittel)** — `editingid` wird vor dem neuen `await` gesetzt (Zeile 280), `editingEvent` erst danach. Klickt der Nutzer auf A und dann auf B und kommt die Antwort für A zuletzt, hat der Dialog die Id von B mit den Daten von A. Nachgestellt: Das `PUT` auf B enthält die Portionen von A. Ebenso kann „Termin erstellen“ während der Abfrage mit den Daten von A gefüllt werden.

  Empfehlung: `editingid`, `editingEvent` und `showForm` erst nach der Antwort gemeinsam setzen und veraltete Antworten verwerfen, zum Beispiel über einen Zähler.

- **10. Bestätigung nach mehr als einer Minute wirkt nicht (niedrig)** — JS-Aufrufe laufen in Blazor Server nach einer Minute ab (`JSInteropDefaultCallTimeout`, hier unverändert `00:01:00`). Klickt der Nutzer erst danach auf „OK“, wird nichts gelöscht, und es erscheint keine Meldung; der Abbruch landet nur im Log (Zeilen 342–345). Außerdem blockiert `confirm()` das Browser-JavaScript, sodass die Verbindung vorher abreißen kann. Aus dem Frameworkverhalten abgeleitet, nicht im Browser nachgestellt. Betrifft auch die drei älteren Stellen.

  Empfehlung: Für diesen Aufruf `Timeout.InfiniteTimeSpan` übergeben oder bei einem Abbruch eine Meldung anzeigen. Langfristig einen eigenen Blazor-Dialog verwenden.

### CalendarEventDialog.razor (CalendarEventDialog)

- **3. Abschalten der Wiederholung verschiebt den Termin auf den Serienbeginn (mittel)** — Entfernt der Nutzer bei einem späteren Vorkommen „Wöchentlich wiederholen“ und lässt das Datum stehen, sendet Zeile 440 den Serienbeginn. Nachgestellt: Angezeigt wird der 09.06., gespeichert wird ein Einzeltermin am 05.05. Der sichtbare Termin verschwindet ohne Hinweis. Neu durch `787432c`; vorher wurde das angezeigte Datum gesendet.

  Empfehlung: Den Serienbeginn nur senden, wenn der Termin weiterhin wöchentlich ist, sonst `form.StartDate`. Einen Test ergänzen.

- **12. Leeres Datumsfeld wird als 01.01.0001 gespeichert (niedrig, vorbestehend)** — Leert der Nutzer das Datum, setzt Blazor `DateTime.MinValue`. Das gilt als bewusste Änderung und wird gesendet (nachgestellt). Ein Einzeltermin ist danach praktisch unauffindbar. Die neue Validierung in `SubmitForm` (Zeilen 397–407) prüft das nicht.

  Empfehlung: Dort zusätzlich ein leeres Datum mit einer Meldung ablehnen.

### ScheduledRecipes.razor (ScheduledRecipes)

- **5. Abfragezeitraum ist jetzt um den Zeitzonenversatz verschoben (mittel)** — Zeile 100 verwendet seit `12f515e` `DateTime.Now.Date`. Dieser Wert hat `Kind = Local`, Zeile 102 sendet ihn deshalb mit Versatz, etwa `+02:00`. ASP.NET Core rechnet solche Query-Werte in UTC um, `CalendarService` vergleicht sie aber mit Ortszeit. In der deutschen Sommerzeit beginnt der Zeitraum dadurch gestern um 22:00 Uhr.

  Folge: Ein „Nachts“-Termin (22:00) von gestern steht im Sommer weiter unter „Geplante Rezepte“. Nachgestellt mit UTC+2. Bei UTC+1 betrifft es Termine ab 23:00 Uhr. Mit der Zeile vor `12f515e` tritt der Fehler nicht auf.

  Empfehlung: `DateTime.SpecifyKind(DateTime.Now.Date, DateTimeKind.Unspecified)` verwenden, wie sinngemäß in `Calendar.razor:197`. Damit bestehen die eigenen Tests. Zusätzlich testen, dass `from` und `to` ohne „Z“ und ohne Versatz gesendet werden.

### RecipePage.razor (RecipePage)

- **6. Fünfte UTC-Stelle übersehen (mittel)** — Zeile 292 belegt das Datum beim Einplanen eines Rezepts weiterhin mit `DateTime.UtcNow.Date` vor. In Deutschland steht dort zwischen 0 und 1 Uhr (Sommer: 2 Uhr) der Vortag. Es ist derselbe Dialog und derselbe Fehler, den `12f515e` an vier Stellen behebt. Eine Suche nach `UtcNow.Date` in `.cs` und `.razor` ergab keine weitere Stelle.

  Empfehlung: Auf `DateTime.Now.Date` umstellen und die Angabe „an vier Stellen“ in `plan.md` anpassen.

### CalendarDeleteConfirmationTests.cs (CalendarDeleteConfirmationTests)

- **7. Test für das abgelehnte Löschen ist wirkungslos (mittel)** — `Delete_OfRecurringOccurrence_WhenDeclined_ShouldKeepTheSeries` (Zeile 62) wartet nicht auf den Klick-Handler und fragt den Server sofort ab. Gegenprobe: Ohne `if (!confirmed) return;` in `Calendar.razor:347` wird trotz Ablehnung gelöscht, und der Test besteht trotzdem (3 von 3 Läufen).

  Empfehlung: `await cut.Find(...).ClickAsync(new())` verwenden. Damit schlägt der Test bei der Gegenprobe fehl und besteht mit dem echten Code (geprüft).

### Fehlende Tests zu `787432c` (Calendar.razor, CalendarController.cs)

- **8. Der eigentliche Fehlerfall ist ungetestet (mittel)** — Die neuen Tests prüfen nur den Dialog mit einem fertig übergebenen `SeriesStartDate`. Gegenprobe: Übergibt `Calendar.Edit` den Serienbeginn nicht mehr (Zeile 307), bestehen weiterhin alle Kalendertests. Für `GET api/calendar/{id}` gibt es keinen Test, auch nicht für fremde Termine.

  Empfehlung: Mit `SqliteFileWebApplicationFactory` ergänzen:
  - Serie im Folgemonat öffnen und unverändert speichern; der Serienbeginn bleibt gleich
  - Endpunkt für eigenen, fremden und unbekannten Termin

### CalendarOccurrenceLocalTimeGuardTests.cs (CalendarOccurrenceLocalTimeGuardTests)

- **9. Guard übersieht Aufrufe hinter `//` in Strings (niedrig)** — `CommentPattern` (Zeile 27) entfernt alles ab `//`, auch in URLs und im Razor-Markup. Nachgestellt: `<a href="https://…">@it.Occurrence.ToLocalTime()</a>` wird nicht gemeldet. Derzeit enthält keine der beiden Dateien eine solche Zeile. Weitere Lücken:
  - `TimeZoneInfo.ConvertTimeFromUtc(...)` und `.LocalDateTime` werden nicht erkannt.
  - `CalendarEventDialog.razor` verarbeitet dasselbe Datum, wird aber nicht geprüft.
  - Nennungen in `@* *@` und `/* */` lösen einen Fehlalarm aus.
  - Anders als in `ChromiumLaunchGuardTests` prüft kein Test die Erkennung selbst.

  Empfehlung: Nur ganze Kommentarzeilen entfernen (`^\s*//.*$`) sowie `@* *@` und `/* */`. Den Dialog und die beiden weiteren Umrechnungen aufnehmen und die Erkennung mit Positiv- und Negativbeispielen testen.

### CalendarEventDialogTests.cs (CalendarEventDialogTests)

- **11. Wochentagstest schlägt mit invarianter Kultur weiterhin fehl (niedrig)** — Laut Kommentar (Zeilen 144–146) macht das Festlegen auf `de-DE` den Test auch bei invarianter Globalisierung deterministisch. Das stimmt nicht: `new CultureInfo("de-DE")` (Zeile 151) wirft dort `CultureNotFoundException` (nachgestellt). Für eine nur abweichende Kultur, vermutlich auch auf den CI-Runnern, reicht die Korrektur aus. Der Workflow aktiviert den invarianten Modus nicht.

  Empfehlung: Den Kommentar berichtigen oder den Test in diesem Modus überspringen. `NotBe("Monday")` in Zeile 163 ist nach `Be("Montag")` überflüssig.

- **13. Validierungstests unterscheiden die Meldungen nicht (niedrig)** — Beide Tests (Zeilen 115 und 133) prüfen nur, dass irgendein Text erscheint. Vertauschte Meldungen oder ein fehlender Eintrag in `UiStrings.resx` fallen nicht auf.

  Empfehlung: Den jeweils erwarteten Text prüfen.

### CalendarService.cs (CalendarService)

- **14. Ungenutzte Variable (niedrig, vorbestehend)** — `cursor` (Zeile 190) wird nie gelesen.

  Empfehlung: Entfernen.

## Ohne Befund

- `CalendarController.cs`: Der Standardzeitraum in Ortszeit ist richtig, die Werte bleiben im Prozess und werden nicht umgerechnet.
- `CalendarServiceTests.cs`: Die Erwartung ist auf einen Eintrag für den Starttag korrigiert.
- `CalendarPageDateTimeTests.cs`: Der Test hängt nicht mehr vom Monatsende ab.
- `UiStrings.resx`: Alle drei neuen Texte sind vorhanden und werden verwendet.
- `28fa7de`: Hebt die versehentliche Umbenennung aus `787432c` vollständig auf.

## Hinweis

Aus der vorigen Iteration (`review-code.4.md`) sind die niedrigen Befunde 8 (Tests prüfen nur .NET), 10 (Portionen beim Update), 11 (Lücken in den Dialogtests) und 12 (ungenutzter Inline-Zweig) weiterhin offen. Die acht Commits behandeln sie nicht. Sie sind oben nicht mitgezählt.

`12f515e` hat keinen eigenen Test. Weil `DateTime.Now` direkt verwendet wird, lässt sich der Tageswechsel nicht gezielt testen. Der bereits registrierte `TimeProvider` würde das ermöglichen.

## Geprüfte Dateien

Vollständig gelesen:

- `Rezepte.Tests/Components/CalendarDeleteConfirmationTests.cs`
- `Rezepte.Tests/Components/CalendarEventDialogTests.cs`
- `Rezepte.Tests/Components/CalendarOccurrenceLocalTimeGuardTests.cs`
- `Rezepte.Tests/Components/CalendarPageDateTimeTests.cs`
- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/ScheduledRecipes.razor`
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`
- `Rezepte.Web/Controllers/CalendarController.cs`
- `Rezepte.Web/Services/CalendarService.cs`

Nur die geänderten Abschnitte und ihr Umfeld gelesen:

- `Docs/features/task/issue-287-6d615a44ef9e47929ff9cc0c99666d6a-playwright-chromium-jumplists/plan.md`
- `Rezepte.Tests/Services/CalendarServiceTests.cs`
- `Rezepte.Web/Models/CalendarEventDto.cs`
- `Rezepte.Web/Resources/UiStrings.resx`

Zum Vergleich herangezogen, in den acht Commits nicht geändert:

- `Rezepte.Tests/Components/ScheduledRecipesDateTimeTests.cs`
- `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs` (nur Testnamen und Beispiele)
- `Rezepte.Tests/Services/CalendarDateTimeWireFormatTests.cs`
- `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs`
- `Rezepte.Web/Components/Pages/RecipePage.razor` (Zeilen 222–345)
- `Rezepte.Web/Controllers/ApiControllerBase.cs`
- `Rezepte.Web/Entities/CalendarEvent.cs`
- `Rezepte.Web/Services/ICalendarService.cs`
