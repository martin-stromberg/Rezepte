# Bestandsaufnahme: Test-, CI- und Dokumentationskonventionen

## Projektdokumentation

| Datei | Relevanter Ist-Stand |
|-------|----------------------|
| `Docs/testing.md` | Zeilen 5–8 nennen `dotnet test` als Gesamteinstieg. Zeilen 11–23 beschreiben die Trennung in eine blockierende deterministische Lane (`Rezepte.Tests` mit `Category!=OsInterface`) und eine best-effort-Lane (`Rezepte.Tests.Browser` plus `Category=OsInterface`). Zeilen 25–33 beschreiben die Playwright-Voraussetzung für Browser-Tests. Zeilen 35–43 nennen den vollständigen transitiven Vulnerability-Scan vor Pull Requests mit Paketänderungen. |
| `Docs/dependencies.md` | Zeile 31 dokumentiert den aktuellen Serilog-Stand: `Serilog.AspNetCore` `11.0.1`, `Serilog.Sinks.Console` `6.1.2`, `Serilog.Sinks.File` bleibt auf `7.0.0`, weil das Major-Update `8.0.0` in ein Folge-Issue mit Breaking-Change-Analyse ausgelagert wurde. |
| `Docs/help/os-interface-tests.md` | Zeilen 34–48 definieren die Lane-Wirkung: blockierende deterministische Lane versus nicht-blockierende Browser-/OsInterface-Lane. Zeilen 49–78 definieren die Trait-Kategorien `OsInterface` und `Flaky`. |
| `Docs/Anforderungskatalog.md` | Zeile 18 enthält eine allgemeine Logging/Diagnostik-Anforderung für Development; keine spezifische File-Sink- oder Serilog-Versionsanforderung. |

## CI-Konventionen

### Pull Request gegen `staging`

Datei: `.github/workflows/pr-staging-ci.yml`

| Job/Schritt | Befehl/Verhalten | Zeilen |
|-------------|------------------|--------|
| `static-checks` Restore | `dotnet restore Rezepte.sln` | 82–83 |
| Format-Gate | `dotnet format Rezepte.sln --verify-no-changes --no-restore --severity error` | 85–90 |
| Security-Gate | Composite Action `.github/actions/security-scan` | 92–97 |
| Static analysis | `dotnet build Rezepte.sln --configuration Release --no-restore -p:TreatWarningsAsErrors=true` | 99–101 |
| Build application/plugins | `dotnet build Rezepte.Web/Rezepte.Web.csproj --configuration Release --no-restore` | 121–122 |
| Build tests | `dotnet build Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-restore` | 124–125 |
| blockierende Test-Lane | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --collect:"XPlat Code Coverage" ...` | 127–138 |
| Coverage-Gate | hartes Minimum 70 % Line Coverage | 146–161 |
| Browser-Job | `continue-on-error: true`; installiert Playwright, publiziert `Rezepte.Web`, führt Browser-Tests und danach `Category=OsInterface` aus | 207–270 |

### Staging-Pre-Release

Datei: `.github/workflows/staging-ci.yml`

Die gleiche Lane-Trennung und dieselben zentralen Build-/Test-Kommandos stehen in den Zeilen 77–127 und 192–270. Der Browser-Job ist ebenfalls `continue-on-error: true` und nicht Teil der `version`-Abhängigkeiten.

### Security-Scan-Action

Datei: `.github/actions/security-scan/action.yml`

- Führt `dotnet list <solution> package --vulnerable --include-transitive` aus (Zeile 33).
- Schlägt mit Exit 1 fehl, wenn die Ausgabe vulnerability-spezifische Textmarker enthält (Zeilen 35–38).
- Ein Deprecation-Scan ist dort nicht Teil des Gates.

## Für die Anforderung bereits ermittelte Verifikationskommandos

Die folgenden Kommandos sind in Anforderung, Projektdoku oder CI bereits verbindlich benannt und wurden für den Ist-Stand ausgeführt:

| Kommando | Ist-Ergebnis | Nachweis |
|----------|--------------|----------|
| `dotnet restore Rezepte.sln` | Exit 0 | [01-restore.txt](test-results/01-restore.txt) |
| `dotnet build Rezepte.sln -c Release --no-restore -p:TreatWarningsAsErrors=true` | Exit 0, 0 Warnungen, 0 Fehler | [03-build-release.txt](test-results/03-build-release.txt) |
| `dotnet list Rezepte.sln package --vulnerable --include-transitive` | Exit 0; für alle 11 Projekte keine anfälligen Pakete gemeldet | [07-vulnerable.txt](test-results/07-vulnerable.txt) |
| `dotnet list Rezepte.sln package --deprecated --include-transitive` | Exit 0; für alle 11 Projekte keine veralteten/deprecatierten Pakete gemeldet | [08-deprecated.txt](test-results/08-deprecated.txt) |
| `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" ...` | Exit 0; Details in [tests.md](tests.md) | [04-test-deterministic.txt](test-results/04-test-deterministic.txt) |
| `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category=OsInterface" ...` | Exit 0; Details in [tests.md](tests.md) | [05-test-osinterface.txt](test-results/05-test-osinterface.txt) |
| `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build ...` | Erstlauf Exit 1, sequenzieller Wiederholungslauf Exit 0; Details in [tests.md](tests.md) | [06-test-browser.txt](test-results/06-test-browser.txt), [06b-test-browser-rerun.txt](test-results/06b-test-browser-rerun.txt) |

## Feststellungen zur Ausführungsumgebung

- CI-Läufe verwenden `ubuntu-latest`; die Bestandsaufnahme lief lokal unter Windows x64.
- Die CI installiert Playwright-Chromium explizit. Lokal wurde dieser Installationsschritt nicht wiederholt; die Browser-Tests waren dennoch ausführbar, weil eine vorhandene Playwright-Installation verwendet werden konnte. Die genaue Browser-Binary-Version wurde nicht ermittelt.
- Das CI-Kommando der blockierenden Lane enthält Coverage-Collection und ein 70-%-Gate. In dieser Bestandsaufnahme wurde die Lane ohne `--collect` ausgeführt; daher liegt kein Coverage-Prozentwert für den Ist-Stand vor.
