# Übersetzte Anforderung: Serilog.Sinks.File 8.0.0 — Major-Update bewerten und migrieren (Issue #256)

## Fachliche Zusammenfassung

Die NuGet-Abhängigkeit `Serilog.Sinks.File` in `Rezepte.Web` soll von `7.0.0` auf `8.0.0` migriert werden — jedoch erst nach einer evidenzbasierten Bewertung der Breaking Changes und Verhaltensänderungen des Major-Updates. Das Update entstand als aufgeschobener Befund des turnusmäßigen Paket-Reviews aus Issue #251 und ist eine Wartungs-/Major-Migration, kein akuter Security-Fall. Ergibt die Analyse keine relevanten Kompatibilitätsprobleme, wird das Update umgesetzt und verifiziert; andernfalls wird der Hold dokumentiert und ein nächster Schritt empfohlen.

## Fachlicher Scope

- **Verarbeitungseinheit:** Eine Paketmigration der direkten Abhängigkeit `Serilog.Sinks.File` (`7.0.0` → `8.0.0`) in `Rezepte.Web`, einschließlich der zugehörigen Analyse- und Verifikationsnachweise. Genau ein Paket, genau eine Entscheidung (Migration oder Hold).
- **Auslösende Ereignisse:** Turnusmäßige NuGet-Paketprüfung (Issue #251), bei der `8.0.0` als verfügbares Major-Update festgestellt und gemäß Risikoregel des Turnus-Reviews in ein dediziertes Issue ausgelagert wurde.
- **Erwartete Wirkung:** Entweder: `Rezepte.Web` referenziert `Serilog.Sinks.File` `8.0.0`, Restore/Build/Tests sind erfolgreich, der Serilog-Paketgraph löst einheitlich ohne `7.0.0`-Verbleib auf, und `docs/dependencies.md` sowie das Logging-Verhalten (insbesondere `Fatal`-Flush) sind dokumentiert. Oder: ein evidenzbasierter Hold auf `7.0.0` mit dokumentierter Begründung und empfohlenem nächstem Schritt.
- **Umgang mit fehlenden Objekten:** Keine neuen fachlichen Objekte erforderlich. Der bestehende File-Sink in `Rezepte.Web/Extensions/LoggingExtensions.cs` (Methode `ConfigureSerilog`) ist die einzige Verwendungsstelle und wird wiederverwendet bzw. nur bei nachgewiesener Notwendigkeit angepasst.
- **Scope-Ausschlüsse:**
  - Keine Updates anderer Serilog-Pakete, sofern nicht zwingend für die kompatible Auflösung dieser Migration erforderlich.
  - Keine Neuausrichtung des Logging-Konzepts: keine geänderten Retention- oder Loglevel-Regeln, keine Format-Umstellungen, keine zusätzlichen Sinks.
  - Kein Central Package Management, keine Lockfiles, keine allgemeinen NuGet-Prozessänderungen.
  - Keine npm-Abhängigkeiten, keine GitHub-Actions-Versionen, keine SDK-/TargetFramework-Updates.
  - Keine „vorsorglichen" Code- oder Konfigurationsanpassungen ohne nachgewiesene Notwendigkeit.

## Betroffene Klassen und Komponenten

- `Rezepte.Web/Rezepte.Web.csproj` — `PackageReference` `Serilog.Sinks.File` `7.0.0` → `8.0.0` (bei positiver Entscheidung).
- `Rezepte.Web/Extensions/LoggingExtensions.cs` — `ConfigureSerilog`: einzige direkte Verwendung von `WriteTo.File(...)`; Anpassung nur falls durch die API-Analyse erforderlich.
- `docs/dependencies.md` — Aktualisierung der Abhängigkeitsdokumentation.
- Nachweis-/Analysedokumentation der Entscheidung (Migration oder Hold) mit Quellen, Datum und Befunden — gemäß projekteigenem Lifecycle-Prozess.
- Tests: bestehende deterministische Lane gemäß `docs/testing.md`; ggf. neuer Smoke-Test/Nachweis für Datei-Erzeugung, Rolling, Retention und `Fatal`-Flush des File-Sinks (falls upstream Verhaltensänderung bestätigt wird).

## Implementierungsansatz

1. **Baseline:** Auf `staging`-Stand im Feature-Branch arbeiten; `dotnet restore Rezepte.sln` ausführen und aktuellen Serilog-Paketgraph dokumentieren.
2. **Upstream-Analyse:** Release Notes, Changelog und Diff der Tags `Serilog.Sinks.File/v7.0.0` → `Serilog.Sinks.File/v8.0.0` im Repository `serilog/serilog` (Paketpfad `src/Serilog.Sinks.File`) auswerten. Bewertung insbesondere von: `Fatal`-Flush-Verhalten, periodischem Flushing (`ObjectDisposedException`-Race), Rollierung/Retention, Dateipfadauflösung, File-Locking/`shared`, öffentlichen API-Signaturen, Failure-Listener-/SelfLog-Verhalten sowie Lizenz (`Apache-2.0`), Release-Rechenz und Pflegezustand.
3. **Projektauswirkungen:** Abgleich der Verwendung in `ConfigureSerilog` gegen alle identifizierten Änderungen; Verifikation der NuGet-Auflösung des nächstniedrigeren kompatiblen Assets (voraussichtlich `net10.0`) unter `net11.0`; Prüfung der transitiven `Serilog.Sinks.File`-Abhängigkeit aus `Serilog.AspNetCore` `11.0.1` auf Konflikte/Downgrades; Mindestabhängigkeit `Serilog` `4.4.2` gegen den Ist-Stand prüfen.
4. **Migration (sofern freigegeben):** Versionserhöhung in `Rezepte.Web.csproj`, nur erforderliche Anpassungen, Dokumentationsaktualisierung.
5. **Verifikation:**
   - `dotnet restore Rezepte.sln` erfolgreich.
   - `dotnet build Rezepte.sln -c Release --no-restore -p:TreatWarningsAsErrors=true` — 0 Warnungen, 0 Fehler.
   - `dotnet list Rezepte.sln package --vulnerable --include-transitive` und `--deprecated --include-transitive` ausführen, Befunde dokumentieren.
   - Blockierende deterministische Test-Lane gemäß `docs/testing.md`; bei Laufzeitverhaltensänderungen zusätzlich Integrations-/Smoke-Tests.
   - Ggf. gezielter Smoke-Nachweis: Logdatei erzeugen, Rolling-/Retention-Parameter bestätigen, `Fatal`-Flush prüfen.
   - Finaler Paketgraph: `Serilog.Sinks.File` einheitlich `8.0.0`, keine unbeabsichtigte `7.0.0`-Auflösung, kompatibler Serilog-Core-Stand.
6. **Abschluss:** Pull Request gegen `staging` gemäß Repository-Workflow; Issue-Titel bleibt unverändert; Entscheidung mit Quellen und Datum dokumentiert.

## Konfiguration

Keine neue Konfiguration erforderlich. Bestehende File-Sink-Parameter in `ConfigureSerilog` (`RollingInterval.Day`, `retainedFileTimeLimit: 7 Tage`, `restrictedToMinimumLevel: Information`, `shared: false`, `buffered: false`, absoluter Pfad unter `AppContext.BaseDirectory/logs`) bleiben unverändert, sofern die Analyse keine Anpassung erzwingt.

## Offene Fragen

- **[offen]** Welcher konkrete API-/Vertragsbruch oder welche upstream Policy begründet die Major-Einstufung von `8.0.0`? Die Release Notes allein beantworten das nicht eindeutig.
- **[offen]** Ist die Nutzung des voraussichtlich aufgelösten `net10.0`-Assets unter `net11.0` ausreichend verifiziert, oder soll auf ein explizites `net11.0`-Asset gewartet werden?
- **[offen]** Reicht die automatisierte Testabdeckung für den File-Sink aus, oder ist ein dedizierter lokaler/CI-Smoke-Test für Datei-Erzeugung, Rolling, Retention und `Fatal`-Flush erforderlich?
- **[offen]** Muss die produktive bzw. staging-nahe Betriebsumgebung zusätzlich auf Dateisystemrechte, Speicherplatz und Log-Rotation geprüft werden, obwohl diese Aspekte nicht direkt vom Paketupdate geändert werden?
- **[offen]** Falls ein relevanter Breaking Change gefunden wird: Hold auf `7.0.0` mit dokumentierter Risikoakzeptanz oder Anpassung mit erhöhtem Testumfang?
