# Test-Ergebnisse

## Ergebnis

**Status:** Fehler vorhanden

Grund: Die reale Abnahme `generate-screenshots.js` (Pflicht, manuelle Abnahme laut plan.md) bricht ab (Exit 1). Die Browser-Suite und die Unit-Suite sind grün.

## Fehlgeschlagene Tests

### scripts/screenshots/generate-screenshots.js (reale Abnahme, kein xUnit-Test)

- **Schritt 6 „Calendar“ (`waitForFunction`, Zeile 181)** — `TimeoutError` nach 30 s: Die Bedingung „genau 5 Kalender-Events“ wurde nicht erfüllt. Die Ursache ist nicht geprüft; die Vermutung eines datumsabhängigen Seitenzustands ist unbestätigt.
- Die Schritte 1 bis 5 liefen durch; `cookbooks.png`, `home.png`, `recipes.png`, `register.png` wurden geschrieben. `calendar.png`, `shopping-list.png`, `recipe-detail.png` und `demo.gif` wurden nicht erzeugt.
- Die geschriebenen PNGs unterscheiden sich byte-weise von den eingecheckten Versionen. Eine visuelle Prüfung hat nicht stattgefunden, daher ist unklar, ob es sichtbare Abweichungen gibt.
- Nebenwirkung: Das Skript überschreibt die getrackten Dateien in `Docs/screenshots/`. Die Ausgabe wurde nach `C:\Users\Martin\AppData\Local\Temp\claude\s\046014552780\scratchpad\screenshot-run1-output\` gesichert, danach wurden die Dateien per `git checkout` wiederhergestellt (Arbeitsbaum wieder sauber).

## E2E-Abdeckung

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| Voller Chromium mit Launch-Standard erzeugt keine Jumplist | `ChromiumJumpListTests.LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` | Bestanden (3 von 3 Läufen) |
| Vollständige Browser-Suite mit Launch-Standard | `Rezepte.Tests.Browser`, 60 Tests | Bestanden (3 von 3 Läufen) |
| `generate-screenshots.js` läuft vollständig durch | Manuelle Abnahme, kein automatischer Test | Fehlgeschlagen (Exit 1, Schritt 6) |
| Plugin-Update über `.work`-Fallback (T2) | `PluginWorkspaceBrowserTests.CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` | Bestanden (3 von 3 Läufen) |
| T2-Regressionstest Verzeichnisisolation | `PluginWorkspaceBrowserTests.ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` | Bestanden (3 von 3 Läufen) |
| Health-Tests (T1) | `HealthEndpointTests`, `HealthEndpointPathBaseTests` | Bestanden (Unit-Lauf) |
| T1-Fix Plugin-Discovery | `PluginManagerTests` (inkl. `ShouldDiscoverExternalPluginFromApplicationBaseDirectory`, `ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot`) | Bestanden (Unit-Lauf) |
| Guard-Tests | `ChromiumLaunchGuardTests` (alle Tests inkl. Theories) | Bestanden (Unit-Lauf) |

## Reale End-to-End-Abnahme

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| Browser-Suite mit Chromium unter Windows (Akzeptanzszenario 1 und 8) | `dotnet test Rezepte.Tests.Browser` dreimal seriell, echte Chromium-Prozesse | Bestanden, 60/60 je Lauf |
| CustomDestinations-Vergleich (Akzeptanzszenario 1) | Snapshot (Name, Größe, Änderungszeit) vor und nach jedem Lauf | Keine Änderung, siehe unten |
| Screenshot-Skript (Akzeptanzszenario 2) | `node generate-screenshots.js` gegen `Rezepte.Web/bin/Release/net11.0/publish` | Fehlgeschlagen bei Schritt 6 (Kalender) |
| Sichtprüfung der Screenshots | Nicht durchgeführt (Skript brach ab; die vier erzeugten Bilder wurden nicht visuell geprüft) | Nicht durchgeführt |

Einschränkungen:

- Das Release-Publish unter `Rezepte.Web/bin/Release/net11.0/publish` wurde nicht neu erzeugt. Das Skript verwendet das vorhandene Build-Artefakt. Es ist unbestätigt, ob es dem aktuellen Quellstand entspricht.
- Die Unit-Suite und die Browser-Suite liefen auf dem Debug-Build der gesamten Solution (`dotnet build Rezepte.sln`, 0 Warnungen, 0 Fehler).
- Der Debug-Lauf `PWDEBUG=1` (Akzeptanzszenario 4), der Lauf ohne installiertes Chromium (Szenario 6) und der Lauf mit doppeltem Unit-Lauf (Szenario 7) wurden nicht ausgeführt.

### CustomDestinations-Vergleich

Ordner: `%AppData%\Microsoft\Windows\Recent\CustomDestinations` (vor dem Lauf 69 Einträge). Verglichen wurden Name, Größe und Änderungszeit mit `ls -l --time-style=full-iso`.

| Lauf | Ergebnis |
|------|----------|
| Browser-Suite, Lauf 1 | Keine Änderung |
| Browser-Suite, Lauf 2 | Keine Änderung |
| Browser-Suite, Lauf 3 | Keine Änderung |
| Screenshot-Skript | Keine Änderung |

Damit entstand während aller Läufe keine neue oder geänderte Jumplist-Datei. Diese Messung ist eine Momentaufnahme des Ordners vor und nach jedem Lauf. Eine Messung vor der Änderung (ohne Launch-Standard) fand in diesem Lauf nicht statt, daher ist der Wirksamkeitsnachweis des Schalters in dieser Messung nicht enthalten; er stammt aus `ChromiumJumpListTests` mit Positivkontrolle laut plan.md.

## Ausführungsnachweise

| Behauptung / Nachweis | Selbst ausgeführter Befehl oder geprüftes Artefakt | Ergebnis / Beleg |
|------------------------|----------------------------------------------------|------------------|
| Build | `dotnet build Rezepte.sln` | 0 Warnungen, 0 Fehler, Exit 0 |
| Unit-Suite | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --no-build --logger "console;verbosity=normal"` (Log: `scratchpad\unit-run1.log`) | Gesamt 1096, Bestanden 1094, Übersprungen 2, Fehlgeschlagen 0, Exit 0 |
| Unit-Suite mit Abdeckung | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --no-build --collect:"XPlat Code Coverage"` (Report: `scratchpad\coverage\97ad96c0-aee9-4c39-a029-53acf6e4299e\coverage.cobertura.xml`) | Gesamt 1096, Bestanden 1094, Übersprungen 2, Exit 0 |
| Browser-Suite, Lauf 1 bis 3 | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --no-build` (Logs: `scratchpad\browser-run1.log` bis `browser-run3.log`) | Je Lauf Gesamt 60, Bestanden 60, Exit 0 |
| Screenshot-Skript | `node generate-screenshots.js` (Log: `scratchpad\screenshot-run.log`) | Exit 1, `TimeoutError` in Schritt 6 |
| CustomDestinations | Snapshots in `scratchpad\cd-pre-run*.txt` und `cd-post-run*.txt` sowie `cd-pre-shot.txt` und `cd-post-shot.txt` | Keine Differenz in allen Läufen |

Übersprungene Unit-Tests (2, beide `Assert.SkipUnless(!OperatingSystem.IsWindows(), ...)` bzw. Windows-Permission-Tests in `PluginIntegrityVerifierTests`):

- `VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive`
- `VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable`

## Zusammenfassung

Die Zusammenfassung gilt für die drei Läufe der Browser-Suite und den Unit-Lauf.

| Projekt | Gesamt | Bestanden | Fehlgeschlagen | Übersprungen |
|---------|--------|-----------|----------------|--------------|
| Rezepte.Tests | 1096 | 1094 | 0 | 2 |
| Rezepte.Tests.Browser (je Lauf, 3 Läufe) | 60 | 60 | 0 | 0 |
| Screenshot-Skript (manuelle Abnahme) | — | — | 1 (Abbruch, Schritt 6) | — |

## Testabdeckung

**Abdeckung:** 74,94 % Zeilen (24476 von 32660), 47,03 % Verzweigungen (Methode: Coverlet/Cobertura, nur `Rezepte.Tests`). Die Browser-Suite wurde nicht mit Abdeckung gemessen.

Dateien mit 0 % Zeilenabdeckung (Auswahl, 76 Dateien insgesamt, siehe `scratchpad\coverage\97ad96c0-aee9-4c39-a029-53acf6e4299e\zero.txt`): überwiegend Razor-Seiten und -Komponenten unter `Rezepte.Web/Components`, außerdem `Rezepte.Import.Plugins.AIFoto/AIFotoImportHandler.cs`, `Rezepte.Import.Plugins.AIUrl/AIUrlImportHandler.cs` und Controller unter `Rezepte.Web/Controllers`.

## Fehlende Tests

Quelle: `Coverage-Daten`

- `Rezepte.Import.Plugins.AIFoto/AIFotoImportHandler.cs` — „0 % Abdeckung“
- `Rezepte.Import.Plugins.AIUrl/AIUrlImportHandler.cs` — „0 % Abdeckung“
- Weitere 74 Dateien mit 0 % sind in der Zählung der Coverage-Datei enthalten (vollständige Liste siehe `zero.txt`).
