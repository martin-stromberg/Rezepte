# Plan-Review

## Ergebnis

**Status:** Vollständig umgesetzt

Geprüft wurde der Gesamtstand `956353d..05f4255` gegen `plan.md` (Iteration 6), mit Schwerpunkt auf Commit `05f4255`.

1. **Jumplist-Test:** Die letzte offene Aufgabe ist erledigt. Der Test schlägt jetzt auch fehl, wenn eine vorbestehende Datei nach dem Lauf neu auf das Testprofil verweist. Gelöscht wird eine solche Datei in keinem Fall.
2. **Meldung im Aufräumblock:** `ChromiumJumpListTests.cs` Zeilen 98–100 sind für einen der gemeldeten Fälle ungenau formuliert. Das betrifft kein Planelement und nicht das Verhalten (siehe „Hinweise“).
3. **Weiterhin offen, aber nicht statusrelevant:** der PR gegen `staging` (planmäßig der letzte Schritt) und die unten bewerteten Messlücken. Die Aufgaben 1, 2, 4, 24 und 44 bleiben in der Aufgabentabelle deshalb auf „Offen“.

Eigene Läufe mit einem Export von `05f4255` außerhalb des Repositories (Release-Build, 0 Warnungen):

| Lauf | Ergebnis |
|------|----------|
| `Rezepte.Tests` vollständig, beide Lanes | 1145 bestanden, 2 übersprungen, 0 fehlgeschlagen; kein Plugin-Verzeichnis im Test-Output |
| `Rezepte.Tests.Browser` vollständig | 60 bestanden, 0 fehlgeschlagen, einschließlich `ChromiumJumpListTests` |
| `CustomDestinations` vor und nach der Browser-Suite | identisch (69 Einträge; Name, Größe, Zeit und Hash) |

Nicht wiederholt wurden das Screenshot-Skript und die Starts mit `PWDEBUG=1`: Seit den letzten Nachweisen (`review.3.md`, `review.4.md`) haben sich nur Testcode und `Docs/testing.md` geändert.

## Prüfung von Commit `05f4255`

### Verhalten

Alle 32 Kombinationen aus vier Vorher- und acht Nachher-Zuständen wurden mit der Originalklasse durchgespielt. Zusammengefasst:

| Vorher | Nachher | Test schlägt fehl | Datei wird gelöscht | Bewertung |
|--------|---------|-------------------|---------------------|-----------|
| nicht vorhanden | lesbar, verweist auf Profil | ja | ja | korrekt |
| nicht vorhanden | lesbar, ohne Verweis | nein | nein | korrekt |
| nicht vorhanden | unlesbar | ja | nein | korrekt |
| lesbar | lesbar, geändert, verweist auf Profil | **ja** | nein | **behoben** |
| lesbar | lesbar, geändert, ohne Verweis | nein | nein | korrekt |
| lesbar | lesbar, unverändert (auch mit Verweis) | nein | nein | korrekt |
| lesbar | unlesbar | nein | nein | korrekt, siehe unten |
| unlesbar | lesbar, verweist auf Profil | **ja** | nein | **behoben** |
| unlesbar | lesbar, ohne Verweis | nein | nein | korrekt |
| unlesbar | unlesbar | nein | nein | korrekt |
| beliebig | nicht vorhanden | nein | nein | korrekt |

In keiner Kombination wird eine vorbestehende Datei zum Löschen angeboten. Das gilt auch, wenn sich nur die Änderungszeit oder die Schreibweise des Dateinamens ändert.

### Abgleich mit dem Plan

| Planstelle | Anforderung | Ergebnis |
|------------|-------------|----------|
| Zeile 34 | Keine neue oder geänderte Datei, die dem Testprofil zugeordnet ist | **Erfüllt** — `CustomDestinationsAttribution.cs` Zeilen 106–128 |
| Zeile 45, Ausschluss 2 | Nur löschen, wenn die Datei vorher fehlte **und** auf das Profil verweist | **Erfüllt** — Zeilen 118–127; das Aufräumen in `ChromiumJumpListTests.cs` Zeilen 90–93 löscht nur `DeletableFileNames` |
| Zeile 189 | Vergleich über Name, Größe, Änderungszeit und Hash | **Erfüllt** — Zeile 113 vergleicht den vollständigen Eintrag |
| Zeile 191 | Zuordnung nur bei Verweis auf das eindeutige Profil | **Erfüllt** — Zeile 108. Neue unlesbare Dateien werden zusätzlich gemeldet; das ist strenger als der Plan und passt zu Zeile 322 („im Zweifel bleibt die Datei liegen und wird im Ergebnis genannt“) |
| Zeile 399 | Test prüft auf neue oder geänderte Jumplists | **Erfüllt** — `ChromiumJumpListTests.cs` Zeilen 77–81; der Kommentar in Zeile 28 stimmt jetzt mit dem Verhalten überein |
| Zeile 400 | Fehlender Ordner zählt als leer, nur eigene Artefakte aufräumen | **Erfüllt** — Zeilen 139–142 und 90–93 |

**Fall „lesbar, danach unlesbar“:** Er wird weiter nicht gemeldet. Das entspricht dem Plan, weil sich ohne lesbaren Inhalt kein Bezug zum Profil feststellen lässt. Der Dateiname erscheint trotzdem in der Fehlerausgabe (`TryReadEntry`, Zeilen 194 und 199).

### Tests

Die beiden Tests zu vorbestehenden Dateien (`CustomDestinationsAttributionTests.cs` Zeilen 138 und 159) verlangen jetzt „gemeldet, nicht löschbar“ und passen zu Code und Plan.

Zur Gegenprobe wurden im Export nacheinander sechs Fehler in die Zuordnungslogik eingebaut, darunter das vorherige Verhalten und zwei Varianten, die vorbestehende Dateien löschen würden. Jeder Fehler ließ mindestens einen der acht Tests fehlschlagen.

## Umgesetzte Planelemente

### Launch-Standard

- [x] `ChromiumLauncher` (statische Klasse, `internal`) — `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs` Zeile 27; `Args` mit `--test-type` Zeile 33
- [x] Methoden `LaunchAsync` und `LaunchPersistentContextAsync` — ebenda, Zeilen 40 und 59
- [x] `PlaywrightBrowserFixture.InitializeAsync` nutzt den Launcher — `PlaywrightBrowserFixture.cs` Zeile 38
- [x] `chromium-launcher.js` mit `launchChromium` — `scripts/screenshots/chromium-launcher.js` Zeilen 21–27
- [x] `generate-screenshots.js` umgestellt — Zeilen 2 und 112

### Guard- und Regressionstests

- [x] `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` — `Rezepte.Tests.Browser/ChromiumJumpListTests.cs` Zeile 32
- [x] Hilfsmethode für den Bestandsvergleich — `CaptureCustomDestinations` ebenda, Zeile 133; Zuordnung in `Rezepte.Tests/TestHelpers/CustomDestinationsAttribution.cs` Zeile 100 und `CustomDestinationsProfileMatcher.cs` Zeile 23
- [x] `ChromiumLaunchScanner` mit den Regeln R1 bis R3 und R5 — `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs` Zeilen 62, 100 und 123
- [x] `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` — `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs` Zeile 53
- [x] `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` (R4) — Zeile 85
- [x] `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` — Zeile 158
- [x] `FindViolations_UnprotectedLaunch_IsReported` — Zeilen 192 und 235
- [x] `FindViolations_CentralLauncherUsage_IsNotReported` — Zeilen 253 und 267

### Testfehler T1 und T2

- [x] `PluginManager` mit optionalem `applicationDirectory` — `PluginManager.cs` Zeilen 33, 40 und 413
- [x] Tests aus H2 und H5 auf eigene Verzeichnisse umgestellt — `PluginManagerTests.cs` Zeilen 65 und 943, `CreateServices` Zeile 1092; Health-Tests bestehen
- [x] Erweiterungspunkt `PrepareApplicationDirectory` — `RezepteAppFixture.cs` Zeile 502, überschrieben in `PluginWorkspaceAppFixture.cs` Zeile 66
- [x] `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` und `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` — `PluginWorkspaceBrowserTests.cs` Zeilen 116 und 49, beide bestanden
- [x] Analyseergebnisse zu T1 und T2 — `plan.md` Zeilen 95 und 131

### Scope-Erweiterungen zum Kalender

- [x] Demo-Termine bleiben im laufenden Monat — `Rezepte.Web/Services/DemoDataSeeder.cs` Zeilen 241–246
- [x] Rohtext `:t` entfernt — `Rezepte.Web/Components/Pages/Calendar.razor` Zeilen 104 und 121; die Suche nach `():` mit folgendem Buchstaben in allen `.razor`-Dateien unter `Rezepte.Web` ergab keinen Treffer

### Abnahme, Dokumentation und Ausschlüsse

- [x] Browser-Suite mit Bestandsvergleich — eigener Lauf; Screenshot-Skript zuletzt in `review.3.md`, `PWDEBUG=1` je Stack in `review.4.md`
- [x] `Docs/testing.md` — Launch-Standard Zeilen 35–53, Regel zu Test-Plugins Zeilen 55–66
- [x] `Docs/screenshot-generation.md` Zeilen 17 und 73, `Docs/help/os-interface-tests.md` Zeilen 66 und 261
- [x] Ausschlüsse 1, 3, 6 und 7 eingehalten — die drei Fixtures aus Ausschluss 7, `package.json`, `Docs/screenshots/` und `.github` sind im Diff unverändert
- [x] Ausschluss 2 eingehalten — kein Löschen vorbestehender Dateien, siehe oben

## Offene Aufgaben

Keine.

## Bewertung der bekannten Lücken

„Vertretbar“ heißt: für den Abschluss keine offene Aufgabe, aber im PR zu nennen.

| Punkt | Aufgabe | Bewertung |
|-------|---------|-----------|
| V2 für Revision 1255 nur einmal statt dreimal | 1 | **Vertretbar** (siehe `review.3.md`) |
| V2, V3 und V5 für Revision 1234 nicht gemessen | 2 | **Vertretbar**; die Entscheidungsregel des Plans für den Quelltextbeleg greift (siehe `review.4.md`) |
| V6 für Revision 1234 | 2 | **Weitgehend abgedeckt** durch das Screenshot-Skript (siehe `review.3.md`) |
| Telemetrie nur im Hauptzweig gesucht, nicht an den Tags | 4 | **Vertretbar**; `Docs/testing.md` nennt den Hauptzweig ausdrücklich |
| T2, Analyseschritte 3 und 4 | 29 | **Vertretbar**, im Plan vermerkt |
| `ApplicationDirectory_…` prüft die Kopierlogik an einem künstlichen Quellordner statt am gemeinsamen Publish-Verzeichnis (`plan.md` Zeilen 406 und 408) | 30 | **Vertretbar**; der geplante Weg verstieße gegen die neue Regel in `Docs/testing.md` |
| Code-Review-Befunde 6 bis 9 (niedrig) | 44 | **Vertretbar**, kein Planelement betroffen |
| Pflichtangaben und PR gegen `staging` | 24 | **Späterer Schritt**; bisher gibt es weder einen PR noch einen Remote-Branch |

## Hinweise

- **Ungenaue Meldung:** `ChromiumJumpListTests.cs` Zeilen 98–100 begründet das Liegenlassen mit „because this run did not create them“ und zählt dazu auch neue, unlesbare Dateien. Bei diesen ist die Herkunft aber gerade ungeklärt; der Lauf kann sie selbst erzeugt haben. Der XML-Kommentar in `CustomDestinationsAttribution.cs` Zeilen 86–89 beschreibt es richtig. Vorschlag: „because this run cannot be proven to have created them (new but unreadable, or pre-existing)“.
- **Ungenauer Kommentar:** Der erste Satz in `CustomDestinationsAttribution.cs` Zeile 75 spricht nur von neuen Dateien („Attributes new …“). Der Rest des Kommentars nennt die geänderten korrekt.
- **Theoretische Restlücke beim Löschen:** Verschwindet eine fremde Datei genau während der Vorher-Erfassung kurz, etwa beim Neuschreiben, gilt sie als nicht vorhanden (`ChromiumJumpListTests.cs` Zeilen 146–154 und 184–187). Gelöscht würde sie nur, wenn sie danach auch den je Lauf eindeutigen Profilnamen enthält. Das ist praktisch auszuschließen und entspricht der Löschregel in Planzeile 45.
- **Fehlschlag ohne Schalter nicht erneut gezeigt:** Für die aktuelle Testfassung gibt es keinen dokumentierten Lauf mit leerer Argumentliste, der fehlschlägt. Belegt sind die Jumplist-Datei ohne Schalter bei Revision 1255 (V1 und V4) und die Meldung neuer Dateien durch die Unit-Tests. Der Lauf wurde hier ausgelassen, weil er in den echten `CustomDestinations`-Ordner schreibt, während andere Prüfläufe aktiv waren.
- **`test-results.md` veraltet:** Die Datei stand bei dieser Prüfung noch auf „Fehler vorhanden“ wegen des inzwischen behobenen `:t`.
- **Nicht einchecken:** `.claude/.locks/` ist eine Build-Sperre laufender Prozesse und gehört nicht in den Commit.
- **Aufgabentabelle:** aktualisiert, 40 Aufgaben erledigt, 5 offen (Nr. 1, 2, 4, 24, 44). Nr. 11 ist neu erledigt.
