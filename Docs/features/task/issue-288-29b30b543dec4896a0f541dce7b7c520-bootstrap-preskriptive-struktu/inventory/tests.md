## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): Stand-Erfassung (Commit, Status) 2026-12-28T09:16:01+01:00. Testlauf 1 war zu diesem Zeitpunkt bereits im Hintergrund gestartet (Log-Endezeit 09:16); die Erfassung liegt damit nicht strikt vor dem Lauf. Quellcode- und Git-Stand waren dabei unverändert (Build schreibt nur in ignorierte bin-/obj-Ordner). Testläufe 2 und 3: Log-Endezeiten 09:17 bzw. 09:19 (+01:00).
- Branch und Commit-ID: `task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu`, Commit `890af6b66d79bc8d3e0f9678e37807f0bc769842` (Commit-Datum 2026-12-28T08:57:44+01:00).
- Uncommittete Änderungen im getesteten Stand: `git status --porcelain` liefert nur `?? Docs/features/task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu/` (Anforderungs- und Inventurartefakte dieses Issues). Keine Änderung an Produktiv- oder Testcode. Ignorierte Artefakte aus dem Build bzw. Testlauf: `Rezepte.Web/plugins/` (siehe unten), `issue.md`, `.claude/` (untracked, nicht ignoriert). Die Testläufe erzeugen bin-/obj-Ausgaben (ignoriert).
- Testumgebung und Runtime-/SDK-Versionen: Windows 11 Pro 10.0.26300; .NET SDK `11.0.101` (`global.json`: `rollForward: latestFeature`, Ziel `net11.0`); Shell Git Bash für `dotnet`; Konfiguration Debug (Standard, kein `-c` angegeben).
- Ermittelte Testsuiten und Quellen der Testbefehle:
  - `Docs/testing.md` (Abschnitt „Test-Lanes“): blockierend `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category!=OsInterface"`; umgebungssensitiv `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category=OsInterface"`; Browser `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --no-build` (nach Build und Playwright-Chromium-Installation laut `Docs/testing.md`).
  - `Docs/help/os-interface-tests.md` bestätigt die Lane-Struktur (blockierend `Rezepte.Tests` ohne OsInterface; best-effort `Rezepte.Tests.Browser` und OsInterface-Teilmenge).
  - `.github/workflows/pr-staging-ci.yml` enthält die beiden Filter `--filter "Category!=OsInterface"` (Zeile 138) und `--filter "Category=OsInterface"` (Zeile 270) und bestätigt damit die Lane-Zuordnung aus `Docs/help/os-interface-tests.md`. Die übrigen Workflows wurden nicht gelesen.
  - Testprojekte mit Tests: `Rezepte.Tests` (153 Dateien), `Rezepte.Tests.Browser` (48 Dateien). Projekte `Rezepte.Tests.PluginFixture`, `Rezepte.Tests.PhotoImportPlugin`, `Rezepte.Updater.TestHost` und alle `Rezepte.Import.*`-Projekte enthalten keine `[Fact]`/`[Theory]`-Methoden (geprüft per `grep`).
  - Nicht ausgeführt: `dotnet list Rezepte.sln package --vulnerable --include-transitive`, Build aller Solution-Projekte (nur über Testprojekt-Abhängigkeiten gebaut), Coverage-Gate (70 %) aus `Docs/help/os-interface-tests.md`. Die Kategorien-Filter wurden exakt wie dokumentiert angewendet.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| 1 (blockierend) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category!=OsInterface"` | Repository-Wurzel | 0 | 1173 | 0 | 2 | [run1-blocking-lane.log](test-results/run1-blocking-lane.log) |
| 2 (OsInterface) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category=OsInterface" --logger "trx;LogFileName=run2-oSinterface-lane.trx"` | Repository-Wurzel | 0 | 25 | 0 | 0 | [run2-osinterface-lane.log](test-results/run2-osinterface-lane.log) |
| 3 (Browser) | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --logger "trx;LogFileName=run3-browser-lane.trx"` | Repository-Wurzel | 0 | 60 | 0 | 0 | [run3-browser-lane.log](test-results/run3-browser-lane.log) |

Summe Rezepte.Tests aus Lauf 1 und 2: 1198 erfolgreich, 2 übersprungen, gesamt 1200 (abgeleitet aus den Filtern; kein Einzellauf ohne Filter).

Hinweise zu den Nachweisen:
- `run1-blocking-lane.log` und alle `*.log`-Dateien sind durch `.gitignore` Zeile 92 (`*.log`) von Git ausgeschlossen; sie liegen auf Platte. Die ursprünglich erzeugten `.trx`-Dateien (`run2-oSinterface-lane.trx`, `run3-browser-lane.trx`) enthielten den Rechnernamen und lokale Benutzerkontoangaben und sind nicht ignoriert; sie wurden deshalb nachträglich gelöscht und nicht eingecheckt (Anwenderentscheidung 2026-12-28). Die `.log`-Dateien tragen den vollständigen Nachweis.
- Logs enthalten keine Zugangsdaten; sie wurden nicht nachbearbeitet.
- Ein Lauf-Log ist ein Konsolen-Log von `dotnet test` (keine Stacktraces, da keine Fehler auftraten).

### Nachgewiesene bestehende Testfehler

Keine. In allen drei Läufen gab es 0 fehlgeschlagene Tests.

### Testlücken und Ausführungsprobleme

- Übersprungene Tests (Lauf 1, 2 Stück, beide `[Fact]` mit `Assert.SkipUnless(!OperatingSystem.IsWindows(), "Unix file modes are not supported on Windows.")`):
  - `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable` (`Rezepte.Tests/Services/Import/PluginIntegrityVerifierTests.cs:631`)
  - `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive` (ab Zeile ~640 derselben Datei)
  - Umfang: beide Tests prüfen Unix-Dateimodi und werden auf Windows bewusst übersprungen; auf Linux-CI nicht übersprungen (nicht ausgeführt hier).
- Build-/Setup-Fehler: keine.
- Nicht ausgeführt: der Build mit `-c Release` und der Playwright-Install-Schritt aus `Docs/testing.md`. Lauf 3 (Browser) war erfolgreich (60/60); die Ursache, warum Chromium bereits vorhanden war, wurde nicht geprüft.
- Keine Coverage-Messung durchgeführt.
- Die Lane `OsInterface` lief unter Windows, die CI-Lane unter `ubuntu-latest` (laut `Docs/help/os-interface-tests.md`); Ergebnis gilt nur für Windows.

### Nebenwirkungen der Testläufe

- `Rezepte.Web/plugins/` (ignoriert durch `.gitignore:418`) enthält nach dem Lauf `.install-state.json` und mehrere `.install-state.json.*.tmp`-Dateien (Zeitstempel 09:16). Dieser Ordner entstand durch den Testlauf.
- `.claude/.locks/` existiert (untracked, Zeitstempel 09:18). Ob der Testlauf diesen Ordner erzeugt hat, wurde nicht geprüft.

## Testklassen

Keine Änderung und keine Analyse der Testklassen-Inhalte in diesem Dokument; die Testdateien sind in [verzeichnislayout.md](verzeichnislayout.md) und [artefakt-ablageorte.md](artefakt-ablageorte.md) zugeordnet.

## Hilfsmethoden

Test-Hilfsklassen liegen in `Rezepte.Tests/TestHelpers/` (16 Dateien, u. a. `RepositoryPaths.cs`, `TempDirectoryCleanup.cs`, `RecordingLogger.cs`, `GoogleCredentialsEnvironmentCollection.cs`, `IntegrityTestHelpers.cs`) und `Rezepte.Tests/TestSupport/` (3 Dateien: `FixedTimeProvider.cs`, `SqliteFileWebApplicationFactory.cs`, `PathBaseSqliteFileWebApplicationFactory.cs`). Browser-Infrastruktur: `Rezepte.Tests.Browser/Infrastructure/` (29 Dateien).
