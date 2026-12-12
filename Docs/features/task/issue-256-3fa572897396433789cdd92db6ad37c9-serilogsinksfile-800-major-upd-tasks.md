# Tasks: `Serilog.Sinks.File` 8.0.0 — Major-Update bewerten und migrieren (Issue #256)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Analyse | Binäre öffentliche API der v7-`net9.0`- und v8-`net10.0`-Assembly in einem temporären Prüfwerkzeug oder temporärer Reflection-Probe vergleichen | Erledigt | Reflection-Vergleich (MetadataLoadContext): v7 net9.0 vs v8 net10.0 je 40 Member, keine Differenz — persistente Zusammenfassung in Docs/dependencies.md |
| 2 | Analyse | Commit-/PR-Kontext und Release-Hinweise zur Major-Einstufung ergänzend auswerten und mit Quelle/Datum festhalten | Erledigt | Major-Einstufung = Versionierungsentscheidung beim Monorepo-Umzug (serilog/serilog#2301, Commit 16ea441e), kein benannter Breaking Change — persistente Zusammenfassung in Docs/dependencies.md |
| 3 | Analyse | Go/No-Go-Entscheidung für Migration oder Hold anhand der Restverifikation dokumentieren | Erledigt | GO dokumentiert in Docs/dependencies.md (2026-12-09) |
| 4 | Tests | Testklasse `FileSinkMigrationSmokeTests` in `Rezepte.Tests/Extensions` anlegen | Erledigt | 3/3 Tests erfolgreich (gefilterter Lauf, 2026-12-09) |
| 5 | Tests | Private Hilfsmethode `CreateProductionShapedFileLogger` für produktionsnahe File-Sink-Testlogger in temporären Verzeichnissen hinzufügen | Erledigt | 3/3 Tests erfolgreich |
| 6 | Tests | Private Hilfsmethode `ReadAllLinesShared` für shared lesbare Flush-Assertions hinzufügen | Erledigt | 3/3 Tests erfolgreich |
| 7 | Tests | Private Hilfsmethode `CreateTempLogDirectory` inklusive `TempDirectoryCleanup`-Verwendung hinzufügen | Erledigt | 3/3 Tests erfolgreich |
| 8 | Tests | Test `ProductionShape_ShouldCreateDailyRollingFile` schreiben | Erledigt | ProductionShape_ShouldCreateDailyRollingFile erfolgreich |
| 9 | Tests | Test `ProductionShape_ShouldApplySevenDayRetention` schreiben | Erledigt | ProductionShape_ShouldApplySevenDayRetention erfolgreich |
| 10 | Tests | Test `BufferedFileSink_ShouldFlushPendingEventsOnFatal` schreiben | Erledigt | BufferedFileSink_ShouldFlushPendingEventsOnFatal erfolgreich |
| 11 | Tests | Testmethode `DependenciesDocumentation_ShouldDocumentSerilogFileSink8Decision` in `DeploymentDocumentationTests` hinzufügen | Erledigt | DependenciesDocumentation_ShouldDocumentSerilogFileSink8Decision erfolgreich |
| 12 | Paketmigration | `Serilog.Sinks.File` in `Rezepte.Web/Rezepte.Web.csproj` von `7.0.0` auf `8.0.0` erhöhen | Erledigt | csproj: Serilog.Sinks.File 8.0.0 |
| 13 | Verifikation | `dotnet restore Rezepte.sln` nach der Paketänderung ausführen | Erledigt | dotnet restore Rezepte.sln erfolgreich (2026-12-09) |
| 14 | Verifikation | `Rezepte.Web/obj/project.assets.json` auf `Serilog.Sinks.File/8.0.0`, Compile-Asset `lib/net10.0/Serilog.Sinks.File.dll`, `Serilog/4.4.2` und fehlende `7.0.0`-Restauflösung prüfen | Erledigt | project.assets.json: Serilog.Sinks.File/8.0.0, compile lib/net10.0/Serilog.Sinks.File.dll, Serilog/4.4.2, keine 7.0.0-Auflösung |
| 15 | Verifikation | `dotnet list Rezepte.Web/Rezepte.Web.csproj package --include-transitive` als finalen Paketgraph-Nachweis auswerten | Erledigt | dotnet list --include-transitive: File 8.0.0 direkt, Serilog 4.4.2 transitiv, keine 7.0.0 |
| 16 | Verifikation | `dotnet format Rezepte.sln --verify-no-changes --no-restore --severity error` ausführen | Erledigt | dotnet format --verify-no-changes --severity error Exit 0 |
| 17 | Verifikation | `dotnet build Rezepte.sln -c Release --no-restore -p:TreatWarningsAsErrors=true` ausführen | Erledigt | dotnet build -c Release TreatWarningsAsErrors=true: 0 Warnungen, 0 Fehler |
| 18 | Verifikation | Neue `FileSinkMigrationSmokeTests` gefiltert ausführen | Erledigt | Filter FullyQualifiedName~FileSinkMigrationSmokeTests: 3 erfolgreich, 0 fehlgeschlagen |
| 19 | Verifikation | Blockierende deterministische Lane mit `Category!=OsInterface` und projektüblicher Coverage-Collection ausführen | Erledigt | 899 erfolgreich, 0 fehlgeschlagen, 2 Windows-bedingt übersprungen (901 gesamt); Line Coverage 77,1 % (Gate 70 %) |
| 20 | Verifikation | `dotnet list Rezepte.sln package --vulnerable --include-transitive` ausführen und Ergebnis dokumentieren | Erledigt | Vulnerability-Scan ohne Befund in allen Projekten |
| 21 | Verifikation | `dotnet list Rezepte.sln package --deprecated --include-transitive` ausführen und Ergebnis dokumentieren | Erledigt | Deprecation-Scan ohne Befund in allen Projekten |
| 22 | Verifikation | Bestehende Browser-Suite und `Category=OsInterface`-Teilmenge sequenziell lokal oder über PR-CI als best-effort-Regression ausführen | Erledigt | Lokal sequenziell vor Iteration-2-Testcodefix erfolgreich: Browser 58/58, OsInterface 15/15; danach nur Testcode geändert, Begründung in `test-results.md` |
| 23 | Dokumentation | `Docs/dependencies.md` vom Hold auf `7.0.0` auf die dokumentierte `8.0.0`-Migrationsentscheidung aktualisieren | Erledigt | DependenciesDocumentation_ShouldDocumentSerilogFileSink8Decision |
| 24 | Dokumentation | `Docs/help/logging.md` mit Logort, täglicher Rollierung, Sieben-Tage-Retention, `shared: false`, Betriebsvoraussetzungen und v8-`Fatal`-Flush anlegen | Erledigt | DependenciesDocumentation_ShouldDocumentSerilogFileSink8Decision |
| 25 | Dokumentation | `Docs/help/index.md` um den Verweis auf `logging.md` ergänzen | Erledigt | DependenciesDocumentation_ShouldDocumentSerilogFileSink8Decision |
| 26 | Dokumentation | Entscheidungsquellen, Datum und finale Verifikationsnachweise im persistenten Dokumentationsstand zusammenführen | Erledigt | Entscheidungsquellen/Datum in Docs/dependencies.md und changes.log |
| 27 | Abschluss | PR gegen `staging` vorbereiten und die Issue-Verknüpfung mit Closing-Keyword für Issue #256 sicherstellen | Erledigt | PR #259 gegen `staging` erstellt; Implementierungs-Commit enthält `Closes #256` |
| 28 | Dokumentation | `Docs/RELEASE_NOTES.md` um den v8-`Fatal`-Flush-Hinweis ergänzen und bestehende Einträge des laufenden Release-Zyklus unverändert erhalten | Erledigt | Dokumentationsdiff geprüft; `DeploymentDocumentationTests` 4/4 erfolgreich |

Einordnung zu Aufgabe 27: Die PR-Vorbereitung ist kein implementierungs- oder dokumentationsseitiges Planelement, sondern ein SCM-/Orchestrator-Abschlussschritt nach dem lifecycle-internen Abschluss-Commit. Sie bleibt bis zu diesem nachgelagerten Schritt offen und wird im Plan-Review nicht als Implementierungslücke gewertet.
