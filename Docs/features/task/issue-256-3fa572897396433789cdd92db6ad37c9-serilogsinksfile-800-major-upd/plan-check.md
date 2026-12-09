# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

Die `requirement.md` enthält keinen expliziten Abschnitt „Akzeptanzkriterien"; die Prüfbasis bilden daher die fachlichen Muss-Anforderungen aus `Fachlicher Scope` und `Implementierungsansatz`.

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Migration `Serilog.Sinks.File` `7.0.0` → `8.0.0` in `Rezepte.Web` (genau ein Paket, genau eine Entscheidung) | Umsetzungsreihenfolge Schritt 4 (`Rezepte.Web.csproj`), Scope-Klärung, Konfigurationsänderungen | Schritt 5 (Restore/Asset-Verifikation), Schritt 6 (Release-Build) | Abgedeckt |
| Evidenzbasierte Bewertung der Breaking Changes vor der Migration (Release Notes, Diff, API-Signaturen, Lizenz, Pflegezustand) | Schritt 1 (binäre Public-API- und Major-Kontext-Restanalyse), Designentscheidung „API-Verifikation", Go/No-Go in Schritt 2 | Go/No-Go-Gate vor jeder Paketänderung; Hold-Pfad als Programmablauf und Akzeptanzszenario 5 | Abgedeckt |
| Alternativpfad: evidenzbasierter Hold auf `7.0.0` mit Begründung und empfohlenem nächstem Schritt | Programmablauf „Hold-Pfad", Schritt 2, Akzeptanzszenario 5 | Dokumentierter Hold-Nachweis in `Docs/dependencies.md` | Abgedeckt |
| `dotnet restore Rezepte.sln` erfolgreich; finaler Paketgraph ohne `7.0.0`-Verbleib, einheitliches `Serilog` `4.4.2`, Auflösung des `net10.0`-Assets unter `net11.0` | Schritt 5 inkl. Auswertung von `project.assets.json` und `dotnet list package --include-transitive` | Explizite Erwartungswerte in Schritt 5 (Asset `lib/net10.0/Serilog.Sinks.File.dll`, kein `7.0.0`) | Abgedeckt |
| Release-Build mit `TreatWarningsAsErrors=true`, 0 Warnungen/0 Fehler | Schritt 6 (inkl. `dotnet format --verify-no-changes`) | Build-Gate als Pflichtschritt | Abgedeckt |
| Vulnerability- und Deprecation-Scan inkl. transitiver Pakete, Befunde dokumentiert | Schritt 10 | Scan-Ausführung mit Dokumentationspflicht, neue Befunde vor PR zu klären | Abgedeckt |
| Blockierende deterministische Test-Lane gemäß `docs/testing.md` | Schritt 9 ( gefiltert `Category!=OsInterface`, Coverage-Gate nicht schwächen) | Ausführungsnachweis der Lane | Abgedeckt |
| Smoke-Nachweis Datei-Erzeugung, Rolling, Retention, `Fatal`-Flush | Schritte 3 und 7; neue Testklasse `FileSinkMigrationSmokeTests` mit produktionsnahen Parametern | `ProductionShape_ShouldCreateDailyRollingFile`, `ProductionShape_ShouldApplySevenDayRetention`, `BufferedFileSink_ShouldFlushPendingEventsOnFatal` | Abgedeckt |
| Aktualisierung von `docs/dependencies.md` und Dokumentation des Logging-Verhaltens (insbesondere `Fatal`-Flush) | Schritt 8; Designentscheidung „Persistente Dokumentation" (`Docs/help/logging.md` + Verlinkung in `Docs/help/index.md`) | `DependenciesDocumentation_ShouldDocumentSerilogFileSink8Decision` in `DeploymentDocumentationTests` | Abgedeckt |
| Keine vorsorglichen Code-/Konfigurationsanpassungen; `ConfigureSerilog` bleibt unverändert, sofern nichts erzwungen wird | Scope-Ausschluss 5 (bestätigt), „Änderungen an bestehenden Klassen", Designentscheidungen | Indirekt durch Build-/Smoke-Verifikation | Abgedeckt |
| Umgang mit fehlenden Objekten (Logverzeichnis-Erzeugung, keine improvisierten Codeänderungen bei fehlenden Assets) | Scope-Klärung Feld „Umgang mit fehlenden Objekten", Programmablauf „Anwendungsstart" | Akzeptanzszenario 1 nennt fehlendes Logverzeichnis als Ausgangszustand | Abgedeckt |
| Scope-Ausschlüsse (keine anderen Serilog-Updates, kein Logging-Konzept-Umbau, kein CPM/Lockfiles, keine npm/Actions/SDK-Updates) | Scope-Ausschlüsse 1–5, jeweils mit Begründung und Status `bestätigt` | Schritt 4 begrenzt die Paketänderung explizit auf das eine Paket | Abgedeckt |
| Einordnung aller offenen Issue-Fragen (Major-Grund, net10.0-Asset, Testabdeckung, Betriebsprüfung, Breaking-Change-Verhalten) | Abschnitt „Einordnung der offenen Issue-Fragen" mit je einer Behandlung und evidenzbasierter Einordnung | Verifikationsschritte 1, 5, 7; Betriebsvoraussetzungen in Akzeptanzszenario 6 und Logging-Doku | Abgedeckt |
| PR gegen `staging`, Entscheidung mit Quellen und Datum, Closing-Keyword für Issue #256 | Schritt 12 | Finale Nachweissicherung als Pflichtschritt | Abgedeckt |
| Transitive `Serilog.Sinks.File`-Deklaration aus `Serilog.AspNetCore` `11.0.1` auf Konflikte/Downgrades prüfen | Seiteneffekt „Transitive Untergrenze", Verifikation in Schritt 5 | Paketgraph-Auswertung Schritt 5 | Abgedeckt |

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Es existiert kein über UI oder Nutzeraktion erreichbarer Benutzerfluss; die Anforderung ist eine serverseitige Infrastruktur-Paketmigration ohne sichtbare Interaktion und ohne HTTP-Vertragsänderung | Keine neuen E2E-Tests; primärer Funktionsnachweis über Restore/Paketgraph, Build, direkte Dateisystem-Smoke-Tests und bestehende Anwendungsstart-Regression | Nicht erforderlich mit Begründung (Plan, Abschnitt „E2E-Tests": nachvollziehbar begründet, warum kein Benutzerfluss berührt ist) |
| Bestehende Browser-/OsInterface-Regression | Best-effort-Ausführung der vorhandenen Suites gemäß Projektkonvention (Schritt 11), inkl. Pflicht zur Untersuchung migrationsspezifischer Start-/Logging-Fehler | Abgedeckt |

## Hinweise

- Eine `inventory/querschnitt.md` existiert nicht; der Plan benennt dies explizit, eine Querschnittsliste ist daher nicht erforderlich.
- Die Scope-Klärung ist vollständig gefüllt (Verarbeitungseinheit, auslösende Ereignisse, erwartete Wirkung, Umgang mit fehlenden Objekten); alle Scope-Ausschlüsse tragen Begründung und Status.
- Der Abschnitt `Akzeptanzszenarien` enthält mit Szenario 1 einen vollständigen Happy Path vom Migrationsauslöser bis zur sichtbaren Wirkung inkl. Ausgangszustand (fehlendes Logverzeichnis) sowie Szenarien für Retention, `Fatal`-Flush, Sequenzdateien, Hold-Pfad und Betriebsvoraussetzungen. Wartesituationen/asynchrone Prozesse sind im Fließtext danach adressiert (endliche externe Prüfprozesse, kein fachlicher Wiederaufnahmezustand).
- Reihenfolge-Hinweis (keine Lücke): Die Smoke-Tests werden in Schritt 3 vor der Paketerhöhung in Schritt 4 angelegt; sie laufen damit zunächst gegen `7.0.0` und werden erst in Schritt 7 gegen `8.0.0` verifiziert. Das ist als baseline-then-verify-Reihenfolge konsistent, da die Tests konfigurations- und nicht versionsbezogen formuliert sind.
- Der einmalige, nicht reproduzierte Browser-Timeout aus der Bestandsaufnahme ist im Plan als dokumentierter Ausgangsbefund benannt und ausdrücklich kein Migrationsblocker — konsistent mit den Inventory-Nachweisen.
