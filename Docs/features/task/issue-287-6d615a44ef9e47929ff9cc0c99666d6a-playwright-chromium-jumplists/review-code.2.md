# Code-Review

## Ergebnis

**Status:** Befunde vorhanden

Geprüft wurde der Diff `956353d..9d3a28c` (Merge-Base mit `staging`), Iteration 2. 11 Befunde: 0 hoch, 4 mittel, 7 niedrig. Alle vier mittleren betreffen Tests, die grün bleiben können, obwohl der abgesicherte Fehler vorliegt. Im Produktivcode wurde kein Fehler gefunden.

Von den 12 Befunden aus `review-code.1.md` sind sieben behoben und fünf teilweise behoben (3, 5, 6, 7 und 9). Die drei hohen Befunde sind behoben.

Ausgeführt wurden die Tests der Klassen `ChromiumLaunchGuardTests`, `CustomDestinationsProfileMatcherTests`, `DemoDataSeederTests_Sequence` und `PluginManagerTests` (Release, `--no-build`): 90 bestanden, 0 fehlgeschlagen. Die Befunde 1 bis 4 und 6 wurden zusätzlich mit einem Prüfprogramm außerhalb des Repositories nachgestellt. Browsertests und Screenshot-Skript liefen für dieses Review nicht.

## Stand der Befunde aus Iteration 1

| Nr. | Thema | Stand |
|-----|-------|-------|
| 1 | Kommentarerkennung im Scanner | Behoben. Für alle 492 versionierten C#-Dateien stimmt das Ergebnis mit der Kommentarerkennung von Roslyn überein. Eine kleinere Lücke bei JavaScript: Befund 6 |
| 2 | Empfänger und Paketnamen im Scanner | Behoben. Alle genannten Varianten werden gemeldet, auch mit `new()` |
| 3 | Aussagekraft der Guard-Tests | Teilweise, siehe Befunde 2 und 3 |
| 4 | Suche des Profilnamens bei ungeradem Offset | Behoben |
| 5 | Dateizugriffe im Jumplist-Test | Teilweise, siehe Befund 1 |
| 6 | `Playwright.CreateAsync()` vor dem `try`-Block | Teilweise, siehe Befund 5 |
| 7 | Isolationstest schreibt in den Publish-Ordner | Teilweise, siehe Befund 7 |
| 8 | Aufräumen nach gescheiterter Kopie | Behoben. Die Auflösung liegt im `try`-Block, und das Zielverzeichnis ist vor dem Kopieren vermerkt |
| 9 | Name und Seiteneffekt des Erweiterungspunkts | Teilweise, siehe Befund 8 |
| 10 | Ungenutzte Optionen in `chromium-launcher.js` | Behoben |
| 11 | Standardwert von `fullChromium` | Behoben |
| 12 | Doppelter Verzeichnisaufbau in `PluginManagerTests` | Behoben |

## Befunde

### ChromiumJumpListTests.cs (ChromiumJumpListTests)

- **1. Fehlerbehandlung / Test kann den Fehler übersehen (mittel)** — Eine neue Jumplist, die der Test nicht lesen kann, führt zu einem grünen Ergebnis. Die Empfehlung aus Iteration 1, solche Dateien in der Prüfphase zu melden, wurde nicht umgesetzt.
  - `TryReadEntry` (Zeile 145) überspringt eine dauerhaft gesperrte Datei und schreibt nur nach `Console.Error`. Sie fehlt dann im Bestand „nachher“ und wird nie geprüft.
  - `FileReferencesProfile` (Zeile 172) liest mit `File.ReadAllBytes`, also ohne `FileShare.ReadWrite`. Hat ein anderer Prozess die Datei noch zum Schreiben offen, gelingt der erste Zugriff in `TryReadEntry`, der zweite löst eine `IOException` aus (nachgestellt). Der `catch` in Zeile 174 wertet das ohne Meldung als „gehört nicht zum Profil“.
  - `UnauthorizedAccessException` fängt die Testklasse nirgends ab. Tritt sie im `finally`-Block auf (Zeile 79), verdeckt sie das Testergebnis, und `DeleteBestEffort(userDataDir)` läuft nicht.

  Empfehlung: Den Inhalt in `TryReadEntry` einmal lesen und daraus Hash und Profilzuordnung bestimmen; `FileReferencesProfile` entfällt. Unlesbare Dateien als solche im Bestand führen und den Test fehlschlagen lassen, wenn eine davon neu ist. `UnauthorizedAccessException` wie `IOException` behandeln und `DeleteBestEffort(userDataDir)` in einen eigenen `finally`-Block legen.

- **5. Fehlerbehandlung (niedrig)** — `Playwright.CreateAsync()` steht in Zeile 36 weiterhin vor dem `try`-Block. Behoben ist nur der Teil zur Plattformprüfung. Eine `PlaywrightException` aus dem Treiberstart lässt den Test unter Windows fehlschlagen, während `PlaywrightBrowserFixture` denselben Fall als Überspringen behandelt. Die Commit-Nachricht `238a109` beschreibt den Aufruf als „inside the test method's own try block“; das trifft nicht zu.

  Empfehlung: Den Aufruf in den Block ziehen, dessen `catch (PlaywrightException)` zu `Assert.Skip` führt, und die Instanz im `finally` freigeben.

### ChromiumLaunchGuardTests.cs (ChromiumLaunchGuardTests)

- **2. Testqualität (mittel)** — Die vier neuen Beispiele für Indexer, `?.`, `!.` und Aufrufergebnis (Zeilen 146–149) belegen die Empfängerprüfung nicht. Jedes enthält einen verbotenen Optionstyp und wird deshalb auch ohne sie gemeldet. Allein auf der Empfängerprüfung beruht nur Zeile 145 (`browserType\n    .LaunchAsync(options)`); für `LaunchPersistentContextAsync` gibt es keinen solchen Fall. Der Scanner selbst arbeitet richtig: Mit `new()` werden alle vier Varianten gemeldet.

  Empfehlung: In den Zeilen 146–149 `new()` statt des Typnamens verwenden. Zusätzlich die erwartete Beschreibung als Theory-Parameter prüfen statt nur `NotBeEmpty()`, damit jedes Beispiel die gemeinte Regel belegt.

- **3. Randfall / unvollständige Erkennung (mittel)** — `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` (Zeile 86) erkennt eine dritte Startmethode ohne `Args` nur, wenn der Aufruf in einer Zeile steht. `DotNetLaunchCallPattern` (Zeile 43) erlaubt vor `.Launch` keinen Zeilenumbruch. Nachgestellt mit einer an `ChromiumLauncher.cs` angehängten Methode:
  - `p.Chromium.LaunchAsync(…)`: 3 Aufrufe, 2 Übergaben, der Test schlägt an
  - `p.Chromium\n    .LaunchAsync(…)`: 2 Aufrufe, 2 Übergaben, der Test bleibt grün
  - `var t = p.Chromium; return t.LaunchAsync(…)`: ebenfalls grün

  `JavaScriptLaunchCallPattern` (Zeile 47) hat dieselbe Einschränkung. Da beide Launcher vom Repository-Scan ausgenommen sind, fängt keine andere Prüfung diesen Fall ab. Gezählt wird außerdem im Rohtext, also auch in Kommentaren.

  Empfehlung: Jeden Aufruf `.LaunchAsync(` und `.LaunchPersistentContextAsync(` in der Datei unabhängig vom Empfänger zählen, mit `\s*` um den Punkt und nach Entfernen der Kommentare. Für JavaScript entsprechend `.launch(` und `.launchPersistentContext(`. Den Vergleich in eine Methode auslagern und mit den drei Beispielen testen.

### DemoDataSeederTests_Sequence.cs (DemoDataSeederTests_Sequence) / DemoDataSeeder.cs (DemoDataSeeder)

- **4. Testqualität / datumsabhängige Prüfung (mittel)** — `SeedForUserAsync_WithDemoDataSource_CreatesFiveCalendarEvents` (Zeile 55) verspricht die Prüfung „regardless of how close today is to month end“, verwendet aber `DateTime.Today`. An 305 von 365 Tagen des Jahres 2026 würden die Datumsprüfungen auch mit der alten Berechnung `AddDays(i + 1)` bestehen. Der letzte Tag des Monats (`daysLeftInMonth == 0`) wird nur an zwölf Tagen im Jahr geprüft. Außerdem ist die frühere Prüfung entfallen, dass die Termine mitten im Monat auf fünf aufeinanderfolgende Tage fallen: Lägen alle fünf auf heute, bliebe der Test grün.

  Empfehlung: Das Datum in `DemoDataSeeder` über `TimeProvider` beziehen; er ist in `ServiceCollectionExtensions.cs` (Zeile 283) registriert, und `FixedTimeProvider` liegt in `Rezepte.Tests/TestSupport`. Den Test als Theory mit festen Daten und exakt erwarteten Tagen schreiben: Monatsmitte, genau fünf Resttage, zwei Resttage, letzter Tag des Monats.

### ChromiumLaunchScanner.cs (ChromiumLaunchScanner)

- **6. Randfall / Fehlermeldung ohne Kontext (niedrig)** — Der JavaScript-Zweig kennt keine Regex-Literale. Ein `//` oder `/*` darin gilt als Kommentar. Nachgestellt:
  - `s.replace(/\/*$/, '')` löst die `InvalidOperationException` „Found an unterminated '/*' block comment.“ aus.
  - Nach `s.replace(/[/*]/g, '')` wird ein folgender `require('playwright')` nicht gemeldet, wenn später im Text ein `*/` steht.

  Im Repository ist derzeit nur `scripts/check-site.mjs` Zeile 200 betroffen; dort wird das Zeilenende ausgeblendet, ein Import geht nicht verloren. Die Ausnahme nennt weder Datei noch Zeile. Auch `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` ergänzt den Dateinamen nicht, die Ursache wäre also schwer zu finden.

  Empfehlung: Regex-Literale beim Scannen überspringen oder die Einschränkung im Kommentar nennen. In jedem Fall die Startzeile in die Meldung aufnehmen und im Guard-Test den Dateipfad ergänzen.

- **9. Struktur / doppelter Code (niedrig)** — `ConsumeCSharpQuotedString` (Zeilen 324–386) ist 63 Zeilen lang. Die Klammerzählung für Interpolationen (Zeilen 331–344) steht fast wortgleich in `ConsumeTemplateLiteral` (Zeilen 423–436).

  Empfehlung: Die Klammerzählung in eine Methode wie `SkipInterpolationHole(content, i)` auslagern und an beiden Stellen verwenden.

### PluginWorkspaceBrowserTests.cs (PluginWorkspaceBrowserTests)

- **7. Testqualität (niedrig)** — `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` (Zeile 116) schreibt nicht mehr in den gemeinsamen Ordner. Zwei Punkte bleiben:
  - Die Prüfung in Zeile 122 kann nicht fehlschlagen. `OwnApplicationDirectory` stammt immer aus `CreateTempSubdirectory` und ist daher nie gleich `SharedPublishDirectory`. Würde `RezepteAppFixture` den Rückgabewert von `PrepareApplicationDirectory` ignorieren und aus dem Publish-Ordner starten, bliebe sie grün.
  - Die Kopierregeln brauchen keine Anwendung, werden aber übersprungen, wenn `Rezepte.Web` nicht veröffentlicht ist. Der Test prüft zwei getrennte Fälle.

  Empfehlung: Den Test teilen. Im ersten Teil das tatsächliche Startverzeichnis prüfen, also `ApplicationDirectory` aus `RezepteAppFixture` statt `_ownApplicationDirectory`. Den Teil zu `CopyApplicationDirectory` in eine eigene Testklasse ohne Fixtures verschieben.

### RezepteAppFixture.cs (RezepteAppFixture)

- **8. Namenskonvention / verdeckter Seiteneffekt (niedrig)** — Umbenennung und Konstante aus Iteration 1 sind umgesetzt. `ResolveApplicationDllPath` (Zeilen 464 und 484) ruft `PrepareApplicationDirectory` aber weiterhin selbst auf. Eine Methode, die nach einer Abfrage klingt, kopiert damit in `PluginWorkspaceAppFixture` das gesamte Publish-Verzeichnis.

  Empfehlung: `ResolveApplicationDllPath` nur den Publish-Pfad liefern lassen und `PrepareApplicationDirectory` in `InitializeAsync` innerhalb des `try`-Blocks aufrufen.

### Docs/features.md, Docs/help/user-accounts.md

- **10. Konsistenz (niedrig)** — Beide Dateien beschreiben noch das alte Verhalten der Demo-Kalendereinträge und liegen außerhalb des Diffs. Betroffen sind `Docs/features.md` Zeile 10 („für die nächsten fünf Tage“) und `Docs/help/user-accounts.md` Zeilen 35, 36 und 42 („für die nächsten fünf Tage“, „für den nächsten Tag geplant“, `DateTime.Today.AddDays(1..5)`). Am Monatsende stimmt das nicht mehr: Einträge teilen sich dann Tage, am letzten Tag liegen alle fünf auf heute.

  Empfehlung: Die vier genannten Stellen um die Begrenzung auf den laufenden Monat ergänzen.

### generate-screenshots.js

- **11. Fehlerbehandlung (niedrig)** — Schritt 8 (Zeilen 198–209) überspringt das Bild der Rezeptdetailseite ohne Meldung, wenn kein Eintrag gefunden wird oder `absoluteHref` leer ist. Anders als Schritt 5 wartet er nicht auf die Trefferliste. Das Skript endet dann mit Exit 0 und „Screenshots saved“, während `recipe-detail.png` auf dem alten Stand bleibt. Die Korrektur der Adresse selbst ist richtig.

  Empfehlung: Vor dem Zugriff auf den ersten Eintrag warten, wie in Schritt 5, und bei fehlendem Eintrag oder leerer Adresse einen Fehler werfen.

## Ohne Befund

- `DemoDataSeeder.SeedCalendarAsync`: Die Berechnung ist richtig, auch bei genau fünf Resttagen und am letzten Tag des Monats. `Calendar.razor` zeigt mehrere Einträge am selben Tag ohne Begrenzung an, das Screenshot-Skript findet also weiterhin fünf.
- `CustomDestinationsProfileMatcher`: Die Bytesuche ist unabhängig vom Offset. Der zugehörige Test deckt gerade und ungerade Offsets ab und schlüge mit der alten Dekodierung ab Byte 0 fehl.
- `PluginWorkspaceAppFixture`, `PluginManager.cs`, `ChromiumLauncher.cs`, `PlaywrightBrowserFixture.cs` und `chromium-launcher.js`: keine Befunde.
- Zwei falsche oder zu weit gehende Aussagen in `Docs/testing.md` (geprüfter Chromium-Tag für Revision 1234, Nebenwirkungen) stehen bereits in `review.md` und sind hier nicht erneut gezählt.
- Eine Datei `inventory/querschnitt.md` existiert nicht; der Abgleich entfällt.

## Geprüfte Dateien

Vollständig gelesen:

- `Rezepte.Tests.Browser/ChromiumJumpListTests.cs`
- `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs`
- `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs`
- `Rezepte.Tests.Browser/Infrastructure/PluginWorkspaceAppFixture.cs`
- `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`
- `Rezepte.Tests.Browser/PluginWorkspaceBrowserTests.cs`
- `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj`
- `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`
- `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsProfileMatcher.cs`
- `Rezepte.Tests/TestHelpers/CustomDestinationsProfileMatcherTests.cs`
- `scripts/screenshots/chromium-launcher.js`
- `scripts/screenshots/generate-screenshots.js`

Nur die geänderten Abschnitte und ihr Umfeld gelesen:

- `Rezepte.Tests/Services/DemoDataSeederTests_Sequence.cs`
- `Rezepte.Tests/Services/Import/PluginManagerTests.cs`
- `Rezepte.Web/Services/DemoDataSeeder.cs`
- `Rezepte.Web/Services/Import/Plugins/PluginManager.cs`
- `Docs/help/os-interface-tests.md`
- `Docs/screenshot-generation.md`
- `Docs/testing.md`
