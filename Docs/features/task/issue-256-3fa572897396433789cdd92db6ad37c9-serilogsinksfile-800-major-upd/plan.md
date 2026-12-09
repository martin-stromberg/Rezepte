# Umsetzungsplan: `Serilog.Sinks.File` 8.0.0 — Major-Update bewerten und migrieren (Issue #256)

## Übersicht

Die direkte NuGet-Abhängigkeit `Serilog.Sinks.File` in `Rezepte.Web` wird evidenzbasiert von `7.0.0` auf `8.0.0` migriert, sofern die abschließende API-/Auflösungs-/Laufzeitverifikation die bereits ermittelte positive Befundlage bestätigt. Betroffen sind primär `Rezepte.Web/Rezepte.Web.csproj`, die Abhängigkeits- und Logging-Dokumentation sowie neue, gezielte Smoke-Tests für Datei-Erzeugung, tägliche Rollierung, zeitbasierte Retention und `Fatal`-Flush. Die produktive Sink-Konfiguration in `Rezepte.Web/Extensions/LoggingExtensions.cs` bleibt nach aktueller Evidenz unverändert; eine Anpassung ist nur zulässig, wenn die noch durchzuführende Verifikation eine tatsächliche Notwendigkeit nachweist.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw. konkretisiert aus dem Abschnitt `Fachlicher Scope` der `requirement.md`:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Genau eine Paketmigration der direkten Abhängigkeit `Serilog.Sinks.File` `7.0.0` → `8.0.0` in `Rezepte.Web`, einschließlich Entscheidungs-, Verifikations- und Dokumentationsnachweisen. |
| Auslösende Ereignisse | Turnusmäßige NuGet-Paketprüfung aus Issue #251 mit festgestelltem Major-Update `8.0.0` und Risikoregel, Major-Updates gesondert zu bewerten. |
| Erwartete Wirkung | Bevorzugt: `Rezepte.Web` referenziert `Serilog.Sinks.File` `8.0.0`; Restore/Build/Tests sind erfolgreich; der Paketgraph enthält keine tatsächlich aufgelöste `7.0.0` mehr; `Docs/dependencies.md` und das Logging-Verhalten sind dokumentiert. Falls die Verifikation einen relevanten Bruch nachweist: evidenzbasierter Hold auf `7.0.0` mit Begründung und nächstem Schritt. |
| Umgang mit fehlenden Objekten | Das Logverzeichnis unter `AppContext.BaseDirectory/logs` wird wie bisher von `ConfigureSerilog` erzeugt. Der bestehende File-Sink wird wiederverwendet. Fehlende oder inkompatible Paketassets führen nicht zu improvisierten Codeänderungen, sondern zum dokumentierten Hold bzw. zur Korrektur der Paketentscheidung. Fehlende Live-Zustände der Betriebsumgebung werden nicht erzeugt; die Migration prüft die betroffenen Dateisystemmechanismen in isolierten Testverzeichnissen. |

### Einordnung der offenen Issue-Fragen

Die im Issue genannten Fragen werden als Untersuchungs- und Verifikationsaufgaben innerhalb dieses Tasks behandelt. Nach aktueller Befundlage erfordert keine davon vorab eine Anwenderentscheidung.

| Issue-Frage | Behandlung im Task | Vorläufige evidenzbasierte Einordnung |
|-------------|--------------------|----------------------------------------|
| Grund der Major-Einstufung | Analyse von Release Notes, Commit-/PR-Kontext und öffentlicher API vor der Migration; Ergebnis wird in der Entscheidungsdokumentation festgehalten. | In den bereits gesicherten Quellen ist keine explizite Breaking-Change-Begründung enthalten. Die Major-Einstufung wird daher nicht als bloßes Freigabekriterium interpretiert; entscheidend ist die konkrete API-/Verhaltensbewertung. |
| `net10.0`-Asset unter `net11.0` | Verifikation durch echten Solution-Restore, `project.assets.json`, Build und Laufzeit-/Smoke-Tests. | Die isolierte Probe zeigt bereits eine erfolgreiche Auflösung des nächstniedrigeren kompatiblen `net10.0`-Assets. Auf ein `net11.0`-Asset wird nicht gewartet, solange diese Verifikation erfolgreich ist. |
| Ausreichende Testabdeckung | Die bestehende Lücke wird durch neue Smoke-Tests in `Rezepte.Tests` geschlossen; danach entscheidet das Testergebnis über die Migration. | Aktuell existiert keine direkte File-Sink-Abdeckung; sie ist für diese Major-Migration erforderlich. |
| Dateisystemrechte, Speicherplatz und Log-Rotation in Betrieb/staging-nah | Prüfung der unveränderten betrieblichen Annahmen anhand der vorhandenen Konfiguration und isolierter Dateisystemtests; zusätzlich wird dokumentiert, dass Schreibrechte und ausreichender Speicher weiterhin Betriebsvoraussetzungen sind. | Das Paketupdate ändert Pfad, Retention-Ziel und `shared`-Konfiguration nicht. Eine Live-Prüfung fremder Betriebsumgebungen ist deshalb kein migrationsblockierender neuer Scope; sie bleibt reguläre Betriebsverantwortung. |
| Verhalten bei relevantem Breaking Change | Vor der endgültigen Migration festgelegtes Stop-Kriterium: Bei nachgewiesenem relevantem Bruch wird nicht improvisiert angepasst, sondern der Hold auf `7.0.0` dokumentiert und ein Folgeschritt empfohlen. | Nach aktueller Evidenz liegt kein relevanter Bruch vor. Sollte die Restverifikation wider Erwarten einen finden, ist der Hold bereits vom Anforderungsscope gedeckt. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Updates anderer Serilog-Pakete, sofern sie nicht zwingend für die kompatible Auflösung dieser einen Migration erforderlich sind. | Die Anforderung begrenzt die Wartung auf genau ein Paket und genau eine Entscheidung. | bestätigt (verbindliche Issue-Beschreibung, 2026-12-09) |
| 2 | Keine Neuausrichtung des Logging-Konzepts: keine geänderten Retention- oder Loglevel-Regeln, keine Format-Umstellungen, keine zusätzlichen Sinks. | Das Update soll keine fachliche Logging-Änderung einführen. | bestätigt (verbindliche Issue-Beschreibung, 2026-12-09) |
| 3 | Kein Central Package Management, keine Lockfiles und keine allgemeinen NuGet-Prozessänderungen. | Diese Prozessänderungen sind unabhängige Architektur-/Workflow-Entscheidungen. | bestätigt (verbindliche Issue-Beschreibung, 2026-12-09) |
| 4 | Keine npm-Abhängigkeiten, keine GitHub-Actions-Versionen und keine SDK-/TargetFramework-Updates. | Nicht Teil der Paketmigration und nicht zur Kompensierung eines Paketproblems erforderlich. | bestätigt (verbindliche Issue-Beschreibung, 2026-12-09) |
| 5 | Keine vorsorglichen Produktivcode- oder Konfigurationsanpassungen ohne nachgewiesene Notwendigkeit. | `ConfigureSerilog` kompiliert nach aktueller API-Evidenz unverändert; spekulative Refactorings würden den Wartungsumfang ohne Nutzen erhöhen. | bestätigt (verbindliche Issue-Beschreibung, 2026-12-09) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Migrationsentscheidung | Migration auf `8.0.0` nach einem expliziten Go/No-Go-Verifikationsschritt. | Die dokumentierte API-Membermenge ist gleich, die `File(...)`-Signaturen sind im Diff unverändert, die Lizenz bleibt `Apache-2.0`, `Serilog` ist bereits `4.4.2`, und die isolierte net11.0-Probe löst `8.0.0` als `net10.0`-Asset ohne verbleibende `7.0.0` auf. Bei widersprechender Restverifikation gilt der dokumentierte Hold-Pfad. |
| API-Verifikation | Ergänzende binäre Public-API-Gegenüberstellung der v7-`net9.0`- und v8-`net10.0`-Assembly mit einem temporären, nicht ins Repository übernommenen Prüfwerkzeug oder einer temporären Reflection-Probe außerhalb des Repositories. | Die XML-Membermenge ist bereits gleich, aber noch keine dedizierte binäre API-/ABI-Prüfung erfolgt. Für diese Prüfung wird keine neue Projekt- oder Tool-Abhängigkeit im Repository benötigt. |
| Testansatz | Gezielte direkte File-Sink-Smoke-Tests in `Rezepte.Tests` mit temporären Verzeichnissen; keine Änderung an `ConfigureSerilog` und keine Browser-E2E-Neuentwicklung. | Es gibt keinen UI-Benutzerfluss. Direkte Tests können die relevanten Sink-Verhalten isoliert und deterministisch prüfen, ohne den statischen `Log.Logger` der Anwendung oder das fest verdrahtete Produktiv-Logverzeichnis zu gefährden. |
| Abbildung der Produktivkonfiguration in Tests | Die Smoke-Tests spiegeln die relevanten Parameter aus `ConfigureSerilog` (`RollingInterval.Day`, `retainedFileCountLimit: null`, `retainedFileTimeLimit: 7 Tage`, `restrictedToMinimumLevel: Information`, `shared: false`, `buffered: false`) in temporären Pfaden. | Dadurch wird das paketseitige Verhalten unter der produktiven Konfigurationsform geprüft, ohne produktiven Code allein für Testbarkeit umzubauen. |
| `Fatal`-Flush-Nachweis | Zusätzlich zum produktionsnahen nicht gepufferten Pfad wird ein gepuffertes Testszenario nach dem upstream Regressionstestmodell geprüft. | Das neue v8-Verhalten ist bei `buffered: true` beobachtbar: ein `Fatal`-Event flusht vorherige gepufferte Ereignisse sofort bis auf den Underlying Stream. |
| Persistente Dokumentation | Ergebnis und betriebsrelevante Verhaltensnotizen werden in `Docs/dependencies.md` sowie einer kurzen Logging-Dokumentation unter `Docs/help/logging.md` festgehalten; `Docs/help/index.md` verlinkt sie. | Die temporären Feature-Nachweise werden im Lifecycle später aufgeräumt. Die dauerhafte Entscheidung und die Betriebshinweise müssen im Bestand dokumentiert bleiben. |

## Programmabläufe

### Migrations- und Go/No-Go-Ablauf

1. Die Restverifikation gleicht die binäre öffentliche API der v7- und v8-Assets sowie den upstream Commit-/PR-Kontext ab.
2. Bei unverändert positivem Befund wird in `Rezepte.Web/Rezepte.Web.csproj` nur `Serilog.Sinks.File` auf `8.0.0` angehoben.
3. `dotnet restore Rezepte.sln` läuft erneut gegen die echte Solution.
4. `Rezepte.Web/obj/project.assets.json` wird ausgewertet: `Serilog.Sinks.File` muss `8.0.0` sein, das Compile-Asset muss `lib/net10.0/Serilog.Sinks.File.dll` sein, `Serilog` muss einheitlich `4.4.2` bleiben und keine tatsächlich aufgelöste `Serilog.Sinks.File/7.0.0`-Library darf verbleiben.
5. Bei Abweichung, Restore-/Build-Bruch oder nachgewiesener Verhaltensinkompatibilität wird die Migration nicht fortgesetzt; die Änderung wird verworfen oder zurückgenommen und stattdessen der Hold dokumentiert.

Beteiligte Klassen/Komponenten: `Rezepte.Web.csproj`, NuGet Restore, `project.assets.json`, Entscheidungs-/Abhängigkeitsdokumentation.

### Anwendungsstart mit File-Sink nach der Migration

1. `Program` ruft vor `builder.Build()` `builder.ConfigureSerilog()` auf.
2. `ConfigureSerilog` bildet `logDir` aus `AppContext.BaseDirectory` und `logs` und erzeugt fehlende Verzeichnisse über `Directory.CreateDirectory(logDir)`.
3. `LoggerConfiguration` konfiguriert Console- und File-Sink; die bestehende `WriteTo.File(...)`-Parameterliste bleibt unverändert.
4. `builder.Host.UseSerilog(Log.Logger, dispose: true)` registriert den Logger in der Hostintegration.
5. Normale Laufereignisse werden bei `buffered: false` weiterhin je Ereignis in die Datei geschrieben; `Fatal`-Events rufen in v8 zusätzlich `FlushToDisk()` auf dem Underlying Stream auf.
6. Beim ersten Schreiben in eine neue rollierende Datei wendet der Sink die Retention anhand der rollierenden Dateinamen an.

Beteiligte Klassen/Komponenten: `Program`, `LoggingExtensions`, `LoggerConfiguration`, `WriteTo.File`, `UseSerilog`, `FileSink`, `RollingFileSink`.

### Rollierung und zeitbasierte Retention

1. Die Produktivkonfiguration verwendet `RollingInterval.Day` mit dem Basispfad `app-.log`; der Sink erzeugt Dateinamen mit Tagesperiode, z. B. `app-yyyyMMdd.log`.
2. `retainedFileCountLimit: null` deaktiviert die Count-Grenze.
3. `retainedFileTimeLimit: TimeSpan.FromDays(7)` lässt Dateien innerhalb der Sieben-Tage-Grenze bestehen und entfernt ältere, zum gleichen Rollmuster passende Dateien beim Öffnen einer aktuellen Datei.
4. Sequenzdateien (`_001` usw.) können weiterhin entstehen, wenn eine primäre Datei wegen `shared: false` gesperrt ist; das ist bestehendes Verhalten und wird nicht als Migrationseffekt umgedeutet.

Beteiligte Klassen/Komponenten: `RollingFileSink`, `PathRoller`, `FileSink`, `LoggingExtensions`.

### Direkter Smoke-Nachweis in Tests

1. Jeder Test erzeugt ein eigenes temporäres Logverzeichnis und räumt es best-effort über `TempDirectoryCleanup` auf.
2. Der produktionsnahe Test erzeugt einen Logger mit denselben relevanten File-Sink-Parametern wie `ConfigureSerilog`, schreibt ein `Information`-Event und verwirft den Logger kontrolliert.
3. Der Retention-Test legt vorab passende alte und nicht abgelaufene Roll-Dateinamen an, schreibt ein aktuelles Event und prüft die Sieben-Tage-Wirkung.
4. Der `Fatal`-Flush-Test nutzt bewusst `buffered: true`, schreibt zunächst nicht-flushende `Information`- und `Warning`-Events, liest die Datei shared, schreibt anschließend `Fatal` und prüft vor dem Dispose, dass alle drei Events sichtbar wurden.

Beteiligte Klassen/Komponenten: `FileSinkMigrationSmokeTests`, `LoggerConfiguration`, `TempDirectoryCleanup`, Serilog-File-Sink.

### Hold-Pfad bei entgegenstehender Restverifikation

1. Wenn die binäre API-Prüfung, der echte Restore, der Build oder die Smoke-Verifikation einen relevanten Bruch nachweist, wird die Paketänderung nicht in den PR übernommen.
2. `Docs/dependencies.md` dokumentiert dann stattdessen den Hold auf `7.0.0`, die konkrete Begründung, Quellen, Datum und den empfohlenen nächsten Schritt.
3. Eine Anpassung des Logging-Codes zur Umgehung eines Breaking Changes ist nicht Teil dieses Tasks, solange die Anforderung nicht erweitert wird.

Beteiligte Klassen/Komponenten: `Rezepte.Web.csproj`, `Docs/dependencies.md`, Entscheidungsnachweise.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `FileSinkMigrationSmokeTests` | Testklasse in `Rezepte.Tests/Extensions` | Kapselt die direkten Smoke-Tests für Datei-Erzeugung, tägliche Rollierung, zeitbasierte Retention und `Fatal`-Flush von `Serilog.Sinks.File` `8.0.0`. |

Es sind keine neuen Produktivklassen geplant. Hilfsmethoden wie `CreateProductionShapedFileLogger` und `ReadAllLinesShared` werden privat in der Testklasse gehalten, solange keine weitere Wiederverwendung besteht.

## Änderungen an bestehenden Klassen

Keine C#-Produktivklassen werden geändert.

Explizite Festlegungen:

- `LoggingExtensions.ConfigureSerilog` bleibt unverändert, solange Build und API-Verifikation keine Anpassung erzwingen.
- `Program` bleibt unverändert.
- `DeploymentDocumentationTests` erhält lediglich eine neue Testmethode für den persistenten Dokumentationsvertrag; bestehende Methoden bleiben unverändert.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine. Es werden keine fachlichen Eingaben, externen API-Verträge oder Benutzerdaten geändert. Die Paket- und Verhaltensprüfung erfolgt durch Restore, Build, Paketgraphanalyse und Tests statt durch neue Eingabevalidierung.

## Konfigurationsänderungen

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `Serilog.Sinks.File` in `Rezepte.Web/Rezepte.Web.csproj` | NuGet-`PackageReference` | `8.0.0` | Major-Migration der einzigen direkt betroffenen Paketabhängigkeit. |

Keine `appsettings`-Änderungen. Die File-Sink-Parameter in `ConfigureSerilog` bleiben unverändert.

## Seiteneffekte und Risiken

- **`Fatal`-Flush:** v8 flusht `Fatal`-Events zusätzlich mit `FlushToDisk()` bis auf den Underlying Stream. Das ist die zentrale gewünschte Verhaltensänderung, kann bei sehr häufigen `Fatal`-Events zusätzliche Dateisystemkosten verursachen; im normalen Anwendungsprofil sind `Fatal`-Events selten.
- **Periodisches Flushing:** v8 ignoriert den `ObjectDisposedException`-Race beim periodischen Flushing still. Das Projekt konfiguriert aktuell kein `flushToDiskInterval`; das Risiko einer Verhaltensänderung ist daher gering.
- **Transitive Untergrenze:** `Serilog.AspNetCore` `11.0.1` deklariert weiterhin `Serilog.Sinks.File >= 7.0.0`. Das ist keine Downgrade-Anforderung; die direkte Referenz `8.0.0` erfüllt die Untergrenze. Der echte Paketgraph muss dennoch abschließend auf eine verbleibende tatsächliche `7.0.0`-Auflösung geprüft werden.
- **Asset-Auswahl:** Unter `net11.0` wird voraussichtlich `lib/net10.0` verwendet. Das entspricht NuGet-Kompatibilitätsverhalten und ist bereits bei anderen Serilog-Paketen im Projekt der Fall, muss aber im echten Solution-Restore verifiziert werden.
- **Pflegezustand/Recency:** v8 wurde am 2026-12-04 veröffentlicht; es handelt sich um ein sehr neues Release. Die Migration ist nur zulässig, wenn die projektinterne Verifikation sauber bleibt; andernfalls ist der Hold der vorgesehene Risikopfad.
- **Lizenz:** Beide Paketversionen verwenden `Apache-2.0`; es ist keine kopyleft-pflichtige Lizenz absehbar.
- **Testinterferenz:** Produktiv-Integrationstests starten die Anwendung bereits und schreiben über den statischen `Log.Logger` in das Test-Output-`logs`-Verzeichnis. Die neuen Smoke-Tests müssen daher bewusst isolierte temporäre Verzeichnisse und eigene Logger verwenden, statt sich auf diesen globalen Zustand zu verlassen.
- **Browser-Test-Befund:** Der einmalige Browser-Timeout im parallelen lokalen Inventory-Erstlauf war im sequenziellen Wiederholungslauf nicht reproduzierbar und ist nicht nachweislich mit Serilog verbunden. Er bleibt ein dokumentierter Ausgangsbefund, aber kein Migrationsblocker.
- **Dokumentationsdrift:** Ohne dauerhafte Aktualisierung von `Docs/dependencies.md` und der Logging-Doku würde der bisherige Hold-Stand fälschlich weiter kommuniziert.

Eine `inventory/querschnitt.md` existiert nicht; eine Querschnittsliste ist daher nicht erforderlich.

## Umsetzungsreihenfolge

1. **Binäre Public-API- und Major-Kontext-Restanalyse abschließen**
   - Voraussetzungen: Vorhandene Inventory-Nachweise unter `inventory/upstream-evidence/`; Zugriff auf NuGet/upstream Quellen; .NET SDK `11.0.101` oder kompatibel; temporärer Arbeitsbereich außerhalb des Repositories.
   - Beschreibung: Öffentliche Typen und Member der v7-`net9.0`- und v8-`net10.0`-Assembly binär bzw. reflection-basiert vergleichen; Commit-/PR-Kontext zur Major-Einstufung ergänzend prüfen. Ergebnis als Go/No-Go-Grundlage mit Datum und Quelle festhalten. Kein permanenter neuer Tool- oder Paketbezug im Repository.

2. **Migrationsentscheidung vorläufig als Go bestätigen oder Hold auslösen**
   - Voraussetzungen: Schritt 1 abgeschlossen; bekannte Fakten aus `inventory.md` und `inventory/upstream.md`.
   - Beschreibung: Nur bei unveränderter positiver Befundlage mit Schritt 3 fortfahren. Bei relevantem Bruch die nachfolgenden Paket-/Testschritte auslassen, Hold in `Docs/dependencies.md` dokumentieren und den Task mit Hold-Nachweis abschließen.

3. **Neue File-Sink-Smoke-Tests anlegen**
   - Voraussetzungen: `Rezepte.Tests` mit xunit.v3, FluentAssertions und `TempDirectoryCleanup` ist vorhanden; transitive Serilog-Compile-Assets stehen über die vorhandene `ProjectReference` auf `Rezepte.Web` zur Verfügung; positives Go aus Schritt 2.
   - Beschreibung: `FileSinkMigrationSmokeTests` in `Rezepte.Tests/Extensions` mit privaten Hilfsmethoden und den unten genannten Testmethoden anlegen. Keine Produktivcodeänderung.

4. **Paketversion in `Rezepte.Web` erhöhen**
   - Voraussetzungen: Go aus Schritt 2; Testklasse aus Schritt 3 liegt vor; keine anderen Paketupdates werden gleichzeitig geändert.
   - Beschreibung: In `Rezepte.Web/Rezepte.Web.csproj` ausschließlich `Serilog.Sinks.File` von `7.0.0` auf `8.0.0` setzen.

5. **Restore und echten Paketgraph verifizieren**
   - Voraussetzungen: Schritt 4 abgeschlossen; `NuGet.config` mit nuget.org und lokalem Feed unverändert.
   - Beschreibung: `dotnet restore Rezepte.sln` ausführen. Anschließend `Rezepte.Web/obj/project.assets.json` und `dotnet list Rezepte.Web/Rezepte.Web.csproj package --include-transitive` auswerten: erwartet sind `Serilog.Sinks.File/8.0.0`, Compile-Asset `lib/net10.0/Serilog.Sinks.File.dll`, einheitliches `Serilog/4.4.2` und keine tatsächlich aufgelöste `Serilog.Sinks.File/7.0.0`.

6. **Release-Build und Format-/Warnungsgates prüfen**
   - Voraussetzungen: Schritt 5 erfolgreich.
   - Beschreibung: `dotnet format Rezepte.sln --verify-no-changes --no-restore --severity error` sowie `dotnet build Rezepte.sln -c Release --no-restore -p:TreatWarningsAsErrors=true` ausführen. Bei Warnungen oder Fehlern zuerst die Minimalursache beheben; keine spekulative Logging-Umstellung.

7. **Gezielte Smoke-Tests ausführen**
   - Voraussetzungen: Schritt 6 erfolgreich; Testklasse aus Schritt 3.
   - Beschreibung: Die neue Testklasse gefiltert ausführen. Ein Fehlschlag des Retention-, Rollierungs- oder `Fatal`-Nachweises ist ein relevantes Migrationsproblem und kein reines Testproblem.

8. **Persistente Dokumentation aktualisieren**
   - Voraussetzungen: Schritte 5–7 erfolgreich; Entscheidungsdatum und Quellenlage bekannt.
   - Beschreibung: `Docs/dependencies.md` vom Hold-Stand auf die Migration `8.0.0` umstellen und die wesentlichen Befunde (API, Asset, Verhalten, Lizenz) dokumentieren. `Docs/help/logging.md` mit Speicherort, täglicher Rollierung, Sieben-Tage-Retention, `shared: false` und v8-`Fatal`-Flush anlegen; `Docs/help/index.md` verlinken.

9. **Blockierende deterministische Test-Lane ausführen**
   - Voraussetzungen: Schritte 3–8 abgeschlossen; Release-Build vorhanden.
   - Beschreibung: `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --collect:"XPlat Code Coverage"` mit den projektüblichen Logger-Parametern ausführen und das 70-%-Coverage-Gate der CI nicht schwächen.

10. **Security- und Deprecation-Scan ausführen**
    - Voraussetzungen: Restore der finalen Paketversion erfolgreich.
    - Beschreibung: `dotnet list Rezepte.sln package --vulnerable --include-transitive` und `dotnet list Rezepte.sln package --deprecated --include-transitive` ausführen. Befunde dokumentieren; neue Befunde sind vor PR zu klären.

11. **Bestehende Browser-/OsInterface-Regression bestmöglich prüfen**
    - Voraussetzungen: Release-Build vorhanden; lokale Playwright-Installation oder CI-Run. Keine neue Playwright-Installation als zwingender lokaler Scope, falls CI verfügbar ist.
    - Beschreibung: Die vorhandene Browser-Suite und die `Category=OsInterface`-Teilmenge sequenziell oder über PR-CI ausführen. Diese Lanes bleiben gemäß Projektkonvention best-effort; ein neuer reproduzierbarer Start-/Logging-Fehler wäre jedoch migrationsspezifisch zu untersuchen.

12. **Finale Nachweise und PR vorbereiten**
    - Voraussetzungen: Schritte 1–11 abgeschlossen oder begründete Hold-Entscheidung dokumentiert.
    - Beschreibung: Finalen Paketgraph, Testausgänge, Entscheidungsquellen und Datum sichern; PR gegen `staging` erstellen. Die Commit-/PR-Beschreibung muss Issue #256 mit einem Closing-Keyword verknüpfen, wenn die Migration bzw. Hold-Entscheidung abgeschlossen ist.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `ProductionShape_ShouldCreateDailyRollingFile` | `FileSinkMigrationSmokeTests` | Ein mit den Produktivparametern konfigurierter File-Sink erzeugt in einem temporären Verzeichnis eine tagesgerollte `app-*.log`-Datei und schreibt ein `Information`-Event nachweisbar hinein. |
| `ProductionShape_ShouldApplySevenDayRetention` | `FileSinkMigrationSmokeTests` | Zum gleichen Rollmuster passende Dateien, die älter als sieben Tage sind, werden beim Öffnen/Schreiben entfernt; eine nicht abgelaufene Datei und die aktuelle Datei bleiben erhalten. |
| `BufferedFileSink_ShouldFlushPendingEventsOnFatal` | `FileSinkMigrationSmokeTests` | Bei `buffered: true` sind kleine `Information`- und `Warning`-Events zunächst nicht sichtbar; nach einem `Fatal`-Event sind alle drei Events bereits vor dem Dispose shared lesbar. |
| `DependenciesDocumentation_ShouldDocumentSerilogFileSink8Decision` | `DeploymentDocumentationTests` | `Docs/dependencies.md` dokumentiert `Serilog.Sinks.File` `8.0.0` nicht mehr als aufgeschobenen Hold und verweist auf die wesentlichen Migrationsnachweise; die Logging-Doku ist vorhanden und verlinkt. |
| `CreateProductionShapedFileLogger` | private Hilfsmethode in `FileSinkMigrationSmokeTests` | Erzeugt einen eigenen Serilog-Logger in einem übergebenen temporären Verzeichnis mit den relevanten Produktivparametern, ohne `Log.Logger` zu verändern. |
| `ReadAllLinesShared` | private Hilfsmethode in `FileSinkMigrationSmokeTests` | Liest eine aktuell vom Sink geöffnete Datei mit geeigneter `FileShare`-Semantik für den `Fatal`-Flush-Nachweis. |
| `CreateTempLogDirectory` | private Hilfsmethode in `FileSinkMigrationSmokeTests` | Erzeugt einen eindeutigen temporären Verzeichnispfad und stellt sicher, dass `TempDirectoryCleanup` im `finally` verwendet wird. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `DeploymentDocumentationTests` | Erhält eine zusätzliche Testmethode für den aktualisierten Abhängigkeits-/Logging-Dokumentationsvertrag. Bestehende Methoden bleiben unverändert. |

Andere bestehende Tests müssen nach aktueller Evidenz nicht angepasst werden. Browser- und Integrationstests nutzen zwar indirekt die produktive Serilog-Konfiguration, besitzen aber keine signatur- oder verhaltensabhängigen Assertions zum File-Sink.

### E2E-Tests (primärer Funktionsnachweis)

Keine neuen E2E-Tests erforderlich.

Begründung: Die Anforderung ändert keinen über UI oder Nutzeraktion erreichbaren Benutzerfluss, keine sichtbare Interaktion und keinen HTTP-Vertrag. Es handelt sich um eine Infrastruktur-Paketmigration des serverseitigen File-Sinks. Der fachliche Nachweis liegt in Restore/Paketgraph, Build, direkten Dateisystem-Smoke-Tests und der bestehenden Anwendungsstart-Regression. Ein Browser-E2E-Test könnte die Datei-Flush-Semantik nicht zuverlässiger nachweisen als die geplanten direkten Tests und würde zusätzliche UI- oder Prozessabhängigkeiten ohne fachlichen Mehrwert einführen.

Bestehende E2E-/Browser-Tests müssen nicht angepasst werden. Sie werden als best-effort-Regression gemäß Projektkonvention ausgeführt, sind aber nicht der primäre Funktionsnachweis dieser Migration.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: Migration und Anwendungslogging | Paket-Review/Migration des Feature-Branches | `Serilog.Sinks.File` ist `7.0.0`; Logverzeichnis kann fehlen; keine neuen fachlichen Objekte nötig | Version auf `8.0.0` erhöhen; Restore und Assetprüfung; Build; Smoke-Tests; Anwendungsstart-Regression; Dokumentation aktualisieren | `Rezepte.Web` nutzt `8.0.0`; das Logverzeichnis wird bei Bedarf erzeugt; rollierende Informationslogs entstehen; Paketgraph und Doku zeigen den neuen Stand | Restore-/Asset-Auswertung, Release-Build ohne Warnungen, neue Smoke-Tests, deterministische Lane, Security-/Deprecation-Scan |
| 2 | Zeitbasierte Retention | Erstes Schreiben in einer neuen täglichen Logdatei | Temporäres Verzeichnis enthält eine passende Roll-Datei älter als sieben Tage und eine nicht abgelaufene Datei | Logger mit Produktivparametern schreibt ein `Information`-Event; Retention läuft beim Öffnen der aktuellen Datei | Die ältere Datei ist entfernt; nicht abgelaufene und aktuelle Datei bleiben erhalten | `ProductionShape_ShouldApplySevenDayRetention` |
| 3 | `Fatal`-Flush | Schreiben eines `Fatal`-Events bei gepuffertem Sink | Temporäre Logdatei; zwei kleine nicht-fatale Events sind noch gepuffert | `Information` und `Warning` schreiben; shared lesen; `Fatal` schreiben; erneut shared lesen, noch vor Dispose | Nach dem `Fatal`-Event sind alle drei Events in der Datei sichtbar | `BufferedFileSink_ShouldFlushPendingEventsOnFatal` |
| 4 | Gesperrte primäre Logdatei / Sequenzverhalten | Mehrere Logger oder Prozesse mit `shared: false` zielen auf denselben Basispfad | Eine primäre Tagesdatei ist bereits geöffnet/gesperrt | Ein weiterer Sink öffnet/schreibt auf denselben Basispfad | Der Sink kann statt eines produktiven Absturzes auf eine Sequenzdatei wie `_001` ausweichen; dieses bestehende Verhalten bleibt unverändert dokumentiert | Code-/Upstream-Analyse plus bestehender Anwendungsstart-/Integrationsbetrieb; kein neuer plattformabhängiger Pflichttest |
| 5 | Hold-Pfad bei unerwartetem Bruch | Restverifikation vor oder während der Migration | API-, Restore-, Build- oder Smoke-Nachweis zeigt einen relevanten Bruch | Paketänderung stoppen/zurücknehmen; Befund mit Quelle und Datum dokumentieren; `7.0.0` beibehalten; nächsten Schritt empfehlen | Kein fehlerhaftes Update erreicht `staging`; `Docs/dependencies.md` enthält einen evidenzbasierten Hold statt falscher Migration | Dokumentierter Hold-Nachweis und erfolgreiche Baseline auf `7.0.0` |
| 6 | Betriebsvoraussetzungen Dateisystem | Betrieb oder Deployment der migrierten Anwendung | Logverzeichnis, Schreibrechte oder Speicherplatz können in einer realen Umgebung fehlen | Logging-Doku beschreibt Logort, Erzeugung des Verzeichnisses, Schreibrecht-/Speicherplatzannahmen und unveränderte Retention | Betreiber können die unveränderten Voraussetzungen prüfen; es entsteht keine falsche Erwartung, das Paketupdate löse Betriebsprobleme | `Docs/help/logging.md` und Dokumentationstest |

Es gibt keine neue wartende Benutzerinteraktion und keinen neuen asynchronen Hintergrundprozess. NuGet-Restore und CI-Läufe sind endliche externe Prüfprozesse: Bei Netzwerk-/Runner-Unterbrechung wird derselbe Befehl bzw. derselbe PR-Check erneut gestartet; ein fachlicher Wiederaufnahmezustand entsteht nicht.

## Offene Punkte

Keine.
