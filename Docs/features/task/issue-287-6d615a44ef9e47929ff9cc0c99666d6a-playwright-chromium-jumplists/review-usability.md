# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurde Commit 916a841 in der laufenden Anwendung (veröffentlichter Release-Build dieses Commits, temporäre Datenbank mit Demodaten, Chromium).

**916a841 selbst ist ohne Befund.** Die Befunde 1 bis 3 des vorigen Reviews (`review-usability.5.md`) sind behoben, Befund 4 ist durch den allgemeineren Text erledigt. Jede Änderung im Dialog, durch die Termine einer bestehenden Serie wegfallen können (Datum, „Wöchentlich wiederholen", Wochentage), fragt jetzt vorher nach, ebenso das Löschen der Serie.

Die vier Befunde unten stammen nicht aus diesem Commit. Befund 1 führt zu verschwundenen Terminen, die Befunde 2 bis 4 sind gering.

## Befunde

### CalendarEventDialog.razor (Dialog „Neuer Termin" / „Termin bearbeiten")

- **Wirkungslose Aktion** — **Befund 1 (vorbestehend, bereits in `origin/staging`):** Wer das Datumsfeld leert und speichert, verliert den Termin ohne Fehlermeldung (Zeile 70).

  Beobachtet: Im Feld „Datum" die Rücktaste gedrückt. Das Feld springt auf „01.01.0001". Nach „Speichern" schließt sich der Dialog wie bei Erfolg, und der Termin liegt im Jahr 0001.
  - Neuer Einzeltermin: erscheint nirgends im geplanten Monat.
  - Bestehender Einzeltermin (08.09.2027): verschwindet aus dem Kalender, ohne Rückfrage.
  - Serie ab 13.09.2027: Die Serienwarnung erscheint. Nach dem Bestätigen beginnt die Serie im Jahr 0001 und zeigt auch vor dem bisherigen Beginn Termine (06.09.).

  Empfehlung: Leeres Datum in `SubmitForm` (Zeile 443) abweisen, vor der Serienwarnung und mit einer Meldung wie „Bitte ein Datum auswählen." Das Feld sollte leer bleiben statt „01.01.0001" zu zeigen.

- **Wirkungslose Aktion** — **Befund 2 (gering, nur bei sehr langsamer Antwort; Befund 5 des vorigen Reviews, weiter offen):** Eine eigene Rezeptwahl wird in der Anzeige von der verspäteten Vorschau des alten Rezepts überschrieben.

  Beobachtet mit künstlich um 9 Sekunden verzögerter Vorschau: Termin mit „Spaghetti Carbonara" geöffnet, währenddessen „Kartoffelsalat für den Grillabend" gewählt. Der Dialog springt danach auf „Spaghetti Carbonara" zurück. Gespeichert wird richtig der Kartoffelsalat.

  Empfehlung: In `SelectRecipe` (Zeile 680) und `RemoveSelectedRecipe` (Zeile 697) `dialogParamsVersion` erhöhen, damit die Prüfung in Zeile 390 greift.

- **Wirkungslose Aktion** — **Befund 3 (gering, vorbestehend):** Ein Doppelklick auf „Speichern" legt einen neuen Termin zweimal an (Zeile 144, Prüfung in Zeile 504).

  Beobachtet: vier schnelle Doppelklicks, viermal zwei gleiche Termine. Bei 80 und 150 Millisekunden Abstand zwischen den Klicks entstand hier nur ein Termin. Bei langsamerer Antwort des Servers wird das Zeitfenster voraussichtlich größer (nicht gemessen).

  Empfehlung: „Speichern" während des laufenden Speicherns deaktivieren oder weitere Aufrufe von `SubmitForm` ignorieren.

- **Unerklärte Blockade** — **Befund 4 (gering, vorbestehend):** Die Portionenzahl 0 wird uneinheitlich behandelt (Zeile 97).

  Beobachtet: Beim Neuanlegen erscheint nur „Termin konnte nicht gespeichert werden." ohne Hinweis auf die Portionen. Beim Bearbeiten wird 0 angenommen, und im Kalender steht „Portionen: 0".

  Empfehlung: In `SubmitForm` prüfen und in beiden Fällen „Bitte mindestens 1 Portion angeben." anzeigen.

## Gezielte Prüfpunkte zu 916a841

1. **Nur Wochentage einer Serie geändert** → unauffällig. Serie Montag und Mittwoch, beim 15.02.2027 Mittwoch ab- und Freitag angewählt: Die Warnung erscheint. „Abbrechen" speichert nichts und lässt den Dialog mit den Eingaben offen. Wird die Auswahl zurückgestellt, erscheint keine Warnung. Nach Bestätigen wechseln alle Mittwochstermine auf Freitag, auch die früheren, wie angekündigt. Der Text spricht nicht mehr vom Datum und passt zur Änderung.
2. **„Wöchentlich wiederholen" abgewählt** → unauffällig. Die Wochentage werden sofort ausgegraut, Kästchen und Beschriftung, auch bei 390 Pixeln Breite. Bisherige Haken bleiben blass sichtbar und sind nach erneutem Anwählen wieder da. Ein eigener Hinweistext fehlt, der Grund ist aber erkennbar: „Wöchentlich wiederholen" steht direkt über „Wöchentlich an".
3. **Nur Portionen, Rezept oder Tageszeit einer Serie geändert** → unauffällig, keine Warnung, Serienbeginn und Termine bleiben.
4. **Neuer Termin mit Wiederholung** → unauffällig, keine Warnung, weder im Kalender noch von der Rezeptseite aus.
5. **Text der Bestätigung** → unauffällig. Er beginnt und endet wie der Löschdialog („Dieser Termin gehört zu einer wöchentlichen Serie. … Fortfahren?") und hebt ebenfalls „GESAMTE" hervor.

## Beobachtungen (keine Befunde)

- Beim Beenden einer Serie entfallen alle übrigen Termine. Der Text sagt vorsichtiger, die Änderung „kann frühere Termine der Serie entfernen". Die Warnung reicht aus; ein eigener Satz für diesen Fall wäre genauer.
- Der erste Termin einer Serie bleibt stehen, auch wenn sein Wochentag abgewählt wird. Beispiel: Serie ab Montag, 01.03.2027, Montag abgewählt. Der 01.03. bleibt neben den Mittwochsterminen sichtbar. Der Serienbeginn wird immer angezeigt (`CalendarService.cs`, `GetOccurrencesAsync`).
- Portionen, Rezept und Tageszeit gelten immer für die ganze Serie, auch für frühere Termine, ohne dass der Dialog darauf hinweist. Das entspricht dem Auftrag; Änderungen an einzelnen Terminen gehören zum Umfeld von Issue #291.

## Geprüfte Interaktionen

- Serie anlegen, Wochentage ohne „Wöchentlich wiederholen" anklicken → unauffällig, Wochentage sind gesperrt
- „Wöchentlich wiederholen" ohne Wochentag, neu gewählt oder bei bestehender Serie alle abgewählt → unauffällig, verständliche Meldung, keine Warnung
- Datum eines Serientermins ändern → unauffällig, Warnung erscheint
- Datum, Wochentage und Wiederholung zugleich ändern → unauffällig, nur eine Rückfrage
- Serie beenden → unauffällig, Warnung erscheint, nach Bestätigen bleibt der angeklickte Termin
- Einzeltermin anlegen, verschieben, in eine Serie umwandeln, löschen → unauffällig, keine Rückfrage
- Serie löschen, abbrechen und bestätigen → unauffällig
- Datumsfeld leeren → Befund 1
- Rezept wählen, während die Vorschau noch lädt → Befund 2
- Doppelklick auf „Speichern" → Befund 3
- Portionen 0 → Befund 4
- Kalender im laufenden Monat, Monatswechsel, Uhrzeiten → unauffällig
- „Geplante Rezepte" auf der Startseite („Morgen", Wochentag) → unauffällig
- Termin von der Rezeptseite aus planen → unauffällig
- Kalender und Dialog bei 390 × 844 Pixeln → unauffällig

## Grenzen der Prüfung

- Der Bestätigungsdialog ist ein Browserdialog und auf Screenshots nicht sichtbar. Geprüft wurden sein Text und die Wirkung beider Schaltflächen.
- Die langsame Antwort bei Befund 2 wurde mit einem vorgeschalteten Proxy erzeugt.
- Die Beschriftung „Heute" in „Geplante Rezepte" kam nicht vor, weil für den Prüftag kein Termin angelegt war.
- Die Meldung bei fehlgeschlagenem Laden eines Serientermins wurde nicht erneut geprüft.

## Geprüfte Dateien

- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`
- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/Calendar.razor.css` (nur Diff)
- `Rezepte.Web/Components/Pages/ScheduledRecipes.razor`
- `Rezepte.Web/Components/Pages/RecipePage.razor` (nur Diff gelesen, Ablauf im Browser geprüft)
- `Rezepte.Web/Resources/UiStrings.resx` (nur die Texte zu Kalender und Dialog)
