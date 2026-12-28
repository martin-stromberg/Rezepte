# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurde der gesamte Diff `956353d..05f4255` (Merge-Base mit `origin/staging`), Iteration 3. 10 Befunde: 0 hoch, 1 mittel, 9 niedrig. Im Produktivcode wurde kein Fehler gefunden.

- **Zuordnungslogik:** `CustomDestinationsAttribution` ist korrekt. Eine vorbestehende Datei wird in keiner Kombination zum Löschen freigegeben.
- **Neu (Befunde 1 bis 6):** Der wichtigste ist eine Testlücke. Dass eine nur gemeldete Datei den Jumplist-Test wirklich fehlschlagen lässt, sichert kein Test ab.
- **Weiterhin offen (Befunde 7 bis 10):** Das sind die niedrigen Befunde 6 bis 9 aus `review-code.2.md`. Sie sind nicht behoben, sondern laut Aufgabentabelle Nr. 44 bewusst zurückgestellt.

Ausgeführt mit einem Export von `05f4255` außerhalb des Repositories (Release):

| Lauf | Ergebnis |
|------|----------|
| `ChromiumLaunchGuardTests`, `CustomDestinations*Tests`, `DemoDataSeeder*`, `PluginManagerTests` | 117 bestanden, 0 fehlgeschlagen |
| `ChromiumJumpListTests`, `PluginWorkspaceBrowserTests` | 4 bestanden, 0 übersprungen, 0 fehlgeschlagen |
| `CustomDestinations` vor und nach diesen Läufen | identisch (69 Dateien; Name und Hash) |

Nicht ausgeführt wurden die übrigen Unit- und Browsertests und das Screenshot-Skript.

## Prüfung der Zuordnungslogik

### Kann eine vorbestehende, fremde Datei gelöscht werden?

**In der Zuordnungslogik: nein.** Alle Kombinationen wurden mit der Originalklasse ausgeführt („Verweis“ = Inhalt nennt das Testprofil):

| Vorher | Nachher | Test schlägt fehl | Datei wird gelöscht |
|--------|---------|-------------------|---------------------|
| nicht vorhanden | lesbar mit Verweis | ja | ja |
| nicht vorhanden | lesbar ohne Verweis | nein | nein |
| nicht vorhanden | unlesbar | ja | nein |
| lesbar (mit oder ohne Verweis) | lesbar mit Verweis, geändert | ja | nein |
| lesbar mit Verweis | unverändert | nein | nein |
| lesbar (mit oder ohne Verweis) | lesbar ohne Verweis | nein | nein |
| lesbar (mit oder ohne Verweis) | unlesbar | nein | nein |
| unlesbar | lesbar mit Verweis | ja | nein |
| unlesbar | lesbar ohne Verweis | nein | nein |
| unlesbar | unlesbar | nein | nein |
| beliebig | nicht vorhanden | nein | nein |

`ChromiumJumpListTests.cs` Zeile 90 löscht ausschließlich Einträge aus `DeletableFileNames`. Beide Bestände vergleichen Dateinamen ohne Beachtung der Groß-/Kleinschreibung (Zeilen 136 und 137).

**Theoretisches Restrisiko bei der Bestandsaufnahme (kein Befund):** Verschwindet eine Datei in `CaptureCustomDestinations` zwischen Auflistung und Öffnen, etwa weil eine Anwendung sie gerade ersetzt, fehlt sie im Bestand „vorher“ (Zeilen 146–154). Sie gälte danach als neu. Gelöscht würde sie nur, wenn sie später zusätzlich den je Lauf zufälligen Profilnamen enthält. Wer auch das ausschließen will, merkt sich beim Bestand „vorher“ alle aufgelisteten Namen als vorhanden.

### Ist `previous == entry` für „unverändert“ korrekt und vollständig?

**Ja.** `CustomDestinationsEntry` ist ein `record` aus `string`, `long`, `DateTime` und `bool`. Der Vergleich umfasst damit Name, Größe, Änderungszeit, Hash und Profilverweis, also alle im Plan genannten Merkmale. Eine inhaltsgleich neu geschriebene Datei gilt wegen der Änderungszeit als geändert. Eine Abweichung führt nur zu einer Meldung, nie zu einer Löschung.

Im echten Lauf greift dieser Zweig praktisch nie: Der Profilname entsteht unmittelbar vor der ersten Bestandsaufnahme, daher kann vorher keine Datei darauf verweisen.

### Testabdeckung

Die Logik wurde an zwölf Stellen gezielt verfälscht und jeweils gegen die acht vorhandenen Tests ausgeführt. Sieben Verfälschungen wurden erkannt, darunter alle vier zur Prüfung, ob eine Datei schon vorher existierte. Fünf blieben unbemerkt, siehe Befunde 1 und 2.

## Befunde

### CustomDestinationsAttributionTests.cs (CustomDestinationsAttributionTests)

- **1. Testqualität / fehlende Absicherung des Hotfixes (mittel)** — `AllFileNames` (`CustomDestinationsAttribution.cs:50`) ist die einzige Eigenschaft, die der Jumplist-Test auswertet (`ChromiumJumpListTests.cs:80`). Die Unit-Tests prüfen sie nur im leeren Fall. Die Tests für gemeldete Dateien (Zeilen 91, 145 und 166) prüfen nur `ReportOnlyFileNames`.

  Nachgestellt: Lässt `AllFileNames` die nur gemeldeten Dateien weg, bestehen weiterhin alle acht Tests. Der Jumplist-Test bliebe dann bei einer geänderten vorbestehenden Datei grün. Genau das sollte Commit `05f4255` verhindern. Dasselbe gilt, wenn `AllFileNames` die löschbaren Dateien weglässt.

  Empfehlung: In den vier Tests mit Treffer (Zeilen 36, 84, 138 und 159) zusätzlich prüfen, dass `AllFileNames` genau diese Datei enthält. Einen Test mit je einer löschbaren und einer nur gemeldeten Datei ergänzen.

- **2. Testqualität (niedrig)** — Der Vergleich `previous == entry` (`CustomDestinationsAttribution.cs:113`) ist nur teilweise abgesichert. Ersetzt man ihn durch `previous.ReferencesProfile`, durch einen Vergleich nur dieses Merkmals oder nur des Hashs, bestehen alle acht Tests. Es fehlt der Fall, dass eine Datei vorher und nachher auf das Profil verweist, sich aber geändert hat.

  Empfehlung: Eine Theory mit Verweis in beiden Beständen ergänzen, bei der sich jeweils nur Hash, Größe oder Änderungszeit unterscheidet. Erwartung: gemeldet, nicht löschbar.

### ChromiumJumpListTests.cs (ChromiumJumpListTests)

- **3. Testabdeckung (niedrig)** — `CaptureCustomDestinations` und `TryReadEntry` (Zeilen 133–205) sind ungetestet. Sie sind `private` und fest an den echten Ordner gebunden. Die Zuordnung ist aber nur so sicher wie dieser Bestand: Entfiele `unreadableFiles.Add` in Zeile 153, gälte eine vorher gesperrte Datei als neu, und eine neue gesperrte Jumplist bliebe unbemerkt.

  Empfehlung: Beide Methoden in eine Hilfsklasse unter `Rezepte.Tests/TestHelpers` verschieben, die das Verzeichnis als Parameter erhält. Dort mit einem temporären Ordner testen: lesbare Datei, exklusiv gesperrte Datei, fehlender Ordner.

- **4. Fehlermeldung (niedrig)** — Die Meldung in den Zeilen 97–101 sagt „because this run did not create them“ und nennt als einen der Gründe eine unlesbare Datei ungeklärter Herkunft. Eine neue unlesbare Datei kann aber sehr wohl aus diesem Lauf stammen. Auch die Assertion in Zeile 80 nennt nur Dateinamen, nicht den Grund. Ein Fehlschlag durch eine neue, gesperrte Datei einer anderen Anwendung sieht dadurch aus wie eine Jumplist des Testprofils.

  Empfehlung: Neutral formulieren, zum Beispiel „because they are pre-existing or their origin cannot be verified“. In der Assertion löschbare und nur gemeldete Dateien getrennt ausgeben.

- **5. God-Methode (niedrig)** — `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` (Zeilen 32–114) ist 83 Zeilen lang und vereint Browserstart, Prüfung und Aufräumen mit fünf `try`-Blöcken. Die Löschlogik, in der die bisherigen Fehler lagen, steht dadurch tief verschachtelt.

  Empfehlung: Das Aufräumen (Zeilen 85–107) in eine Methode wie `CleanUpAttributedJumpLists(before, profileName)` auslagern.

### CustomDestinationsAttribution.cs (CustomDestinationsAttribution)

- **6. Doppelter Code (niedrig)** — Die sicherheitsrelevante Bedingung „existierte vorher in irgendeiner Form“ steht zweimal gleichlautend in `FindChangesAttributedToProfile` (Zeilen 118–119 und 132–133). Frühere Fehler entstanden, weil genau diese Prüfung in einem Zweig fehlte.

  Empfehlung: Als Methode `Contains(string fileName)` in `CustomDestinationsSnapshot` auslagern und an beiden Stellen verwenden.

### ChromiumLaunchScanner.cs (ChromiumLaunchScanner)

- **7. Randfall / Fehlermeldung ohne Kontext (niedrig, offen aus Iteration 2, dort Nr. 6)** — Der JavaScript-Zweig (Zeilen 317–323) kennt keine Regex-Literale; ein `//` oder `/*` darin gilt als Kommentar. Die Ausnahme in Zeile 246 nennt weder Datei noch Zeile. Auch `ChromiumLaunchGuardTests.cs` Zeilen 66–71 ergänzt den Dateinamen nicht. Der Kommentar in den Zeilen 202–213 nennt diese Einschränkung nicht.

  Empfehlung: Regex-Literale überspringen oder die Einschränkung dokumentieren. In jedem Fall die Startzeile in die Meldung aufnehmen und im Guard-Test den Dateipfad ergänzen.

- **8. Struktur / doppelter Code (niedrig, offen aus Iteration 2, dort Nr. 9)** — `ConsumeCSharpQuotedString` (Zeilen 347–409) ist 63 Zeilen lang. Die Klammerzählung in den Zeilen 354–367 steht wortgleich in `ConsumeTemplateLiteral` (Zeilen 446–459).

  Empfehlung: Die Klammerzählung in eine gemeinsame Methode auslagern, zum Beispiel `SkipInterpolationHole(content, i)`.

### PluginWorkspaceBrowserTests.cs (PluginWorkspaceBrowserTests)

- **9. Testqualität (niedrig, offen aus Iteration 2, dort Nr. 7)** — Die Prüfung in Zeile 122 kann nicht fehlschlagen: `OwnApplicationDirectory` stammt immer aus `CreateTempSubdirectory` und ist daher nie gleich `SharedPublishDirectory`. Ob die Anwendung wirklich aus der Kopie startet, bleibt ungeprüft. Der Test vereint außerdem zwei Fälle, und die Kopierregeln werden ohne veröffentlichte Anwendung übersprungen, obwohl sie keine brauchen.

  Empfehlung: Den Test teilen. Im ersten Teil das tatsächliche Startverzeichnis prüfen (`ApplicationDirectory` aus `RezepteAppFixture`). Den Teil zu `CopyApplicationDirectory` in eine Testklasse ohne Fixtures verschieben.

### RezepteAppFixture.cs (RezepteAppFixture)

- **10. Namenskonvention / verdeckter Seiteneffekt (niedrig, offen aus Iteration 2, dort Nr. 8)** — `ResolveApplicationDllPath` ruft in den Zeilen 464 und 484 `PrepareApplicationDirectory` auf. Eine Methode, die nach einer Abfrage klingt, kopiert damit in `PluginWorkspaceAppFixture` das gesamte Publish-Verzeichnis.

  Empfehlung: `ResolveApplicationDllPath` nur den Publish-Pfad liefern lassen und `PrepareApplicationDirectory` in `InitializeAsync` innerhalb des `try`-Blocks aufrufen.

## Stand der Befunde aus Iteration 2

| Nr. | Thema | Stand |
|-----|-------|-------|
| 1 | Unlesbare Jumplist führt zu grünem Test | Behoben. Der Inhalt wird einmal gelesen, neue unlesbare Dateien werden gemeldet |
| 2 | Beispiele belegen die Empfängerprüfung nicht | Behoben, eigene Theory ab `ChromiumLaunchGuardTests.cs` Zeile 204 |
| 3 | Dritte Startmethode bleibt unerkannt | Behoben durch `CountLaunchCalls` |
| 4 | Datumsabhängiger Seeder-Test | Behoben, vier feste Daten über `TimeProvider` |
| 5 | `Playwright.CreateAsync()` außerhalb des `try`-Blocks | Behoben |
| 6 bis 9 | Regex-Literale, Isolationstest, Seiteneffekt, doppelte Klammerzählung | Offen, siehe Befunde 7, 9, 10 und 8 |
| 10 | Veraltete Kalenderbeschreibung | Behoben |
| 11 | Screenshot-Skript überspringt Bild ohne Meldung | Behoben |

## Ohne Befund

- `DemoDataSeeder.cs`: Die Datumsberechnung ist an allen vier getesteten Monatsständen richtig. `TimeProvider` ist registriert (`ServiceCollectionExtensions.cs` Zeile 283).
- `PluginManager.cs`: Ohne Angabe gilt weiterhin `AppContext.BaseDirectory`.
- `Calendar.razor`: Beide Uhrzeitangaben (Zeilen 104 und 121) verwenden `ToString("t", …)`.
- `ChromiumLauncher.cs`, `PlaywrightBrowserFixture.cs`, `PluginWorkspaceAppFixture.cs`, `CustomDestinationsProfileMatcher.cs`, `chromium-launcher.js`, `generate-screenshots.js`: keine Befunde.
- Direkte Chromium-Starts: Die Suche nach `chromium.launch`, `require('playwright`, `require("playwright` und `.Chromium` in `.cs`-, `.js`-, `.mjs`-, `.ts`-, `.ps1`- und `.py`-Dateien (ohne `node_modules`, `bin`, `obj` und die beiden Guard-Dateien) fand nur die zentralen Launcher.
- Eine Datei `inventory/querschnitt.md` existiert nicht; der Abgleich entfällt.

## Hinweis

Die eingecheckten TRX-Dateien unter `inventory/test-results/` enthalten Rechner- und Benutzernamen (`computerName`, `runUser`). Das ist im Repository bereits bei Issue #212 so. Nach einem Push bleiben die Angaben in der Historie, auch wenn das Feature-Verzeichnis später gelöscht wird. Der Branch ist nach lokalem Stand noch nicht gepusht.

## Geprüfte Dateien

Vollständig gelesen:

- `Rezepte.Tests.Browser/ChromiumJumpListTests.cs`
- `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs`
- `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`
- `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsAttribution.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsAttributionTests.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsProfileMatcher.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsProfileMatcherTests.cs`
- `scripts/screenshots/chromium-launcher.js`
- `scripts/screenshots/generate-screenshots.js`

Nur die geänderten Abschnitte und ihr Umfeld gelesen:

- `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs`
- `Rezepte.Tests.Browser/Infrastructure/PluginWorkspaceAppFixture.cs`
- `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`
- `Rezepte.Tests.Browser/PluginWorkspaceBrowserTests.cs`
- `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj`
- `Rezepte.Tests/Services/DemoDataSeederMocks.cs`
- `Rezepte.Tests/Services/DemoDataSeederTests_Sequence.cs`
- `Rezepte.Tests/Services/Import/PluginManagerTests.cs`
- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Services/DemoDataSeeder.cs`
- `Rezepte.Web/Services/Import/Plugins/PluginManager.cs`
- `Docs/features.md`
- `Docs/help/os-interface-tests.md`
- `Docs/help/user-accounts.md`
- `Docs/screenshot-generation.md`
- `Docs/testing.md`
