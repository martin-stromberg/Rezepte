# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

Der Rohtext „:t" ist behoben: Die Kalenderansicht zeigt nur noch eine kurze Uhrzeit, z. B. „19:00 · Portionen: 4". Die angezeigte Uhrzeit ist auf einem Server mit deutscher Zeitzone aber falsch (Befund 1). Der Fehler ist vorbestehend und nicht durch diesen Branch entstanden, betrifft aber genau die beiden geänderten Ausdrücke.

## Befunde

### Calendar.razor (Kalender, `/calendar`)

- **Wirkungslose Aktion** — Termine erscheinen mit falscher Uhrzeit und im Sommer teils am falschen Tag. Ein Termin wird als Ortszeit gespeichert (`StartDate` + `TimeOfDay`) und von der API ohne Zeitzonenangabe geliefert. `ToLocalTime()` behandelt ihn als UTC und addiert den Zeitzonenversatz des Servers.

  In der laufenden Anwendung beobachtet (Server auf deutscher Zeitzone):

  | Eingabe | Gespeicherte Zeit | Anzeige |
  |---|---|---|
  | Demo-Termine (laut `Docs/help/user-accounts.md` „jeweils um 18:00 Uhr"), Dezember | 18:00 | 19:00 |
  | „Morgens", Dezember | 08:00 | 09:00 |
  | „Mittags", Dezember | 12:00 | 13:00 |
  | „Nachts", Dezember | 22:00 | 23:00 |
  | „Abends", 14.07.2027 | 18:00 | 20:00 |
  | „Nachts", 14.07.2027 | 22:00 | **15.07.2027**, 00:00 |

  Folge für Anwender: Ein im Sommer für „Nachts" geplanter Termin steht am Folgetag. Wird er geöffnet und ohne Änderung gespeichert, wandert er dauerhaft einen weiteren Tag nach hinten (beobachtet: 14.07. → Anzeige 15.07. → nach dem Speichern Anzeige 16.07.).

  Fundstellen: `Rezepte.Web/Components/Pages/Calendar.razor` Zeilen 104 und 121 (auf dem Branch geändert) sowie 57, 58, 73, 283, 284 und 317 (gleiche Umrechnung, unverändert).

  Vorbestehend: Das ältere Bild `Docs/screenshots/calendar.png` vom 09.09.2026 zeigt für die 18-Uhr-Demo-Termine bereits „20:00:00:t".

  Empfehlung: `Occurrence` in `Calendar.razor` an allen genannten Stellen ohne `ToLocalTime()` verwenden. Zugleich die Monatsgrenzen in `LoadMonthAsync` (Zeilen 191–194) als Ortszeit statt als UTC übergeben, weil `CalendarService.GetOccurrencesAsync` sie direkt mit der gespeicherten Ortszeit vergleicht. `ScheduledRecipes.razor` Zeile 215 nutzt dieselbe Umrechnung und sollte mitgeprüft werden (hier nicht getestet). Ein Regressionstest sollte einen „Nachts"-Termin in der Sommerzeit abdecken.

## Vorbestehende Beobachtungen außerhalb des Diffs

`CalendarEventDialog.razor` wurde auf diesem Branch nicht geändert. Der Dialog ist aber über die Schaltflächen der Kalenderansicht erreichbar und wurde deshalb mitgeprüft. Ob diese Punkte in diesem Issue behoben werden, ist eine Scope-Entscheidung.

- **Wirkungslose Aktion: Rezept eines Termins ändern oder entfernen** — Beim Bearbeiten lassen sich „Ändern" und „Entfernen" bedienen, und der Dialog zeigt die neue Auswahl an. Nach „Speichern" steht ohne Fehlermeldung wieder das alte Rezept im Kalender (beides beobachtet). Ursache: `UpdateDto` (`CalendarEventDialog.razor`) und `UpdateCalendarEventDto` (`CalendarController.cs`) enthalten keine `RecipeId`.

  Empfehlung: `RecipeId` beim Aktualisieren mitgeben und speichern, oder die beiden Schaltflächen im Bearbeiten-Modus ausblenden.

- **Wirkungslose Aktion: „Wöchentlich an"** — Ein Termin mit allen sieben angehakten Wochentagen erschien nur einmal, im Folgemonat gab es keinen einzigen Termin (beobachtet). Ursache: Der Dialog setzt `Recurrence` nie auf `Weekly`, und `CalendarService` wiederholt nur Termine mit diesem Wert.

  Empfehlung: Beim Speichern `Recurrence = Weekly` setzen, sobald mindestens ein Wochentag gewählt ist, sonst `None`.

- **Erreichbarkeit: Beschriftungen im Dialog** — Die Wochentage stehen auf Englisch („Monday" … „Sunday") in einer deutschen Oberfläche. Ein Klick auf den Text „Nachts" wählt die Option nicht aus, nur der kleine Kreis reagiert (beobachtet).

  Empfehlung: Wochentage lokalisieren und die `label`-Elemente mit ihren Eingabefeldern verknüpfen.

- **Veraltetes README-Bild** — `Docs/screenshots/calendar.png` zeigt weiterhin den Rohtext „:t". Es sollte nach der Korrektur der Uhrzeit neu erzeugt werden, danach auch `demo.gif` (Inhalt des GIFs nicht geprüft).

## Geprüfte Interaktionen

Die Anforderung beschreibt für die Oberfläche nur die korrekte Zeitanzeige im Kalender (dritte Scope-Erweiterung). Alle weiteren Aktionen der Kalenderansicht wurden auftragsgemäß zusätzlich geprüft.

- Uhrzeit ohne Rohtext „:t" lesen, Termin mit Rezept (Zeile 104) → unauffällig
- Uhrzeit ohne Rohtext „:t" lesen, Termin ohne Rezept (Zeile 121) → unauffällig
- Schreibweise der Uhrzeit → unauffällig: „19:00" mit deutscher Serverkultur und ebenso mit invarianter Kultur. Mit invarianter Kultur erscheinen Tages- und Monatsnamen auf Englisch, weil die ganze Seite der Serverkultur folgt (vorbestehend).
- Richtigkeit von Uhrzeit und Tag → Befund vorhanden
- Monat vor und zurück wechseln → unauffällig
- Vergangene Tage anzeigen und verbergen → unauffällig
- Rezept über die Terminkarte öffnen → unauffällig
- Termin mit und ohne Rezept erstellen, Rezept über die Suche wählen → unauffällig
- Tageszeit eines Termins ändern → unauffällig
- Rezept eines Termins ändern oder entfernen → wirkungslos (vorbestehend, außerhalb des Diffs)
- Wöchentliche Wiederholung festlegen → wirkungslos (vorbestehend, außerhalb des Diffs)
- Termin löschen → unauffällig
- Interne Kennungen → unauffällig: Im Kalender und im Bearbeiten-Dialog ist keine GUID sichtbar, Rezepte werden über Titel und Bild gewählt. Das Feld für die Rezept-Id im Dialog ist visuell ausgeblendet.

## Geprüfte Dateien

- `Rezepte.Web/Components/Pages/Calendar.razor` (einzige UI-Datei der Anwendung im Diff)
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor` (nicht im Diff, mitgeprüft)

## Vorgehen

- Basisbranch: `staging` (laut Reflog), Merge-Base mit `origin/staging`: `956353d`.
- Geprüft wurde das vorhandene Release-Publish vom 27.12.2026, 12:29 Uhr (nach der Änderung an `Calendar.razor`), gestartet aus einer Kopie außerhalb des Repositories mit eigener Datenbank und Demo-Daten.
- Statt `generate-screenshots.js` lief ein eigenes Skript mit demselben Ablauf und `launchChromium`. Dadurch wurden die versionierten Bilder in `Docs/screenshots/` nicht überschrieben.
