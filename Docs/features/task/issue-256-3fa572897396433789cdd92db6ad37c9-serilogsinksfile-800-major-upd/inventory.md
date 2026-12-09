# Bestandsaufnahme: `Serilog.Sinks.File` 8.0.0 — Major-Update bewerten und migrieren (Issue #256)

Analysiert wurden die bestehende Serilog-Verwendung in `Rezepte.Web`, der aktuelle NuGet-Paketgraph, projektseitige Test-/CI-Konventionen sowie öffentlich und paketbasiert nachprüfbare Fakten zu `Serilog.Sinks.File` `7.0.0` und `8.0.0`. Grundlage ist die übersetzte Anforderung in `requirement.md`; es wurde keine Implementierung durchgeführt.

## Zusammenfassung

- `Rezepte.Web` targetet `net11.0` und referenziert aktuell direkt `Serilog.AspNetCore` `11.0.1`, `Serilog.Sinks.Console` `6.1.2` und `Serilog.Sinks.File` `7.0.0`.
- Die einzige direkte `WriteTo.File(...)`-Verwendung liegt in `Rezepte.Web/Extensions/LoggingExtensions.cs` innerhalb von `ConfigureSerilog`; die Methode konfiguriert tägliche Rollierung, 7-tägige zeitbasierte Retention, `retainedFileCountLimit: null`, `restrictedToMinimumLevel: Information`, `shared: false` und `buffered: false`.
- Im Ist-Paketgraph deklariert `Serilog.AspNetCore` `11.0.1` transitiv `Serilog.Sinks.File` `7.0.0`; dieselbe Version ist direkt gepinnt. `Serilog` ist bereits einheitlich `4.4.2`. Das v7-File-Sink-Asset wird unter `net11.0` als `lib/net9.0` aufgelöst.
- Eine isolierte net11.0-Restore-Probe mit `Serilog.Sinks.File` `8.0.0` ergab Auflösung des `lib/net10.0`-Assets, `Serilog` `4.4.2` und keinen verbleibenden `7.0.0`-Graph-Eintrag. Diese Probe wurde außerhalb der Produktivprojekte durchgeführt.
- Beide Paketversionen sind `Apache-2.0`. v7 wurde am 2025-04-28 veröffentlicht und stammt aus dem inzwischen archivierten Einzelrepository; v8 wurde am 2026-12-04 nach dem Umzug in `serilog/serilog` veröffentlicht. v8 ergänzt ein `net10.0`-Asset und hebt die Serilog-Mindestabhängigkeit von `4.2.0` auf `4.4.2`.
- Die dokumentierten XML-API-Member des v7-`net9.0`-Assets und des v8-`net10.0`-Assets sind mengengleich (je 41 Member, keine Differenz). Der Diff der öffentlichen `File(...)`-Erweiterungen enthält nachweisbar XML-Dokumentationsänderungen, aber keine Signaturänderungen. Eine dedizierte Binär-API-/ABI-Analyse wurde nicht durchgeführt.
- Inhaltlich nachweisbare v8-Verhaltensänderungen sind das sofortige `FlushToDisk()` bei `Fatal`-Events und das stille Abfangen von `ObjectDisposedException` im periodischen Flush-Race. Die upstream Release Notes nennen außerdem Dokumentations- und Build-/Repository-Umzüge.
- In den ausgewerteten upstream Quellen wurde keine ausdrückliche Begründung gefunden, welche konkrete Breaking-Change- oder Policy-Entscheidung die Major-Einstufung `8.0.0` veranlasst hat.
- Im Projekt gibt es keine direkten Tests für `ConfigureSerilog`, Datei-Erzeugung, Rolling, Retention, File-Locking oder `Fatal`-Flush.
- Relevante Dokumentation ist vorhanden in `Docs/dependencies.md` (aktueller Hold-Stand) und `Docs/testing.md` bzw. `Docs/help/os-interface-tests.md` (Test-Lanes und CI-Konventionen).

Test-Ausgangszustand: Restore, Release-Build mit `TreatWarningsAsErrors=true`, Vulnerability-Scan und Deprecation-Scan waren erfolgreich bzw. befundfrei. Die deterministische Lane endete mit 895 erfolgreichen, 0 fehlgeschlagenen und 2 Windows-bedingt übersprungenen Tests; die OsInterface-Lane mit 15/15 erfolgreich. Die Browser-Suite zeigte im parallel zu den anderen lokalen Lanes ausgeführten Erstlauf 57 erfolgreiche und 1 fehlgeschlagenen Test; derselbe fehlgeschlagene Test war in einem anschließenden sequenziellen Wiederholungslauf zusammen mit allen 58 Browser-Tests erfolgreich. Der Erstfehlschlag ist dokumentiert, seine Ursache ist nicht ermittelt. Details und maschinenlesbare TRX-Nachweise stehen in [inventory/tests.md](inventory/tests.md).

## Details

- [Logging-Logik und konkrete Serilog-Verwendung](inventory/logic.md)
- [Paketgraph und NuGet-Auflösung](inventory/package-graph.md)
- [Upstream-Fakten zu Release, Lizenz, TFMs und Diff](inventory/upstream.md)
- [Test-, CI- und Dokumentationskonventionen](inventory/ci-verification.md)
- [Tests und Test-Ausgangszustand](inventory/tests.md)

Es wurden keine projekteigenen Datenmodelle, Enums oder Interfaces gefunden, die unmittelbar von dieser Paketmigration betroffen sind; entsprechende Detaildateien entfallen. Eine projektweite Konventionsänderung im Sinne der Querschnittsanalyse liegt nicht vor, da die Anforderung eine einzelne Paketabhängigkeit und eine einzelne zentrale Sink-Konfiguration betrifft.
