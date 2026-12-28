# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurden die Commits 787432c, 28fa7de, 7a24097, db70744, 14d4d03, 12f515e, a0c273e und 0404c68 in der laufenden Anwendung (veröffentlichter Release-Build, temporäre Datenbanken, Chromium). Die angekündigten Korrekturen wirken in den geprüften Abläufen. Es bleiben drei Befunde: Befund 1 ist eine neue Regression aus 12f515e, die Befunde 2 und 3 betreffen das Bearbeiten von Serienterminen.

## Befunde

### ScheduledRecipes.razor (Startseite, „Geplante Rezepte")

- **Wirkungslose Aktion** — **Befund 1 (Regression durch 12f515e):** „Geplante Rezepte" fragt einen um den Zeitzonenversatz verschobenen Zeitraum ab. In der deutschen Sommerzeit erscheint dadurch ein „Nachts"-Termin von gestern noch auf der Startseite.

  Ursache: `DateTime.Now.Date` (Zeile 100) hat `Kind=Local`. `ToString("o")` (Zeile 102) hängt deshalb den Versatz an, z. B. `+02:00`, und die API rechnet den Wert nach UTC um. Aus „heute 00:00" wird „gestern 22:00". `CalendarService.cs` Zeile 182 vergleicht das direkt mit der gespeicherten Ortszeit. Vorher war der Wert `Kind=Utc` und wurde nicht verschoben.

  Beobachtet (Zeitzone nur im Testprozess simuliert, „heute" ist jeweils das lokale Datum):

  | Stand | Zeitzone | „Geplante Rezepte" |
  |---|---|---|
  | HEAD | UTC+2 (wie deutsche Sommerzeit), heute 27.12. | zeigt zusätzlich „Kartoffelsalat … 26.12.2026" (gestern, 22:00) |
  | 14d4d03 (vor 12f515e) | UTC+2, gleiche Daten | gestriger Termin fehlt, korrekt |
  | HEAD | UTC+13, heute 28.12. | die beiden Termine von übermorgen (30.12., 18:00) fehlen, der Kalender zeigt sie |
  | HEAD | deutsche Winterzeit (UTC+1), heute 27.12. | korrekt |

  Empfehlung: Die Grenzen wie in `Calendar.razor` (`LoadMonthAsync`) ohne Zeitzonenangabe senden, z. B. mit `DateTime.SpecifyKind(DateTime.Now.Date, DateTimeKind.Unspecified)`. Ein Regressionstest sollte prüfen, dass die Anfrage-URL keinen Versatz enthält.

### Calendar.razor (Kalender, Schaltfläche „Bearbeiten")

- **Wirkungslose Aktion** — **Befund 2:** Beim Bearbeiten eines Serientermins zeigt der Dialog nicht das Datum des angeklickten Termins, sondern das des ersten Serientermins im angezeigten Monat. Beobachtet: „Bearbeiten" bei „Montag, 15. Februar" öffnet den Dialog mit Datum 01.02.2027.

  Folge: Wer das vermeintlich falsche Datum auf den 15.02.2027 korrigiert und speichert, verschiebt den Serienbeginn dorthin. Alle früheren Termine (28.12. bis 08.02.) verschwinden ohne Warnung (beobachtet).

  Ursache: `Edit` erhält nur die Termin-Id (Zeilen 109 und 126) und nimmt mit `FirstOrDefault` (Zeile 281) das erste Vorkommen im Monat. Dessen Datum geht in Zeile 302 an den Dialog. Die Suche gab es schon vor diesen Commits. 787432c setzt aber voraus, dass das angeklickte Datum angezeigt wird.

  Empfehlung: Beim Klick das konkrete Vorkommen (`it`) an `Edit` übergeben und dessen Datum anzeigen. Zusätzlich im Dialog bei Serien klar sagen, dass Änderungen für die gesamte Serie gelten und ein neues Datum den Serienbeginn verschiebt. Bisher fehlt jeder Hinweis: Eine Portionsänderung im Februar galt auch für Dezember und Januar.

### CalendarEventDialog.razor (Dialog „Termin bearbeiten")

- **Unerklärte Blockade** — **Befund 3:** Eine Serie lässt sich über den Dialog nur mit Umwegen beenden, und das Ergebnis passt nicht zur Anzeige.

  1. Wer bei einer bestehenden Serie „Wöchentlich wiederholen" abwählt und speichert, erhält: „Bitte „Wöchentlich wiederholen" aktivieren, um die ausgewählten Wochentage zu übernehmen." Das fordert zum Gegenteil dessen auf, was die Person will. Dass sie stattdessen die Wochentage abwählen muss, steht nirgends (Zeile 405, Text in `UiStrings.resx` Zeile 297).
  2. Sind auch die Wochentage abgewählt, wird gespeichert, aber nicht am angezeigten Datum. Beobachtet: Der Dialog zeigt 01.02.2027. Nach dem Speichern sind Januar und Februar leer, der Einzeltermin steht am 28.12.2026. Ursache ist Zeile 440, die bei unverändertem Datum immer den Serienbeginn sendet, auch wenn der Termin keine Serie mehr ist.

  Empfehlung: Wochentage ausblenden oder deaktivieren und ignorieren, solange „Wöchentlich wiederholen" nicht aktiv ist. Alternativ mindestens beide Auswege nennen, z. B. „Bitte „Wöchentlich wiederholen" aktivieren oder die Wochentage abwählen." In Zeile 440 den Serienbeginn nur beibehalten, wenn der Termin eine Serie bleibt, sonst das angezeigte Datum speichern.

## Vorbestehende Beobachtung (kein Befund dieser Commits)

- Liegt das Startdatum nicht auf einem gewählten Wochentag, erscheint der Starttag trotzdem als zusätzlicher Termin. Beobachtet: Serie „Montag, Sonntag" mit Start am Mittwoch, 30.12., ergibt auch einen Termin am Mittwoch. Da das Datumsfeld mit „heute" vorbelegt ist, trifft das leicht zu. Ob das gewollt ist, ist eine fachliche Entscheidung (`CalendarService.cs` Zeile 182).

## Geprüfte Interaktionen

- Wöchentliche Serie anlegen, Starttag (28.12.) ist selbst ein Montag → unauffällig, der Starttag erscheint genau einmal
- Späteres Vorkommen bearbeiten (Februar), nur Portionen ändern → frühere Vorkommen bleiben erhalten, der Serienbeginn bleibt der 28.12.; angezeigtes Datum falsch (Befund 2)
- „Wöchentlich wiederholen" ohne Wochentag speichern → unauffällig, verständliche Meldung, nichts gespeichert
- Wochentag ohne „Wöchentlich wiederholen" speichern → beim Neuanlegen unauffällig (Meldung, nichts gespeichert); beim Beenden einer Serie irreführend (Befund 3)
- Eingabe nach der Fehlermeldung korrigieren und speichern → unauffällig
- Klick auf den Text eines Wochentags → unauffällig, schaltet an und wieder aus (Montag, Mittwoch, Sonntag geprüft)
- Serientermin löschen, „Abbrechen" → unauffällig, die Serie bleibt vollständig erhalten
- Serientermin löschen, bestätigen → unauffällig, die Warnung nennt ausdrücklich „die GESAMTE Serie"
- Einzeltermin löschen → ohne Rückfrage, wie bisher
- „Heute" im Kalender und Datumsvorgabe im Dialog → unauffällig, auch wenn in UTC noch der Vortag gilt
- „Heute"/„Morgen"/Wochentag in „Geplante Rezepte" → Beschriftungen korrekt, Auswahl der Termine je nach Zeitzone falsch (Befund 1)
- Fehlermeldung im Dialog bei 390 × 700 Pixeln → unauffällig, im sichtbaren Bereich

## Grenzen der Prüfung

- Die Sommerzeit wurde über eine UTC+2-Zeitzone im Testprozess nachgestellt, nicht an einem echten Sommertag.
- Der Bestätigungsdialog ist ein Browserdialog und auf Screenshots nicht sichtbar. Geprüft wurden sein Text und die Wirkung beider Schaltflächen.

## Geprüfte Dateien

- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/ScheduledRecipes.razor`
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`
- `Rezepte.Web/Resources/UiStrings.resx` (neue Texte)
- Zur Ursachenklärung: `Rezepte.Web/Controllers/CalendarController.cs`, `Rezepte.Web/Services/CalendarService.cs`, `Rezepte.Web/Models/CalendarEventDto.cs`
