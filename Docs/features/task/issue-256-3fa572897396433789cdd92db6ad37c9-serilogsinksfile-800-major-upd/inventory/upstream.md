# Bestandsaufnahme: Upstream-Fakten zu `Serilog.Sinks.File` 7.0.0 und 8.0.0

## Quellen und gesicherte Nachweise

| Quelle | Verwendeter Nachweis |
|--------|----------------------|
| [GitHub-Release `serilog/serilog`, Tag `Serilog.Sinks.File/v8.0.0`](https://github.com/serilog/serilog/releases/tag/Serilog.Sinks.File/v8.0.0) | öffentliche Release-Seite; Eckdaten zusätzlich in [repository-state.txt](upstream-evidence/repository-state.txt) |
| [GitHub-Release `serilog/serilog-sinks-file`, Tag `v7.0.0`](https://github.com/serilog/serilog-sinks-file/releases/tag/v7.0.0) | öffentliche Release-Seite; Tag-Zuordnung in [repository-state.txt](upstream-evidence/repository-state.txt) |
| Git-Diff `Serilog.Sinks.File/v7.0.0...Serilog.Sinks.File/v8.0.0` im Repository `serilog/serilog` | [diff-summary.txt](upstream-evidence/diff-summary.txt), [relevant-code.diff](upstream-evidence/relevant-code.diff), [public-extension-xml-doc.diff](upstream-evidence/public-extension-xml-doc.diff) |
| NuGet-Flatcontainer `.nupkg` für 7.0.0/8.0.0 | [nupkg-facts.txt](upstream-evidence/nupkg-facts.txt) |
| NuGet-Registrationsmetadaten | [nuget-registration-facts.txt](upstream-evidence/nuget-registration-facts.txt) |
| XML-Dokumentationsmember der Assets `net9.0` (v7) und `net10.0` (v8) | [xml-api-member-comparison.txt](upstream-evidence/xml-api-member-comparison.txt) |
| v8-README aus dem Tag | [README-v8.md](upstream-evidence/README-v8.md) |

## Release-, Lizenz- und Pflegezustands-Fakten

| Fakt | `7.0.0` | `8.0.0` |
|------|---------|---------|
| NuGet-Veröffentlichungszeitpunkt | 2025-04-28T00:39:12.867+00:00 | 2026-12-04T06:31:58.567+00:00 |
| NuGet-Status | listed, keine Deprecation im Registrationsmetadatum | listed, keine Deprecation im Registrationsmetadatum |
| Lizenz | `Apache-2.0` | `Apache-2.0` |
| Release-Commit/Tag | `53280f51d74deaa3e1bcde686a1653737832422d` | `4591c03ab076027498ce064ed89b549e9979f0a6` |
| Repository-Kontext | ursprünglich `serilog/serilog-sinks-file`; dieses Repository ist seit 2026-12-04 archiviert/read-only | in `serilog/serilog` unter `src/Serilog.Sinks.File` importiert |
| Projekt-URL im Paket | `https://github.com/serilog/serilog-sinks-file` | `https://github.com/serilog/serilog/tree/main/src/Serilog.Sinks.File` |

Zum Aktivitätsstand des untersuchten Clones: `origin/main` von `serilog/serilog` stand auf einem Commit vom 2026-12-08; im Verzeichnis `src/Serilog.Sinks.File` gab es seit dem v8.0.0-Tag keine weiteren Commits. Das ist eine Momentaufnahme vom 2026-12-09 und keine dauerhafte Pflegezustandsprognose. Nachweis: [repository-state.txt](upstream-evidence/repository-state.txt).

## Inhalt des v8.0.0-Releases laut Release Notes

Die Release Notes zu `Serilog.Sinks.File` `8.0.0` nennen:

- `serilog/serilog-sinks-file#368` — `ObjectDisposedException`-Race beim periodischen Flushing stummschalten
- `serilog/serilog-sinks-file#366` — Funktionsweise von `retainedFileTimeLimit` dokumentieren
- `serilog/serilog-sinks-file#364` — XML-Dokumentation des `path`-Parameters aktualisieren
- `serilog/serilog-sinks-file#356` — Sink bei `Fatal`-Events immer flushen
- `serilog/serilog-sinks-file#357` — Build und Tests auf `ubuntu-latest`
- `serilog/serilog#2301` — neues Build-/Publishing-Setup nach dem Repository-Umzug

Die v7.0.0-Release-Notes im früheren Repository nennen den Force-Reopen-Fix nach 30 Minuten (`#337`) und die Unterstützung von `ILoggingFailureListener` (`#342`).

## Diff-Umfang v7.0.0 → v8.0.0

Der auf `src/Serilog.Sinks.File` und `test/Serilog.Sinks.File.Tests` begrenzte Git-Diff umfasst 9 Dateien mit 427 Einfügungen und 35 Löschungen. Die geänderten/ neuen Dateien sind in [diff-summary.txt](upstream-evidence/diff-summary.txt) aufgeführt.

Wesentliche nachweisbare inhaltliche Änderungen:

| Bereich | Faktischer Unterschied |
|---------|------------------------|
| `FileSink` | Bei `logEvent.Level == LogEventLevel.Fatal` wird `FlushToDisk()` aufgerufen; andernfalls wird wie bisher bei nicht gepuffertem Betrieb `_output.Flush()` ausgeführt. `FlushToDisk()` führt zusätzlich `_underlyingStream.Flush(true)` aus. Nachweis: [relevant-code.diff](upstream-evidence/relevant-code.diff) |
| `PeriodicFlushToDiskSink` | `ObjectDisposedException` wird gesondert abgefangen und ohne Failure-Listener-Meldung ignoriert; andere Ausnahmen werden weiterhin als temporärer Logging-Fehler gemeldet. Die Methode wurde von privat auf `internal` geändert. |
| Target Frameworks | `net10.0` wurde zu den Package-Assets hinzugefügt; die bisherigen TFMs blieben erhalten. |
| Serilog-Mindestabhängigkeit | Paketmetadaten: `Serilog` `>= 4.2.0` in v7, `>= 4.4.2` in v8. |
| Repository/Build | Umzug in das `serilog/serilog`-Monorepository und neues Build-/Publishing-Setup; im Projekt selbst ist `Serilog` nun eine `ProjectReference`. |
| Dokumentation | Neues paketiertes README; XML-Dokumentation zu relativem `path` und zum `buffered`-Parameter präzisiert. |

## Öffentliche API-Oberfläche

Zwei unabhängige Feststellungen liegen vor:

1. Im Diff von `FileLoggerConfigurationExtensions.cs` sind die Änderungen an den öffentlichen `File(...)`-Erweiterungen XML-Dokumentationsänderungen; im gesicherten Diff wurden keine Signaturzeilen verändert. Nachweis: [public-extension-xml-doc.diff](upstream-evidence/public-extension-xml-doc.diff).
2. Die XML-Dokumentationsmember des v7-`net9.0`-Assets und des v8-`net10.0`-Assets umfassen jeweils 41 eindeutige Member; die Mengen sind identisch (`only in 7: []`, `only in 8: []`). Nachweis: [xml-api-member-comparison.txt](upstream-evidence/xml-api-member-comparison.txt).

Damit ist die gleiche dokumentierte API-Membermenge nachgewiesen. Eine vollständige binäre API-/ABI-Kompatibilitätsanalyse mit einem dedizierten ApiCompat-Werkzeug wurde in dieser Bestandsaufnahme nicht durchgeführt.

## Verhaltens- und Dokumentationsfakten im Bezug zur bestehenden Projektkonfiguration

Reine Gegenüberstellung, ohne Migrationsentscheidung:

| Thema | Upstream-Fakt | Bezug zum Ist-Stand in `ConfigureSerilog` |
|-------|---------------|--------------------------------------------|
| `Fatal`-Flush | v8 flusht `Fatal` immer mit `FlushToDisk()`; README v8 dokumentiert dies ausdrücklich auch für `buffered: true`. | Das Projekt setzt `buffered: false`; im bisherigen Codepfad werden Ereignisse bereits per `_output.Flush()` geschrieben, aber das neue v8-Verhalten nutzt bei `Fatal` zusätzlich den Underlying-Stream-Flush. |
| periodisches Flushing | v8 ignoriert `ObjectDisposedException` beim periodischen Flush-Race. | Das Projekt übergibt kein `flushToDiskInterval`; in der Aufrufstelle ist kein periodisches Flushing konfiguriert. |
| Dateipfad | v8-XDOC empfiehlt absolute Pfade und beschreibt, dass relative Pfade zur Laufzeit unter dem Current Working Directory aufgelöst werden. | Das Projekt bildet den Pfad aus `AppContext.BaseDirectory` plus `logs/app-.log`; es wird kein literal relatives Logverzeichnis übergeben. |
| Rolling/Retention | README v8: `retainedFileTimeLimit` gilt für zeitbasiert gerollte Dateien und wird ohne zeitbasiertes Rolling ignoriert; bei gleichzeitig gesetztem Count- und Time-Limit gelten beide Grenzen gemeinsam. | Das Projekt nutzt `RollingInterval.Day`, `retainedFileTimeLimit: 7 Tage` und setzt `retainedFileCountLimit` explizit auf `null`. |
| File-Sharing/Locking | README v8: Standardmäßig darf nur ein Prozess gleichzeitig in eine Logdatei schreiben; `shared: true` aktiviert Multi-Prozess-Sharing. | Das Projekt setzt `shared: false` explizit. |
| Failure Listener | v7 hatte bereits `ILoggingFailureListener`-Unterstützung eingeführt; v8 ändert nachweisbar das Failure-Verhalten beim periodischen `ObjectDisposedException`-Race. | Das Projekt konfiguriert keinen eigenen Failure Listener und kein `SelfLog`. |

## Nicht eindeutig ermittelter Fakt

In den ausgewerteten Release Notes, Paketmetadaten und dem gesicherten Diff wurde keine ausdrückliche upstream formulierte Begründung gefunden, warum die Version als Major `8.0.0` statt als Minor/Patch veröffentlicht wurde. Die Release Notes listen Verhaltens- und Infrastrukturänderungen, benennen aber keine einzelne breaking-change-Policiesaussage als Grund der Major-Einstufung.
