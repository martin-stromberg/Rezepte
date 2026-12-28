# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurde auftragsgemäß der Commit `916a841`, Iteration 8. 7 Befunde: 0 hoch, 1 mittel, 6 niedrig.

- **Behoben:** Beide mittleren Befunde der letzten Runde. Das Beenden einer Serie fragt jetzt nach, und die Wochentage sind ohne „Wöchentlich wiederholen“ gesperrt.
- **Offen, mittel:** Rezept, Tageszeit und Portionen ändern weiterhin die ganze Serie samt vergangener Termine, ohne jeden Hinweis (Befund 1). Es verschwinden dabei keine Termine.

Ausgeführt mit einem Export von `916a841` außerhalb des Repositories (Release, deutsches Windows, UTC+1):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` mit `Category!=OsInterface` | 1173 bestanden, 2 übersprungen |
| Kalender- und „Geplante Rezepte“-Tests | 74 bestanden |
| 10 Gegenproben mit absichtlich eingebautem Fehler | 6 erkannt, 4 nicht erkannt (2 ohne praktische Wirkung, 2 in den Befunden 2 und 3) |
| Eigene Tests zu allen Feldern des Dialogs, zu „Einzeltermin wird Serie“ und zum Löschen | Verhalten wie unten beschrieben |

Nicht ausgeführt wurden die Browsertests und die `OsInterface`-Tests.

## Antworten auf die Prüffragen

### Ist der Vergleich der Wochentage korrekt?

**Ja.** `WeekDays` ist ein `[Flags]`-Enum mit den Einzelwerten 1 bis 64 (`CalendarEvent.cs:24–59`). `!=` vergleicht also den Zahlenwert, nicht die Referenz. `selectedWeekDays` wird in den Zeilen 452–454 aus den aktuellen Kontrollkästchen gebildet, der Vergleich folgt erst in Zeile 473. `form.RecurrenceDays` wird erst danach überschrieben (Zeile 494).

Geprüft: Eine Serie mit drei Wochentagen, bei der ein Tag ab- und wieder angewählt wird, löst keine Rückfrage aus und sendet denselben Wert.

### Übersieht `wasWeeklyAtLoad` einen Fall?

**Nein.** Wird ein Einzeltermin zur Serie, geht nichts verloren. Mit der echten API geprüft:

| Fall | Termine vorher → nachher | Rückfrage |
|------|--------------------------|-----------|
| Einzeltermin 09.06. wird wöchentlich | 1 → 4, erster bleibt 09.06. | nein |
| Zusätzlich Datum auf 05.05. geändert | 1 → 9, erster am 05.05. | nein |

Termine entstehen erst ab dem gewählten Startdatum. Eine Kollisionsprüfung zwischen Terminen gibt es in der Anwendung nirgends (`CalendarService.cs` gelesen), es wird also auch keine umgangen.

### Welche Änderungen an einer Serie wirken wie, und wo wird gewarnt?

Der Dialog sendet sechs Felder. Diese Liste ist damit vollständig. Geprüft mit der echten API: Serie ab 05.05., bearbeitet wurde der Termin am 09.06.

| Geändertes Feld | Wirkung auf die Termine vor dem 09.06. | Rückfrage |
|-----------------|-----------------------------------------|-----------|
| Datum | verschwinden oder kommen hinzu | ja |
| „Wöchentlich wiederholen“ aus | verschwinden alle, spätere auch | ja |
| Wochentage | verschwinden oder kommen hinzu | ja |
| Rezept | alle erhalten das neue Rezept | **nein (Befund 1)** |
| Tageszeit | alle erhalten die neue Uhrzeit | **nein (Befund 1)** |
| Portionen | alle erhalten die neue Anzahl | **nein (Befund 1)** |
| Schalter aus und wieder ein, sonst nichts | keine | nein, richtig |

**Weitere Wege im Dialog, auf denen Termine ohne Rückfrage verschwinden, gibt es nicht.**

### Gibt es Überschneidungen mit der Löschabfrage?

**Überschneidungen nein, eine kleine Inkonsistenz ja.** Beide Abfragen haben eigene Texte, und der Dialog verdeckt die Löschschaltfläche. Der Dialog entscheidet aber anhand frisch geladener Serverdaten, das Löschen anhand der Liste vom letzten Laden des Monats (Befund 4).

### Ist der Resource-Key überall umbenannt?

**Ja.** `git grep` nach `ConfirmMoveSeriesStart` über alle versionierten Dateien liefert keinen Treffer. Der neue Name steht in `UiStrings.resx:299` und `CalendarEventDialog.razor:480`. Der alte Name kommt nur noch in `review.md` vor, einem älteren Prüfbericht. Ein Tippfehler im Namen würde allerdings nicht auffallen (Befund 3).

### Gibt es im gesamten Branch noch hohe oder mittlere Befunde?

**Keinen hohen, einen mittleren:** Befund 1. Der gesamte Diff von `Rezepte.Web` gegen `956353d` wurde in dieser Runde gelesen. Launcher, Guard-Tests, Browsertests und Skripte sind seit `bec85b3` unverändert; für sie gilt das Ergebnis aus `review-code.6.md`.

## Befunde

### Rezepte.Web/Components/Shared/CalendarEventDialog.razor (CalendarEventDialog)

- **1. Rezept, Tageszeit und Portionen ändern unbemerkt die ganze Serie (mittel)** — Zeilen 470–473. Wer bei einem Serientermin nur für diesen Tag ein anderes Rezept wählt, ändert damit alle Termine, auch die vergangenen. Der Dialog zeigt dabei das Datum des angeklickten Termins und keinen Hinweis auf die Serie.

  Einordnung:
  - Es verschwinden keine Termine, und die Änderung lässt sich über denselben Dialog zurücknehmen. Für Tageszeit und Portionen allein wäre der Befund niedrig.
  - Mittel ist er wegen des Rezepts: Das ist im Essensplan die naheliegendste Änderung, und sie wirkt erst seit `33ae28b` in diesem Branch. Vorher wurde ein geändertes Rezept gar nicht gespeichert.
  - Der Hinweis wurde schon in `review-usability.3.md` (Zeile 36) empfohlen. In `requirement.md` und `plan.md` ist er weder umgesetzt noch zurückgestellt. Issue #291 schließt das Bearbeiten einzelner Vorkommen ausdrücklich aus.
  - `SubmitForm_WhenNothingSeriesAffectingChanges_ShouldNotAskForConfirmation` schreibt das heutige Verhalten fest. Eine Entscheidung des Anwenders dazu ist nicht dokumentiert.

  Außerdem ist die Begründung im Kommentar falsch (Zeilen 317–319 und 462–467): Vorkommen entstehen nicht „purely“ aus Datum, Wiederholung und Wochentagen. Uhrzeit, Rezept und Portionen kommen ebenfalls aus dem einen Serieneintrag (`CalendarService.cs:181` und `204`, `CalendarController.cs:43–46`).

  Empfehlung: Keine weitere Rückfrage, sondern ein fester Hinweis im Dialog, sobald `EditingId != null && wasWeeklyAtLoad` gilt, zum Beispiel: „Dieser Termin gehört zu einer wöchentlichen Serie. Änderungen gelten für alle Termine der Serie, auch für vergangene.“ Das deckt alle sechs Felder ab, und die vorhandenen Rückfragen bleiben unverändert. Alternativ ausdrücklich zurückstellen. Den Kommentar berichtigen.

- **5. Rückfrage teils unnötig, teils ungenau (niedrig)**
  - Wird das Datum auf den tatsächlichen Serienbeginn gesetzt, erscheint die Rückfrage, obwohl sich nichts ändert (nachgestellt, 9 → 9 Termine). Unverändert aus Befund 4 der letzten Runde.
  - Beim Beenden einer Serie heißt es, die Änderung „kann frühere Termine der Serie entfernen“ (`UiStrings.resx:299`). Tatsächlich entfallen alle anderen Termine, auch die künftigen (nachgestellt, 9 → 1).

  Empfehlung: Beim Datum zusätzlich `form.StartDate != seriesStartDateAtLoad` verlangen. Den Text auf „kann andere Termine der Serie entfernen, auch vergangene“ ändern.

- **6. Doppelter Code und lange Methode (niedrig)**
  - Der Block aus `confirm`, zwei `catch`-Zweigen und Abbruch steht fast gleich in `CalendarEventDialog.razor:477–491` und `Calendar.razor:369–383`.
  - `SubmitForm` umfasst rund 100 Zeilen und erledigt Prüfung, Rückfrage, Anlegen mit Beilagen und Ändern.
  - In `CalendarEventDialogTests.cs` steht dieselbe `ApiClientTestFactory`-Vorbereitung sechsmal (ab Zeilen 245, 283, 348, 389, 458 und 499).

  Empfehlung: Die Rückfrage in eine gemeinsame Hilfsmethode auslagern, `SubmitForm` in Prüfen, Anlegen und Ändern aufteilen und die Testvorbereitung in eine Methode ziehen.

### Rezepte.Tests/Components/CalendarEventDialogTests.cs (CalendarEventDialogTests)

- **2. Das Ignorieren angehakter Wochentage ist nicht mehr getestet (niedrig)** — `916a841` hat den einzigen Test dafür entfernt. Gegenprobe: Werden die Wochentage auch bei ausgeschaltetem Schalter gesendet, bestehen alle 74 Tests. Vor diesem Commit wurde das erkannt (`review.md`, Tabelle „Testabdeckung“).

  Die beiden Tests zum Beenden einer Serie wählen den Dienstag nach dem Ausschalten noch ab (Zeilen 412 und 442). Das ist in der Oberfläche nicht mehr möglich, weil das Kästchen dann gesperrt ist.

  Empfehlung: Beide Zeilen entfernen und im ersten Test zusätzlich `"recurrenceDays":0` prüfen. Mit dem aktuellen Code trifft das zu (geprüft).

- **3. Der Text der Rückfrage wird nicht geprüft (niedrig)** — Alle Tests nehmen jeden `confirm`-Text an (`_ => true`). Gegenprobe: Fehlt `ConfirmSeriesAffectingChange` in `UiStrings.resx`, bestehen alle Tests, und der Nutzer sähe nur den Schlüsselnamen. Gerade eine Umbenennung wie in diesem Commit kann das auslösen.

  Empfehlung: In einem Test das Argument des Aufrufs gegen den genauen Text prüfen. Dasselbe gilt für `ConfirmDeleteRecurringSeries` in `CalendarDeleteConfirmationTests.cs`.

### Rezepte.Web/Components/Pages/Calendar.razor (Calendar)

- **4. Löschabfrage beruht auf veralteten Daten (niedrig)** — Zeilen 366–367. Wurde ein Einzeltermin in einem anderen Tab zur Serie, löscht ein Klick die ganze Serie ohne Rückfrage (nachgestellt). Dasselbe gilt, wenn `occ` nicht gefunden wird, etwa während der Monat neu lädt (aus dem Code abgeleitet, nicht nachgestellt).

  Empfehlung: Wie beim Bearbeiten den Termin vor dem Löschen frisch laden. Mindestens bei `occ == null` nicht löschen.

### Weiterhin offen aus früheren Iterationen

- **7. Nicht behandelte niedrige Punkte (niedrig)** — Der betroffene Code ist unverändert:
  - `review-code.7.md` Nr. 3: Eine späte Rezeptvorschau überschreibt die Anzeige des neu gewählten Rezepts (`SelectRecipe`, Zeile 680).
  - `review-code.7.md` Nr. 6 mit den dort genannten Punkten aus `review-code.6.md` (Nr. 4 bis 10, soweit nicht erledigt).

  Empfehlung: Beheben oder ausdrücklich zurückstellen.

## Ohne Befund

- **Teile der Bedingung:** Fehlt `wasWeeklyAtLoad`, der Datumsvergleich, der Wochentagsvergleich oder das Setzen von `recurrenceDaysAtLoad`, schlagen Tests fehl. Die Lücke aus Befund 5 der letzten Runde ist geschlossen.
- **Zwei überflüssige, aber harmlose Teile:** `EditingId != null` ist durch `wasWeeklyAtLoad` abgedeckt. Der Vergleich des Schalters ist durch den Wochentagsvergleich abgedeckt, außer bei einer Serie ohne Wochentage, die nur über die API entstehen kann. Beide machen die Absicht lesbar.
- **Ablehnen der Rückfrage:** Es wird nichts gesendet. Eine Gegenprobe wird erkannt.
- **Gesperrte Wochentage:** Bei neuen und bestehenden Terminen richtig. Beim Wiedereinschalten bleibt die Auswahl erhalten.

## Strukturprüfung

- Quellen: Suche nach `AGENTS.md` im gesamten Repository, keine gefunden. `CLAUDE.md` enthält keine Ablagevorgaben. Keine verwendbare Strukturquelle gefunden.
- Abdeckung: Für alle vier Dateien des Commits gilt „keine anwendbare Ablageaussage“. Neue Quelldateien kamen nicht hinzu.

## Nicht blockierende, auftragsfremde Hinweise

- **Fehlende Strukturkonvention:** Betrifft das gesamte Repository. Empfohlen wird ein Bootstrap der Struktur-Governance.
- **Speichern nicht gesperrt (vorbestehend):** Die beiden Hinweise aus `review-code.6.md` (Doppelklick auf „Speichern“ legt zwei Termine an, abgebrochener Dialog schließt den nächsten) gelten unverändert.

## Geprüfte Dateien

In `916a841` geändert:

- `Rezepte.Tests/Components/CalendarEventDialogTests.cs` (vollständig gelesen)
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor` (vollständig gelesen)
- `Rezepte.Web/Resources/UiStrings.resx` (nur Änderungen gelesen)
- `Docs/features/task/issue-287-6d615a44ef9e47929ff9cc0c99666d6a-playwright-chromium-jumplists/review-usability.4.md` (reine Umbenennung, Inhalt nicht geprüft)

Übriger Branch, in dieser Runde erneut vollständig gelesen:

- `Rezepte.Tests/Components/CalendarEditOccurrenceSelectionTests.cs`
- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Controllers/CalendarController.cs`
- `Rezepte.Web/Models/CalendarEventDto.cs`
- `Rezepte.Web/Services/CalendarService.cs`

Übriger Branch, nur Änderungen oder Auszüge gelesen:

- `Rezepte.Tests/Components/CalendarDeleteConfirmationTests.cs`
- `Rezepte.Web/Components/Pages/Calendar.razor.css`
- `Rezepte.Web/Components/Pages/RecipePage.razor`
- `Rezepte.Web/Components/Pages/ScheduledRecipes.razor`
- `Rezepte.Web/Services/DemoDataSeeder.cs`, `ICalendarService.cs`, `Import/Plugins/PluginManager.cs`

Alle weiteren Dateien des Branches wurden in dieser Runde nicht erneut gelesen; siehe `review-code.6.md`.
