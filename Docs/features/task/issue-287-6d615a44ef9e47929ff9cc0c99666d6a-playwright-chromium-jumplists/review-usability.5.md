# Usability-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurden die Commits f427cd6, f8d6485, 6349c50, 99a38a7, 66de7e5 und d6cb103 in der laufenden Anwendung (veröffentlichter Release-Build von d6cb103, temporäre Datenbank mit Demodaten, Chromium). 66de7e5 und d6cb103 ändern nur Tests.

Die angekündigten Korrekturen wirken in den Hauptabläufen: Die Verschiebungs-Warnung erscheint, „Abbrechen" verhindert das Speichern, eine Serie lässt sich ohne Fehlermeldung beenden, und die Lademeldung verschwindet beim Monatswechsel. Es bleiben fünf Befunde. Befund 1 ist eine Regression aus f8d6485. Bei Befund 3 gehen Termine ohne Warnung verloren. Die Befunde 4 und 5 sind von geringer Bedeutung.

## Befunde

### CalendarEventDialog.razor (Dialog „Neuer Termin" / „Termin bearbeiten")

- **Wirkungslose Aktion** — **Befund 1 (Regression durch f8d6485):** Wer beim **Neuanlegen** nur unter „Wöchentlich an" einen Wochentag ankreuzt und „Wöchentlich wiederholen" übersieht, bekommt ohne jeden Hinweis einen Einzeltermin statt einer Serie.

  Beobachtet: neuer Termin am 01.03.2027, nur „Montag" angekreuzt, „Speichern". Der Dialog schließt sich wie bei Erfolg. Im Kalender steht nur der 01.03., die Montage 08., 15., 22. und 29.03. fehlen. Vor f8d6485 erschien hier „Bitte „Wöchentlich wiederholen" aktivieren, um die ausgewählten Wochentage zu übernehmen."

  Die fünfte Scope-Erweiterung in `requirement.md` verlangt diese Prüfung ausdrücklich („Wochentag ohne wöchentlich"). f8d6485 hat sie für alle Fälle entfernt, nicht nur für das Beenden einer Serie (Zeilen 442–444).

  Empfehlung: Die Wochentage nur anzeigen oder bedienbar machen, solange „Wöchentlich wiederholen" angehakt ist. Das behebt auch Befund 2. Bleiben sie immer bedienbar, muss die Meldung zurückkehren, außer wenn eine bestehende Serie beendet wird (`wasWeeklyAtLoad`).

- **Wirkungslose Aktion** — **Befund 2:** Nach dem Abwählen von „Wöchentlich wiederholen" bleiben die Wochentage unverändert blau angehakt und anklickbar, obwohl sie nicht mehr wirken (Zeilen 129–141).

  Beobachtet: Serie „Dienstag, Freitag", Haken bei „Wöchentlich wiederholen" entfernt. Unter der Überschrift „Wöchentlich an" stehen weiterhin „Dienstag" und „Freitag" mit Haken, nicht ausgegraut. Das Formular sagt damit gleichzeitig „nicht wöchentlich" und „wöchentlich an Dienstag, Freitag". Erst nach Speichern und erneutem Öffnen sind die Haken weg.

  Empfehlung: Block „Wöchentlich an" ausblenden oder die Kontrollkästchen deaktivieren, solange „Wöchentlich wiederholen" nicht angehakt ist.

- **Erreichbarkeit** — **Befund 3 (fehlender Warnhinweis):** Das Beenden einer Serie entfernt ohne Warnung alle anderen Termine der Serie, auch die vor dem angeklickten.

  Beobachtet: Serie mit neun Terminen im März 2027. Beim 16.03. „Wöchentlich wiederholen" abgewählt und gespeichert. Es erscheint keine Rückfrage, übrig bleibt nur der 16.03. Auch die Termine am 02., 05., 09. und 12.03. sind weg. Wird im selben Schritt das Datum geändert (17.03. auf 20.03.), erscheint ebenfalls keine Warnung, weil die Bedingung in Zeile 456 `isWeeklyRecurrence` verlangt.

  Eine Laiin erwartet „ab jetzt keine Wiederholung mehr" und nicht den Verlust der früheren Termine. Beim Löschen der Serie und beim Verschieben des Serienbeginns warnt die Anwendung vor genau dieser Folge. Seit f8d6485 führt der naheliegende Weg ohne Zwischenmeldung dorthin.

  Empfehlung: Vor dem Speichern über denselben Bestätigungsweg nachfragen, wenn `wasWeeklyAtLoad` gilt und `isWeeklyRecurrence` nicht mehr gesetzt ist. Textvorschlag: „Die wöchentliche Wiederholung wird beendet. Es bleibt nur der Termin am {Datum}; alle anderen Termine der Serie, auch frühere, werden entfernt. Fortfahren?"

- **Erreichbarkeit** — **Befund 4 (gering, Text der Verschiebungs-Warnung):** Der Text ist für den Hauptfall klar, passt aber in zwei Fällen nicht zum Ergebnis (`UiStrings.resx` Zeile 299, Bedingung in Zeile 456).

  1. Wird der erste Termin auf ein früheres Datum gelegt (12.10. auf 05.10.2027), behauptet die Warnung, frühere Termine würden entfernt. Tatsächlich wird keiner entfernt, es kommt einer hinzu.
  2. Wird ein Dienstagstermin auf einen Donnerstag gelegt (19.10. auf 21.10.2027), steht danach ein einzelner Termin am Donnerstag, und die Serie läuft weiter dienstags (26.10., 02.11. usw.). Der Text „verschiebt den Beginn der GESAMTEN Serie" lässt erwarten, dass auch die folgenden Termine donnerstags liegen.

  Empfehlung: Den Satz zu den früheren Terminen nur zeigen, wenn das neue Datum nach dem bisherigen Serienbeginn liegt (`seriesStartDateAtLoad`). Ergänzen: „Die Wochentage der Serie bleiben unverändert."

- **Wirkungslose Aktion** — **Befund 5 (gering, nur bei sehr langsamer Antwort):** 6349c50 schützt vor verspäteten Vorschau-Antworten eines **anderen** Termins, aber nicht vor einer eigenen Rezeptwahl im selben Dialog.

  Beobachtet mit künstlich um 9 Sekunden verzögerter Vorschau: Termin mit „Spaghetti Carbonara" geöffnet, währenddessen „Kartoffelgratin" gewählt. Der Dialog zeigt zuerst „Kartoffelgratin" und springt dann auf „Spaghetti Carbonara" zurück. Gespeichert wird richtig „Kartoffelgratin", die Anzeige ist also falsch. `SelectRecipe` (Zeile 661) und `RemoveSelectedRecipe` (Zeile 678) erhöhen `dialogParamsVersion` nicht, deshalb greift die Prüfung in Zeile 381 nicht.

  Empfehlung: In beiden Methoden `dialogParamsVersion` erhöhen.

## Vorbestehende Beobachtungen (keine Befunde dieser Commits)

- Rezeptsuche im Dialog: Tippen allein liefert keine Treffer und keinen Hinweis, erst „Suchen" startet die Suche. Die vorgesehene Suche während der Eingabe (Zeilen 214 und 592) arbeitet offenbar mit dem alten Feldwert, weil `@bind` ihn erst beim Verlassen des Feldes übernimmt.
- Während die Rezeptvorschau lädt, zeigt der Dialog „Kein Rezept ausgewählt", obwohl der Termin ein Rezept hat.
- Wurde eine Serie in einem anderen Tab gelöscht, hilft „Bitte versuche es erneut" nicht. Der Eintrag bleibt bis zum nächsten Laden des Monats stehen, jeder Versuch scheitert gleich.

## Geprüfte Interaktionen

- Späteres Vorkommen einer Serie, Datum geändert, speichern → Warnung erscheint und ist für den Hauptfall verständlich; Text in Sonderfällen ungenau (Befund 4)
- Warnung mit „Abbrechen" beantworten → unauffällig: Dialog bleibt mit den Eingaben offen, in der Datenbank ist nichts geändert; erneutes Speichern warnt wieder
- Datum danach zurückstellen und speichern → unauffällig, keine Warnung, alle Termine der Serie erhalten
- Warnung bestätigen → unauffällig, Ergebnis wie angekündigt
- Nur Wochentage oder Portionen einer Serie ändern → unauffällig, keine Verschiebungs-Warnung, Serienbeginn bleibt
- Serie beenden mit angehakten Wochentagen → keine Fehlermeldung mehr; Haken bleiben sichtbar (Befund 2), übrige Termine verschwinden ohne Warnung (Befund 3)
- „Wöchentlich wiederholen" ohne Wochentag → unauffällig, verständliche Meldung
- Wochentag ohne „Wöchentlich wiederholen" beim Neuanlegen → Befund 1
- Ladefehler (Serie in zweitem Tab gelöscht, dann „Bearbeiten") → unauffällig: Meldung ist auch weit unten auf der Seite sichtbar und nicht verdeckt
- Ladefehler, danach Monat vor, Monat zurück oder „Termin erstellen" → unauffällig, Meldung verschwindet und kommt nicht wieder
- Neuer Einzeltermin, neue Serie, Termin von der Rezeptseite → unauffällig, keine Verschiebungs-Warnung
- Einzeltermin verschieben oder in eine Serie umwandeln → unauffällig, keine Verschiebungs-Warnung
- Eingaben ändern, während die Rezeptvorschau noch lädt (3 Sekunden verzögert) → unauffällig, Eingaben bleiben erhalten; Rezeptwahl währenddessen siehe Befund 5
- Dialog abbrechen und anderen Termin öffnen, während die erste Vorschau noch lädt → unauffällig, der zweite Termin wird richtig angezeigt
- Serie löschen (abbrechen und bestätigen), Einzeltermin löschen → unauffällig
- „Geplante Rezepte" auf der Startseite („Heute", „Morgen", Wochentag) → unauffällig
- „Heute" um 00:00 Uhr Ortszeit (in UTC noch der Vortag) → unauffällig in „Geplante Rezepte", als erster Kalendertag und als Datumsvorgabe im Dialog
- Kalender und Dialog bei 390 × 844 Pixeln → unauffällig, „Speichern" ist erreichbar

## Grenzen der Prüfung

- Der Bestätigungsdialog ist ein Browserdialog und auf Screenshots nicht sichtbar. Geprüft wurden sein Text und die Wirkung beider Schaltflächen.
- Langsame Antworten wurden mit einem vorgeschalteten Proxy erzeugt.

## Geprüfte Dateien

- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/Calendar.razor.css`
- `Rezepte.Web/Components/Pages/ScheduledRecipes.razor`
- `Rezepte.Web/Components/Pages/RecipePage.razor` (nur Diff und Dialogaufruf gelesen, Ablauf im Browser geprüft)
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`
- `Rezepte.Web/Resources/UiStrings.resx` (nur die Texte zu Kalender und Dialog)
