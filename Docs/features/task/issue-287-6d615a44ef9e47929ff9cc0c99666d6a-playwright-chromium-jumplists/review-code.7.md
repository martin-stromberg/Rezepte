# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurden auftragsgemäß die sechs Commits `f427cd6`, `f8d6485`, `6349c50`, `99a38a7`, `66de7e5` und `d6cb103`, Iteration 7. 6 Befunde: 0 hoch, 2 mittel, 4 niedrig.

- **Behoben:** Die sechs Punkte der letzten Runde sind umgesetzt, und die Regression aus der Gegenprobe ist vollständig zurückgenommen.
- **Neu, mittel:** Beide Befunde entstehen durch `f8d6485`. Eine Serie zu beenden löscht jetzt ohne Warnung alle übrigen Termine (Befund 1). Beim Neuanlegen werden angehakte Wochentage wieder stillschweigend verworfen (Befund 2).

Ausgeführt mit einem Export von `d6cb103` außerhalb des Repositories (Release, deutsches Windows, UTC+1):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` mit `Category!=OsInterface` | 1166 bestanden, 2 übersprungen |
| Kalender- und „Geplante Rezepte“-Tests | 67 bestanden |
| 10 Gegenproben mit absichtlich eingebautem Fehler | 8 erkannt, 2 nicht erkannt (Befund 5) |
| `CalendarEditOccurrenceSelectionTests` mit sechs simulierten Tagen, darunter 31.01., 28.02., 29.02. und 31.12. | alle bestanden |
| Eigene Tests zu den Befunden 1 bis 4 | Verhalten jeweils nachgestellt |

Nicht ausgeführt wurden die Browsertests und die `OsInterface`-Tests.

## Antworten auf die Prüffragen

### Ist die Bestätigungsbedingung richtig?

**Ja, für Datumsänderungen.** `CalendarEventDialog.razor:456`, alle Fälle nachgestellt oder durch vorhandene Tests belegt:

| Fall | Warnung | Bewertung |
|------|---------|-----------|
| Neuer Termin, auch mit vorbelegter Wiederholung | nein | richtig |
| Einzeltermin: Datum geändert und gleichzeitig „wöchentlich“ aktiviert | nein | richtig, es gibt noch keine Serie |
| Serie: Schalter aus- und wieder eingeschaltet, Datum geändert | ja | richtig |
| Serie: Datum unverändert | nein | richtig |
| Serie: Datum auf den tatsächlichen Serienbeginn gesetzt | ja | unnötig (Befund 4) |
| Serie: Schalter ausgeschaltet, mit oder ohne Datumsänderung | nein | **falsch (Befund 1)** |

`wasWeeklyAtLoad` wird bei jedem Laden zusammen mit dem Formular gesetzt und stammt aus der frischen Serverabfrage. Eine falsche Initialisierung wurde nicht gefunden.

### Ist das Ignorieren der Wochentage vollständig?

**Beim Speichern ja, in der Oberfläche nein.** Gesendet werden `recurrence: 0` und `recurrenceDays: 0`. Die Wochentage bleiben aber sichtbar, angehakt und bedienbar, obwohl sie nichts bewirken (Befund 2).

### Kann eine veraltete Antwort noch durchrutschen?

**Bei überlappenden Dialogaufrufen nein.** Drei überlappende Aufrufe wurden in allen sechs Antwortreihenfolgen geprüft; immer blieb der zuletzt geöffnete Termin stehen. Eine Lücke gibt es, wenn der Nutzer selbst ein anderes Rezept wählt, während die Vorschau noch lädt (Befund 3).

### Ist die Gegenprobe vollständig zurückgenommen?

**Ja.**

- Im Arbeitsverzeichnis weicht außerhalb von `Docs` keine versionierte Datei von `d6cb103` ab.
- `d6cb103` ändert nur die Testdatei.
- `Calendar.razor:335` übergibt `original.startDate.Date`.
- Entfernt man diese Zeile, schlägt der neue Test fehl. Die Gegenprobe ist damit unabhängig bestätigt.

### Gibt es im gesamten Branch noch hohe oder mittlere Befunde?

**Ja, zwei mittlere:** Befund 1 und 2. Seit der letzten Runde haben sich nur sechs Dateien geändert. Für den übrigen Branch gilt das Ergebnis aus `review-code.6.md` (kein hoher oder mittlerer Befund); er wurde in dieser Runde nur teilweise erneut gelesen (siehe „Geprüfte Dateien“).

## Befunde

### CalendarEventDialog.razor (CalendarEventDialog)

- **1. Serie beenden löscht alle übrigen Termine ohne Warnung (mittel)** — Ablauf: ein späteres Vorkommen öffnen, „Wöchentlich wiederholen“ abwählen, speichern. Aus der Serie wird ein Einzeltermin am angezeigten Tag. Alle anderen Termine verschwinden, auch die vergangenen. Mit der echten API nachgestellt: vorher 9 Termine in 60 Tagen, danach 1; der Termin am Serienbeginn fehlt, und es erschien keine Rückfrage.

  Es ist derselbe Datenverlust, vor dem beim Löschen und beim Verschieben des Datums inzwischen gewarnt wird. Die Bedingung in Zeile 456 verlangt aber `isWeeklyRecurrence`. Bis `f8d6485` verhinderte die Wochentagsprüfung diesen Ablauf, solange noch ein Wochentag angehakt war. Jetzt genügt ein Klick.

  Empfehlung: Auch bei `EditingId != null && wasWeeklyAtLoad && !isWeeklyRecurrence` nachfragen, mit eigenem Text, zum Beispiel: „Nur der Termin am … bleibt erhalten, alle anderen Termine der Serie werden entfernt. Fortfahren?“ Dazu je ein Test für Bestätigen und Ablehnen. `SubmitForm_WhenWeeklyToggleIsTurnedOff_ShouldSendTheDisplayedDateNotTheSeriesStartDate` braucht dann eine vorbereitete Bestätigung.

- **2. Wochentage ohne Schalter werden beim Neuanlegen stillschweigend verworfen (mittel)** — Wer bei einem neuen Termin „Montag“ anhakt, aber „Wöchentlich wiederholen“ nicht, erhält ohne Hinweis einen Einzeltermin (Zeilen 442–444). Nachgestellt: Der Dialog schließt sich, als wäre alles übernommen.

  Das ist der ursprünglich gemeldete Fehler aus `review-usability.1.md` (Zeile 42) und Befund 5 aus `review-code.4.md` (mittel). `db70744` hatte ihn mit einer Meldung behoben; `f8d6485` entfernt diese Meldung für alle Fälle, nicht nur für das Beenden einer Serie. `review-usability.3.md` (Zeile 45) empfahl, die Wochentage auszublenden oder zu deaktivieren **und** zu ignorieren. Umgesetzt ist nur das Ignorieren.

  Empfehlung: Die Wochentage nur bei aktivem Schalter bedienbar machen (Zeile 136):

  ```razor
  <input class="form-check-input" type="checkbox" id="@weekDayCheckboxId" disabled="@(!isWeeklyRecurrence)" @bind="bindWeekDays[wd]" />
  ```

  Damit bestehen alle 67 vorhandenen Tests (geprüft). Das beseitigt auch die angehakten, aber wirkungslosen Felder. `SubmitForm_WithWeekDaySelectedAndWeeklyToggleUnchecked_…` sollte danach das Beenden einer Serie prüfen statt eines Ablaufs, den die Oberfläche nicht mehr zulässt.

- **3. Späte Vorschau zeigt das falsche Rezept (niedrig)** — Wählt der Nutzer ein anderes Rezept, während die Vorschau des bisherigen noch lädt, überschreibt deren Antwort die Anzeige (Zeilen 379–393). Nachgestellt: Der Dialog zeigt wieder das alte Rezept, gespeichert wird das neue. `SelectRecipe` (Zeile 661) erhöht `dialogParamsVersion` nicht.

  Empfehlung: `dialogParamsVersion++;` am Anfang von `SelectRecipe` ergänzen. Das behebt den Fall (geprüft).

- **4. Warnung ohne tatsächliche Verschiebung (niedrig)** — Setzt der Nutzer das Datum auf den tatsächlichen Serienbeginn, wird gewarnt, obwohl sich nichts ändert (nachgestellt). Bei einem früheren Datum ist der Satz „frühere Termine der Serie werden dabei entfernt“ falsch.

  Empfehlung: Nur bei `form.StartDate > seriesStartDateAtLoad` nachfragen, zusätzlich zur vorhandenen Bedingung.

### CalendarEventDialogTests.cs (CalendarEventDialogTests)

- **5. Zwei Teile der Bestätigungsbedingung sind ungetestet (niedrig)** — Entfernt man `wasWeeklyAtLoad` oder `isWeeklyRecurrence` aus Zeile 456, bestehen alle 67 Tests.

  Empfehlung: Einen Test ergänzen, in dem ein Einzeltermin gleichzeitig verschoben und auf „wöchentlich“ gestellt wird; dabei darf keine Rückfrage erscheinen. Den zweiten Teil deckt der Test zu Befund 1 ab.

### Weiterhin offen aus Iteration 6

- **6. Nicht behandelte niedrige Punkte (niedrig)** — Die Nummern beziehen sich auf `review-code.6.md`:
  - Nr. 4: `PrevMonth`, `NextMonth` und `Delete` erhöhen `editRequestVersion` nicht (`Calendar.razor:266–276` und `364–388`). Dadurch greift auch das neue Zurücksetzen der Fehlermeldung nicht immer: Schlägt eine noch laufende Abfrage erst nach dem Monatswechsel fehl, erscheint die Meldung im neuen Monat (nachgestellt).
  - Nr. 5, letzter Punkt: Bei einer inzwischen gelöschten Serie (404) rät die Meldung zu einem neuen Versuch.
  - Nr. 6: Ein Einzeltermin wird mit veraltetem Datum gespeichert (`Calendar.razor:330`).
  - Nr. 7: `GetById_OfOwnEvent_ReturnsOkWithTheStoredFields` prüft nur drei der sieben Felder.
  - Nr. 8: Lücken im Guard-Scanner.
  - Nr. 9: Nie erreichter Zweig in `CalendarEditOccurrenceSelectionTests.cs:68–73`. Die Zeilen 128 und 161 prüfen nur, dass irgendein Text erscheint.
  - Nr. 10: Die dort aufgeführten Restpunkte. Der erste betrifft jetzt auch die neue Rückfrage im Dialog: Nach mehr als einer Minute bleibt „OK“ ohne Meldung wirkungslos (aus dem Code abgeleitet, nicht nachgestellt).

  Empfehlung: Beheben oder ausdrücklich zurückstellen.

## Ohne Befund

- `f427cd6`: Bei Ablehnung wird nichts gesendet, und der Dialog bleibt offen. Der Test erkennt eine fehlende Prüfung.
- `6349c50`: Beide Schutzmechanismen sind durch je einen Test abgesichert; ohne sie schlägt der Test fehl. `RecipePage.razor` erzeugt beim Öffnen jedes Mal ein neues `InitialEvent`, der Vergleich über die Referenz passt also auch dort.
- `99a38a7`: Die Meldung bleibt beim Scrollen sichtbar. Geprüft in Chromium (Headless Shell) mit den echten Stylesheets und nachgebautem Markup, nicht in der laufenden Anwendung. Das Zurücksetzen beim Monatswechsel ist getestet.
- `66de7e5`: Der Test besteht auch am Monatsletzten.
- `d6cb103`: Der Test nutzt die echte API und erkennt die Regression.

## Strukturprüfung

- Quellen: Suche nach `AGENTS.md` im gesamten Repository ohne `node_modules` und `bin`, keine gefunden. `CLAUDE.md` enthält keine Ablagevorgaben. Keine verwendbare Strukturquelle gefunden.
- Abdeckung: Für alle sechs berührten Dateien gilt „keine anwendbare Ablageaussage“. Es kamen keine neuen Dateien hinzu.

## Nicht blockierende, auftragsfremde Hinweise

- **Fehlende Strukturkonvention:** Betrifft das gesamte Repository. Empfohlen wird ein Bootstrap der Struktur-Governance.
- **Speichern nicht gesperrt (vorbestehend):** Die beiden Hinweise aus `review-code.6.md` (Doppelklick auf „Speichern“ legt zwei Termine an, abgebrochener Dialog schließt den nächsten) gelten unverändert.

## Geprüfte Dateien

In den sechs Commits geändert, vollständig gelesen:

- `Rezepte.Tests/Components/CalendarEditOccurrenceSelectionTests.cs`
- `Rezepte.Tests/Components/CalendarEventDialogTests.cs`
- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/Calendar.razor.css`
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`

In den sechs Commits geändert, nur Änderungen gelesen:

- `Rezepte.Web/Resources/UiStrings.resx`

Übriger Branch, in dieser Runde erneut vollständig gelesen:

- `Rezepte.Web/Controllers/CalendarController.cs`
- `Rezepte.Web/Models/CalendarEventDto.cs`
- `Rezepte.Web/Services/CalendarService.cs`
- `scripts/screenshots/chromium-launcher.js`

Übriger Branch, nur Auszüge gelesen:

- `Rezepte.Web/Components/Pages/RecipePage.razor`
- `Rezepte.Web/Components/Pages/ScheduledRecipes.razor`

Alle weiteren Dateien des Branches sind seit `bec85b3` unverändert und wurden in dieser Runde nicht erneut gelesen; siehe `review-code.6.md`.
