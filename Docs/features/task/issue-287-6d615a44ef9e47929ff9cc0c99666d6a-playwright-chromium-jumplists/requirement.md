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
- **Bestätigte Scope-Ausschlüsse (siehe `plan.md`, Tabelle „Scope-Ausschlüsse"):** Keine Absicherung fremder/manuell gestarteter Browser (3), keine Angleichung der Playwright-Versionen/kein neues Lockfile (6), sowie — nach der zweiten Planungsrunde — kein Umstellen von `PluginIntegrityAppFixture`, `ImportPhotoAppFixture` und `PathBaseImportAppFixture` auf ein eigenes Anwendungsverzeichnis (7). Alle vom Anwender am 2026-12-27 bestätigt.

## Offene Fragen

1. **Wirksamer Schalter:** Welcher Chromium-Schalter verhindert unter Windows tatsächlich das Erzeugen von `CustomDestinations`-Dateien bei den eingesetzten Playwright-Chromium-Builds? Vor Umsetzung experimentell zu verifizieren (Aufgabe 1).
2. **Nebenwirkungen von `--test-type`:** Welche Auswirkungen hat der Schalter auf Testergebnisse, Warnungen oder Verhalten der Browser-Fixture? Ist er für alle automatisierten Läufe akzeptabel?
3. **Reproduzierbarkeit:** Lässt sich die Dateiflut vor der Änderung in einem kontrollierten Windows-Lauf reproduzieren? Falls nicht, ist die Messgrenze zu dokumentieren (Aufgabe 5).
4. ~~**Aufräumen verwaister Profile:**~~ Entschieden (siehe „Nachträgliche Scope-Entscheidungen“): nicht Bestandteil dieses Issues.
5. ~~**Bestehende Jumplist-Dateien:**~~ Entschieden (siehe „Nachträgliche Scope-Entscheidungen“): nicht Bestandteil dieses Issues.
6. **Geltungsbereich Regressionssicherung:** Soll die Sicherung auch Diagnoseskripte außerhalb von `scripts/screenshots/` erfassen? Laut Befund existieren keine weiteren direkten Chromium-Starts; dies ist eine unverifizierte Annahme, die die Bestandsaufnahme prüfen muss.
