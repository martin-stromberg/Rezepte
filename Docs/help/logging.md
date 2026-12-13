# Logging

Serverseitiges Logging der Anwendung über Serilog. Die Konfiguration liegt fest im Code in `Rezepte.Web/Extensions/LoggingExtensions.cs` (`ConfigureSerilog` / `CreateLoggerConfiguration`) und wird beim Anwendungsstart vor `builder.Build()` ausgeführt; sie wird nicht aus `appsettings.json` gelesen.

## Sinks und Logorte

| Sink | Ziel | Mindestlevel |
|------|------|--------------|
| Console | Standardausgabe (für systemd/`journalctl` unter Linux) | `Error` |
| Datei | `logs/app-.log` unter dem Anwendungsverzeichnis (`AppContext.BaseDirectory`) | `Information` |

Das Logverzeichnis `logs` wird beim Start automatisch erzeugt, falls es fehlt (`Directory.CreateDirectory`). Der übergebene Dateipfad ist absolut aus `AppContext.BaseDirectory` gebildet — es wird kein relatives Logverzeichnis verwendet.

## Datei-Rollierung und Retention

Das Dateilogging begrenzt Wachstum nachweisbar über **Größe, Anzahl und Alter** (Security F-09, Issue #65):

- **Tägliche Rollierung** (`RollingInterval.Day`): Die Logdateien tragen das Tagesdatum im Namen, z. B. `app-20261212.log`.
- **Größenbegrenzung je Datei** (`fileSizeLimitBytes: 10 MiB`, `rollOnFileSizeLimit: true`): Überschreitet eine Tagesdatei **10 MiB**, wird automatisch auf eine Sequenzdatei (`app-20261212_001.log`, `_002.log`, …) weitergerollt.
- **Anzahlbegrenzung** (`retainedFileCountLimit: 14`): Es werden höchstens **14 Dateien** aufbewahrt. Zusammen mit dem 10-MiB-Limit je Datei ist der maximale Speicherbedarf der Logdateien selbst bei einer Logflut auf **140 MiB** begrenzt.
- **Zeitbasierte Retention** (`retainedFileTimeLimit: 7 Tage`): Dateien, die älter als **7 Tage** sind, werden entfernt, sobald eine neue Datei geöffnet wird — auch wenn weniger als 14 Dateien vorhanden sind. Die Retention gilt nur für Dateien, die zum gleichen Rollmuster passen.
- **`shared: false`**: Nur ein Prozess bzw. Sink darf gleichzeitig in eine Logdatei schreiben. Ist die primäre Tagesdatei bereits gesperrt (z. B. durch eine zweite laufende Instanz), weicht der Sink auf eine Sequenzdatei aus, statt den Start abzubrechen.
- **`buffered: false`**: Jedes Ereignis wird unmittelbar in die Datei geschrieben.

## Redaction und Vermeidung sensitiver Daten

Zwei zusammenwirkende Schutzebenen verhindern, dass Geheimnisse, Zugangsdaten oder Freigabe-Tokens im Klartext im Log landen (`Rezepte.Web/Extensions/LogRedaction.cs`):

1. **Vermeidung an der Quelle (`RequestLoggingMiddleware`)**:
   - Eingebettete Share-Tokens in Request-Pfaden (`/share/{token}`, `/api/share/{token}/...`) werden vor dem Loggen durch `[REDACTED]` ersetzt.
   - Query-Strings werden parameterweise bereinigt: Werte sensitiver Parameter (z. B. `token`, `access_token`, `password`, `secret`, `api_key`, `key`, `code`, `pat`, `auth`, `cookie`) werden durch `[REDACTED]` ersetzt, während unkritische Diagnoseparameter (z. B. `includePdf=true`) erhalten bleiben.
2. **Zentrale Serilog-Redaction (`SensitiveDataRedactionEnricher`)**:
   - Der Enricher läuft für alle Sinks (Datei und Konsole) vor der Ausgabe.
   - Strukturierte Log-Properties (auch verschachtelt in Objekten/Dictionaries) mit sensitiven Namen (u. a. `Password`, `Secret`, `Token`, `ApiKey`, `Pat`, `Authorization`, `Cookie`, `Credential`, `PrivateKey`, `SigningKey`, `ConnectionString`, `Jwt`) werden vollständig auf `[REDACTED]` gesetzt.
   - In allen String-Property-Werten werden bekannte Secret-Muster redigiert: `Bearer`-/`Basic`-Header, JWTs (`eyJ...`), GitHub-PATs (`ghp_...`, `github_pat_...`), Google-API-Keys (`AIza...`), Share-URL-Tokens sowie sensitive `key=value`-Paare.

Unkritische Betriebseigenschaften (z. B. `Path`, `PathBase`, `StatusCode`, `AdminId`) bleiben unverändert für die Fehleranalyse verfügbar.

## Zugriffsschutz für Logdateien

Logdateien enthalten betriebliche Diagnosedaten (IP-/Host-Angaben, Pfade, Benutzer-IDs, Stacktraces) und dürfen nicht für beliebige Systembenutzer lesbar sein.

### Linux (systemd / Dateisystem)

- Eigentümer auf den dedizierten Service-Account beschränken und Welt-Zugriff entziehen:
  ```bash
  sudo chown -R rezepte:rezepte /var/www/rezepte/logs
  sudo chmod 750 /var/www/rezepte/logs
  sudo find /var/www/rezepte/logs -type f -exec chmod 640 {} +
  ```
- In der systemd-Unit `UMask=0027` setzen, damit neu angelegte bzw. gerollte Logdateien automatisch mit `0640` (`rw-r-----`) statt weltlesbar entstehen.
- Der Zugriff auf den Konsolen-Sink (`journalctl -u rezepte.service`) bleibt auf `root` sowie Mitglieder der Systemgruppen `systemd-journal` bzw. `adm` beschränkt.

### Windows

- Auf dem Verzeichnis `logs\` per NTFS-ACL ausschließlich dem Dienstkonto (Ändern/Vollzugriff) und der lokalen Gruppe `Administratoren` Zugriff gewähren; Vererbung aufbrechen und Leserechte für `Benutzer`/`Jeder` entfernen.

Siehe auch die Installationsanleitung in [Docs/install.md](../install.md#log-verzeichnis-absichern).

## Incident-relevante Ereignisse und Alerting

Die folgende Tabelle definiert sicherheits- und betriebskritische Ereignisse, die über Log-Monitoring / `journalctl` überwacht und alarmiert werden sollten:

| Ereignisklasse | Log-Quelle / Level | Erkennungsmerkmal im Log | Empfohlene Alarmierung & Reaktion |
|---|---|---|---|
| **Brute-Force / Rate-Limit auf Auth-Endpunkten** | `RequestLoggingMiddleware` (`Information`) | Häufung von `status 429` oder `status 401` auf `/api/auth/login`, `/api/auth/register`, `/api/session/login` | Alert bei Schwellwertüberschreitung (z. B. > 20 Treffer in 5 Min.); Quell-IP am Reverse-Proxy prüfen und ggf. sperren |
| **Unberechtigte Admin-/API-Zugriffe** | `RequestLoggingMiddleware` (`Information`) | Wiederholte `status 401` / `status 403` auf `/api/admin/**` oder `/api/updates/**` | Alert bei Häufung; kompromittiertes Benutzerkonto oder Fehlkonfiguration prüfen |
| **Admin-Export & destruktiver Restore** | `AdminExportsController`, `ExportService` (`Information` / `Warning` / `Error`) | `Admin {AdminId} queued full export`, `Starting restore by {AdminUserId}`, `Destructive restore`, `Restore validation failed`, `Restore failed` | Jedes Restore-Ereignis und wiederholte `Restore validation failed` zeitnah prüfen; bei unerwartetem Restore sofort Admin-Zugang und Backup-Integrität verifizieren |
| **Plugin-Integritäts- oder Rechtewarnung** | `PluginManager`, `PluginIntegrityVerifier` (`Warning` / `Error`) | `IntegrityFailed`, `loaded via an administrator approval`, Warnungen aus `VerifyPermissionsOnStartup`, fehlgeschlagene Plugin-Updates | Sofort-Alert bei unerwarteter Integritätsabweichung oder Rechtewarnung; `plugins/`-Verzeichnis auf Manipulation prüfen |
| **Anwendungsfehler & Abstürze** | Console (`journalctl`) & Datei (`Error` / `Fatal`) | Alle `Error`-/`Fatal`-Einträge (u. a. fehlgeschlagene Update-Backups, unhandled Exceptions, Prozessabstürze) | Alert auf `journalctl -u rezepte.service -p err`; Ursache in `logs/app-*.log` korrelieren |

Für kleinere Self-Hosting-Installationen genügt als Minimal-Alerting die Überwachung von `journalctl -u rezepte.service -p err` (alle `Error`/`Fatal`-Ereignisse) kombiniert mit einer täglichen oder periodischen Auswertung von `logs/app-*.log` auf `status 429`, `Destructive restore`, `Restore failed` und `IntegrityFailed`.

## Verhalten bei `Fatal`-Ereignissen (seit `Serilog.Sinks.File` 8.0.0)

Seit der Migration auf `Serilog.Sinks.File` `8.0.0` (Issue #256, 2026-12-09) werden `Fatal`-Ereignisse zusätzlich mit `FlushToDisk()` bis auf den Underlying Stream geflusht. Im produktiven, nicht gepufferten Pfad ändert sich dadurch praktisch wenig — Ereignisse werden ohnehin je Ereignis geschrieben —, aber ein letztes `Fatal`-Ereignis vor einem Prozessabsturz ist damit zuverlässiger auf dem Datenträger. Die Betriebskosten sind vernachlässigbar, da `Fatal`-Ereignisse im normalen Anwendungsprofil selten sind.

## Betriebsvoraussetzungen

- Das Anwendungskonto benötigt **Schreibrechte** im Anwendungsverzeichnis bzw. im `logs`-Unterverzeichnis.
- Es müssen mindestens **150 MiB freier Speicherplatz** für das Log-Verzeichnis eingeplant werden (Obergrenze 14 Dateien × 10 MiB = 140 MiB plus Reserve); Retention ersetzt keine Plattenüberwachung.
- Eine fälschlich gesperrte primäre Logdatei (Sequenzdateien `_001` ohne Erreichen des 10-MiB-Limits) kann auf parallel laufende Instanzen oder nicht sauber beendete Prozesse hinweisen.

## Mindestlevel

- Der `LoggingLevelSwitch` steht in allen Umgebungen auf `Information`.
- Microsoft-eigene Kategorien (`Microsoft.*`) sind auf `Warning` eingeschränkt.
- Der Request-Logging-Middleware-Ausgabestrom läuft über dieselbe Serilog-Hostintegration (`UseSerilog` mit `dispose: true`).
