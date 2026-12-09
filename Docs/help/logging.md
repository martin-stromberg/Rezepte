# Logging

Serverseitiges Logging der Anwendung über Serilog. Die Konfiguration liegt fest im Code in `Rezepte.Web/Extensions/LoggingExtensions.cs` (`ConfigureSerilog`) und wird beim Anwendungsstart vor `builder.Build()` ausgeführt; sie wird nicht aus `appsettings.json` gelesen.

## Sinks und Logorte

| Sink | Ziel | Mindestlevel |
|------|------|--------------|
| Console | Standardausgabe (für systemd/`journalctl` unter Linux) | `Error` |
| Datei | `logs/app-.log` unter dem Anwendungsverzeichnis (`AppContext.BaseDirectory`) | `Information` |

Das Logverzeichnis `logs` wird beim Start automatisch erzeugt, falls es fehlt (`Directory.CreateDirectory`). Der übergebene Dateipfad ist absolut aus `AppContext.BaseDirectory` gebildet — es wird kein relatives Logverzeichnis verwendet.

## Datei-Rollierung und Retention

- **Tägliche Rollierung** (`RollingInterval.Day`): Die Logdateien tragen das Tagesdatum im Namen, z. B. `app-20261209.log`.
- **Zeitbasierte Retention**: Dateien, die älter als **7 Tage** sind, werden entfernt, wenn die aktuelle Tagesdatei geöffnet wird (`retainedFileTimeLimit: 7 Tage`). Die Retention gilt nur für Dateien, die zum gleichen Rollmuster passen.
- **Keine Anzahl-Grenze**: `retainedFileCountLimit` ist explizit `null`; es gilt ausschließlich die Zeitgrenze.
- **`shared: false`**: Nur ein Prozess bzw. Sink darf gleichzeitig in eine Logdatei schreiben. Ist die primäre Tagesdatei bereits gesperrt (z. B. durch eine zweite laufende Instanz), weicht der Sink auf eine Sequenzdatei wie `app-20261209_001.log` aus, statt den Start abzubrechen.
- **`buffered: false`**: Jedes Ereignis wird unmittelbar in die Datei geschrieben.

## Verhalten bei `Fatal`-Ereignissen (seit `Serilog.Sinks.File` 8.0.0)

Seit der Migration auf `Serilog.Sinks.File` `8.0.0` (Issue #256, 2026-12-09) werden `Fatal`-Ereignisse zusätzlich mit `FlushToDisk()` bis auf den Underlying Stream geflusht. Im produktiven, nicht gepufferten Pfad ändert sich dadurch praktisch wenig — Ereignisse werden ohnehin je Ereignis geschrieben —, aber ein letztes `Fatal`-Ereignis vor einem Prozessabsturz ist damit zuverlässiger auf dem Datenträger. Die Betriebskosten sind vernachlässigbar, da `Fatal`-Ereignisse im normalen Anwendungsprofil selten sind.

## Betriebsvoraussetzungen

Das Paketupdate ändert die betrieblichen Annahmen nicht:

- Das Anwendungskonto benötigt **Schreibrechte** im Anwendungsverzeichnis bzw. im `logs`-Unterverzeichnis.
- Es muss **ausreichend Speicherplatz** für mindestens sieben Tage Logdateien vorhanden sein; die zeitbasierte Retention begrenzt das Wachstum, ersetzt aber keine Plattenüberwachung.
- Eine fälschlich gesperrte primäre Logdatei (Sequenzdateien `_001` usw.) ist ein Hinweis auf parallel laufende Instanzen oder nicht sauber beendete Prozesse, kein Paketfehler.

## Mindestlevel

- Der `LoggingLevelSwitch` steht in allen Umgebungen auf `Information`.
- Microsoft-eigene Kategorien (`Microsoft.*`) sind auf `Warning` eingeschränkt.
- Der Request-Logging-Middleware-Ausgabestrom läuft über dieselbe Serilog-Hostintegration (`UseSerilog` mit `dispose: true`).
