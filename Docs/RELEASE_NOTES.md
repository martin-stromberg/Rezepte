# Release Notes

## Important Notes Before Update

- `Jwt:LifetimeMinutes` is now actually applied: a value already configured in your deployment takes effect with this update, and an invalid value (not a positive integer) prevents the application from starting — missing or empty values fall back to the default of 480 minutes (8 hours).
- Import plugins are now integrity-checked on load (SHA-256 manifest, `PluginIntegrity:Mode` defaults to `Enforce`): manually deployed plugins without a manifest are rejected until an administrator approves them once in the plugin management — set `PluginIntegrity:Mode` to `Audit` for a staged migration of existing deployments.
- Signed-in sessions are now checked against the current user data: removing the admin role, deleting a user or changing the password ends existing sessions of that user immediately (open pages lose the sign-in within at most `AuthCookie:ValidationInterval`, default 1 minute). Existing sessions remain valid after the update; the database migration (`Users.SecurityVersion`) runs automatically.
- The sign-in cookie lifetime is now configured via `AuthCookie:Lifetime` (default 8 days, sliding — the lifetime that was effectively applied before); zero or negative values for `AuthCookie:Lifetime` or `AuthCookie:ValidationInterval` prevent the application from starting.
- Framework-dependent installations: application updates do not update the server's .NET runtimes — keep `Microsoft.NETCore.App` and `Microsoft.AspNetCore.App` on the latest .NET 11 patch (currently `11.0.1`, a security release). The self-contained release packages already bundle runtime `11.0.1`.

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
- Hardened URL import against server-side request forgery: redirects are followed manually and every target is validated again (at most `RemoteContent:MaxRedirects`, default 5; HTTPS-to-HTTP redirects are rejected), connections to local or private addresses are blocked at connection time (also after DNS changes), and downloads are limited to `RemoteContent:MaxResponseBytes` (default 50 MiB) and `RemoteContent:RequestTimeout` (default 30 seconds).
- The image URL recognized by the AI import is validated like user-provided URLs and limited to `Images:MaxSizeBytes` and `Images:AllowedContentTypes`; URL import errors no longer return remote error bodies or internal exception messages to the client.
- Sessions are invalidated after admin role removal, user deletion or password change; logout removes the cached API token immediately, and API tokens are issued from the current user data instead of the cookie claims.
- Updated to the .NET 11.0.1 security patch level: all direct Microsoft .NET 11 packages are on `11.0.1`, and the release pipeline verifies before packaging that both self-contained packages (`linux-x64`, `win-x64`) bundle the newest .NET 11 security runtime.
- Bootstrap, Bootstrap Icons and Cropper.js are now served by the application itself instead of external CDNs (`cdn.jsdelivr.net`, `unpkg.com`); the browser no longer contacts third-party hosts for scripts, styles or fonts.

## Wichtige Hinweise vor dem Update

- `Jwt:LifetimeMinutes` wird jetzt tatsächlich ausgewertet: ein bereits konfigurierter Wert wird mit diesem Update wirksam, und ein ungültiger Wert (keine positive ganze Zahl) verhindert den Anwendungsstart — fehlende oder leere Werte fallen auf den Standard von 480 Minuten (8 Stunden) zurück.
- Import-Plugins werden beim Laden jetzt integritätsgeprüft (SHA-256-Manifest, `PluginIntegrity:Mode` standardmäßig `Enforce`): manuell abgelegte Plugins ohne Manifest werden zurückgewiesen, bis ein Administrator sie einmalig in der Pluginverwaltung freigibt — für eine gestufte Migration bestehender Installationen `PluginIntegrity:Mode` auf `Audit` setzen.
- Angemeldete Sitzungen werden jetzt gegen den aktuellen Benutzerstand geprüft: Entzug der Admin-Rolle, Löschen eines Benutzers oder Passwortwechsel beenden bestehende Sitzungen dieses Benutzers sofort (offene Seiten verlieren die Anmeldung spätestens nach `AuthCookie:ValidationInterval`, Standard 1 Minute). Bestehende Sitzungen bleiben nach dem Update gültig; die Datenbankmigration (`Users.SecurityVersion`) läuft automatisch.
- Die Lebensdauer des Anmelde-Cookies wird jetzt über `AuthCookie:Lifetime` eingestellt (Standard 8 Tage, gleitend — die bisher tatsächlich geltende Dauer); Werte von 0 oder kleiner für `AuthCookie:Lifetime` oder `AuthCookie:ValidationInterval` verhindern den Anwendungsstart.
- Framework-abhängige Installationen: Ein Anwendungsupdate aktualisiert die .NET-Runtimes des Servers nicht — `Microsoft.NETCore.App` und `Microsoft.AspNetCore.App` auf dem neuesten .NET-11-Patchstand halten (aktuell `11.0.1`, ein Sicherheits-Release). Die self-contained Release-Pakete bringen die Runtime `11.0.1` bereits mit.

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
- URL-Import gegen Server-Side Request Forgery gehärtet: Weiterleitungen werden manuell verfolgt und jedes Ziel erneut geprüft (höchstens `RemoteContent:MaxRedirects`, Standard 5; Weiterleitungen von HTTPS auf HTTP werden abgelehnt), Verbindungen zu lokalen oder privaten Adressen werden beim Verbindungsaufbau blockiert (auch nach DNS-Änderungen), und Downloads sind auf `RemoteContent:MaxResponseBytes` (Standard 50 MiB) und `RemoteContent:RequestTimeout` (Standard 30 Sekunden) begrenzt.
- Die vom KI-Import erkannte Bild-URL wird wie eine Benutzer-URL geprüft und auf `Images:MaxSizeBytes` und `Images:AllowedContentTypes` begrenzt; Fehler beim URL-Import geben keine Fehlertexte der Gegenseite oder interne Exception-Meldungen mehr an den Client aus.
- Sitzungen werden nach Entzug der Admin-Rolle, Löschen des Benutzers oder Passwortwechsel ungültig; Logout entfernt das gecachte API-Token sofort, und API-Tokens werden aus dem aktuellen Benutzerstand statt aus den Cookie-Claims ausgestellt.
- .NET-11.0.1-Sicherheitspatchstand: Alle direkten Microsoft-.NET-11-Pakete stehen auf `11.0.1`, und die Release-Pipeline prüft vor dem Paketieren, dass beide self-contained Pakete (`linux-x64`, `win-x64`) die neueste .NET-11-Sicherheits-Runtime enthalten.
- Bootstrap, Bootstrap Icons und Cropper.js werden jetzt von der Anwendung selbst statt von externen CDNs (`cdn.jsdelivr.net`, `unpkg.com`) ausgeliefert; der Browser kontaktiert für Scripts, Styles und Fonts keine Drittanbieter mehr.
