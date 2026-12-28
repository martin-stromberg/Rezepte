# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurde der Diff `956353d..9d3a28c` gegen `plan.md` (Iteration 2). Alle im Plan genannten Klassen, Methoden, Tests und Dokumente sind vorhanden, und die Guard-Lücken aus Iteration 1 sind geschlossen. Offen sind vor allem Nachweise: Teile der Schalter-Matrix, die Bewertung der Nebenwirkungen, der Start mit `PWDEBUG=1` und die Pflichtangaben für den PR. Dazu kommen zwei Aussagen in `Docs/testing.md`, die nicht stimmen oder zu weit gehen, und zwei nur teilweise behobene Code-Review-Befunde.

Eigene Läufe für dieses Review, jeweils Release mit `--no-build` (Build von 09:42, nach dem letzten Commit):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` ohne `OsInterface` | 1098 bestanden, 2 übersprungen, 0 fehlgeschlagen; danach kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 fehlgeschlagen; `CustomDestinations` vorher und nachher identisch (69 Einträge, Name, Größe, Zeit und Hash) |
| `Rezepte.Tests.Browser` mit leerem `PLAYWRIGHT_BROWSERS_PATH` | 2 bestanden, 58 übersprungen („Executable doesn't exist …“), kein Download |

Nicht ausgeführt wurden die `OsInterface`-Lane von `Rezepte.Tests`, das Screenshot-Skript und die Matrixläufe.

## Umgesetzte Planelemente

### Launch-Standard

- [x] `ChromiumLauncher` (statische Klasse, `internal`) — `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs` Zeile 27; XML-Dokumentation nennt jetzt Zweck, Beleg und verworfenen Schalter (Zeilen 12–26)
- [x] Feld `Args` mit `--test-type` — ebenda, Zeile 33
- [x] `LaunchAsync(IPlaywright)` — ebenda, Zeile 40; headless, kein `Channel`
- [x] `LaunchPersistentContextAsync(IPlaywright, …, fullChromium)` — ebenda, Zeile 59
- [x] `PlaywrightBrowserFixture.InitializeAsync` — `PlaywrightBrowserFixture.cs` Zeile 38; sonst unverändert
- [x] `chromium-launcher.js` mit `launchChromium` — `scripts/screenshots/chromium-launcher.js`; Beleg im Modulkommentar vorhanden
- [x] `generate-screenshots.js` — Zeilen 2 und 112; kein direkter `playwright`-Import
- [x] Quelltextbeleg B4 — für dieses Review an beiden Chromium-Tags nachgelesen (151.0.7922.34 und 159.0.8154.6): `JumpListUpdater::IsEnabled()` liefert `false`, wenn `switches::kTestType` gesetzt ist

### Guard- und Regressionstests

- [x] `ChromiumLaunchScanner` — `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs`; R1 Zeilen 23–25, R2 Zeilen 35 und 72, R3 Zeile 41, R5 Zeile 44. Indexer, `?.`, `!.` und Aufrufergebnisse als Empfänger werden erfasst; Literale bleiben beim Entfernen der Kommentare erhalten
- [x] `ChromiumLaunchGuardTests` — `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`, ohne Kategorie `OsInterface`; bekannte Grenzen im Klassenkommentar
- [x] `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` — Zeile 57
- [x] `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` (R4) — Zeile 86; vergleicht je Stack die Zahl der Starts mit der Zahl der Argumentübergaben
- [x] `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` (R5) — Zeile 118
- [x] `FindViolations_UnprotectedLaunch_IsReported` — Zeilen 152 (C#) und 175 (JavaScript); alle geplanten Beispiele enthalten (Aussagekraft einzelner Fälle siehe „Offene Aufgaben“)
- [x] `FindViolations_CentralLauncherUsage_IsNotReported` — Zeilen 193 und 207; „unbeteiligter Code“ ergänzt
- [x] `ChromiumJumpListTests.LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` — `Rezepte.Tests.Browser/ChromiumJumpListTests.cs` Zeile 32, Kategorie `OsInterface`
- [x] Hilfsmethoden für den Bestandsvergleich — ebenda, Zeilen 106–180; Zuordnung über `CustomDestinationsProfileMatcher` (`Rezepte.Tests/TestHelpers/`)

### Testfehler T1 (Health)

- [x] `PluginManager`: optionaler Parameter `applicationDirectory`, Standard `AppContext.BaseDirectory` — `PluginManager.cs` Zeilen 33 und 40; Verwendung in `GetPluginRoots`, Zeile 413
- [x] Beide Tests aus H2 und H5 auf ein eigenes Verzeichnis umgestellt — `PluginManagerTests.cs` Zeilen 65 und 943
- [x] `CreateServices` reicht das Verzeichnis durch — ebenda, Zeile 1092
- [x] Acht Health-Testfälle bestehen (eigener Lauf)
- [x] Analyseergebnis im Plan — `plan.md` Zeile 95

### Testfehler T2 (Plugin-Workspace)

- [x] Erweiterungspunkt in `RezepteAppFixture` — `PrepareApplicationDirectory`, Zeile 502
- [x] `PluginWorkspaceAppFixture` startet aus eigener Kopie — Zeilen 66 und 177; `CleanupPluginArtifacts` entfernt, Kopie wird in `DisposeAsync` gelöscht (Zeile 154)
- [x] `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` — `PluginWorkspaceBrowserTests.cs` Zeile 116
- [x] `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` besteht in der vollständigen Suite, Assertions unverändert
- [x] Analyseergebnis im Plan — `plan.md` Zeile 131, einschließlich der nicht ausgeführten Analyseschritte 3 und 4

### Zweite Scope-Erweiterung (Kalender-Seeding)

- [x] `DemoDataSeeder.SeedCalendarAsync` bleibt im laufenden Monat — `Rezepte.Web/Services/DemoDataSeeder.cs` Zeilen 237–242; `Calendar.razor` unverändert
- [x] Test angepasst — `DemoDataSeederTests_Sequence.SeedForUserAsync_WithDemoDataSource_CreatesFiveCalendarEvents`, Zeile 55
- [x] Screenshot-Skript läuft vollständig durch — zwei Protokolle mit Exit 0; dafür wurde auch die fehlerhafte Adresse der Rezeptdetailseite korrigiert (`generate-screenshots.js`, Schritt 8)

### Abnahme, Dokumentation und Scope-Ausschlüsse

- [x] Browser-Suite mit Bestandsvergleich (eigener Lauf)
- [x] Screenshot-Skript ohne Jumplist — alle 69 Hashes von 08:20 Uhr stimmen mit dem Stand nach den Läufen dieses Reviews überein; die Skriptläufe um 09:26 und 09:27 Uhr liegen dazwischen
- [x] Überspringen ohne installiertes Chromium (eigener Lauf)
- [x] `Docs/testing.md` Zeilen 35 und 50, `Docs/screenshot-generation.md` Zeilen 17 und 73, `Docs/help/os-interface-tests.md` Zeilen 66 und 261
- [x] Ausschlüsse 1, 2, 3, 6 und 7 eingehalten — `PluginIntegrityAppFixture`, `ImportPhotoAppFixture`, `PathBaseImportAppFixture`, `package.json` und Workflows im Diff unverändert; kein Code zum Aufräumen fremder Artefakte

## Offene Aufgaben

### Verifikation

- [ ] **Matrix für Revision 1234 (JavaScript)** — teilweise umgesetzt. Es liegen nur V1 (3 Läufe) und V4 ohne Schalter (1 Lauf) vor, beide ohne Jumplist.
  - Die Entscheidungsregel erlaubt den Rückzug auf den Quelltextbeleg erst nach Wartezeit **und mehreren geladenen Seiten**. Das Prüfskript lädt nur eine Seite. V1 mit mehreren Seiten ist deshalb der wichtigste fehlende Lauf.
  - Entsteht dabei eine Datei, sind V2 und V3 nötig. Entsteht keine, sind sie ohne Aussagekraft, und der Quelltextbeleg gilt nach der Regel.
  - V5 und V6 fehlen. V5 ist im Plan ein sichtbarer Start mit `launch` und `newContext` und braucht kein `PWDEBUG`.
- [ ] **Matrix für Revision 1255 (.NET)** — teilweise umgesetzt. V2 (`--disable-custom-jumplist`) lief einmal statt dreimal.
- [ ] **Nebenwirkungen, Teil A** — teilweise umgesetzt.
  - Telemetrie und unterdrückte Hinweise sind nirgends bewertet (Suche nach `telemetr`, `metrics`, `infobar` und `unsupported` in `Docs/testing.md`, beiden Launchern und allen Commit-Nachrichten: kein Treffer). Zusätzliche Datenübertragung ist ein Ausschlusskriterium der Freigabe 2.
  - Die geänderten Exit-Codes stehen nur in der Commit-Nachricht `69f33a0`.
  - Der Vergleich von `navigator.webdriver`, User-Agent und Version ist nur für Revision 1255 belegt; das Prüfskript für Revision 1234 enthält ihn nicht.
- [ ] **Nebenwirkungen, Teil B: Bilder mit und ohne Schalter** — teilweise umgesetzt. Für `calendar`, `shopping-list` und `recipe-detail` gibt es kein Vergleichsbild ohne Schalter, weil das unveränderte Skript vorher abbrach. Seit der Korrektur lässt sich das mit einem Lauf mit leerer Argumentliste im Arbeitsverzeichnis nachholen.
- [ ] **Start mit `PWDEBUG=1` je Stack** — nicht nachgewiesen. Der .NET-Versuch wurde abgebrochen, für JavaScript gab es keinen Versuch. Bewertung siehe nächster Abschnitt.

### Dokumentation

- [ ] **`Docs/testing.md`, Revision 1234** — falsche Angabe. „Am selben Chromium-Tag wie Revision 1255 geprüft“ widerspricht B4: Geprüft wurde je Revision der eigene Tag. So wie es dasteht, wäre der einzige Beleg für Revision 1234 am falschen Stand erhoben.
- [ ] **`Docs/testing.md`, Nebenwirkungen** — Aussage geht über den Nachweis hinaus. „Keine Änderung von `navigator.webdriver`, User-Agent oder Browser-Version“ ist nicht auf Revision 1255 eingeschränkt.
- [ ] **Pflichtangaben und PR gegen `staging`** (Schritt 14) — fehlt. Für den Branch existiert kein PR. Im Ablauf ist das erst nach den Reviews vorgesehen.

### Rest aus dem Code-Review

Kein eigenes Planelement, aber in der Aufgabentabelle (Nr. 43) als vollständig erledigt geführt:

- [ ] **Befund 3** — teilweise behoben. Die neuen Beispiele für Indexer, `?.`, `!.` und Aufrufergebnis enthalten alle einen verbotenen Optionstyp wie `BrowserTypeLaunchOptions`. Regel R1 meldet sie daher auch dann, wenn die Empfängerprüfung R2 ausfällt. Nur `browserType\n    .LaunchAsync(options)` prüft R2 allein, für `LaunchPersistentContextAsync` gibt es keinen solchen Fall. Abhilfe: `new()` statt des Typnamens verwenden.
- [ ] **Befund 6** — teilweise behoben. `Playwright.CreateAsync()` läuft jetzt nach der Plattformprüfung, steht aber in `ChromiumJumpListTests.cs` Zeile 36 vor dem `try`-Block. Die Commit-Nachricht `238a109` sagt etwas anderes. Ein Treiberfehler unter Windows lässt den Test fehlschlagen statt ihn zu überspringen.

## Bewertung der zurückgestellten Punkte

| Punkt | Bewertung |
|-------|-----------|
| Matrix V1–V6 nur teilweise | **Bleibt offen.** `Docs/testing.md` benennt die fehlenden Läufe ehrlich, bis auf die beiden oben genannten Aussagen. Es fehlt der Hinweis, dass die Bedingung „mehrere geladene Seiten“ nicht erfüllt ist. |
| `PWDEBUG=1` | **Bleibt offen.** Dass der Lauf fehlt, ist ehrlich dokumentiert. „Nicht automatisiert nachholbar“ trifft nur auf die ganze Suite zu: Im npm-Treiber 1.62.0 pausieren `goto` und `close`, `newContext` und `newPage` dagegen nicht (`coreBundle.js` Zeilen 3809–3884 und 51288). Der Plan verlangt nur **einen Start** je Stack. Starten, Seite öffnen, warten und den Prozess beenden sollte ohne Bedienung möglich sein; ausprobiert wurde das nicht. |
| T2, Analyseschritte 3 und 4 | **Kein offener Umsetzungspunkt.** Die Ursache ist reproduziert, und die Entscheidungsregel lässt den Fix ausdrücklich auch bei Beteiligung der anderen Fixtures zu. `plan.md` vermerkt die Auslassung korrekt. Sie gehört als Einschränkung in den PR. |

## Hinweise

- **Reihenfolge:** Zuerst die fehlenden Läufe, danach `Docs/testing.md` in einem Zug korrigieren, zuletzt der PR-Text.
- **Zahl der Screenshot-Läufe:** Commit `4a6eedc` und die Aufgabentabelle nannten drei vollständige Läufe mit „7 images + demo.gif“. Protokolliert sind drei Läufe, von denen der erste bei der Rezeptdetailseite abbrach und zwei erfolgreich waren. `demo.gif` erzeugt dieses Skript nicht. Die Tabelle ist korrigiert; der PR sollte zwei Läufe nennen.
- **Revision im npm-Paket:** `playwright-core` 1.62.0 verweist in `browsers.json` auf Revision 1234 (151.0.7922.34). Damit ist die Ableitung aus dem Inventar an den Paketdaten bestätigt. Ein Protokoll der tatsächlich gestarteten Binary liegt nicht vor.
- **`plan.md` nicht nachgeführt:** Die zweite Scope-Erweiterung (Kalender) steht nur in `requirement.md` und in der Aufgabentabelle, nicht im Plan. Die Zeilen 18, 61 und 455 bezeichnen Ursachen und Laufzeitnachweis weiter als ausstehend.
- **Abweichung vom Plan beim Isolationstest:** `ApplicationDirectory_…` baut ein künstliches Quellverzeichnis auf, statt in den gemeinsamen Publish-Ordner zu schreiben. Das folgt aus Code-Review-Befund 7 und erfüllt den geplanten Zweck.
- **Seeding-Test vom Datum abhängig:** Der Test verwendet das aktuelle Datum. Das Verhalten am Monatsende prüft er nur in den letzten fünf Tagen eines Monats; an anderen Tagen bestünde er auch mit dem alten Code.
- **`test-results.md` veraltet:** Die Datei beschreibt Iteration 1 und endet mit „Fehler vorhanden“ wegen des inzwischen behobenen Skriptabbruchs. Der nächste Testschritt muss sie ersetzen.
- **Aufgabentabelle:** aktualisiert, 35 Aufgaben erledigt, 8 offen (Nr. 1, 2, 4, 20, 24, 37, 38, 43).
