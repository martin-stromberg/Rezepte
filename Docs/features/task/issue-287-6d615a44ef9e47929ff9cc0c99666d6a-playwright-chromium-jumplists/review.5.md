# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurden die Commits `ebd4b31` und `1ca8834` sowie der Gesamtstand `956353d..1ca8834` gegen `plan.md` (Iteration 5).

1. **Jumplist-Test:** Der Löschfehler ist behoben, vorbestehende Dateien werden in keinem Fall mehr gelöscht. Dabei ging aber eine geforderte Prüfung verloren: Verweist eine vorbestehende Datei nach dem Lauf auf das Testprofil, besteht der Test jetzt. Der Plan verlangt, dass er auch bei **geänderten** Dateien fehlschlägt. Das ist die einzige offene Aufgabe, ihr praktisches Risiko ist gering.
2. **`Docs/testing.md`:** Alle gemeldeten Fehler sind behoben.
3. **PR gegen `staging`:** planmäßig ein späterer Schritt, zählt hier nicht zum Status.

Eigene Läufe mit einem Export von `1ca8834` außerhalb des Repositories (Release-Build, 0 Warnungen):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes, 3 Läufe mit TRX | je 1145 bestanden, 2 übersprungen, 0 fehlgeschlagen; kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 fehlgeschlagen, einschließlich `ChromiumJumpListTests` |
| `CustomDestinations` vor und nach der Browser-Suite | identisch (69 Einträge; Name, Größe, Zeit und Hash) |

Nicht wiederholt wurden das Screenshot-Skript und die Starts mit `PWDEBUG=1`: Seit dem letzten Review haben sich nur Testcode und `Docs/testing.md` geändert.

## Prüfung der beiden Commits

### `ebd4b31` — Zuordnung der Jumplist-Dateien

Alle Kombinationen wurden mit der Originalklasse durchgespielt:

| Vorher | Nachher | Test schlägt fehl | Datei wird gelöscht | Bewertung |
|--------|---------|-------------------|---------------------|-----------|
| nicht vorhanden | lesbar, verweist auf Profil | ja | ja | korrekt |
| nicht vorhanden | lesbar, ohne Verweis | nein | nein | korrekt |
| nicht vorhanden | unlesbar | ja | nein | korrekt |
| lesbar | lesbar, ohne Verweis | nein | nein | korrekt |
| **lesbar** | **lesbar, geändert, verweist auf Profil** | **nein** | nein | Löschen behoben; **Meldung fehlt** |
| lesbar | unlesbar | nein | nein | korrekt |
| unlesbar | lesbar, ohne Verweis | nein | nein | korrekt |
| **unlesbar** | **lesbar, verweist auf Profil** | **nein** | nein | Löschen behoben; **Meldung fehlt** |
| unlesbar | unlesbar | nein | nein | korrekt |
| beliebig | nicht vorhanden | nein | nein | korrekt |

Das letzte Review hatte für beide markierten Fälle „melden, aber nicht löschen“ vorgeschlagen. Umgesetzt wurde „weder melden noch löschen“.

### `1ca8834` — `Docs/testing.md`

| Gemeldeter Punkt | Ergebnis |
|------------------|----------|
| `PWDEBUG=1` bei Revision 1255 pausiert angeblich nicht | **Behoben**, Zeilen 50 und 53 |
| Timeout oder Kill angeblich nötig | **Behoben**, Zeile 51 |
| Aussage zum Einfluss des Schalters nicht belegt | **Behoben**, Zeile 53. Der genannte Lauf betrifft nur Revision 1255. Für 1234 trägt der Code: Die Pause hängt in beiden Treibern nur vom Inspector-Modus und vom Methodenmerkmal `pause` ab, nicht von Browser-Argumenten (`coreBundle.js`, 1.62.0 Zeile 12862, 1.65.2 Zeile 14098). |
| V5 als `PWDEBUG=1`-Start bezeichnet | **Behoben**, Zeile 42 |
| Bestandsvergleich für `PWDEBUG=1` fehlt | **Behoben**, Zeile 53 |
| `navigator.webdriver`, User-Agent und Version für beide Revisionen | **Korrekt ergänzt**, Zeile 46; Belege in Commit `69f33a0` (1255) und `review.4.md` (1234) |

## Umgesetzte Planelemente

### Launch-Standard

- [x] `ChromiumLauncher` (statische Klasse, `internal`) — `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs`; `Args` mit `--test-type` Zeile 33
- [x] Methoden `LaunchAsync` und `LaunchPersistentContextAsync` — ebenda, Zeilen 40 und 59
- [x] `PlaywrightBrowserFixture.InitializeAsync` nutzt den Launcher — `PlaywrightBrowserFixture.cs` Zeile 38
- [x] `chromium-launcher.js` mit `launchChromium` — `scripts/screenshots/chromium-launcher.js` Zeilen 21–27
- [x] `generate-screenshots.js` umgestellt — Zeilen 2 und 112

### Guard- und Regressionstests

- [x] `ChromiumLaunchScanner` mit den Regeln R1 bis R3 und R5 — `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs`
- [x] `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` — `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs` Zeile 53
- [x] `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` (R4) — Zeile 85
- [x] `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` — Zeile 158
- [x] `FindViolations_UnprotectedLaunch_IsReported` — Zeilen 192 und 235
- [x] `FindViolations_CentralLauncherUsage_IsNotReported` — Zeilen 253 und 267

### Testfehler T1 und T2

- [x] `PluginManager` mit optionalem `applicationDirectory` — `PluginManager.cs` Zeilen 33, 40 und 413
- [x] Tests aus H2 und H5 auf eigene Verzeichnisse umgestellt — `PluginManagerTests.cs` Zeilen 65 und 943; Health-Tests bestehen
- [x] Erweiterungspunkt `PrepareApplicationDirectory` — `RezepteAppFixture.cs` Zeile 502, überschrieben in `PluginWorkspaceAppFixture.cs` Zeile 66
- [x] `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` und `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` — `PluginWorkspaceBrowserTests.cs` Zeilen 116 und 49, beide bestanden
- [x] Analyseergebnisse zu T1 und T2 — `plan.md` Zeilen 95 und 131

### Scope-Erweiterungen zum Kalender

- [x] Demo-Termine bleiben im laufenden Monat — `Rezepte.Web/Services/DemoDataSeeder.cs` Zeilen 235–246
- [x] Rohtext `:t` entfernt — `Rezepte.Web/Components/Pages/Calendar.razor` Zeilen 104 und 121; die Suche nach `():` mit folgendem Buchstaben in allen `.razor`-Dateien unter `Rezepte.Web` ergab keinen Treffer

### Abnahme, Dokumentation und Ausschlüsse

- [x] Browser-Suite mit Bestandsvergleich — eigener Lauf; Screenshot-Skript zuletzt in `review.3.md`
- [x] Start mit `PWDEBUG=1` je Stack mit Bestandsvergleich — `review.4.md`
- [x] `Docs/testing.md` — Launch-Standard Zeilen 35–53, Regel zu Test-Plugins Zeilen 55–66
- [x] `Docs/screenshot-generation.md` Zeilen 17 und 73, `Docs/help/os-interface-tests.md` Zeilen 66 und 261
- [x] Ausschlüsse 1, 3, 6 und 7 eingehalten — die drei Fixtures aus Ausschluss 7, `package.json`, `Docs/screenshots/` und `.github` sind im Diff unverändert
- [x] Ausschluss 2 eingehalten — kein Löschen vorbestehender Dateien, siehe Tabelle oben

## Offene Aufgaben

- [ ] **`LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` samt Hilfsmethode für den Bestandsvergleich** — teilweise umgesetzt: Geänderte vorbestehende Dateien mit Verweis auf das Testprofil werden nicht mehr gemeldet.
  - **Ursache:** `Rezepte.Tests/TestHelpers/CustomDestinationsAttribution.cs` Zeilen 102–107 überspringt jede Datei, die es vorher schon gab, bevor der Profilverweis geprüft wird.
  - **Verstoß gegen:** `plan.md` Zeile 399 („keine neue oder geänderte Jumplist“), ebenso Zeilen 34, 189 und 191. Auch der Kommentar in `ChromiumJumpListTests.cs` Zeile 28 sagt noch „no new or changed“ zu.
  - **Folge:** Größe, Änderungszeit und Hash werden erfasst, aber nirgends mehr verglichen. Die beiden neuen Tests in `CustomDestinationsAttributionTests.cs` Zeilen 135 und 153 schreiben das abweichende Verhalten fest.
  - **Risiko:** gering. Der Profilname ist je Lauf eindeutig, und Chromium legte in den Messungen je Profil eine neue Datei an. Dieser Hauptfall wird weiterhin erkannt.
  - **Vorschlag:** Vorbestehende lesbare Dateien, die sich geändert haben oder vorher unlesbar waren **und** auf das Profil verweisen, nur melden und nie löschen. Dafür eine eigene Liste neben `UnreadableReportFileNames` führen, weil die Dateien lesbar sind. Die beiden neuen Tests entsprechend auf „gemeldet, nicht löschbar“ umstellen. Der Fall „lesbar, danach unlesbar“ bleibt ignoriert.
  - **Alternative:** Soll das jetzige Verhalten bleiben, müssen Plan (Zeilen 34, 189, 191 und 399) und Testkommentar bewusst auf „neue Dateien“ eingeschränkt werden. Das Akzeptanzkriterium des Issues verlangt nur „keine neue Datei“ und wäre damit erfüllt.

## Bewertung der bekannten Lücken

„Vertretbar“ heißt: für den Abschluss keine offene Aufgabe, aber im PR zu nennen.

| Punkt | Bewertung |
|-------|-----------|
| V2 für Revision 1255 nur einmal | **Vertretbar** (siehe `review.3.md`) |
| V2, V3 und V5 für Revision 1234 nicht gemessen | **Vertretbar**; die Entscheidungsregel des Plans für den Quelltextbeleg greift (siehe `review.4.md`) |
| V6 für Revision 1234 | **Weitgehend abgedeckt** durch das Screenshot-Skript (siehe `review.3.md`) |
| Telemetrie nur im Hauptzweig gesucht, nicht an den Tags | **Vertretbar**; `Docs/testing.md` nennt den Hauptzweig ausdrücklich |
| T2, Analyseschritte 3 und 4 | **Vertretbar**, im Plan vermerkt |
| Code-Review-Befunde 6 bis 9 (niedrig) | **Vertretbar**, kein Planelement betroffen |

## Hinweise

- **Abweichende Testzahl in einem Lauf:** Ein erster Unit-Lauf ohne TRX meldete 1143 bestandene von 1145 Tests statt 1145 von 1147, ebenfalls ohne Fehler. Drei weitere Läufe mit derselben DLL ergaben übereinstimmend 1147 Tests mit identischen Namen. Die Ursache ist ungeklärt.
- **`test-results.md` veraltet:** Die Datei beschreibt einen Stand vor den letzten acht Commits und endet mit „Fehler vorhanden“ wegen des inzwischen behobenen `:t`.
- **Fremde Sperrdatei:** Unter `.claude/.locks/` lag während der Prüfung eine nicht versionierte Build-Sperre. Sie stammt nicht aus diesem Review und gehört nicht in den Commit.
- **Aufgabentabelle:** aktualisiert, 39 Aufgaben erledigt, 6 offen (Nr. 1, 2, 4, 11, 24, 44). Nr. 21 ist neu erledigt. Statusrelevant ist nur Nr. 11: Nr. 1, 2, 4 und 44 sind die vertretbaren Lücken oben, Nr. 24 gehört zum späteren PR-Schritt.
