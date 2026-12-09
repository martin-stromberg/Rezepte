# Tasks: `Serilog.Sinks.File` 8.0.0 — Major-Update bewerten und migrieren (Issue #256)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Analyse | Binäre öffentliche API der v7-`net9.0`- und v8-`net10.0`-Assembly in einem temporären Prüfwerkzeug oder temporärer Reflection-Probe vergleichen | Offen | — |
| 2 | Analyse | Commit-/PR-Kontext und Release-Hinweise zur Major-Einstufung ergänzend auswerten und mit Quelle/Datum festhalten | Offen | — |
| 3 | Analyse | Go/No-Go-Entscheidung für Migration oder Hold anhand der Restverifikation dokumentieren | Offen | — |
| 4 | Tests | Testklasse `FileSinkMigrationSmokeTests` in `Rezepte.Tests/Extensions` anlegen | Offen | — |
| 5 | Tests | Private Hilfsmethode `CreateProductionShapedFileLogger` für produktionsnahe File-Sink-Testlogger in temporären Verzeichnissen hinzufügen | Offen | — |
| 6 | Tests | Private Hilfsmethode `ReadAllLinesShared` für shared lesbare Flush-Assertions hinzufügen | Offen | — |
| 7 | Tests | Private Hilfsmethode `CreateTempLogDirectory` inklusive `TempDirectoryCleanup`-Verwendung hinzufügen | Offen | — |
| 8 | Tests | Test `ProductionShape_ShouldCreateDailyRollingFile` schreiben | Offen | — |
| 9 | Tests | Test `ProductionShape_ShouldApplySevenDayRetention` schreiben | Offen | — |
| 10 | Tests | Test `BufferedFileSink_ShouldFlushPendingEventsOnFatal` schreiben | Offen | — |
| 11 | Tests | Testmethode `DependenciesDocumentation_ShouldDocumentSerilogFileSink8Decision` in `DeploymentDocumentationTests` hinzufügen | Offen | — |
| 12 | Paketmigration | `Serilog.Sinks.File` in `Rezepte.Web/Rezepte.Web.csproj` von `7.0.0` auf `8.0.0` erhöhen | Offen | — |
| 13 | Verifikation | `dotnet restore Rezepte.sln` nach der Paketänderung ausführen | Offen | — |
| 14 | Verifikation | `Rezepte.Web/obj/project.assets.json` auf `Serilog.Sinks.File/8.0.0`, Compile-Asset `lib/net10.0/Serilog.Sinks.File.dll`, `Serilog/4.4.2` und fehlende `7.0.0`-Restauflösung prüfen | Offen | — |
| 15 | Verifikation | `dotnet list Rezepte.Web/Rezepte.Web.csproj package --include-transitive` als finalen Paketgraph-Nachweis auswerten | Offen | — |
| 16 | Verifikation | `dotnet format Rezepte.sln --verify-no-changes --no-restore --severity error` ausführen | Offen | — |
| 17 | Verifikation | `dotnet build Rezepte.sln -c Release --no-restore -p:TreatWarningsAsErrors=true` ausführen | Offen | — |
| 18 | Verifikation | Neue `FileSinkMigrationSmokeTests` gefiltert ausführen | Offen | — |
| 19 | Verifikation | Blockierende deterministische Lane mit `Category!=OsInterface` und projektüblicher Coverage-Collection ausführen | Offen | — |
| 20 | Verifikation | `dotnet list Rezepte.sln package --vulnerable --include-transitive` ausführen und Ergebnis dokumentieren | Offen | — |
| 21 | Verifikation | `dotnet list Rezepte.sln package --deprecated --include-transitive` ausführen und Ergebnis dokumentieren | Offen | — |
| 22 | Verifikation | Bestehende Browser-Suite und `Category=OsInterface`-Teilmenge sequenziell lokal oder über PR-CI als best-effort-Regression ausführen | Offen | — |
| 23 | Dokumentation | `Docs/dependencies.md` vom Hold auf `7.0.0` auf die dokumentierte `8.0.0`-Migrationsentscheidung aktualisieren | Offen | — |
| 24 | Dokumentation | `Docs/help/logging.md` mit Logort, täglicher Rollierung, Sieben-Tage-Retention, `shared: false`, Betriebsvoraussetzungen und v8-`Fatal`-Flush anlegen | Offen | — |
| 25 | Dokumentation | `Docs/help/index.md` um den Verweis auf `logging.md` ergänzen | Offen | — |
| 26 | Dokumentation | Entscheidungsquellen, Datum und finale Verifikationsnachweise im persistenten Dokumentationsstand zusammenführen | Offen | — |
| 27 | Abschluss | PR gegen `staging` vorbereiten und die Issue-Verknüpfung mit Closing-Keyword für Issue #256 sicherstellen | Offen | — |
