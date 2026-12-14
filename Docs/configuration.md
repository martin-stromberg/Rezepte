# Konfiguration

Die wichtigsten Einstellungen liegen in `Rezepte.Web/appsettings.json` und können wie üblich per User Secrets, Umgebungsvariablen oder Deployment-Konfiguration überschrieben werden.

## Übersicht der Einstellungen

| Einstellung | Bedeutung |
|-------------|-----------|
| `ConnectionStrings:Default` | SQLite-Connection-String. Fallback: `Data Source=rezepte.db`. |
| `Jwt:Key` | Signaturschlüssel für API-Tokens. Außerhalb der Entwicklungsumgebung zwingend erforderlich (mindestens 32 Zeichen); ohne gültigen Wert startet die Anwendung nicht. In der Entwicklungsumgebung wird ohne Konfiguration ein Zufallsschlüssel pro Prozess erzeugt. Die Rotation erfolgt als Betriebshandlung über Austausch des Werts und Neustart und macht alle zuvor ausgestellten Tokens sofort ungültig — Prozedur siehe [Docs/install.md](install.md#jwt-signierschlüssel-rotieren). |
| `Jwt:Issuer`, `Jwt:Audience` | JWT-Basiskonfiguration. Issuer und Audience werden zum Ausstellen und Validieren der Tokens verwendet (Standard: `rezepte` bzw. `rezepte.api`). |
| `Jwt:LifetimeMinutes` | Gültigkeitsdauer neu ausgestellter API-Tokens in Minuten; steuert sowohl den `exp`-Claim des JWT als auch die Lebensdauer des serverseitig gecachten Tokens (beide Werte identisch). Standard: `480` (8 Stunden). Überschreibbar per Umgebungsvariable `Jwt__LifetimeMinutes`. Fehlende oder leere Werte fallen auf den Standard zurück; ein ungültiger Wert (keine positive ganze Zahl) verhindert den Anwendungsstart. Wirkt nur auf neu ausgestellte Tokens. |
| `AuthCookie:Lifetime` | Gleitende Lebensdauer des Anmelde-Cookies der Website (`TimeSpan`). Jede Aktivität verlängert die Sitzung. Standard: `8.00:00:00` (8 Tage). Umgebungsvariable `AuthCookie__Lifetime`. |
| `AuthCookie:ValidationInterval` | Wie lange der geprüfte Benutzerstand (existiert noch, Security-Version, Admin-Flag) zwischengespeichert wird, bevor Cookie-Sitzungen und Blazor-Circuits erneut gegen die Datenbank geprüft werden (`TimeSpan`). Änderungen über die Benutzerverwaltung (Rollenentzug, Löschen, Passwortwechsel) wirken sofort. Standard: `00:01:00`. Umgebungsvariable `AuthCookie__ValidationInterval`. |
| `DataProtection:KeyRingPath` | Verzeichnis des Data-Protection-Schlüsselrings (Anmelde-Cookies, Antiforgery-Token, PATs der Pluginquellen). Relative Pfade gelten gegen den Content Root (unter systemd das `WorkingDirectory`, unter IIS das Site-Verzeichnis). Standard: `data-protection-keys`. Umgebungsvariable `DataProtection__KeyRingPath`. Das Verzeichnis wird beim Start angelegt (unter Linux mit Modus `700`) und auf Schreibbarkeit geprüft; ein leerer Wert, ein ungültiger oder nicht beschreibbarer Pfad, nicht lesbare Schlüsseldateien oder ein Pfad im Web-Root (`wwwroot/`) verhindern den Anwendungsstart. Der Anwendungsname ist fest `Rezepte`, unabhängig vom Installationspfad. Rechte, Backup und Restore: [Docs/install.md](install.md#data-protection-schlüsselring-absichern). |
| `DataProtection:LegacyKeyRingPath` | Nur für die Umstellung bestehender Installationen: Verzeichnis des Schlüsselrings, den frühere Versionen ohne explizite Konfiguration geschrieben haben. Gespeicherte PATs, die der aktuelle Schlüsselring nicht lesen kann, werden beim Start damit entschlüsselt und neu geschützt. Standard: nicht gesetzt — dann wird der bisherige Standardort von ASP.NET Core verwendet (Linux `$HOME/.aspnet/DataProtection-Keys`, Windows Benutzerprofil bzw. Registry). |
| `RateLimiting:Authentication:PermitLimit`, `RateLimiting:Authentication:WindowSeconds` | Grenzwerte der Ratenbegrenzung für Login und Registrierung pro Client-IP (Standard: 10 Anfragen pro 60 Sekunden). |
| `Images:MaxSizeBytes` | Maximale Upload-Grösse für Bilder. |
| `Images:AllowedContentTypes` | Erlaubte Bildformate. |
| `RemoteContent:MaxResponseBytes`, `RemoteContent:MaxRedirects`, `RemoteContent:RequestTimeout` | Grenzen für serverseitige Downloads beim URL-Import: maximale Antwortgröße nach Dekompression in Bytes (Standard: `52428800`, 50 MiB), maximale Anzahl verfolgter Weiterleitungen (Standard: `5`) und Gesamtzeit für den Download inklusive Weiterleitungen und Antwortinhalt (Standard: `00:00:30`). Weiterleitungen von HTTPS auf HTTP werden nicht verfolgt. Jedes Weiterleitungsziel und die tatsächlich verbundene IP-Adresse werden geprüft; Ziele im Loopback-, Link-Local- oder privaten Netz werden abgelehnt. Von der KI erkannte Rezeptbilder werden zusätzlich auf `Images:MaxSizeBytes` und `Images:AllowedContentTypes` begrenzt. |
| `AI:Simulate`, `AI:EnableCache`, `AI:CacheDurationHours` | Optionale Einstellungen für KI-Importe und Caching. |
| `GoogleCredentials:ServiceAccountFilePath`, `GoogleCredentials:GeminiApiKey` | Fallback für Google-Credentials, wenn die Umgebungsvariablen `GOOGLE_APPLICATION_CREDENTIALS` bzw. `GOOGLE_GEMINI_API_KEY` nicht gesetzt sind. |
| `PluginUpdates:GitHubApiBaseUrl`, `PluginUpdates:TimeoutSeconds`, `PluginUpdates:UserAgent` | Serverseitige GitHub-Kommunikation für die Update-Prüfung konfigurierter Pluginquellen (automatisch beim Start und manuell je Quelle). |
| `PluginUpdates:WorkDirectory` | Optionales Basisverzeichnis für die temporären Arbeitsverzeichnisse der Plugin-Aktualisierung (Download, Paketprüfung, Install-Backup). Hat Vorrang vor dem System-Temp-Verzeichnis und dem Fallback `plugins/.work` unter dem Anwendungsverzeichnis; Standard: nicht gesetzt. |
| `PluginIntegrity:Mode` | Enforcement-Modus der Integritätsprüfung externer Import-Plugins: `Enforce` (Standard; Artefakte ohne verifizierbare SHA-256-Referenz oder mit abweichendem Inhalt werden nicht geladen und erscheinen in der Pluginverwaltung als `IntegrityFailed`), `Audit` (Verifikation läuft und wird protokolliert, das Artefakt wird dennoch geladen — dokumentierter Migrationspfad) oder `Disabled` (keine Verifikation). Unbekannte Werte fallen auf `Enforce` zurück. |
| `PluginIntegrity:VerifyPermissionsOnStartup` | Aktiviert einen best-effort Unix-Modus-Check der Plugin-Roots beim ersten Verifikationslauf: gruppen- oder fremd-beschreibbare Verzeichnisse werden als Warnung ins Log geschrieben. Standard: `false`; unter Windows wirkungslos; kein Eingriff in den Ladevorgang. |
| `UpdateBackups:Directory`, `UpdateBackups:RetentionCount` | Zielverzeichnis und Aufbewahrungsanzahl für automatische Backups vor Programmupdates. |
| `UpdateBackups:IncludeImages`, `UpdateBackups:IncludePdf`, `UpdateBackups:SystemInitiatorUserId` | Umfang und technischer Initiator der Update-Backups. |
| `ApplicationUpdates:*` | Steuerung der eingebundenen `msTools.Updater`-Programmupdates, inklusive Quelle, Downloadpfad, automatischem Download und automatischer Installation. |
| `ApplicationUpdates:ServiceName` | Windows: Name des Dienstes, der während der Installation gestoppt und neu gestartet wird. |
| `ApplicationUpdates:ExecutablePath` | Windows: Pfad zur Executable, falls kein Dienst verwendet wird. |
| `ApplicationUpdates:AppPoolName` | Windows (ab `msTools.Updater` `0.10.0`): Name des IIS-Application-Pools, der gestoppt und neu gestartet wird. |
| `ApplicationUpdates:SiteName` | Windows (ab `msTools.Updater` `0.10.0`): Optionale IIS-Site für das Logging bei `AppPoolName`. |
| `ApplicationUpdates:UpdateUnitName` | Linux: Name der systemd-Unit, über die das Installationsskript ausgeführt wird. |
| `ApplicationUpdates:StopHostAfterScriptStart` | Linux: Muss `true` sein, damit der Hostprozess stoppt und das Skript Dateien ersetzen kann. |
| `LoadingBar:Enabled` | Aktiviert oder deaktiviert den Ladebalken bei Navigation global (Standard: `true`). |
| `LoadingBar:Height` | Höhe des Ladebalkens als CSS-Länge, z. B. `"3px"` oder `"0.25rem"` (Standard: `"3px"`). |
| `LoadingBar:AnimationDuration` | Dauer eines vollständigen Sweeps von rechts nach links als CSS-Zeit, z. B. `"2s"` (Standard: `"2s"`). |
| `LoadingBar:HideDelay` | Wartezeit nach Navigationsabschluss bis zum Ausblenden des Balkens, z. B. `"300ms"` (Standard: `"300ms"`). |
| `LoadingBar:MaxVisibleDuration` | Sicherheitsgrenze, nach der der Balken auch ohne Abschlusssignal ausgeblendet wird, z. B. `"15s"` (Standard: `"15s"`). |
| `LoadingBar:Colors` | Liste von Hexfarben in der Form `["#RGB", "#RRGGBB", ...]`, aus denen pro Navigationsinteraktion eine zufällige Farbe gewählt wird. |
| `SecurityTxt.Enabled` | Schaltet die security.txt-Auslieferung ein (`true`) oder aus (`false`). Standard: `false`. |
| `SecurityTxt.Contact` | RFC-9116-Direktive `Contact` — URI oder E-Mail, ein Wert pro Zeile. Pflichtfeld bei `Enabled = true`. |
| `SecurityTxt.Expires` | RFC-9116-Direktive `Expires` — Ablaufzeitpunkt als ISO-8601-Datum. Pflichtfeld bei `Enabled = true`; muss in der Zukunft liegen. |
| `SecurityTxt.Encryption` | RFC-9116-Direktive `Encryption` — URL zum öffentlichen Schlüssel. Optional. |
| `SecurityTxt.Acknowledgments` | RFC-9116-Direktive `Acknowledgments` — URL zur Danksagungsseite. Optional. |
| `SecurityTxt.PreferredLanguages` | RFC-9116-Direktive `Preferred-Languages` — kommagetrennte Sprachcodes. Optional. |
| `SecurityTxt.Policy` | RFC-9116-Direktive `Policy` — URL zur Sicherheitsrichtlinie. Optional. |
| `SecurityTxt.Hiring` | RFC-9116-Direktive `Hiring` — URL zu Sicherheitsstellen-Ausschreibungen. Optional. |
| `OpenTelemetry:Otlp:Endpoint` | **Experimentell.** Basis-URL eines OTLP-Collectors (z. B. `http://127.0.0.1:4317` für gRPC oder `http://127.0.0.1:4318` für `http/protobuf`). Nur wenn dieser Wert oder die Standard-Umgebungsvariable `OTEL_EXPORTER_OTLP_ENDPOINT` gesetzt ist, exportiert die Anwendung Traces und Metriken; ohne Endpoint wird OpenTelemetry nicht registriert und es entsteht keine Netzwerkverbindung. Der anwendungsspezifische Schlüssel hat Vorrang. Ein Wert, der keine absolute `http`-/`https`-URI ist, verhindert den Anwendungsstart. Umgebungsvariable: `OpenTelemetry__Otlp__Endpoint`. Details siehe [Docs/help/logging.md](help/logging.md#opentelemetry-optional). |
| `OpenTelemetry:Otlp:Protocol` | `grpc` (Standard des Exporters) oder `http/protobuf`. Bei `http/protobuf` hängt die Anwendung an `OpenTelemetry:Otlp:Endpoint` die Pfade `/v1/traces` bzw. `/v1/metrics` an. Ein anderer Wert verhindert den Anwendungsstart. Ohne Wert gilt `OTEL_EXPORTER_OTLP_PROTOCOL`. |
| `OpenTelemetry:Otlp:Headers` | Optionale Header für den Collector im Format `key1=value1,key2=value2` (z. B. ein API-Key). Secret — nur per Umgebungsvariable `OpenTelemetry__Otlp__Headers` oder `OTEL_EXPORTER_OTLP_HEADERS` setzen, nicht in `appsettings.json`. |

Hinweis: `Canonical` ist nicht admin-konfigurierbar. Die Direktive wird vom Server je Ausgabeformat (Plain-Text/Markdown/HTML) automatisch aus Request-Schema, Host, PathBase und Zielpfad erzeugt.

## Besondere Konfigurationsbereiche

### Health-Checks

`/health/live` und `/health/ready` sind ohne Konfiguration aktiv und anonym erreichbar; sie haben keine eigenen Einstellungen. Verhalten, Plugin-Semantik und Empfehlungen zur Freigabe am Reverse-Proxy stehen in [Docs/install.md](install.md#health-checks-und-monitoring). `ApplicationUpdates:HealthTimeoutSeconds` hat damit nichts zu tun: Der Wert begrenzt nur die Lock-Bewertung des Updaters.

### Ladebalken

Bei der Navigation (Klicks auf Navigationslinks oder Absenden von Formularen) wird ein schmaler, farbiger Ladebalken unterhalb der Navigationsleiste angezeigt. Der Balken erscheint sofort bei Benutzerinteraktionen, nutzt eine zufällig gewählte Farbe aus der konfigurierten Farbpalette und animiert sich mit einer linearen Bewegung von rechts nach links (Sweep-Effekt). Er wird ausgeblendet, sobald die Navigation abgeschlossen ist oder ein Sicherheits-Timeout ausläuft.

Das Feature ist standardmässig aktiviert (`LoadingBar:Enabled: true`), kann aber global deaktiviert werden. Bei aktiviertem `prefers-reduced-motion` (Systemeinstellung) wird die Bewegung durch einen statischen, farbigen Balken ersetzt. Details zu allen `LoadingBar:*`-Parametern, Beispielen und der Problembehandlung stehen in [Docs/help/loading-bar-configuration.md](help/loading-bar-configuration.md).

### Programmupdates und Update-Backups

Die Anwendung bindet `msTools.Updater` als externe Update-Komponente ein. Administratoren sehen den Update-Status in den Einstellungen und können dort Prüfung, Download und Installation auslösen. Vor einer Installation erstellt das `BeforeInstall`-Event ein Update-Backup im konfigurierten Zielverzeichnis und wendet die konfigurierte Aufbewahrungsanzahl an. Schlägt das Backup fehl, wird die Installation abgebrochen. Details stehen in [Docs/help/application-updates.md](help/application-updates.md).

### Google-Credentials

Die Google-Credentials werden nicht als Datei im Projekt abgelegt und nicht in Build-Ausgaben kopiert. Sie werden zur Laufzeit bevorzugt über die Umgebungsvariablen `GOOGLE_GEMINI_API_KEY` und `GOOGLE_APPLICATION_CREDENTIALS` oder alternativ über die Konfigurationssektion `GoogleCredentials` bereitgestellt. URL-basierte KI-Importe können allein mit Gemini-API-Key arbeiten; Fotoimporte benötigen für Google Vision eine lesbare Service-Account-Datei und zusätzlich Gemini-Authentifizierung. Details zur lokalen Einrichtung stehen in [Docs/development-guide.md](development-guide.md), Details zum Produktionsbetrieb in [Docs/deployment-guide.md](deployment-guide.md).
