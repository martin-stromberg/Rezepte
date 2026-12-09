# Release Notes

## Important Notes Before Update

- `Jwt:LifetimeMinutes` is now actually applied: a value already configured in your deployment takes effect with this update, and an invalid value (not a positive integer) prevents the application from starting — missing or empty values fall back to the default of 480 minutes (8 hours).
- Import plugins are now integrity-checked on load (SHA-256 manifest, `PluginIntegrity:Mode` defaults to `Enforce`): manually deployed plugins without a manifest are rejected until an administrator approves them once in the plugin management — set `PluginIntegrity:Mode` to `Audit` for a staged migration of existing deployments.

## What's New

- Fixed file/photo upload when importing new recipes behind a reverse proxy with a path prefix (e.g. `https://example.com/rezepte`) — uploads no longer fail with "Error while copying content to a stream"; the import is now processed in-process instead of via an HTTP self-call through the public proxy URL.
- Extended request diagnostics in the application log (host, scheme, `PathBase`, content type and length per request) to simplify troubleshooting reverse-proxy setups.
- Configurable API token lifetime via `Jwt:LifetimeMinutes` (minutes; default 480 = 8 hours, effective behavior unchanged) — the value controls both the JWT `exp` claim and the server-side token cache.
- Integrity verification for import plugins: only SHA-256-verified plugin artifacts are loaded; unverifiable or tampered plugins show an error status in the plugin management.
- Admin approval flow for manually deployed plugins — fingerprint display and confirmation dialog in the plugin management; integrity status and approval persist across restarts.
- Provenance for plugins installed from GitHub sources: release asset digests are verified on download and the installed hashes are recorded; restrictive file permissions for the `plugins/` directory are documented in the installation guide.
- Documented procedure for rotating the JWT signing key (`Jwt:Key`/`Jwt__Key`) in the installation guide — replacing the key and restarting the service immediately invalidates all previously issued tokens.
- Fixed a silent degradation to anonymous authentication in interactive circuits — search, owner toolbar, shopping list, and upload token now correctly use the signed-in user's authentication state.
- Fatal application log events are now flushed to disk more reliably after the `Serilog.Sinks.File` 8.0.0 upgrade; logging configuration, daily rolling and seven-day retention remain unchanged.

## Wichtige Hinweise vor dem Update

- `Jwt:LifetimeMinutes` wird jetzt tatsächlich ausgewertet: ein bereits konfigurierter Wert wird mit diesem Update wirksam, und ein ungültiger Wert (keine positive ganze Zahl) verhindert den Anwendungsstart — fehlende oder leere Werte fallen auf den Standard von 480 Minuten (8 Stunden) zurück.
- Import-Plugins werden beim Laden jetzt integritätsgeprüft (SHA-256-Manifest, `PluginIntegrity:Mode` standardmäßig `Enforce`): manuell abgelegte Plugins ohne Manifest werden zurückgewiesen, bis ein Administrator sie einmalig in der Pluginverwaltung freigibt — für eine gestufte Migration bestehender Installationen `PluginIntegrity:Mode` auf `Audit` setzen.

## Neuerungen

- Datei-/Foto-Upload beim Import neuer Rezepte hinter einem Reverse-Proxy mit Pfad-Präfix (z. B. `https://example.com/rezepte`) behoben — Uploads scheitern nicht mehr mit „Error while copying content to a stream"; der Import wird nun in-process verarbeitet statt über einen HTTP-Selbstaufruf durch die öffentliche Proxy-URL.
- Erweiterte Request-Diagnose im Anwendungsprotokoll (Host, Scheme, `PathBase`, Content-Type und -Länge je Request) zur vereinfachten Fehlersuche bei Reverse-Proxy-Setups.
- Konfigurierbare API-Token-Lebensdauer über `Jwt:LifetimeMinutes` (Minuten; Standard 480 = 8 Stunden, effektives Verhalten unverändert) — der Wert steuert sowohl den `exp`-Claim des JWT als auch die serverseitige Token-Ablage.
- Integritätsprüfung für Import-Plugins: nur per SHA-256 verifizierte Plugin-Artefakte werden geladen; nicht verifizierbare oder manipulierte Plugins erscheinen mit Fehlerstatus in der Pluginverwaltung.
- Admin-Freigabefluss für manuell abgelegte Plugins — Fingerprint-Anzeige und Bestätigungsdialog in der Pluginverwaltung; Integritätsstatus und Freigabe bleiben über Neustarts erhalten.
- Provenance für aus GitHub-Quellen installierte Plugins: Release-Asset-Digests werden beim Download geprüft und die installierten Hashes protokolliert; restriktive Dateirechte für das `plugins/`-Verzeichnis sind in der Installationsanleitung dokumentiert.
- Dokumentierte Prozedur zum Rotieren des JWT-Signierschlüssels (`Jwt:Key`/`Jwt__Key`) in der Installationsanleitung — Schlüsseltausch und Dienstneustart machen alle zuvor ausgestellten Tokens sofort ungültig.
- Stille Degradation auf „anonym" in interaktiven Circuits behoben — Suche, Owner-Toolbar, Einkaufsliste und Upload-Token nutzen nun korrekt den Authentifizierungszustand des angemeldeten Benutzers.
- `Fatal`-Ereignisse des Anwendungsprotokolls werden nach der Umstellung auf `Serilog.Sinks.File` 8.0.0 zuverlässiger auf den Datenträger geschrieben; Logging-Konfiguration, tägliche Rollierung und siebentägige Retention bleiben unverändert.
