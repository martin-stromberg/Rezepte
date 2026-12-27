# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurde der Diff `956353d..1f80047` (Merge-Base mit `staging`). 12 Befunde: 3 hoch, 4 mittel, 5 niedrig. Die drei hohen betreffen Prüfungen, die grün bleiben können, obwohl der abgesicherte Fehler vorliegt.

Es wurde kein Build und kein Testlauf ausgeführt. Die Befunde 1, 2 und 4 wurden mit eigenen Skripten außerhalb des Repositories nachgestellt, die übrigen beruhen auf dem Quelltext.

## Befunde

### ChromiumLaunchScanner.cs (ChromiumLaunchScanner)

- **1. Randfall / unwirksame Prüfung (hoch)** — `StripCStyleComments` (Zeile 130) erkennt keine Zeichenkettenliterale. Ein `/*` innerhalb eines Strings gilt als Beginn eines Blockkommentars, und ohne späteres `*/` wird der gesamte Rest der Datei ausgeblendet. Ein `//` in einem String, etwa in einer URL, blendet den Rest der Zeile aus. Der Guard meldet in diesen Bereichen nichts.

  Der Algorithmus wurde in Node nachgebaut und auf die 506 versionierten C#-/JavaScript-/TypeScript-Dateien angewendet. In fünf Dateien ist der Rest ab der genannten Zeile bis zum Dateiende unsichtbar, darunter drei Browsertest-Klassen, also genau der zu schützende Bereich:
  - `Rezepte.Tests.Browser/ImportFileUploadTests.cs` ab Zeile 59 (`"**/recipes/*"`)
  - `Rezepte.Tests.Browser/ImportFileUploadPathBaseTests.cs` ab Zeile 57 (`"**/rezepte/recipes/*"`)
  - `Rezepte.Tests.Browser/ShareLinkBrowserTests.cs` ab Zeile 93 (`"**/sidedish/**"`)
  - `Rezepte.Web/Services/Http/RemoteContentFetcher.cs` ab Zeile 99
  - `Rezepte.Web/Services/Import/ImportOrchestrator.cs` ab Zeile 336

  Empfehlung: Beim Entfernen der Kommentare Literale überspringen und unverändert ausgeben: in C# normale, verbatim-, interpolierte, Raw-String- und Zeichenliterale, in JavaScript `'`, `"` und Template-Literale. Der Inhalt muss erhalten bleiben, weil R3 und R5 darin suchen. Testfälle ergänzen, in denen `"**/recipes/*"` beziehungsweise `"https://…"` vor einem `playwright.Chromium.LaunchAsync()` steht. Einen nicht geschlossenen Blockkommentar als Fehler melden, statt ihn still zu akzeptieren.

- **2. Randfall / unvollständige Erkennung (hoch)** — `LaunchCallPattern` (Zeile 26) verlangt als Empfänger einen Bezeichner direkt vor dem Punkt. Nicht gemeldet werden:
  - `playwright["chromium"].LaunchAsync(new() { Headless = true })` — der Indexer `IPlaywright.Item(string)` ist in `Microsoft.Playwright` 1.65.2 vorhanden, und durch `new()` erscheint auch kein verbotener Typname
  - `browserType?.LaunchAsync(…)`
  - `GetBrowserType().LaunchAsync(…)`

  `JavaScriptPlaywrightImportPattern` (Zeile 29) übersieht `require('playwright-chromium')`, `require('puppeteer-core')`, `require('playwright/test')`, Template-Literale, einen Zeilenumbruch zwischen `from` und dem Paketnamen sowie `import 'playwright'`. `review.md` nennt einen Teil dieser Lücken bereits unter R2 und R3.

  Empfehlung: Die Regel umkehren: jedes `.LaunchAsync(` und `.LaunchPersistentContextAsync(` melden, dem nicht unmittelbar `ChromiumLauncher` vorausgeht. Im JavaScript-Muster `\s*` statt `[ \t]*` verwenden, Backticks zulassen, `import '…'` aufnehmen und die Paketnamen auf `playwright(-core|-chromium)?`, `@playwright/test` und `puppeteer(-core)?` samt Unterpfaden erweitern. Jede genannte Variante als `InlineData` ergänzen.

### ChromiumLaunchGuardTests.cs (ChromiumLaunchGuardTests)

- **3. Testqualität (mittel)** — `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` (Zeile 76) prüft die Übergabe der Argumente nur teilweise:
  - Für JavaScript wird nur die Konstante `ARGS` gelesen. Entfällt `args: ARGS` in `launchChromium`, bleibt der Test grün.
  - Für .NET wird die feste Anzahl 2 erwartet (Zeile 87). Eine dritte Startmethode ohne `Args` fällt nicht auf, eine dritte mit `Args` lässt den Test fehlschlagen.

  Außerdem fehlt Abdeckung für den Scanner: `FindIneffectiveSwitchUsages` hat keinen eigenen Test, daher bestünde die Prüfung zu R5 auch bei defekter Erkennung. Für JavaScript gibt es keinen Negativfall (Import von `./chromium-launcher`, Erwähnung im Kommentar). `playwright-core`, `@playwright/test` und `puppeteer` sind ungetestet. Die Empfängerregel für `LaunchPersistentContextAsync` ist nicht einzeln belegt, weil beide Beispiele zugleich `.Chromium` und `IBrowserType` oder einen Optionstyp enthalten.

  Empfehlung: In `ChromiumLauncher.cs` die Anzahl der Aufrufe `.Chromium.Launch…Async(` mit der Anzahl der Übergaben `Args = Args.ToList()` vergleichen. In `chromium-launcher.js` ebenso `chromium.launch…(` mit `args: ARGS`. Die fehlenden Positiv- und Negativfälle ergänzen und in der Theory die erwartete Beschreibung prüfen statt nur `NotBeEmpty()`.

### ChromiumJumpListTests.cs (ChromiumJumpListTests)

- **4. Randfall / Test kann den Fehler übersehen (hoch)** — `FileReferencesProfile` (Zeile 132) dekodiert die Datei ab Byte 0 als UTF-16 und sucht darin den Profilnamen. Beginnt der Text an einem ungeraden Byte-Offset, wird er nicht gefunden. Die Jumplist zählt dann nicht als eigene Datei: Der Test besteht, und die Datei bleibt liegen.

  Jumplists enthalten Shell-Links, in denen die Textposition von der Länge des Zielpfads abhängt. Nachgestellt mit vier selbst erzeugten `.lnk`-Dateien, deren Icon-Pfad den Profilnamen enthält: Bei Zielnamen mit 1 und 3 Zeichen lag der Text an geradem Offset, mit 2 und 4 Zeichen an ungeradem. Da `chrome.exe` standardmäßig unter `%LOCALAPPDATA%\ms-playwright` liegt, kann das Ergebnis von der Länge des Benutzernamens abhängen. Mit einer echten Jumplist wurde das nicht nachgestellt.

  Empfehlung: Die UTF-16LE-Bytefolge des Profilnamens unabhängig vom Offset suchen, zum Beispiel `bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes(profileName)) >= 0`, und zusätzlich die ASCII-Bytefolge. Die Suche mit einem Unit-Test für geraden und ungeraden Offset absichern.

- **5. Fehlerbehandlung (mittel)** — `CaptureCustomDestinations` (Zeile 102) liest alle Dateien eines Ordners, den auch andere Anwendungen jederzeit beschreiben. Eine zum Schreiben geöffnete oder zwischen Auflistung und `FileInfo.Length` gelöschte Datei löst eine `IOException` aus, und der Test scheitert ohne Bezug zum Launch-Standard. Derselbe Aufruf steht im `finally`-Block (Zeile 88). Wirft er dort, verdeckt er das eigentliche Testergebnis, und das Profilverzeichnis wird nicht gelöscht. Das widerspricht dem Grundsatz von `TempDirectoryCleanup`, dass Aufräumen nie wirft.

  Empfehlung: Dateien mit `FileShare.ReadWrite | FileShare.Delete` öffnen, verschwundene Dateien überspringen und gesperrte kurz erneut versuchen. Eine dauerhaft unlesbare neue oder geänderte Datei in der Prüfphase melden, damit kein falsches Grün entsteht. Im `finally`-Block Fehler abfangen und nach `Console.Error` schreiben; `DeleteBestEffort(userDataDir)` muss immer laufen.

- **6. Fehlerbehandlung (niedrig)** — `InitializeAsync` (Zeile 26) startet den Playwright-Treiber vor der Plattformprüfung, also auch unter Linux. Eine `PlaywrightException` aus `Playwright.CreateAsync()` lässt den Test fehlschlagen, während `PlaywrightBrowserFixture` denselben Fall als Überspringen behandelt.

  Empfehlung: `Playwright.CreateAsync()` nach `Assert.SkipUnless(OperatingSystem.IsWindows(), …)` in den vorhandenen `try`-Block der Testmethode ziehen. `IAsyncLifetime` und das Feld `_playwright` entfallen dann.

### PluginWorkspaceBrowserTests.cs (PluginWorkspaceBrowserTests)

- **7. Testqualität / Verstoß gegen eine neue Projektregel (mittel)** — `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` (Zeile 114) legt `Rezepte.E2E.Marker.{guid}` im gemeinsamen `publish/plugins` an. Genau das verbietet der in diesem Branch ergänzte Abschnitt „Test-Plugins und gemeinsame Ausgabeordner“ in `Docs/testing.md`; der Test steht dort auch nicht als Ausnahme.

  Der Test kopiert zudem das gesamte Publish-Verzeichnis ein zweites Mal und benötigt eine laufende Anwendung, obwohl nur `CopyApplicationDirectory` geprüft wird. Dass `.install-state.json` und die Ordner `logs`, `data-protection-keys`, `exports` und `updates` nicht kopiert werden, prüft er nicht. Dass die Anwendung tatsächlich aus der eigenen Kopie läuft, prüft er trotz seines Namens ebenfalls nicht.

  Empfehlung: Ein kleines künstliches Quellverzeichnis im Temp-Ordner aufbauen (ausgeliefertes Plugin, Test-Plugin, `.install-state.json`, Laufzeitordner, normaler Unterordner) und daran alle Kopierregeln prüfen. Zusätzlich zusichern, dass das Startverzeichnis der Fixture nicht das Publish-Verzeichnis ist.

### PluginWorkspaceAppFixture.cs / RezepteAppFixture.cs (PluginWorkspaceAppFixture, RezepteAppFixture)

- **8. Fehlerbehandlung (mittel)** — Die Kopie entsteht in `ResolveStartDirectory`, aufgerufen über `ResolveApplicationDllPath()` in `RezepteAppFixture.InitializeAsync` (Zeile 82). Das liegt vor dem `try`-Block (Zeile 91), dessen `catch` das Aufräumen über `DisposeAsync()` auslöst. Scheitert das Kopieren, etwa wegen einer gesperrten Datei oder vollem Datenträger, greift dieses Aufräumen nicht. Die Teilkopie (laut Plan bis rund 175 MB) bleibt dann möglicherweise im Temp-Ordner. Ob xUnit die Fixture in diesem Fall selbst freigibt, wurde nicht geprüft.

  Empfehlung: Die Auflösung des Startverzeichnisses in den `try`-Block von `InitializeAsync` verschieben.

- **9. Namenskonvention und hartcodierte Werte (niedrig)** — `ResolveStartDirectory` klingt nach einer reinen Abfrage, legt in der Ableitung aber ein Verzeichnis an und kopiert die Anwendung. Dadurch hat auch `ResolveApplicationDllPath` einen Seiteneffekt. Das Literal `"Rezepte.Web.dll"` steht jetzt viermal in `RezepteAppFixture` (Zeilen 452, 463, 479, 483).

  Empfehlung: Umbenennen, zum Beispiel in `PrepareApplicationDirectory`, und erst in `InitializeAsync` nach der Pfadauflösung aufrufen. So bleibt `ResolveApplicationDllPath` frei von Seiteneffekten, und Befund 8 lässt sich im selben Schritt beheben. Den Dateinamen in eine Konstante auslagern.

### chromium-launcher.js

- **10. Speculative Generality (niedrig)** — `launchChromium(options = {})` (Zeile 13) nimmt Optionen an, die kein Aufrufer übergibt. `args` und `headless` aus `options` werden ohne Hinweis überschrieben. Der Export `ARGS` (Zeile 17) wird nirgends importiert; der Guard-Test liest den Dateitext.

  Empfehlung: Den Parameter und den Export `ARGS` entfernen. Werden Optionen später gebraucht, zusätzliche `args` mit `[...ARGS, ...(options.args ?? [])]` zusammenführen.

### ChromiumLauncher.cs (ChromiumLauncher)

- **11. Speculative Generality (niedrig)** — `LaunchPersistentContextAsync` (Zeile 44) hat den Standardwert `fullChromium = false`. Der einzige Aufrufer übergibt `true`. Der Standardwert startet die Headless-Shell, die laut XML-Dokumentation keinen Jumplist-Code enthält. Ein künftiger Jumplist-Test, der den Parameter vergisst, könnte daher nie fehlschlagen.

  Empfehlung: Den Standardwert entfernen, damit Aufrufer sich ausdrücklich entscheiden. Der im Plan vorgesehene Parameter bleibt erhalten.

### PluginManagerTests.cs (PluginManagerTests)

- **12. Doppelter Code (niedrig)** — Die beiden umgestellten Tests (Zeilen 68 und 954) bauen dasselbe temporäre Anwendungsverzeichnis samt `try`/`finally`-Aufräumen jeweils selbst auf, obwohl `PluginWorkspace` diese Aufgabe für das Content-Root bereits übernimmt.

  Empfehlung: `PluginWorkspace` um eine Eigenschaft `ApplicationDirectory` erweitern, die in `Dispose()` mit gelöscht wird, und beide Tests darauf umstellen.

## Ohne Befund

- `PluginManager.cs`: Die Änderung ist auf den optionalen Parameter und seine Verwendung in `GetPluginRoots` begrenzt. Ohne Angabe gilt weiterhin `AppContext.BaseDirectory`. Die Registrierung in `ServiceCollectionExtensions.cs` Zeile 295 bleibt unverändert.
- Umstellung der Startstellen: Außerhalb der beiden Launcher wurde kein weiterer direkter Chromium-Start gefunden. Durchsucht wurden alle versionierten Dateien außer Markdown, `Docs/features` und den beiden Guard-Dateien, unter anderem nach `.Chromium`, `LaunchAsync`, `LaunchPersistentContextAsync`, `IBrowserType`, `chromium.launch`, `playwright[`, `msedge`, `chrome.exe` sowie Importen von `playwright` und `puppeteer`.
- Eine Datei `inventory/querschnitt.md` existiert nicht; der Abgleich entfällt.

## Geprüfte Dateien

Vollständig gelesen:

- `Rezepte.Tests.Browser/ChromiumJumpListTests.cs`
- `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs`
- `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs`
- `Rezepte.Tests.Browser/Infrastructure/PluginWorkspaceAppFixture.cs`
- `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`
- `Rezepte.Tests.Browser/PluginWorkspaceBrowserTests.cs`
- `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`
- `Rezepte.Tests/Services/Import/PluginManagerTests.cs`
- `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs`
- `Rezepte.Web/Services/Import/Plugins/PluginManager.cs`
- `scripts/screenshots/chromium-launcher.js`
- `scripts/screenshots/generate-screenshots.js`

Nur die geänderten Abschnitte gelesen:

- `Docs/help/os-interface-tests.md`
- `Docs/screenshot-generation.md`
- `Docs/testing.md`
