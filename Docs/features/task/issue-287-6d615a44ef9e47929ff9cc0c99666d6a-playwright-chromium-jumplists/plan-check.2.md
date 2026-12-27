# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

Der Kern des Plans deckt die Anforderung ab: Schalternachweis mit Positivkontrolle, zentrale Launcher, Guard-Test, Windows-Abnahme und beide zusätzlichen Testfehler. Offen sind vier begrenzte Punkte. Sie lassen sich ohne Änderung des Lösungsansatzes nachtragen.

## Abgleich Akzeptanzkriterien

`requirement.md` enthält keinen eigenen Abschnitt „Akzeptanzkriterien“. Grundlage sind deshalb die Kriterien des Issues, die Muss-Aussagen aus `requirement.md` und die Scope-Entscheidungen vom 2026-12-27.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Jeder Chromium-Start nutzt den zentralen Launch-Standard | `ChromiumLauncher` und `chromium-launcher.js`; Fixture und Screenshot-Skript werden umgestellt (Schritte 7, 10, 11). Eine eigene Suche im Repository bestätigt genau zwei Startstellen. | `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers`, `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` | Abgedeckt |
| Kein bekannt wirkungsloser Schalter; Schalter und Wirksamkeit dokumentiert | Matrix V1 bis V6 je Revision mit Positivkontrolle und Entscheidungsregel (Schritt 6); Beleg in XML-Dokumentation, `Docs/testing.md` und PR | V1 bis V3; `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` | Abgedeckt |
| Lösung so zentral wie sinnvoll; neue Tests und Skripte werden erfasst | Je Stack ein Launcher, der Guard-Test erzwingt gleiche Argumentlisten | `CentralLaunchers_…`, `FindViolations_…` | Abgedeckt |
| Regressionssicherung schlägt bei ungeschützten Starts fehl, einschließlich Screenshot-Skript | `ChromiumLaunchScanner` und `ChromiumLaunchGuardTests` in der blockierenden Lane (Schritt 9) | `FindViolations_UnprotectedLaunch_IsReported`, `FindViolations_CentralLauncherUsage_IsNotReported` | Lücke (Planbestandteil 1) |
| Testsuite oder repräsentativer Lauf nach der Änderung, Ergebnis dokumentiert | Schritte 5 und 13, Pflichtangaben im PR | Vollständige Browser-Suite, Unit-Tests, Screenshot-Skript | Abgedeckt |
| Kein neuer Eintrag in `CustomDestinations` für das temporäre Testprofil | Bestandsvergleich mit Name, Größe, Änderungszeit und Hash; Zuordnung über das eindeutige Profil | `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile`; Schritt 13 | Abgedeckt |
| Nicht reproduzierbare Dateiflut als Messgrenze dokumentieren | Abschnitt „Einordnung“, Entscheidungsregel für V1, Pflichtangaben im PR | V1, V6 | Abgedeckt |
| Nebenwirkungen von `--test-type` bewertet und im PR festgehalten | Abschnitt „Bewertung der Nebenwirkungen“, Schritt 13 | Vergleich der Browser-Suite mit Schritt 5; Vorher-Stand der Screenshots fehlt | Lücke (Testanforderung 2, Planbestandteil 3) |
| Scope-Entscheidung zum Aufräumen dokumentiert | Eigener Abschnitt, Ausschlüsse 1 und 2 bestätigt, Pflichtangabe im PR | Nicht erforderlich (Dokumentation) | Abgedeckt |
| Scope-Erweiterung: acht Health-Testfälle bestehen | Teilaufgabe T1 mit Analyse, Entscheidungsregel und vorläufigem Fix (Schritte 1 und 2) | Die acht Testfälle; zwei Unit-Läufe ohne Bereinigung | Lücke (Testanforderung 1) |
| Scope-Erweiterung: `CheckButton_WhenSystemTempBroken_…` besteht zuverlässig | Teilaufgabe T2 mit Analyse, Entscheidungsregel und vorläufigem Fix (Schritte 3 und 4) | `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory`; drei vollständige Browser-Läufe | Abgedeckt |
| PR gegen `staging` | Schritt 14 | Nicht erforderlich | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **1. Betroffener bestehender Test fehlt (T1).** `PluginManagerTests.InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot` (`Rezepte.Tests/Services/Import/PluginManagerTests.cs`, Zeile 950) kopiert ebenfalls Plugin-DLLs nach `AppContext.BaseDirectory/plugins`. Der Plan nennt nur den Test aus H2. Der Test ist wegen des Punktpräfixes voraussichtlich nicht Ursache des 503. Er verletzt aber die Regel, die der Plan in `Docs/testing.md` einführen will, und prüft genau das Verzeichnis, das der neue Konstruktorparameter ersetzbar macht. Der Plan muss ihn unter „Betroffene bestehende Tests“ aufnehmen und entscheiden: umstellen oder begründet belassen.
- [ ] **2. Vorher-Stand für den Screenshot-Vergleich fehlt (Nebenwirkungen).** Der Plan verlangt, Screenshots „vor und nach der Änderung“ zu vergleichen. Schritt 5 erfasst aber nur Unit-Tests und Browser-Suite, kein anderer Schritt erzeugt Bilder ohne Schalter. Die eingecheckten Bilder eignen sich nicht als Ersatz: Sie stammen vom 2026-09-09 und damit aus der Zeit vor der Migration auf .NET 11 (2026-11-24). Nötig ist ein Lauf des unveränderten Skripts vor Schritt 11, dessen Bilder außerhalb des Repositories abgelegt werden.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Voller Chromium erzeugt mit Launch-Standard keine Jumplist | `ChromiumJumpListTests` mit echtem Chromium unter Windows, zuerst fehlschlagend | Abgedeckt |
| Browser-Suite läuft mit Launch-Standard unverändert | Vollständige bestehende Suite, Vergleich mit Schritt 5 | Abgedeckt |
| Screenshot-Skript nutzt den Launch-Standard | Manuelle Abnahme in Schritt 13, dazu Guard-Test; Begründung (keine Testinfrastruktur, kein CI-Lauf) ist nachvollziehbar | Abgedeckt |
| Debug-Lauf mit `PWDEBUG=1` | V5 und je ein Start pro Stack in Schritt 13 | Abgedeckt |
| Plugin-Update über den `.work`-Fallback | `PluginWorkspaceBrowserTests` in drei vollständigen Läufen | Abgedeckt |
| UI-Flows, Dialoge, geometrische Prüfungen, Berechtigungen, Protokollschnittstellen | Keine | Nicht erforderlich: Die Anforderung ändert keine Oberfläche, keine Berechtigungen und keine externe Schnittstelle |

## Fehlende oder unvollständige Planbestandteile

- [ ] **1. Guard-Regel widerspricht dem geplanten Ablauf.** Laut Validierungsregel darf `LaunchAsync` nur in `ChromiumLauncher.cs` vorkommen, ebenso `LaunchPersistentContextAsync`. Der Plan lässt aber `PlaywrightBrowserFixture` `ChromiumLauncher.LaunchAsync` aufrufen und `ChromiumJumpListTests` `ChromiumLauncher.LaunchPersistentContextAsync`. Wörtlich umgesetzt schlägt der Guard-Test bei der eigenen Lösung fehl. `FindViolations_CentralLauncherUsage_IsNotReported` zeigt die gemeinte Absicht; die Regel muss Aufrufe über `ChromiumLauncher` ausdrücklich zulassen.
- [ ] **2. Entscheidung zu den übrigen Fixtures im gemeinsamen Publish-Verzeichnis fehlt.** `Docs/testing.md` soll verbieten, dass Tests Plugins in gemeinsame Ausgabeordner schreiben. Isoliert wird aber nur `PluginWorkspaceAppFixture`. `PluginIntegrityAppFixture` und `ImportPhotoAppFixture` (mit der abgeleiteten `PathBaseImportAppFixture`) schreiben weiter nach `publish/plugins`; Reste der Integrity-Fixture liegen dort laut P5 bereits. Der Plan muss festlegen, ob sie mit umgestellt werden. Bleiben sie unverändert, gehört das mit Begründung und Status in die Scope-Ausschlüsse, und die Dokumentationsregel ist entsprechend einzuschränken.
- [ ] **3. Bewertung der Nebenwirkungen ist zeitlich nicht passend eingeordnet und hat keine Entscheidungsregel.** Sie steht nur in Schritt 13, also nach dem Verankern des Schalters in Schritt 10; die Aufgabenliste führt sie dagegen unter „Verifikation“. Quelltextsichtung und Vergleich von `navigator.webdriver` und User-Agent gehören in Schritt 6. Außerdem fehlt eine Festlegung, was bei nicht akzeptablen Nebenwirkungen geschieht (offene Frage 2 in `requirement.md`).

## Hinweise

Die folgenden Punkte beeinflussen den Status nicht.

- **Scope-Klärung und Akzeptanzszenarien:** vollständig. Alle Ausschlüsse sind begründet und bestätigt, Happy Path und fehlende Ausgangsobjekte sind beschrieben. Die Erweiterung um T1 und T2 ist autorisiert und wurde nicht als Abweichung gewertet. `inventory/querschnitt.md` existiert nicht; die Begründung im Inventar ist nachvollziehbar.
- **Stichproben zu den Planbefunden:** H1, H3 und P5 sowie die `PWDEBUG`-Aussage aus B6 wurden am Repository beziehungsweise am Playwright-Treiber bestätigt. Die Befunde zu den Chromium-Binaries und zum Chromium-Quelltext (B2 bis B5) wurden nicht nachgeprüft.
- **Szenario 6 (Chromium fehlt):** Als Nachweis ist nur ein Code-Review vorgesehen. Ein kurzer Lauf mit `PLAYWRIGHT_BROWSERS_PATH` auf ein leeres Verzeichnis in Schritt 13 würde das unveränderte Überspringen belegen.
- **`PWDEBUG=1`:** Der Treiber enthält für eigene App-Fenster wie den Inspector einen getrennten Startpfad mit persistentem Kontext, der `--test-type=` selbst setzt. Dieses Fenster läuft nicht über die zentralen Launcher. Bei V5 und in Schritt 13 sollten Treffer daher dem richtigen Prozess zugeordnet werden.
- **Startmodus im Regressionstest:** Laut Designentscheidung bleibt es bei headless ohne `Channel`, `ChromiumJumpListTests` braucht aber den vollen Chromium. `LaunchPersistentContextAsync` benötigt dafür einen Parameter, dessen Wert aus V4 folgt.
- **Regressionstest zu T2:** Der Test sollte vor dem Start selbst ein Test-Plugin in das gemeinsame Verzeichnis legen. Sonst besteht die Prüfung auf fehlende Test-Plugins auch dann, wenn dort gerade keine liegen.
- **Grenzen des Guards:** PowerShell- und Python-Skripte werden nicht geprüft. Aktuell gibt es dort keine Chromium-Starts; die Grenze sollte neben CLI, `Process.Start` und Reflection genannt werden.
- **Timeout-Inventar:** `Docs/help/os-interface-tests.md` führt feste Wartezeiten je Fundstelle auf. Die Wartezeit in `ChromiumJumpListTests` sollte dort ergänzt werden.
