# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurden gezielt die Hotfix-Commits `d6e4349` und `45fbdb2` sowie der Gesamtstand `956353d..45fbdb2` gegen `plan.md` (Iteration 4). Der im letzten Review gemeldete Löschfehler ist behoben. Beide Hotfixes sind aber noch nicht vollständig:

1. **Jumplist-Test:** Eine Datei, die schon vor dem Lauf da war, wird weiterhin gelöscht, wenn sie danach lesbar ist und auf das Testprofil verweist. Praktisch sehr unwahrscheinlich, aber ein Verstoß gegen den Plan und mit einer Bedingung behebbar.
2. **`Docs/testing.md`:** Die neue Aussage zu `PWDEBUG=1` bei Revision 1255 ist falsch. Auch dort öffnet sich der Inspector und wartet auf eine Eingabe.
3. **PR gegen `staging`:** fehlt noch, wie im Ablauf vorgesehen.

Eigene Läufe für dieses Review, mit einem Export von `45fbdb2` in einen Ordner außerhalb des Repositories (Release-Build, 0 Warnungen):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes | 1143 bestanden, 2 übersprungen, 0 fehlgeschlagen; kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 fehlgeschlagen, einschließlich `ChromiumJumpListTests` |
| `PWDEBUG=1` je Stack über den zentralen Launcher | Start, Navigation und reguläres Schließen erfolgreich, nachdem der Inspector geschlossen wurde |
| V1 für Revision 1234 mit drei Seiten, 2 Läufe | keine zugeordnete Datei |
| `CustomDestinations` vor und nach diesen Läufen | identisch (69 Einträge; Name, Größe, Zeit und Hash) |

Nicht wiederholt wurde das Screenshot-Skript: Seit dem letzten Review haben sich nur Testcode und `Docs/testing.md` geändert.

## Prüfung der Hotfixes

### `d6e4349` — Zuordnung der Jumplist-Dateien

Alle Kombinationen wurden mit der Originalklasse durchgespielt:

| Vorher | Nachher | Verhalten | Bewertung |
|--------|---------|-----------|-----------|
| nicht vorhanden | lesbar, verweist auf Profil | Test schlägt fehl, Datei wird gelöscht | korrekt |
| nicht vorhanden | lesbar, ohne Verweis | ignoriert | korrekt |
| nicht vorhanden | unlesbar | Test schlägt fehl, Datei bleibt | korrekt |
| lesbar | unlesbar | ignoriert | korrekt; das war der gemeldete Fehler |
| lesbar | lesbar, unverändert | ignoriert | korrekt |
| lesbar | lesbar, geändert, ohne Verweis | ignoriert | korrekt |
| **lesbar** | **lesbar, geändert, verweist auf Profil** | Test schlägt fehl, **Datei wird gelöscht** | **falsch:** melden, aber nicht löschen |
| unlesbar | unlesbar | ignoriert | korrekt |
| unlesbar | lesbar, ohne Verweis | ignoriert | korrekt |
| **unlesbar** | **lesbar, verweist auf Profil** | Test schlägt fehl, **Datei wird gelöscht** | **falsch:** melden, aber nicht löschen |
| beliebig | nicht vorhanden | ignoriert | korrekt |

Der Vorschlag im letzten Review war an dieser Stelle selbst unvollständig: Er nannte als Bedingung fürs Löschen nur den Profilverweis, nicht das Fehlen im Vorher-Bestand.

### `45fbdb2` — `Docs/testing.md`

| Gemeldeter Punkt | Ergebnis |
|------------------|----------|
| V1 für Revision 1234 mit nur einer Seite | **Behoben** und durch zwei eigene Läufe mit drei Seiten bestätigt |
| V5 fälschlich als `PWDEBUG=1`-Start bezeichnet | **Nicht behoben**, Zeile 42 unverändert falsch |
| Fehlende Nebenwirkungen (Hinweisleisten, Exit-Codes, Telemetrie) | **Behoben**, Zeile 46 |
| Aussage zu `PWDEBUG=1` | **Durch eine neue falsche Aussage ersetzt**, Zeilen 48–53 |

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
- [x] `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` — `Rezepte.Tests.Browser/ChromiumJumpListTests.cs` Zeile 32. Zur Hilfsmethode siehe „Offene Aufgaben“

### Testfehler T1 und T2

- [x] `PluginManager` mit optionalem `applicationDirectory` — `PluginManager.cs` Zeilen 33, 40 und 413
- [x] Tests aus H2 und H5 auf eigene Verzeichnisse umgestellt, Health-Tests bestehen — `PluginManagerTests.cs`, eigener Lauf
- [x] Erweiterungspunkt `PrepareApplicationDirectory` — `RezepteAppFixture.cs` Zeile 502, überschrieben in `PluginWorkspaceAppFixture.cs` Zeile 66
- [x] `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` und `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` — `PluginWorkspaceBrowserTests.cs` Zeilen 116 und 49, beide bestanden
- [x] Analyseergebnisse zu T1 und T2 — `plan.md` Zeilen 95 und 131

### Scope-Erweiterungen zum Kalender

- [x] Demo-Termine bleiben im laufenden Monat — `Rezepte.Web/Services/DemoDataSeeder.cs`, `SeedCalendarAsync`
- [x] Rohtext `:t` entfernt — `Rezepte.Web/Components/Pages/Calendar.razor` Zeilen 104 und 121; die Suche nach `():` mit folgendem Buchstaben in allen `.razor`-Dateien unter `Rezepte.Web` ergab keinen Treffer

### Abnahme, Dokumentation und Ausschlüsse

- [x] Browser-Suite mit Bestandsvergleich — eigener Lauf; Screenshot-Skript zuletzt in `review.3.md`
- [x] Start mit `PWDEBUG=1` je Stack mit Bestandsvergleich (Akzeptanzszenario 4) — **mit diesem Review nachgeholt**, Einzelheiten unten
- [x] `Docs/screenshot-generation.md` Zeilen 17 und 73, `Docs/help/os-interface-tests.md` Zeilen 66 und 261
- [x] Regel zu Plugins in gemeinsamen Ausgabeordnern — `Docs/testing.md` Zeilen 55–66
- [x] Ausschlüsse 1, 3, 6 und 7 eingehalten — `PluginIntegrityAppFixture`, `ImportPhotoAppFixture`, `PathBaseImportAppFixture`, `package.json`, `Docs/screenshots/` und `.github` im Diff unverändert

## Offene Aufgaben

- [ ] **Hilfsmethode für den Bestandsvergleich in `ChromiumJumpListTests`** — teilweise umgesetzt: Vorbestehende Dateien sind nicht in jedem Fall vor dem Löschen geschützt.
  - **Ursache:** `CustomDestinationsAttribution.cs` Zeilen 96–107 trägt jede geänderte lesbare Datei mit Profilverweis als löschbar ein. Ob es sie vorher schon gab, wird nur im Zweig für unlesbare Dateien geprüft (Zeilen 111–113).
  - **Verstoß gegen:** `plan.md` Zeile 45 (löschen nur, wenn die Datei im Vorher-Bestand fehlt **und** auf das Profil verweist) und Ausschluss 2. Auch der XML-Kommentar der Methode und die Commit-Nachricht sagen zu, dass vorbestehende Dateien nie gelöscht werden.
  - **Risiko:** gering. Eine fremde Sprungliste müsste während des Laufs den eindeutigen Profilnamen aufnehmen, und Chromium legte in den Messungen je Profil eine neue Datei an.
  - **Vorschlag:** Nur löschen, wenn die Datei vorher weder lesbar noch unlesbar vorhanden war. Vorbestehende Dateien mit Profilverweis nur melden, damit der Test weiterhin fehlschlägt. Zwei Tests für die beiden fett markierten Zeilen der Tabelle ergänzen.
  - **Dazu passend:** Die Fehlermeldung in `ChromiumJumpListTests.cs` Zeilen 80–82 behauptet, keine vorbestehende Datei dürfe unlesbar werden. Genau dieser Fall wird jetzt absichtlich ignoriert.
- [ ] **`Docs/testing.md`, Launch-Standard** — teilweise umgesetzt:
  - **Zeilen 50 und 53 (falsch):** Laut Text pausiert Revision 1255 bei keinem Aufruf, und es öffnet sich kein wartender Inspector. In allen vier eigenen Läufen mit `Microsoft.Playwright` 1.65.2 blieb `goto` stehen: dreimal bis zum Abbruch nach mindestens 45 s, einmal bis zum Schließen des Inspectors nach 9 s. In den drei Läufen, in denen die Fenster geprüft wurden, war „Playwright Inspector“ offen. Beide Versionen verhalten sich also gleich. Die genannten Codestellen belegen das: `Frame.goto` und `Browser.close` tragen in beiden Treibern `pause: true`. Woher die gemessenen 20 s stammen, ließ sich nicht klären.
  - **Zeile 51 (falsch):** Es braucht keinen Timeout oder Kill. Sobald der Inspector geschlossen wird, läuft der Start normal zu Ende.
  - **Zeile 53, letzter Satz (nicht belegt):** Dass der Schalter in beiden Läufen gesetzt war, beweist nicht, dass er keine Rolle spielt. Ein eigener Lauf ohne Schalter pausierte bei Revision 1255 ebenso; damit ist die Aussage für diese Revision jetzt belegt.
  - **Zeile 42 (falsch):** V5 wird weiterhin als `PWDEBUG=1`-Start geführt. V5 ist ein sichtbarer Start mit `launch` und `newContext`. Außerdem widerspricht „nicht ausgeführt“ dem in Zeile 51 beschriebenen Lauf.
  - **Bestandsvergleich fehlt:** Der Plan verlangt ihn für die Starts mit `PWDEBUG=1`; der Text nennt kein Ergebnis. Die Werte unten können übernommen werden.
- [ ] **Pflichtangaben und PR gegen `staging`** (Schritt 14) — fehlt vollständig; für den Branch existieren weder ein PR noch ein Remote-Branch.

## Bewertung der bekannten Lücken

„Vertretbar“ heißt: für den Abschluss keine offene Aufgabe, aber im PR zu nennen.

| Punkt | Bewertung |
|-------|-----------|
| V2 für Revision 1255 nur einmal | **Vertretbar**, unverändert (siehe `review.3.md`) |
| V2, V3 und V5 für Revision 1234 nicht gemessen | **Vertretbar.** V1 erzeugte auch mit mehreren Seiten keine Datei; damit greift die Entscheidungsregel des Plans für den Quelltextbeleg. |
| V6 für Revision 1234 | **Weitgehend abgedeckt** durch das Screenshot-Skript (siehe `review.3.md`) |
| `navigator.webdriver`, User-Agent und Version für Revision 1234 | **Geschlossen.** Eigene Messung: mit und ohne `--test-type` identisch, in der Headless-Shell und im vollen Chromium. Zeile 46 kann entsprechend angepasst werden. |
| T2, Analyseschritte 3 und 4 | **Vertretbar**, im Plan vermerkt |
| Code-Review-Befunde 6 bis 9 (niedrig) | **Vertretbar**, kein Planelement betroffen |
| Telemetrie nur im Hauptzweig gesucht, nicht an den Tags | **Vertretbar**; `Docs/testing.md` nennt den Hauptzweig ausdrücklich |

## Hinweise

- **Messwerte zu `PWDEBUG=1`** (je ein vollständiger Start über `ChromiumLauncher` und `chromium-launcher.js`, beide mit `--test-type`): Das Browserfenster erscheint, `goto` wartet auf den Inspector. Nach dessen Schließen lief die Seite weitere 12 s, danach wurde der Browser regulär geschlossen (Exit 0). Bestand von `CustomDestinations` vorher und nachher identisch, keine verwaisten Prozesse.
- **Ursache des früheren Hängers:** Dass die ganze Browser-Suite mit `PWDEBUG=1` ohne Ausgabe stehen blieb, passt zu diesem Verhalten. Die ursprüngliche Erklärung (Inspector wartet auf Bedienung) war im Kern richtig; nur „nicht nachholbar“ stimmte nicht.
- **Exit-Codes:** Zeile 46 nennt „geringfügig andere Exit-Codes“ ohne Quelle. Für dieses Review nicht nachgeprüft.
- **`test-results.md` veraltet:** Die Datei beschreibt den Stand vor den letzten sechs Commits und endet mit „Fehler vorhanden“ wegen des inzwischen behobenen `:t`.
- **Release-Build im Repository veraltet:** Er stammt von 11:20 Uhr, also vor dem Hotfix. Vor Läufen mit `--no-build` neu bauen.
- **Aufgabentabelle:** aktualisiert, 38 Aufgaben erledigt, 7 offen (Nr. 1, 2, 4, 11, 21, 24, 44). Nr. 20 ist neu erledigt, Nr. 21 wieder offen.
