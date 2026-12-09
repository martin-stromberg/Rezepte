# Bestandsaufnahme: Tests und Test-Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-09, ca. 05:54:47–06:05:45 +01:00
- Branch: `task/issue-256-3fa572897396433789cdd92db6ad37c9-serilogsinksfile-800-major-upd`
- Commit-ID: `6bce42274916e65678ff807c320329febf7d1569`
- Bezug zum Basisbranch: `staging` stand auf derselben Commit-ID; `git diff --stat staging...HEAD` war leer.
- Uncommittete Änderungen im getesteten Stand: keine Änderungen an getrackten Dateien. Vor Beginn waren `Docs/features/task/issue-256-3fa572897396433789cdd92db6ad37c9-serilogsinksfile-800-major-upd/requirement.md` und `todo.md` bereits untracked vorhanden. Während der Bestandsaufnahme wurden ausschließlich Inventory-Nachweise unter demselben Feature-Verzeichnis ergänzt; Build-/Test-Outputs unter `bin/`, `obj/` und `TestResults/` sind generierte Dateien.
- Testumgebung: Windows x64 (`OS Version 10.0.26300`), .NET SDK `11.0.101`, .NET Runtime/ASP.NET Core `11.0.1`.
- Projektlaufzeit: alle relevanten Projekte targeten `net11.0`.
- Test-Framework-Stand laut Projektdateien: `xunit.v3` `4.0.4`, `xunit.runner.visualstudio` `4.0.2`, `Microsoft.NET.Test.Sdk` `18.12.0`; Browser-Tests nutzen `Microsoft.Playwright` `1.65.2`.
- Playwright-Chromium wurde lokal nicht erneut installiert; eine vorhandene Installation war offensichtlich nutzbar, weil die Browser-Suite startete und im Wiederholungslauf vollständig ausgeführt wurde. Die genaue Browser-Binary-Version wurde nicht ermittelt.
- Ermittelte Testsuiten und Quellen der Testbefehle:
  - `Rezepte.Tests` — deterministische Lane mit `Category!=OsInterface` und OsInterface-Teilmenge (`Docs/testing.md`, `.github/workflows/pr-staging-ci.yml`)
  - `Rezepte.Tests.Browser` — vollständige Browser-Suite (`Docs/testing.md`, `.github/workflows/pr-staging-ci.yml`)

## Ausgeführte Basiskommandos

| Lauf | Befehl | Arbeitsverzeichnis | Exit-Code | Ergebnis | Nachweis |
|------|--------|--------------------|-----------|----------|----------|
| Restore | `dotnet restore Rezepte.sln` | Repository-Wurzel | 0 | alle 11 Projekte wiederhergestellt | [Log](test-results/01-restore.txt) |
| Paketgraph | `dotnet list Rezepte.Web/Rezepte.Web.csproj package --include-transitive` | Repository-Wurzel | 0 | Paketgraph ausgegeben | [Log](test-results/02-package-graph-web.txt), [Serilog-Assets](test-results/02a-serilog-assets.txt) |
| Release-Build | `dotnet build Rezepte.sln -c Release --no-restore -p:TreatWarningsAsErrors=true` | Repository-Wurzel | 0 | 0 Warnungen, 0 Fehler | [Log](test-results/03-build-release.txt) |
| Vulnerability-Scan | `dotnet list Rezepte.sln package --vulnerable --include-transitive` | Repository-Wurzel | 0 | keine anfälligen Pakete in allen 11 Projekten gemeldet | [Log](test-results/07-vulnerable.txt) |
| Deprecation-Scan | `dotnet list Rezepte.sln package --deprecated --include-transitive` | Repository-Wurzel | 0 | keine deprecatierten Pakete in allen 11 Projekten gemeldet | [Log](test-results/08-deprecated.txt) |

### Testläufe

Wichtiger Ausführungskontext: Die ersten drei Testläufe (deterministische Lane, OsInterface-Lane und Browser-Suite) wurden parallel auf derselben Windows-Maschine gestartet. In der CI laufen die Lanes zwar in parallelen Jobs, aber auf getrennten Runnern. Der erste Browserlauf ist daher kein vollständig CI-äquivalentes Einzelrunner-Profil. Der Browser-Wiederholungslauf wurde nach Abschluss der anderen Läufe sequenziell ausgeführt.

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| deterministische Lane, Erstlauf | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --logger "trx;LogFileName=inventory-deterministic.trx" --logger "console;verbosity=normal"` | Repository-Wurzel | 0 | 895 | 0 | 2 | [Log](test-results/04-test-deterministic.txt), [TRX](test-results/inventory-deterministic.trx) |
| OsInterface-Lane, Erstlauf | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category=OsInterface" --logger "trx;LogFileName=inventory-osinterface.trx" --logger "console;verbosity=normal"` | Repository-Wurzel | 0 | 15 | 0 | 0 | [Log](test-results/05-test-osinterface.txt), [TRX](test-results/inventory-osinterface.trx) |
| Browser-Suite, Erstlauf parallel zu den anderen Lanes | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build --logger "trx;LogFileName=inventory-browser.trx" --logger "console;verbosity=normal"` | Repository-Wurzel | 1 | 57 | 1 | 0 | [Log](test-results/06-test-browser.txt), [TRX](test-results/inventory-browser-first.trx) |
| Browser-Suite, Wiederholungslauf sequenziell | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build --logger "trx;LogFileName=inventory-browser-rerun.trx" --logger "console;verbosity=normal"` | Repository-Wurzel | 0 | 58 | 0 | 0 | [Log](test-results/06b-test-browser-rerun.txt), [TRX](test-results/inventory-browser-rerun.trx) |

### Nachgewiesene bestehende Testfehler

| Test-ID inkl. Testfall | Suite / Dateipfad | Fehlerbild / Fehlermeldung | Lauf und Nachweis |
|-----------------------|------------------|---------------------------|-------------------|
| `Rezepte.Tests.Browser.SecurityTxtBrowserTests.GetSecurityTxt_ReturnsOk_WithoutAuthentication_WhenEnabled` | `Rezepte.Tests.Browser/SecurityTxtBrowserTests.cs` | `System.TimeoutException : Timeout 10000ms exceeded.` beim Warten auf `Locator("#securitytxt-enabled")` | Browser-Erstlauf unter dem oben beschriebenen Parallelbedingungen: [TRX](test-results/inventory-browser-first.trx), [Log](test-results/06-test-browser.txt) |

Relevanter Stacktrace-Ausschnitt aus dem TRX:

```text
at Microsoft.Playwright.Core.Frame.WaitForSelectorAsync(String selector, FrameWaitForSelectorOptions options)
at Rezepte.Tests.Browser.Infrastructure.SecurityTxtPageObject.ClickSecurityTxtMenuItemAsync() ... SecurityTxtPageObject.cs:line 52
at Rezepte.Tests.Browser.SecurityTxtBrowserTests.GetSecurityTxt_ReturnsOk_WithoutAuthentication_WhenEnabled() ... SecurityTxtBrowserTests.cs:line 42
at Rezepte.Tests.Browser.SecurityTxtBrowserTests.GetSecurityTxt_ReturnsOk_WithoutAuthentication_WhenEnabled() ... SecurityTxtBrowserTests.cs:line 49
```

Derselbe Testfall wurde im sequenziellen Browser-Wiederholungslauf erneut ausgeführt und bestanden. Der Erstfehlschlag bleibt als eigenständiger Nachweis erhalten; die Ursache ist nicht ermittelt. Wegen der nicht CI-äquivalenten parallelen lokalen Ausführung ist nicht nachgewiesen, ob es sich um einen produktunabhängigen Ressourcen-/Timing-Effekt, einen Test-Flake oder ein produktives Problem handelt.

In der deterministischen Lane und in der OsInterface-Lane wurden keine fehlgeschlagenen Tests nachgewiesen.

### Übersprungene Tests

| Test-ID | Suite / Dateipfad | Grund im TRX | Lauf |
|---------|------------------|--------------|------|
| `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive` | `Rezepte.Tests` | `Unix file modes are not supported on Windows.` | deterministische Lane |
| `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable` | `Rezepte.Tests` | `Unix file modes are not supported on Windows.` | deterministische Lane |

## Testlücken und Ausführungsprobleme

- Es wurde kein Test gefunden, der `LoggingExtensions`, `ConfigureSerilog`, `Serilog.Sinks.File` oder `WriteTo.File` direkt referenziert. Die Suche in `Rezepte.Tests` nach diesen Bezeichnern ergab keine Treffer.
- Es liegt daher im Ist-Stand kein automatisierter projekteigener Test vor, der gezielt Datei-Erzeugung, tägliche Rollierung, Retention, `shared`-/Locking-Verhalten oder `Fatal`-Flush des File-Sinks prüft.
- Die Browser-Suite startet `Rezepte.Web` als realen Prozess. Dadurch wird die Anwendung mit ihrer produktiven Serilog-Konfiguration gestartet; aus den untersuchten Browser-Tests ergibt sich aber keine gezielte Assertion auf Inhalt oder Existenz der rollierenden Datei-Logs.
- Die blockierende CI-Lane nutzt zusätzlich `--collect:"XPlat Code Coverage"` und ein 70-%-Coverage-Gate. Diese Bestandsaufnahme nutzte das Filter-/TRX-Kommando ohne Coverage-Collector; ein Coverage-Prozentwert ist daher unbekannt.
- Der erste Browserlauf zeigte zusätzlich nicht werfende Cleanup-Diagnostiken zu gesperrten Dateien (`TempDirectoryCleanup: ... could not be deleted`). Diese Meldungen veränderten die gemeldeten Testergebnisse nicht, sind aber in den Logs sichtbar.
- Keine Testsuite war insgesamt nicht ausführbar. Alle drei identifizierten Suiten/Teilmengen wurden ausgeführt; eine Browser-Wiederholung war erfolgreich.

## Testklassen

### Keine bereichsspezifischen Testklassen gefunden

Für den File-Sink-Bereich (`LoggingExtensions.ConfigureSerilog`, `WriteTo.File`, `Serilog.Sinks.File`) existieren nach der durchgeführten Suche keine direkten Testklassen oder Testmethoden.

### Bereichsübergreifend relevante Suites

- `Rezepte.Tests` — 895 erfolgreiche und 2 plattformbedingt übersprungene Tests in der deterministischen Lane; 15 erfolgreiche OsInterface-Tests.
- `Rezepte.Tests.Browser` — 58 Tests insgesamt; Erstlauf 57 erfolgreich/1 fehlgeschlagen, sequenzieller Wiederholungslauf 58 erfolgreich.

## Hilfsmethoden

### `TestCategories`

Datei: `Rezepte.Tests/TestHelpers/TestCategories.cs`

- `Category` — zentrale xUnit-Trait-Bezeichnung (`Category`) für die Lane-Filter.
- `OsInterface` — Kennzeichnung umgebungssensitiver Tests.
- `Flaky` — Kennzeichnung dokumentierter umgebungsflaky Tests; laut Konvention nur zusammen mit `OsInterface`.

### `TempDirectoryCleanup`

Datei: `Rezepte.Tests/TestHelpers/TempDirectoryCleanup.cs`

- `DeleteBestEffort(string root, IEnumerable<Process>? processesToKill = null, bool normalizeAttributes = false)` — löscht temporäre Verzeichnisse best-effort mit optionalem vorherigem Prozess-Kill und Retry/Backoff, ohne Restfehler als Testfehler zu werfen.
- `DeleteFileBestEffort(string path)` — löscht einzelne temporäre Dateien best-effort unter demselben nie-werfenden Vertrag.

### `RezepteAppFixture`

Datei: `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`

- `InitializeAsync()` — startet die publizierte `Rezepte.Web`-Anwendung als eigenen Prozess gegen eine temporäre SQLite-Datenbank, wartet auf Erreichbarkeit und registriert standardmäßig einen Testbenutzer.
- `RestartWithEmptyDatabaseAsync()` — stoppt die Anwendung und startet sie mit neuer leerer Datenbank erneut.
- `DisposeAsync()` — stoppt den Anwendungsprozess und löscht die temporäre Datenbank best-effort.
- Die Fixture verwendet `StartupTimeoutSeconds = 120`, bis zu drei Startversuche und schreibt Prozessausgaben in Logdateien/Ringpuffer.
