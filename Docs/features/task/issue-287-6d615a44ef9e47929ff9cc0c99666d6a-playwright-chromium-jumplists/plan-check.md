# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

Zweite Prüfung. Alle fünf Lücken der ersten Prüfung (`plan-check.2.md`) sind geschlossen. Neue Lücken, die den Status beeinflussen, wurden nicht gefunden. Die Hinweise am Ende sollten bei der Umsetzung beachtet werden.

### Lücken der ersten Prüfung

| Lücke | Umsetzung im aktuellen Plan | Status |
|-------|-----------------------------|--------|
| Test `InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot` fehlte (T1) | Befund H5, Entscheidung „umstellen“ mit Regel für den Fall einer widerlegten Hypothese, Schritt 2, „Betroffene bestehende Tests“ | Geschlossen |
| Vorher-Stand der Screenshots fehlte | Befund B9, eigener Ablauf mit unverändertem Skript, Schritt 5, Sperre für Schritt 10 | Geschlossen |
| Guard-Regel widersprach der eigenen Lösung | R1 und R2 bewerten den Empfänger des Aufrufs; Beispieltabelle; beide Theory-Tests decken Verstoß und erlaubten Aufruf ab | Geschlossen |
| Entscheidung zu `PluginIntegrityAppFixture` und `ImportPhotoAppFixture` fehlte | Ausschluss 7 mit Begründung, Restrisiko und Status „bestätigt“; Dokumentationsregel entsprechend eingeschränkt; beide Fixtures sind Teil der Analyse T2 | Geschlossen |
| Nebenwirkungen zu spät bewertet, ohne Entscheidungsregel | Teil A in Schritt 6, Teil B in Schritt 11 vor dem Einchecken; Freigabe 2 mit Kriterien und Vorgehen bei Ablehnung | Geschlossen |

## Abgleich Akzeptanzkriterien

`requirement.md` enthält keinen eigenen Abschnitt „Akzeptanzkriterien“. Grundlage sind die Kriterien des Issues, die Muss-Aussagen aus `requirement.md` und die Scope-Entscheidungen vom 2026-12-27.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Jeder Chromium-Start nutzt den zentralen Launch-Standard | `ChromiumLauncher` und `chromium-launcher.js`; Umstellung in den Schritten 7 und 10 | `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers`, `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` | Abgedeckt |
| Kein bekannt wirkungsloser Schalter; Schalter und Wirksamkeit dokumentiert | Matrix V1 bis V6 je Revision mit Positivkontrolle, Freigabe 1 (Schritt 6); Beleg in XML-Dokumentation, `Docs/testing.md` und PR | V1 bis V3; `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` | Abgedeckt |
| Lösung so zentral wie sinnvoll; neue Tests und Skripte werden erfasst | Je Stack ein Launcher; der Guard-Test erzwingt gleiche Argumentlisten (R4) | `CentralLaunchers_…`, `FindViolations_…` | Abgedeckt |
| Regressionssicherung schlägt bei ungeschützten Starts fehl, einschließlich Screenshot-Skript | `ChromiumLaunchScanner` und `ChromiumLaunchGuardTests` nach R1 bis R5 in der blockierenden Lane (Schritt 9) | `FindViolations_UnprotectedLaunch_IsReported`, `FindViolations_CentralLauncherUsage_IsNotReported` | Abgedeckt |
| Testsuite oder repräsentativer Lauf nach der Änderung, Ergebnis dokumentiert | Schritte 5, 11 und 13, Pflichtangaben im PR | Vollständige Browser-Suite, Unit-Tests, Screenshot-Skript | Abgedeckt |
| Kein neuer Eintrag in `CustomDestinations` für das temporäre Testprofil | Bestandsvergleich mit Name, Größe, Änderungszeit und Hash; Zuordnung über das eindeutige Profil | `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile`; Schritt 13 | Abgedeckt |
| Nicht reproduzierbare Dateiflut als Messgrenze dokumentieren | Abschnitt „Einordnung“, Regel für eine erfolglose Positivkontrolle, Pflichtangaben im PR | V1, V6 | Abgedeckt |
| Nebenwirkungen von `--test-type` bewertet und im PR festgehalten | Teil A und Teil B vor dem Einchecken, Freigabe 2, Szenario 9 | Vergleich von Browser-Suite und Screenshots mit Schritt 5; Vergleich von `navigator.webdriver`, User-Agent und Version | Abgedeckt |
| Scope-Entscheidung zum Aufräumen dokumentiert | Eigener Abschnitt, Ausschlüsse 1 und 2 bestätigt, Pflichtangabe im PR | Nicht erforderlich (Dokumentation) | Abgedeckt |
| Scope-Erweiterung: acht Health-Testfälle bestehen | Teilaufgabe T1 mit Analyse, Entscheidungsregel und vorläufigem Fix (Schritte 1 und 2) | Die acht Testfälle; zwei Unit-Läufe ohne Bereinigung | Abgedeckt |
| Scope-Erweiterung: `CheckButton_WhenSystemTempBroken_…` besteht zuverlässig | Teilaufgabe T2 mit Analyse, Entscheidungsregel und vorläufigem Fix (Schritte 3 und 4) | `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory`; drei vollständige Browser-Läufe | Abgedeckt |
| PR gegen `staging` | Schritt 14 | Nicht erforderlich | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Voller Chromium erzeugt mit Launch-Standard keine Jumplist | `ChromiumJumpListTests` mit echtem Chromium unter Windows, zuerst fehlschlagend | Abgedeckt |
| Browser-Suite läuft mit Launch-Standard unverändert | Vollständige bestehende Suite, Vergleich mit Schritt 5 | Abgedeckt |
| Screenshot-Skript nutzt den Launch-Standard | Manuelle Abnahme mit Bildvergleich in den Schritten 11 und 13, dazu Guard-Test; Begründung (keine Testinfrastruktur, kein CI-Lauf) ist nachvollziehbar | Abgedeckt |
| Debug-Lauf mit `PWDEBUG=1` | V5 und je ein Start pro Stack in Schritt 13 | Abgedeckt |
| Browser-Suite ohne installiertes Chromium | Lauf mit leerem `PLAYWRIGHT_BROWSERS_PATH` in Schritt 13 | Abgedeckt |
| Plugin-Update über den `.work`-Fallback | `PluginWorkspaceBrowserTests` in drei vollständigen Läufen | Abgedeckt |
| UI-Flows, Dialoge, geometrische Prüfungen, Berechtigungen, Protokollschnittstellen | Keine | Nicht erforderlich: Die Anforderung ändert keine Oberfläche, keine Berechtigungen und keine externe Schnittstelle |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

Die folgenden Punkte beeinflussen den Status nicht.

**Für die Umsetzung**

- **Isolationstest zu T2:** Der Plan beschreibt zwei Prüfungen in einem Test: Die Anwendung läuft im eigenen Verzeichnis, und die Kopierlogik lässt Test-Plugins aus. Die Kopierlogik gibt es vor dem Fix noch nicht; der verlangte Fehlschlag braucht daher zuerst den Erweiterungspunkt mit unverändertem Standardverhalten. Die dafür aufrufbare Kopiermethode fehlt unter „Änderungen an bestehenden Klassen“.
- **Testverzeichnis im gemeinsamen Ordner:** Derselbe Test legt ein Verzeichnis in `publish/plugins` an und löscht es, während andere Anwendungen starten können. Ein Verzeichnis ohne DLLs ignoriert `PluginManager`. Verschwindet es aber zwischen Auflisten und Lesen, kann die Plugin-Suche einer parallel startenden Anwendung scheitern. Ein künstliches Quellverzeichnis im Temp-Ordner vermeidet das.
- **Freigabe 1 und V5:** Die Entscheidungsregel wertet nur V1 und V3 aus. V5 entspricht den echten Startstellen unter `PWDEBUG=1`. Entsteht dort oder in V4 und V6 trotz `--test-type` eine zugeordnete Datei, sollte die Umsetzung ebenfalls anhalten.
- **Guard-Beispiele:** `IPlaywright` bietet auch den Zugriff `playwright["chromium"]`. R1 erkennt ihn nicht, R2 fängt den folgenden Start aber ab. Ein entsprechender Fall in `FindViolations_UnprotectedLaunch_IsReported` würde das absichern.

**Nachführen in den Dokumenten**

- Ausschluss 7 ist bestätigt. Aufgabe 40 der Aufgabenliste steht noch auf „Offen“, und Schritt 4 nennt die Entscheidung noch als Voraussetzung.
- `requirement.md` führt die Bestätigung der Ausschlüsse 3, 6 und 7 nicht auf und bezeichnet das Aufräumen im Abschnitt „Fachlicher Scope“ noch als offen. Maßgeblich ist der spätere Abschnitt „Nachträgliche Scope-Entscheidungen“.
- Die Unit-Tests der Abnahme in Schritt 13 fehlen in der Aufgabenliste.

**Geprüfte Planbefunde**

- Am Repository bestätigt: H1, H2, H4, H5, P5 bis P7, B10, das Entstehungsdatum der Bilder aus B9, der Ausschluss von `node_modules` und das fünfmalige Fehlerbild im verworfenen Parallellauf. Außer den beiden genannten `PluginManagerTests` schreibt nach der Quelltextsuche kein Unit-Test Plugins nach `AppContext.BaseDirectory/plugins`. Der PR-Workflow hat keinen Pfadfilter; der Guard-Test läuft daher auch bei reinen Skriptänderungen.
- An den installierten Binaries bestätigt: B2 und B3 für die Revisionen 1234 und 1255. B6 wurde im Playwright-Treiber beider Versionen bestätigt.
- Nicht nachgeprüft: der Chromium-Quelltext (B4, B5), die Auswertung der Benutzerverzeichnisse (B7, B8) und die Zeitangaben aus Test- und Anwendungslogs (P2, P3).

`inventory/querschnitt.md` existiert nicht. Die Begründung im Inventar, dass keine projektweite Konvention geändert wird, ist nachvollziehbar.
