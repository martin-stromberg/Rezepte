# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurden auftragsgemäß die sieben Commits `edadde9`, `300edea`, `567df2c`, `eea212e`, `be431d4`, `e4b3d90` und `bec85b3`, Iteration 6. 10 Befunde: 1 hoch, 2 mittel, 7 niedrig.

- **Behoben:** Alle sechs Punkte sind im Kern umgesetzt. Offen bleibt der fehlende Test, dass der Serienbeginn beim Speichern erhalten bleibt (Befund 2).
- **Neu, hoch:** Ein neuer Test schlägt am letzten Tag jedes Monats fehl, das nächste Mal am 31.12.2026 (Befund 1).
- **Neu, mittel:** Eine verworfene veraltete Antwort setzt trotzdem die Eingaben im offenen Dialog zurück (Befund 3).

**Zum Umfang:** `956353d..bec85b3` enthält 38 Commits, nicht 15. Die genannten 15 sind die letzten beiden Runden ab `787432c`. Der Code der übrigen Commits wurde ebenfalls durchgesehen (siehe „Geprüfte Dateien“); dort ergab sich kein hoher oder mittlerer Befund.

Ausgeführt mit einem Export von `bec85b3` außerhalb des Repositories (Release, deutsches Windows, UTC+1):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` mit `Category!=OsInterface` | 1160 bestanden, 2 nicht ausgeführt |
| Kalender- und „Geplante Rezepte“-Tests | 61 bestanden |
| 13 Gegenproben mit absichtlich eingebautem Fehler | 8 erkannt, 5 nicht erkannt (Befunde 2, 7, 8 und 9) |
| Eigene Tests zu den Befunden 1 bis 6 und 8 | Fehler jeweils nachgestellt |

Nicht ausgeführt wurden die Browsertests und die `OsInterface`-Tests. Andere Zeitzonen wurden in dieser Runde nicht simuliert.

## Antworten auf die Prüffragen

### Ist `editRequestVersion` race-frei?

**Für die Dialogdaten ja, für die Eingaben des Nutzers nein.**

- Prüfung und Zuweisung laufen ohne `await` dazwischen im Renderer-Kontext. Eine veraltete Antwort kann `editingid`, `editingEvent` und `showForm` deshalb nicht mehr überschreiben. Ohne die Prüfung schlägt der neue Test fehl.
- Nach „Termin erstellen“ wird die alte Antwort verworfen, und die Eingaben bleiben erhalten (geprüft).
- Ist dagegen ein Bearbeiten-Dialog offen, gehen dessen Eingaben verloren (Befund 3).
- Monatswechsel und Löschen erhöhen den Zähler nicht. Der Dialog öffnet sich dann nachträglich (Befund 4).

### Was passiert bei fehlgeschlagenem `GET api/calendar/{id}`?

**Die Oberfläche hängt nicht, und die Meldung ist verständlich.** Der Text lautet: „Der Termin konnte nicht zum Bearbeiten geladen werden. Bitte versuche es erneut.“ Ein zweiter Klick auf „Bearbeiten“ öffnet den Dialog, sobald der Server antwortet, und die Meldung verschwindet (geprüft). Kleinere Schwächen stehen in Befund 5.

### Ist `CalendarEventDialog.razor:442` korrekt?

**Ja.**

| Fall | Gesendetes Datum | Bewertung |
|------|------------------|-----------|
| Weiterhin wöchentlich, Datum unverändert | Serienbeginn | richtig |
| Weiterhin wöchentlich, Datum geändert | neues Datum | richtig |
| Datum geändert und wieder zurückgestellt (geprüft) | Serienbeginn | richtig |
| Wiederholung abgeschaltet, Datum unverändert oder zurückgestellt (geprüft) | angezeigtes Datum | richtig |
| Einzeltermin wird wöchentlich | sein eigenes Datum | richtig |

Bekannte Einschränkung: Eine Serie lässt sich nicht auf das gerade angezeigte Datum als neuen Beginn setzen, weil das als unverändert gilt.

### Hat der Guard-Scanner noch Lücken?

**Ja, aber keine wirkt sich derzeit aus.** Keine der drei geprüften Dateien enthält `/*` oder eine der nicht erkannten Umrechnungen. Einzelheiten in Befund 8.

### Deckt der Endpunkt-Test alle vier Fälle ab?

**Ja.** Eigener Termin 200, fremder 404, unbekannter 404, ohne Anmeldung 401. Gegenproben ohne Benutzerfilter und mit `[AllowAnonymous]` werden erkannt. Beim eigenen Termin prüft der Test aber nur drei der sieben Felder (Befund 7).

### Gibt es noch hohe oder mittlere Befunde?

**Ja, drei:** Befund 1 (hoch), Befunde 2 und 3 (mittel).

## Befunde

### CalendarEditOccurrenceSelectionTests.cs (CalendarEditOccurrenceSelectionTests)

- **1. Test schlägt am letzten Tag jedes Monats fehl (hoch)** — `Edit_CalledAgainForADifferentEvent_WhileTheFirstRequestIsStillPending_ShouldKeepTheSecondEventsData` legt Termin B auf `today.AddDays(1)` (Zeilen 193 und 232). Am Monatsletzten liegt er im Folgemonat, und der Kalender zeigt ihn nicht an. Zeile 201 erwartet zwei Schaltflächen und findet eine. Nachgestellt, indem `today` im Test auf den Monatsletzten gesetzt wurde.

  Der Test läuft in der blockierenden CI-Lane. Es ist dieselbe Fehlerart wie Befund 3 in `review-code.4.md` (dort ebenfalls hoch), die `a0c273e` an anderer Stelle behoben hat.

  Empfehlung: Beide Termine auf `today` legen und sie über ein anderes Feld unterscheiden, zum Beispiel über die Portionen.

- **2. Der Erhalt des Serienbeginns ist weiterhin ungetestet (mittel)** — Die erste Hälfte der Empfehlung aus Befund 8 der letzten Runde fehlt. Gegenprobe: Übergibt `Calendar.razor:334` den Serienbeginn nicht mehr, bestehen weiterhin alle 61 Tests. Dann verschwinden beim Speichern alle früheren Termine der Serie, also genau der Datenverlust, den `787432c` behebt.

  Empfehlung: Mit `SqliteFileWebApplicationFactory` eine Serie ab heute anlegen, im Folgemonat ein Vorkommen öffnen, unverändert speichern und prüfen, dass der Termin am ursprünglichen Starttag noch existiert. Ein solcher Test besteht mit dem aktuellen Code und schlägt bei der Gegenprobe fehl (geprüft).

- **9. Kleinere Schwächen der neuen Tests (niedrig)**
  - Zeilen 68–73: Jeder Monat hat einen dritten Montag. Der Zweig wird nie erreicht, und sein Kommentar ist falsch.
  - Zeile 128 prüft nur, dass irgendein Text erscheint. Genau das hat `e4b3d90` an zwei anderen Stellen korrigiert.
  - Entfernt man das Erhöhen des Zählers in `ShowCreate` oder `OnDialogCanceled`, bestehen alle Tests.

  Empfehlung: Zweig entfernen, den genauen Meldungstext prüfen und einen Test für „Bearbeiten, dann sofort Termin erstellen“ ergänzen.

### CalendarEventDialog.razor (CalendarEventDialog)

- **3. Veraltete Antwort löscht Eingaben im offenen Dialog (mittel)** — Ablauf: Klick auf „Bearbeiten“ bei A, dann bei B. Der Dialog für B öffnet sich, und der Nutzer ändert etwas. Erst danach trifft die Antwort für A ein.

  `Edit` verwirft sie zwar (`Calendar.razor:316–321`), aber Blazor rendert die Seite nach jedem beendeten Klick-Handler neu. Dadurch läuft `OnParametersSetAsync` im Dialog erneut und überschreibt das Formular mit den Ausgangswerten (Zeilen 321–338). Nachgestellt: Portionen auf 7 geändert, gesendet wird 1. Der Dialog schließt sich, als wäre alles gespeichert.

  Der Fall ist selten, weil die erste Antwort mehrere Sekunden brauchen muss. Das Zurücksetzen selbst ist älter; auslösbar wurde es auf diesem Weg erst durch die Serverabfrage aus `787432c`.

  Empfehlung: Das Formular nur füllen, wenn sich `InitialEvent` wirklich geändert hat:

  ```csharp
  if (formInitialized && ReferenceEquals(InitialEvent, loadedInitialEvent)) return;
  formInitialized = true;
  loadedInitialEvent = InitialEvent;
  ```

  Damit ist der Fehler behoben, und alle 61 vorhandenen Tests bestehen (geprüft).

### Calendar.razor (Calendar)

- **4. Dialog öffnet sich nach Monatswechsel oder Löschen (niedrig)** — `PrevMonth`, `NextMonth` und `Delete` erhöhen `editRequestVersion` nicht. Eine noch laufende Abfrage öffnet den Dialog danach trotzdem, nach dem Löschen sogar für einen nicht mehr vorhandenen Termin (beides nachgestellt). Das Speichern scheitert dann mit einer Meldung; Daten gehen nicht verloren.

  Empfehlung: Den Zähler auch in diesen drei Methoden erhöhen.

- **5. Fehlermeldung ist leicht zu übersehen und bleibt stehen (niedrig)**
  - Sie erscheint über der Tagesliste (Zeilen 37–40). Wer weiter unten klickt, sieht vermutlich nichts. Das ist aus dem Markup abgeleitet, nicht im Browser geprüft.
  - Sie bleibt nach einem Monatswechsel sichtbar (nachgestellt), weil nur `Edit` und `ShowCreate` sie zurücksetzen.
  - Wurde die Serie inzwischen gelöscht (404), rät sie zu einem neuen Versuch, der nie gelingen kann.

  Empfehlung: `editError` in `LoadMonthAsync` zurücksetzen, die Meldung in den sichtbaren Bereich bringen und bei 404 den Kalender neu laden.

- **6. Einzeltermin wird mit veraltetem Datum gespeichert (niedrig)** — Wurde ein Einzeltermin in einem anderen Tab verschoben, zeigt der Dialog das alte Datum aus der Liste (Zeile 329). Unverändertes Speichern macht die Verschiebung rückgängig (nachgestellt). Bis `0404c68` wurde in diesem Fall das aktuelle Datum gesendet.

  Empfehlung: Das Datum des Vorkommens nur bei `original.recurrence == RecurrenceType.Weekly` verwenden, sonst `original.startDate.Date`.

### CalendarControllerGetByIdTests.cs (CalendarControllerGetByIdTests)

- **7. Nicht alle Felder geprüft (niedrig)** — `GetById_OfOwnEvent_ReturnsOkWithTheStoredFields` prüft `startDate`, `recurrence` und `recurrenceDays` (Zeilen 46–48). Liefert der Endpunkt falsche Portionen und eine falsche Uhrzeit, bestehen alle Tests. Der Dialog übernimmt beide Werte und speichert sie zurück.

  Empfehlung: `timeOfDay`, `portions`, `recipeId` und `id` ergänzen, mit einem Portionswert ungleich 1.

### CalendarOccurrenceLocalTimeGuardTests.cs (CalendarOccurrenceLocalTimeGuardTests)

- **8. Verbleibende Lücken im Scanner (niedrig)** — Nachgestellt, jeweils nicht erkannt:
  - Ein `/*` in einem String oder Zeilenkommentar, zum Beispiel `accept="image/*"`, verdeckt alles bis zum nächsten `*/`.
  - `TimeZoneInfo.ConvertTime`, `ConvertTimeToUtc` und `ConvertTimeBySystemTimeZoneId`
  - `DateTimeOffset.UtcDateTime` und das Addieren von `GetUtcOffset(...)`

  Außerdem testet kein Beispiel die neu aufgenommenen Muster: Entfernt man `LocalDateTime` und `ConvertTimeFromUtc`, bestehen alle Tests. Auch `DateTime.UtcNow` wird nicht gesucht, obwohl dieser Fehler an fünf Stellen behoben wurde und keinen Test hat.

  Empfehlung: Auf `TimeZoneInfo\s*\.\s*Convert\w+`, `UtcDateTime`, `GetUtcOffset` und `DateTime.UtcNow` erweitern, `RecipePage.razor` für `DateTime.UtcNow` aufnehmen und je Muster ein Positivbeispiel ergänzen. Zeilenkommentare vor Blockkommentaren entfernen.

### Weiterhin offen aus Iteration 5

- **10. Nicht behandelte niedrige Punkte (niedrig)** — Die Nummern beziehen sich auf `review-code.5.md`:
  - Nr. 10: Eine Löschbestätigung nach mehr als einer Minute bleibt ohne Meldung wirkungslos (`Calendar.razor:371`).
  - Nr. 11: Der Kommentar zur invarianten Kultur in `CalendarEventDialogTests.cs` ist falsch.
  - Nr. 12: Ein leeres Datumsfeld wird als 01.01.0001 gespeichert (`SubmitForm`).
  - Nr. 14: Die Variable `cursor` in `CalendarService.cs` ist ungenutzt.
  - Zu Nr. 6: `plan.md:402` nennt weiterhin vier statt fünf UTC-Stellen; `RecipePage.razor` fehlt.

  Empfehlung: Beheben oder ausdrücklich zurückstellen.

## Ohne Befund

- `edadde9`: `from` und `to` werden ohne Zeitzonenangabe gesendet. Der neue Test erkennt den alten Stand.
- `300edea`: Die Auswahl über `EventId` und `Occurrence` ist eindeutig, weil eine Serie je Tag nur einen Eintrag hat. Der Test erkennt den alten Stand.
- `567df2c`: Der Lösch-Test schlägt ohne die Abfrage `if (!confirmed) return;` jetzt fehl.
- `eea212e`: `DateTime.Now.Date` wird hier mit Zeitzonenangabe gesendet. Das ist unkritisch, weil die Anwendung sich selbst aufruft und denselben Tag zurückliest.
- `e4b3d90`: Beide Meldungen werden mit ihrem genauen Text geprüft.

## Strukturprüfung

- Quellen: Suche nach `AGENTS.md` im gesamten Repository ohne `node_modules` und `bin`, keine gefunden. `CLAUDE.md` enthält keine Ablagevorgaben. Keine verwendbare Strukturquelle gefunden.
- Abdeckung: Für alle berührten Dateien gilt „keine anwendbare Ablageaussage“. Die neuen Testklassen liegen neben den vorhandenen Tests ihrer Art (`Components`, `Controllers`).

## Nicht blockierende, auftragsfremde Hinweise

- **Fehlende Strukturkonvention:** Betrifft das gesamte Repository. Empfohlen wird ein Bootstrap der Struktur-Governance.
- **Doppelklick auf „Speichern“ legt zwei Termine an (vorbestehend):** Die Schaltfläche wird während des Speicherns nicht gesperrt; nachgestellt mit zwei `POST`-Anfragen. Der Ablauf war schon in `956353d` so.
- **Abgebrochener Dialog schließt den nächsten (vorbestehend):** Bricht der Nutzer während eines laufenden Speicherns ab und öffnet einen anderen Termin, schließt das Ende des ersten Speicherns den neuen Dialog (nachgestellt).

  Beides ließe sich beheben, indem „Speichern“ und „Abbrechen“ während des Speicherns gesperrt werden.

## Geprüfte Dateien

In den sieben Commits geändert, vollständig gelesen:

- `Rezepte.Tests/Components/CalendarDeleteConfirmationTests.cs`
- `Rezepte.Tests/Components/CalendarEditOccurrenceSelectionTests.cs`
- `Rezepte.Tests/Components/CalendarEventDialogTests.cs`
- `Rezepte.Tests/Components/CalendarOccurrenceLocalTimeGuardTests.cs`
- `Rezepte.Tests/Components/ScheduledRecipesDateTimeTests.cs`
- `Rezepte.Tests/Controllers/CalendarControllerGetByIdTests.cs`
- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/ScheduledRecipes.razor`
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`

In den sieben Commits geändert, nur Änderungen und Umfeld gelesen:

- `Rezepte.Web/Components/Pages/RecipePage.razor`
- `Rezepte.Web/Resources/UiStrings.resx`

Übriger Branch, vollständig gelesen:

- `Rezepte.Tests.Browser/ChromiumJumpListTests.cs`
- `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs`
- `Rezepte.Tests/Components/CalendarPageDateTimeTests.cs`
- `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`
- `Rezepte.Tests/Services/CalendarDateTimeWireFormatTests.cs`
- `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsAttribution.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsProfileMatcher.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsProfileMatcherTests.cs`
- `Rezepte.Web/Controllers/CalendarController.cs`
- `Rezepte.Web/Models/CalendarEventDto.cs`
- `Rezepte.Web/Services/CalendarService.cs`
- `scripts/screenshots/chromium-launcher.js`

Übriger Branch, nur Änderungen oder Auszüge gelesen:

- `Docs/features/task/issue-287-6d615a44ef9e47929ff9cc0c99666d6a-playwright-chromium-jumplists/plan.md`
- `Docs/testing.md`, `Docs/screenshot-generation.md`, `Docs/features.md`, `Docs/help/os-interface-tests.md`
- `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs`
- `Rezepte.Tests.Browser/Infrastructure/PluginWorkspaceAppFixture.cs`
- `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`
- `Rezepte.Tests.Browser/PluginWorkspaceBrowserTests.cs`
- `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj`
- `Rezepte.Tests/Services/CalendarServiceTests.cs`
- `Rezepte.Tests/Services/DemoDataSeederMocks.cs`, `DemoDataSeederTests_Sequence.cs`
- `Rezepte.Tests/Services/Import/PluginManagerTests.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsAttributionTests.cs`
- `Rezepte.Web/Services/DemoDataSeeder.cs`, `ICalendarService.cs`, `Import/Plugins/PluginManager.cs`
- `scripts/screenshots/generate-screenshots.js`

Nicht geprüft: `Docs/help/user-accounts.md`, `Docs/screenshots/calendar.png` und die übrigen Lifecycle-Dateien unter `Docs/features/task/` einschließlich der Testprotokolle.
