# Anforderung: Vermeidung von Chromium-Jumplist-Artefakten bei automatisierten Browsern

## Anforderungstyp

`Fehlerbericht`

**Beobachtetes Fehlverhalten:** Automatisierte Playwright-Chromium-Browser (E2E-/Browsertests, Screenshot- und Diagnoseskripte) erzeugen unter Windows in `%AppData%\Microsoft\Windows\Recent\CustomDestinations` Sprunglistendateien, die den temporären Testprofilen zugeordnet sind. Bei der Diagnose wurden 1.984 solcher Dateien gefunden. Die temporären Profile werden außerdem nicht zuverlässig aufgeräumt. Die Dateiflut belastet bzw. beschädigt offenbar profilbezogene Explorer-Zustände (u. a. Navigationsbaum und Icon-Verhalten).

**Erwartetes Verhalten:** Automatisierte Test-, Screenshot- und Diagnosebrowser des Repositories erzeugen unter Windows keine benutzerbezogenen Chromium-Jumplist-Artefakte mehr.

Diese beiden Angaben bilden die fachliche Grundlage für den reproduzierenden Regressionstest (siehe `/fix-with-test`).

## Fachliche Zusammenfassung

Alle automatisierten Chromium-Starts des Repositories (.NET-Browsertests über `PlaywrightBrowserFixture` sowie das JavaScript-Screenshotskript `scripts/screenshots/generate-screenshots.js`) verwenden einen zentral definierten, nachweislich wirksamen Launch-Standard, der die Erzeugung von `CustomDestinations`-Dateien unter Windows verhindert. Der Standard wird über eine gemeinsame fachliche Launch-Konfiguration bzw. eine zentrale Hilfsfunktion je Technologie-Stack bereitgestellt und durch eine Regressionssicherung abgesichert, die direkte, ungeschützte Chromium-Starts erkennt.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein temporäres Chromium-Testprofil, das durch einen automatisierten Browserstart (Test, Fixture, Screenshot- oder Diagnoseskript) unter Windows entsteht.
- **Auslösende Ereignisse:** Jeder automatisierte Chromium-Start im Repository, also Ausführung der .NET-Browsertests über die gemeinsame Fixture und Ausführung von `scripts/screenshots/generate-screenshots.js`.
- **Erwartete Wirkung:** Während und nach einem kontrollierten Playwright-Lauf unter Windows entsteht für das temporäre Testprofil keine neue Datei in `%AppData%\Microsoft\Windows\Recent\CustomDestinations`. Die Testergebnisse bleiben unverändert.
- **Umgang mit fehlenden Objekten:**
  - Temporäre Chromium-Profile: werden bei jedem Browserstart vom Playwright-Chromium erzeugt; sie werden nicht wiederverwendet, sondern durch den Launch-Standard am Entstehen von Jumplist-Artefakten gehindert.
  - Bereits vorhandene `CustomDestinations`-Dateien und verwaiste temporäre Profile: nicht Teil dieses Scopes (siehe Ausschlüsse; Klärung offen).
- **Scope-Ausschlüsse:**
  - Keine Bereinigung bereits vorhandener Jumplist-Dateien in `%AppData%\Microsoft\Windows\Recent\CustomDestinations` (offen, siehe Offene Fragen).
  - Kein Aufräumen verwaister temporärer Playwright-Profile (offen, siehe Offene Fragen).
  - Keine Änderung am Windows-Explorer oder an Windows-Einstellungen für Sprunglisten.
  - Keine Änderung am Browserverhalten des Nutzers außerhalb automatisierter Läufe.
  - Kein Einsatz des Schalters `--disable-custom-jumplist` ohne Wirksamkeitsnachweis; ein unwirksamer Schalter wird nicht formal gesetzt.

## Betroffene Klassen und Komponenten

- **Datenmodellklassen:** keine.
- **Logikklassen / Services:**
  - `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs` (zentrale Launch-Optionen inkl. wirksamem Schalter; aktuell `new BrowserTypeLaunchOptions { Headless = true }` ohne `Args`).
  - Neue zentrale Launch-Konfiguration für .NET (Konstante oder Hilfsklasse, z. B. im Infrastructure-Namespace), die von der Fixture verwendet wird.
- **Interfaces:** keine voraussichtlich erforderlich.
- **Enums:** keine.
- **UI-Komponenten / Controller:** keine.
- **JavaScript-Skripte:**
  - `scripts/screenshots/generate-screenshots.js` (aktuell `chromium.launch({ headless: true })`); umzustellen auf eine zentrale Launch-Hilfsfunktion oder eine dokumentierte gemeinsame Konstante.
- **Tests:**
  - Neue Regressionssicherung (Guard-Test, Quelltext-/Architekturprüfung oder zentraler Launcher), die direkte Chromium-Starts ohne den zentralen Standard erkennt und das Screenshot-Skript einschließt.
  - Bestehende .NET-Browsertests über die gemeinsame Fixture (Ausführung als repräsentativer Lauf).
- **Dokumentation (Pflicht im PR):** Nachweis des wirksamen Schalters je eingesetztem Playwright-Chromium-Build unter Windows, Nebenwirkungsbewertung (insbesondere `--test-type`), Ergebnis des kontrollierten Windows-Laufs mit Vorher-/Nachher-Vergleich von `CustomDestinations`.

## Implementierungsansatz

- **Schalterwahl:** Vor der Umsetzung ist für die eingesetzten Playwright-Chromium-Builds unter Windows zu verifizieren, welcher Schalter das Schreiben von `CustomDestinations`-Dateien tatsächlich unterbindet. Hypothese laut Kundenanforderung: `--disable-custom-jumplist` ist im aktuellen Chromium-Quelltext nicht mehr vorhanden; die Unterdrückung erfolgt voraussichtlich über `--test-type`. Dies ist eine unverifizierte Annahme und muss experimentell belegt werden.
- **Events, Hooks, Erweiterungspunkte:** Keine Anwendungs-Events betroffen. Erweiterungspunkt ist der Launch-Aufruf (`BrowserTypeLaunchOptions.Args` in .NET bzw. `chromium.launch({ args })` in JavaScript).
- **Neue Klasse oder Erweiterung:** Eine zentrale Launch-Konfiguration für .NET (neue Klasse oder Konstante) und eine zentrale Hilfsfunktion bzw. Konstante für JavaScript. Die Pakete `Microsoft.Playwright` und `playwright` sind verschieden; eine gemeinsame Implementierung ist daher nicht möglich, nur eine gemeinsame fachliche Konfiguration.
- **Abhängigkeiten:** Bestehende .NET-Browsertests nutzen `PlaywrightBrowserFixture` über xUnit-Collections; die Fixture ist die einzige .NET-Stelle mit Chromium-Start (laut Befund). Das Screenshot-Skript ist technisch getrennt.
- **Regressionssicherung:** Die Prüfung muss sowohl .NET-Quelltext (direkte `LaunchAsync`-Aufrufe außerhalb der zentralen Konfiguration) als auch JavaScript-Quelltext (direkte `chromium.launch`-Aufrufe ohne zentrale Hilfsfunktion) erfassen.
- **Reproduktion:** Die Diagnose zeigt die Dateiflut im Live-System; ob sie sich in einem kontrollierten Lauf vor der Änderung reproduzieren lässt, ist unverifiziert und vor der Umsetzung zu messen. Lässt sie sich nicht reproduzieren, ist diese Messgrenze im PR zu dokumentieren.

## Konfiguration

Keine Konfiguration über Anwendungseinstellungen vorgesehen. Der Launch-Standard ist eine feste, zentral im Testcode definierte Konfiguration (Entwicklungs-/Testinfrastruktur, nicht benutzer- oder laufzeitabhängig). Der Standard wird nicht über `docs/configuration.md` gesteuert.

## Nachträgliche Scope-Entscheidungen (Anwender, 2026-12-27)

Nach der Planung wurden folgende, bei der ursprünglichen Übersetzung noch offene Fragen durch den Anwender entschieden:

- **Aufräumen verwaister Profile / bestehender Jumplist-Dateien (vormals Offene Fragen 4 und 5):** Ausdrücklich **nicht** Bestandteil dieses Issues. Begründung: Profile in `%TEMP%` stammen nachweislich auch aus anderen Projekten; `CustomDestinations` enthält auch Sprunglisten regulärer, vom Nutzer angehefteter Anwendungen. Ein automatisierter Lauf darf diese Benutzerdaten nicht verändern.
- **Scope-Erweiterung:** Zusätzlich zur ursprünglichen Anforderung sollen im Rahmen dieser Bearbeitung zwei bei der Bestandsaufnahme entdeckte, vorbestehende und auftragsfremde Testfehler analysiert und behoben werden:
  - Die 8 fehlschlagenden Tests `HealthEndpointTests`/`HealthEndpointPathBaseTests` (HTTP 503 statt 200).
  - Der zustandsabhängige Fehler in `PluginWorkspaceBrowserTests.CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback`.

  Diese Korrektur ist fachlich unabhängig von der Jumplist-Vermeidung und wird im Plan als eigene, vorgelagerte Teilaufgabe mit eigener Ursachenanalyse geführt (siehe `plan.md`).
- **Zweite Scope-Erweiterung (Anwender, 2026-12-27, nach dem ersten Testlauf):** Das Screenshot-Skript (`scripts/screenshots/generate-screenshots.js`) bricht reproduzierbar beim Kalender-Schritt ab (`waitForFunction`-Timeout, erwartet genau 5 sichtbare Termine). Ursache: `DemoDataSeeder.SeedCalendarAsync` sät Termine ab `DateTime.Today.AddDays(1..5)`; `Calendar.razor` zeigt standardmäßig nur den laufenden Kalendermonat. Fällt der fünfte Termin in den Folgemonat (z. B. am Monatsende), ist er in der Default-Ansicht nicht sichtbar, und das Skript wartet vergeblich. Dieser Fehler besteht unabhängig vom Chromium-Launch-Standard und trat auch mit dem unveränderten Skript auf. Der Anwender hat entschieden: **Diese Ursache soll im Rahmen dieser Bearbeitung ebenfalls behoben werden**, damit das Skript unabhängig vom aktuellen Datum vollständig durchläuft (analog zu T1/T2). Die konkrete Behebung (z. B. monatsstabile Seed-Daten oder Anpassung der Kalender-Default-Ansicht in den Tests/Demo-Daten) ist Teil der Umsetzung; produktive Nutzer-UI darf dabei nicht beeinträchtigt werden.
- **Dritte Scope-Erweiterung (Anwender, 2026-12-27, nach dem zweiten Testlauf):** Die Sichtprüfung des jetzt vollständig durchlaufenden Screenshot-Skripts deckte einen bisher unbekannten, produktiven Darstellungsfehler auf: In der Kalenderansicht steht hinter jeder Uhrzeit der Rohtext „:t" (z. B. „28.12.2026 19:00:00:t"), vermutlich ein fehlerhafter Format-String. Dieser Fehler ist unabhängig vom Chromium-Launch-Standard und vom Kalender-Seeding-Fix (Scope-Erweiterung 2) — er betrifft die Zeit-Formatierung, nicht das Datum der Termine. Der Anwender hat entschieden: **Auch dieser Fehler soll im Rahmen dieser Bearbeitung behoben werden.** Da die Ursache voraussichtlich in der Kalender-UI (`Calendar.razor` oder einer zugehörigen Formatierungs-/Localizer-Komponente) liegt, ist dies potenziell eine UI-Änderung und löst ggf. ein Usability-Review aus.
- **Bestätigte Scope-Ausschlüsse (siehe `plan.md`, Tabelle „Scope-Ausschlüsse"):** Keine Absicherung fremder/manuell gestarteter Browser (3), keine Angleichung der Playwright-Versionen/kein neues Lockfile (6), sowie — nach der zweiten Planungsrunde — kein Umstellen von `PluginIntegrityAppFixture`, `ImportPhotoAppFixture` und `PathBaseImportAppFixture` auf ein eigenes Anwendungsverzeichnis (7). Alle vom Anwender am 2026-12-27 bestätigt.
- **Vierte Scope-Erweiterung (Anwender, 2026-12-27, nach dem Usability-Review zur dritten Scope-Erweiterung):** Das Usability-Review zur `:t`-Korrektur deckte einen weiteren, vorbestehenden, aber in den geänderten Ausdrücken liegenden Fehler auf: `Calendar.razor` ruft auf `it.Occurrence` zusätzlich `.ToLocalTime()` auf, obwohl der Wert bereits lokal ist (Zeilen u. a. 57, 58, 73, 104, 121, 283, 284, 317). Dadurch verschiebt sich die angezeigte Uhrzeit um die Zeitzonendifferenz (z. B. 18:00 → 19:00 im Winter, 20:00 im Sommer), und ein Termin kurz nach Mitternacht kann dem falschen Kalendertag zugeordnet werden; erneutes Speichern ohne inhaltliche Änderung verschiebt den Termin dann dauerhaft um einen Tag. Der Anwender hat entschieden: **Auch dieser Fehler soll im Rahmen dieser Bearbeitung behoben werden**, einschließlich der Anpassung der UTC-Monatsgrenzen (Zeilen ca. 191–194), die von derselben fehlerhaften Umrechnung abhängen.
- **Fünfte Scope-Erweiterung (Anwender, 2026-12-27, gleichzeitig mit der vierten):** Das Usability-Review fand zusätzlich klar vorbestehende, außerhalb des bisherigen Diffs liegende Fehler: In `CalendarEventDialog.razor` wird eine geänderte oder entfernte Rezept-Zuordnung ohne Fehlermeldung nicht gespeichert, die Option „Wöchentlich“ erzeugt keine wiederkehrende Terminserie, die Wochentagsnamen sind unlokalisiert englisch, und ein Klick auf den Text der Tageszeit wählt sie nicht aus. Außerdem verwendet `ScheduledRecipes.razor:215` dasselbe fehlerhafte `.ToLocalTime()`-Muster wie Calendar.razor (ungetestet, vermutlich derselbe Fehler). Der Anwender hat entschieden: **Auch diese Fehler sollen im Rahmen dieser Bearbeitung behoben werden.**
  - Die Umsetzung (Commits `3b245a3`, `d31eec3`, `33ae28b`) machte die „Wöchentlich wiederholen“-Option erstmals über die UI erreichbar und deckte dadurch zwei weitere, zuvor unerreichbare Logikfehler auf: Der Serienstart erscheint doppelt, wenn sein Wochentag auch als Wiederholungstag gewählt ist (`CalendarService.cs`), und das Bearbeiten/Speichern eines Serientermins in einem späteren Monat verschiebt den Serienbeginn, wodurch frühere Vorkommen verschwinden (`Calendar.razor`). Beides wird als Fertigstellung der fünften Scope-Erweiterung behoben, ebenso zwei durch dieselbe Implementierung eingeführte, umgebungsabhängige Testfehler (kulturabhängige Assertion, monatsendabhängiger Test) sowie die fehlende Validierung „wöchentlich ohne Wochentag“/„Wochentag ohne wöchentlich“ und die fehlende Klick-Verknüpfung der Wochentags-Checkbox-Labels.
  - **Löschen eines Serientermins (Anwender, 2026-12-27):** Das Löschen eines einzelnen angezeigten Termins einer Serie löscht aktuell ohne Warnung die gesamte Serie (das Datenmodell kennt keine Einzelvorkommen-Ausnahmen). Der Anwender hat entschieden: Für dieses Issue nur einen Bestätigungs-/Warnhinweis vor dem Löschen ergänzen; die echte Einzelvorkommen-Lösch-Funktion ist als eigenständiges Feature in Issue [#291](https://github.com/martin-stromberg/Rezepte/issues/291) erfasst und **nicht** Teil dieser Bearbeitung.
- **Sechste Scope-Erweiterung (Anwender, 2026-12-27, nach dem zweiten Usability- und Code-Review der vierten/fünften Erweiterung):** Der aktuelle Tag („Heute“/„Morgen“) wird an mehreren Stellen weiterhin über `DateTime.UtcNow` statt über die lokale Zeit bestimmt (`Calendar.razor:166,168`, `ScheduledRecipes.razor:100`, `CalendarEventDialog.razor:627`, `CalendarController.cs:38–39`), was kurz nach Mitternacht zu einer falschen Tagesanzeige führen kann. Vorbestehend, nicht durch diese Bearbeitung verursacht. Der Anwender hat entschieden: **Auch dieser Fehler soll im Rahmen dieser Bearbeitung behoben werden.**
- **Verschieben des Serienbeginns durch beliebige Serien-Änderungen (Anwender, 2026-12-27/28):** Weitere Review-Runden zur fünften Scope-Erweiterung zeigten, dass nicht nur eine Datumsänderung, sondern auch das Abschalten von „Wöchentlich wiederholen“ oder eine reine Änderung der Wochentagsauswahl bei einem bestehenden Serientermin denselben Effekt hat (frühere Vorkommen verschwinden ohne Warnung), da `CalendarService.GetOccurrencesAsync` alle Vorkommen — auch vergangene — rein virtuell aus dem aktuellen `StartDate`/`Recurrence`/`RecurrenceDays` berechnet. Der Anwender hat entschieden: **Warnhinweis ergänzen (analog zum bereits bestätigten Warnhinweis bei Datumsänderung).** Umgesetzt als eine konsolidierte Prüfung (Commit `916a841`), die vor dem Speichern eines bestehenden Serientermins warnt, sobald sich Datum, Wiederholungs-Status oder Wochentage gegenüber dem geladenen Zustand ändern.
- **Bekannte, bewusst zurückgestellte Einschränkung (Anwender, 2026-12-28):** Rezept, Tageszeit und Portionen eines Serientermins gelten weiterhin für die gesamte Serie (auch für bereits vergangene Vorkommen) — ohne Hinweis im Dialog, aber ohne Datenverlust (es verschwindet kein Termin). Das ist eine Konsequenz desselben fehlenden Einzelvorkommen-Modells wie beim Löschen (siehe oben) und wird **nicht** in diesem Issue behoben, sondern zusammen mit Issue [#291](https://github.com/martin-stromberg/Rezepte/issues/291) als bekannte Grenze des aktuellen Datenmodells dokumentiert.
- **Bekannter, vorbestehender Randfall (nicht behoben):** Wird das Datumsfeld im Bearbeitungsdialog geleert, wird beim Speichern `01.01.0001` gespeichert, ohne Fehlermeldung (`CalendarEventDialog.razor`, ca. Zeilen 443–460). Vorbestehend, nicht durch diese Bearbeitung verursacht oder verschlimmert; als bekannter niedrigpriorer Befund für die PR-Beschreibung vermerkt, nicht Teil dieser Bearbeitung.

## Offene Fragen

1. **Wirksamer Schalter:** Welcher Chromium-Schalter verhindert unter Windows tatsächlich das Erzeugen von `CustomDestinations`-Dateien bei den eingesetzten Playwright-Chromium-Builds? Vor Umsetzung experimentell zu verifizieren (Aufgabe 1).
2. **Nebenwirkungen von `--test-type`:** Welche Auswirkungen hat der Schalter auf Testergebnisse, Warnungen oder Verhalten der Browser-Fixture? Ist er für alle automatisierten Läufe akzeptabel?
3. **Reproduzierbarkeit:** Lässt sich die Dateiflut vor der Änderung in einem kontrollierten Windows-Lauf reproduzieren? Falls nicht, ist die Messgrenze zu dokumentieren (Aufgabe 5).
4. ~~**Aufräumen verwaister Profile:**~~ Entschieden (siehe „Nachträgliche Scope-Entscheidungen“): nicht Bestandteil dieses Issues.
5. ~~**Bestehende Jumplist-Dateien:**~~ Entschieden (siehe „Nachträgliche Scope-Entscheidungen“): nicht Bestandteil dieses Issues.
6. **Geltungsbereich Regressionssicherung:** Soll die Sicherung auch Diagnoseskripte außerhalb von `scripts/screenshots/` erfassen? Laut Befund existieren keine weiteren direkten Chromium-Starts; dies ist eine unverifizierte Annahme, die die Bestandsaufnahme prüfen muss.
