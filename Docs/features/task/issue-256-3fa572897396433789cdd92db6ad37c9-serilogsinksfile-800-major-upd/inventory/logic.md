# Bestandsaufnahme: Logging-Logik in `Rezepte.Web`

## `LoggingExtensions`

Datei: `Rezepte.Web/Extensions/LoggingExtensions.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ConfigureSerilog(this WebApplicationBuilder builder)` | `public static` | Erzeugt das Logverzeichnis, konfiguriert den globalen Serilog-Logger mit Console- und File-Sink und registriert ihn über `UseSerilog(..., dispose: true)`. |

Abonnierte Events: keine  
Publizierte Events: keine

### Ist-Konfiguration in `ConfigureSerilog`

Nachweis: `Rezepte.Web/Extensions/LoggingExtensions.cs`, Zeilen 22–50.

- `logDir` wird mit `Path.Combine(AppContext.BaseDirectory, "logs")` gebildet und per `Directory.CreateDirectory(logDir)` angelegt (Zeilen 24–26).
- Der `LoggingLevelSwitch` steht sowohl in Development als auch außerhalb von Development auf `LogEventLevel.Information` (Zeile 29).
- Die Mindestlevel-Konfiguration nutzt `MinimumLevel.ControlledBy(levelSwitch)` und `MinimumLevel.Override("Microsoft", LogEventLevel.Warning)` (Zeilen 31–33).
- Angereichert wird mit `Enrich.FromLogContext()` und der Eigenschaft `Application` = `Rezepte` (Zeilen 34–35).
- Der Console-Sink ist auf `LogEventLevel.Error` eingeschränkt (Zeile 37).
- Der einzige direkte `WriteTo.File(...)`-Aufruf im Projekt steht in Zeilen 39–46 mit:
  - `path: Path.Combine(logDir, "app-.log")`
  - `rollingInterval: RollingInterval.Day`
  - `retainedFileCountLimit: null`
  - `retainedFileTimeLimit: TimeSpan.FromDays(7)`
  - `restrictedToMinimumLevel: LogEventLevel.Information`
  - `shared: false`
  - `buffered: false`
  - kein `flushToDiskInterval`-Argument
- Die Registrierung erfolgt mit `builder.Host.UseSerilog(Log.Logger, dispose: true)` (Zeile 49).

## Aufrufstellen und Logging-Konsumenten

### `Program`

Datei: `Rezepte.Web/Program.cs`

| Stelle | Bestand |
|--------|---------|
| Zeile 13 | `using Serilog;` |
| Zeile 18 | `builder.ConfigureSerilog();` vor `builder.Build()` |
| Zeilen 26–31 | `Log.Warning(...)` bei fehlender/fehlgeschlagen QuestPDF-Emoji-Font-Registrierung |
| Zeile 79 | `Log.Information("Application starting. Version: {Version}", ...)` |
| Zeile 127 | `app.UseRequestLogging()` |

### `RequestLoggingMiddleware`

Datei: `Rezepte.Web/Middleware/RequestLoggingMiddleware.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `InvokeAsync(HttpContext context)` | `public` | Schreibt über `ILogger<RequestLoggingMiddleware>` je Request eine `LogInformation` vor und nach der Pipeline-Ausführung (Zeilen 30–62). Diese Microsoft-Extensions-Logging-Ereignisse laufen über die in `Program.cs` registrierte Serilog-Hostintegration. |
| `UseRequestLogging(this IApplicationBuilder app)` | `public static` | Registriert die Middleware in der ASP.NET-Core-Pipeline (Zeilen 75–78). |

Abonnierte Events: keine  
Publizierte Events: keine

## Vollständigkeit der Serilog-Fundstellen

Die Suche über die Projektdateien (`*.cs`, `*.csproj` unter `Rezepte.*`) nach `Serilog`, `WriteTo.File`, `UseSerilog`, `Log.Logger`, `LoggingExtensions` und `ConfigureSerilog` ergab außer den oben genannten Fundstellen nur die Paketreferenzen in `Rezepte.Web/Rezepte.Web.csproj`. Es wurde keine zweite direkte `WriteTo.File(...)`-Verwendung und keine Testdatei mit Bezug zu `LoggingExtensions`, `ConfigureSerilog` oder `Serilog.Sinks.File` gefunden.

## Konfigurationsdateien

- `Rezepte.Web/appsettings.json` und `Rezepte.Web/appsettings.Development.json` enthalten jeweils einen generischen `Logging:LogLevel`-Block mit `Default: Information` und `Microsoft.AspNetCore: Warning`.
- `ConfigureSerilog` enthält keinen `ReadFrom.Configuration(...)`-Aufruf; die vorhandene Serilog-Konfiguration ist im Code in `LoggingExtensions.cs` festgelegt.
