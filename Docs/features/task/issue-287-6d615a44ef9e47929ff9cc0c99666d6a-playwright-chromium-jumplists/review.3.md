# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurde der Diff `956353d..a40eb54` gegen `plan.md` (Iteration 3). Alle im Plan genannten Klassen, Methoden, Tests und Dokumente sind vorhanden, und beide Scope-Erweiterungen zum Kalender sind umgesetzt. Offen sind drei Punkte:

1. **Fehler im Jumplist-Test (neu seit `8371f26`):** Das Aufräumen kann Sprunglisten fremder Anwendungen löschen. Das muss vor dem PR behoben werden.
2. **`Docs/testing.md`:** Drei Stellen sind ungenau oder unvollständig. Ohne diese Korrektur sind die fehlenden Messläufe nicht ehrlich dokumentiert.
3. **PR gegen `staging`:** fehlt noch, im Ablauf aber erst nach den Reviews vorgesehen.

Die übrigen bekannten Lücken sind als Einschränkung im PR vertretbar (siehe „Bewertung der bekannten Lücken“).

Eigene Läufe für dieses Review (Release, `--no-build`, Build von 11:20 Uhr nach dem letzten Commit):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes | 1137 bestanden, 2 übersprungen, 0 fehlgeschlagen; danach kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 fehlgeschlagen |
| Screenshot-Skript mit Schalter, 4 Läufe | je Exit 0 und 7 Bilder |
| Screenshot-Skript ohne Schalter, 3 Läufe | je Exit 0 und 7 Bilder |
| `CustomDestinations` vor und nach allen Läufen | identisch (69 Einträge; Name, Größe, Zeit und Hash) |

Das Screenshot-Skript lief in einer Kopie außerhalb des Repositories; die Läufe ohne Schalter nutzten dort eine leere Argumentliste. `Docs/screenshots/` blieb unverändert. Nicht wiederholt wurden die Matrixläufe, der Start mit `PWDEBUG=1` und der Lauf mit leerem `PLAYWRIGHT_BROWSERS_PATH` (zuletzt in Iteration 2 bestätigt).

## Umgesetzte Planelemente

### Launch-Standard

- [x] `ChromiumLauncher` (statische Klasse, `internal`) — `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs` Zeile 27; Zweck, Beleg und verworfener Schalter in den Zeilen 5–26
- [x] Feld `Args` mit `--test-type` in `ChromiumLauncher` — Zeile 33
- [x] Methode `LaunchAsync(IPlaywright)` in `ChromiumLauncher` — Zeile 40
- [x] Methode `LaunchPersistentContextAsync` in `ChromiumLauncher` — Zeile 59
- [x] `PlaywrightBrowserFixture.InitializeAsync` — `PlaywrightBrowserFixture.cs` Zeile 38; sonst unverändert
- [x] `chromium-launcher.js` mit `launchChromium` — `scripts/screenshots/chromium-launcher.js` Zeilen 19–27
- [x] `generate-screenshots.js` — Zeilen 2 und 112; kein direkter `playwright`-Import
- [x] Quelltextbeleg B4 — für dieses Review an beiden Tags nachgelesen (151.0.7922.34 und 159.0.8154.6): `JumpListUpdater::IsEnabled()` liefert `false`, wenn `switches::kTestType` gesetzt ist

### Guard- und Regressionstests

- [x] `ChromiumLaunchScanner` — `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs`; R1 Zeilen 23–25, R2 Zeilen 35 und 77, R3 Zeile 41, R5 Zeile 44, neu `CountLaunchCalls` Zeile 143
- [x] `ChromiumLaunchGuardTests` — `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`, ohne Kategorie `OsInterface`; bekannte Grenzen im Klassenkommentar
- [x] `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` — Zeile 53
- [x] `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` (R4) — Zeile 85; zählt Starts jetzt auch bei Zeilenumbruch oder lokaler Variable
- [x] `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` (R5) — Zeile 158
- [x] `FindViolations_UnprotectedLaunch_IsReported` — Zeilen 192 (C#) und 235 (JavaScript); die Empfängerprüfung ist mit `FindViolations_ReceiverOnlyExamples_AreReportedByReceiverRuleAlone` (Zeile 209) einzeln belegt
- [x] `FindViolations_CentralLauncherUsage_IsNotReported` — Zeilen 253 und 267
- [x] `ChromiumJumpListTests.LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` — `Rezepte.Tests.Browser/ChromiumJumpListTests.cs` Zeile 32; `Playwright.CreateAsync()` steht jetzt im `try`-Block (Zeile 47). Zur Hilfsmethode siehe „Offene Aufgaben“

### Testfehler T1 (Health)

- [x] `PluginManager`: optionaler Parameter `applicationDirectory` — `PluginManager.cs` Zeilen 33 und 40; Verwendung in `GetPluginRoots`, Zeile 413
- [x] Tests aus H2 und H5 auf ein eigenes Verzeichnis umgestellt — `PluginManagerTests.cs` Zeilen 65 und 943; `CreateServices` Zeile 1092
- [x] Health-Tests bestehen (eigener Lauf); Analyseergebnis in `plan.md` Zeile 95

### Testfehler T2 (Plugin-Workspace)

- [x] Erweiterungspunkt `PrepareApplicationDirectory` in `RezepteAppFixture` — `RezepteAppFixture.cs` Zeile 502
- [x] `PluginWorkspaceAppFixture` startet aus eigener Kopie — `PluginWorkspaceAppFixture.cs` Zeilen 66 und 177; Löschen der Kopie in `DisposeAsync`, Zeile 154; `CleanupPluginArtifacts` entfernt
- [x] `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` — `PluginWorkspaceBrowserTests.cs` Zeile 116
- [x] `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` besteht in der vollständigen Suite — ebenda, Zeile 49
- [x] Analyseergebnis in `plan.md` Zeile 131, einschließlich der ausgelassenen Analyseschritte 3 und 4

### Scope-Erweiterungen zum Kalender

- [x] Demo-Termine bleiben im laufenden Monat — `Rezepte.Web/Services/DemoDataSeeder.cs` Zeilen 241–246, Datum jetzt über `TimeProvider`
- [x] Test mit vier festen Daten bis zum Monatsletzten — `DemoDataSeederTests_Sequence.cs` Zeile 72
- [x] Rohtext `:t` entfernt — `Rezepte.Web/Components/Pages/Calendar.razor` Zeilen 104 und 121; der aktuelle Screenshot zeigt „19:00 · Portionen: 4“. Die Suche nach demselben Muster (`():` mit Buchstabe) in allen `.razor`-Dateien ergab keinen weiteren Treffer
- [x] Screenshot-Skript läuft vollständig durch und bricht bei fehlendem Rezept mit einer Fehlermeldung ab — `generate-screenshots.js` Zeilen 195–217

### Abnahme, Dokumentation und Ausschlüsse

- [x] Browser-Suite und Screenshot-Skript mit Bestandsvergleich (eigene Läufe)
- [x] Nebenwirkungen, Teil B — **mit diesem Review nachgeholt.** Mit und ohne Schalter sind `calendar`, `shopping-list`, `cookbooks`, `recipes` und `register` bytegleich. `recipe-detail` wechselt in beiden Varianten zwischen zwei Bildern, weil die Reihenfolge der Zutaten schwankt; `home` zeigt zufällige Rezepte. Keine unzulässige Abweichung
- [x] `Docs/testing.md` Zeilen 35 und 50, `Docs/screenshot-generation.md` Zeilen 17 und 73, `Docs/help/os-interface-tests.md` Zeilen 66 und 261 (inhaltliche Korrekturen siehe unten)
- [x] Ausschlüsse 1, 3, 6 und 7 eingehalten — `PluginIntegrityAppFixture`, `ImportPhotoAppFixture`, `PathBaseImportAppFixture`, `package.json` und Workflows im Diff unverändert. Ausschluss 2 ist durch den folgenden Punkt verletzt

## Offene Aufgaben

- [ ] **Hilfsmethode für den Bestandsvergleich in `ChromiumJumpListTests`** — teilweise umgesetzt: Das Aufräumen ist nicht auf eigene Artefakte beschränkt.
  - **Ursache:** `FindChangesAttributedToProfile` (Zeilen 223–229) zählt jede Datei, die nachher nicht lesbar ist, zum Testprofil. Das gilt auch für Dateien, die vorher schon da und lesbar waren. Der `finally`-Block (Zeilen 87–91) löscht alle Treffer mit bis zu fünf Versuchen.
  - **Folge:** Ist die Sprungliste einer fremden Anwendung in diesem Moment kurz gesperrt, wird sie gelöscht, sobald die Sperre endet, samt angehefteter Einträge. Außerdem kann der Test dadurch grundlos fehlschlagen.
  - **Nachgestellt** mit dem Originalcode in einem Testordner: Eine unbeteiligte Datei war 500 ms gesperrt und danach gelöscht. In den Läufen dieses Reviews trat der Fall nicht auf.
  - **Verstoß gegen:** Plan Zeilen 45, 322 und 400, Ausschluss 2 und die Entscheidung in `requirement.md`, dass ein Lauf diese Benutzerdaten nicht verändern darf.
  - **Vorschlag:** Nur Dateien löschen, deren Inhalt auf das Testprofil verweist. Unlesbare Dateien nie löschen und nur dann als Fehler melden, wenn es sie vorher nicht gab.
- [ ] **`Docs/testing.md`, Launch-Standard** — teilweise umgesetzt; drei Stellen stimmen nicht oder sind unvollständig:
  - **Zeile 48:** „Nicht automatisiert nachholbar“ ist für `PWDEBUG=1` nicht belegt. In beiden Treibern pausieren `goto` und `close`, `launch`, `newContext` und `newPage` aber nicht (`coreBundle.js` 1.62.0 Zeilen 3806–3884, 1.65.2 Zeilen 4440–4520). Der Plan verlangt nur einen Start je Stack, nicht die ganze Suite.
  - **Zeile 42:** Es fehlt der Hinweis, dass V1 für Revision 1234 nur **eine** Seite geladen hat. Die Entscheidungsregel des Plans lässt den reinen Quelltextbeleg erst nach mehreren geladenen Seiten zu. Außerdem ist V5 kein `PWDEBUG=1`-Start, sondern ein sichtbarer Start mit `launch` und `newContext`.
  - **Zeile 46:** Unterdrückte Hinweisleisten, geänderte Exit-Codes und Telemetrie fehlen in der Nebenwirkungsbewertung (Teil A). Material dazu steht unter „Hinweise“.
- [ ] **Pflichtangaben und PR gegen `staging`** (Schritt 14) — fehlt vollständig. Für den Branch existiert kein PR.

## Bewertung der bekannten Lücken

„Vertretbar“ heißt: für den Abschluss keine offene Aufgabe, aber im PR zu nennen.

| Punkt | Bewertung |
|-------|-----------|
| V2 für Revision 1255 nur einmal | **Vertretbar.** Der eine Lauf erzeugte trotz `--disable-custom-jumplist` eine Datei, und der Schalter kommt in der Binary nicht vor. |
| V1 für Revision 1234 mit nur einer Seite | **Vertretbar, sobald `Docs/testing.md` es nennt.** Besser wäre, den Lauf nachzuholen; er dauert unter einer Minute. Entsteht dabei eine Datei, sind V2 und V3 nötig. |
| V2 und V3 für Revision 1234 | **Vertretbar.** Ohne erfolgreiche Positivkontrolle sagen sie nichts aus. |
| V5 für Revision 1234 | **Vertretbar.** Bei Revision 1255 entstand auch ohne Schalter keine Datei, und der Quelltextbeleg gilt für beide Revisionen. |
| V6 für Revision 1234 | **Weitgehend abgedeckt.** Das Screenshot-Skript ist genau dieser Start: 3 Läufe ohne und 4 mit Schalter, keine neue Datei. Die Browser liefen dabei aber kürzer als die geplanten 10 Sekunden. |
| `navigator.webdriver`, User-Agent und Version für Revision 1234 | **Vertretbar.** `Docs/testing.md` schränkt die Aussage jetzt korrekt auf Revision 1255 ein. |
| Start mit `PWDEBUG=1` je Stack | **Vertretbar, sobald Zeile 48 korrigiert ist.** Akzeptanzszenario 4 bleibt damit ohne eigenen Nachweis; das muss im PR stehen. |
| T2, Analyseschritte 3 und 4 | **Vertretbar.** Die Ursache ist reproduziert, die Auslassung im Plan vermerkt. |
| Code-Review-Befunde 6 bis 9 (niedrig) | **Vertretbar.** Kein Planelement betroffen, derzeit keine Auswirkung im Repository. |
| Scope-Erweiterungen fehlen in `plan.md` | **Vertretbar.** Sie stehen in `requirement.md`, und das Feature-Verzeichnis wird laut `todo.md` am Ende gelöscht. Der PR muss beide nennen. |
| Commit-Nachricht `4a6eedc` | **Vertretbar.** Der PR sollte zwei statt drei vollständige Läufe nennen und `demo.gif` weglassen; dieses Skript erzeugt es nicht. Die Aufgabentabelle ist korrigiert, aber noch nicht eingecheckt. |

## Hinweise

- **Material zu den Nebenwirkungen, Teil A:**
  - **Hinweisleisten:** An beiden Tags blendet `infobar_utils.cc` mit `--test-type` einen Teil der Hinweisleisten beim Start aus. Nach der Regel des Plans ist das akzeptabel.
  - **Telemetrie:** Die Codesuche nach `switches::kTestType` im Hauptzweig (nicht an den Tags) zeigte keine Stelle, die Telemetrie einschaltet. Auffällig war nur RLZ ohne Verzögerung. RLZ wird an beiden Tags nur in Chrome-Markenbuilds einkompiliert, und Chrome for Testing darf kein solcher Build sein.
  - **Eigene Nutzung durch Playwright:** Beide Treiber setzen `--test-type=` selbst für ihre App-Fenster (`coreBundle.js` 1.62.0 Zeile 33647, 1.65.2 Zeile 35593).
- **Kein Test für die Uhrzeitanzeige:** Die Korrektur in `Calendar.razor` ist nur per Screenshot belegt. Im Plan ist kein Test vorgesehen.
- **Uhrzeit der Demo-Termine:** Angelegt werden sie für 18:00 Uhr, der Kalender zeigt 19:00 Uhr, weil er die Zeit als UTC behandelt. `Docs/help/user-accounts.md` nennt 18:00 Uhr. Das bestand schon vorher und gehört nicht zum Umfang; ein eigenes Issue wäre sinnvoll.
- **`test-results.md` veraltet:** Die Datei beschreibt den Stand vor den vier letzten Commits und endet mit „Fehler vorhanden“ wegen des inzwischen behobenen `:t`.
- **Aufgabentabelle:** aktualisiert, 38 Aufgaben erledigt, 7 offen (Nr. 1, 2, 4, 11, 20, 24, 44). Nr. 1, 2, 20 und 44 entsprechen den oben als vertretbar bewerteten Lücken.
