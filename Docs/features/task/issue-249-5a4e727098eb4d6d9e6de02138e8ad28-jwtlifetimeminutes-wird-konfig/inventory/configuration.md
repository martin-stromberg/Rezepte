# Konfiguration und Dokumentation

## `Rezepte.Web/appsettings.json`
Datei: `Rezepte.Web/appsettings.json` (Zeilen 9–14)

```json
"Jwt": {
  "Key": "",
  "Issuer": "rezepte",
  "Audience": "rezepte.api",
  "LifetimeMinutes": 43200
}
```

| Schlüssel | Wert | Gelesen von |
|-----------|------|-------------|
| `Jwt:Key` | `""` (leer = nicht konfiguriert) | `JwtSigningKeyProvider` Zeile 51 |
| `Jwt:Issuer` | `rezepte` | `JwtSigningKeyProvider` Zeile 46 (Default identisch) |
| `Jwt:Audience` | `rezepte.api` | `JwtSigningKeyProvider` Zeile 47 (Default identisch) |
| `Jwt:LifetimeMinutes` | `43200` (= 30 Tage) | **niemand — wirkungslos** |

Weitere `appsettings*.json`-Dateien mit `Jwt`-Sektion: keine (nur `Rezepte.Web/appsettings.json` enthält den Abschnitt; Test-Infrastruktur setzt `Jwt:Key` programmatisch via `SqliteFileWebApplicationFactory` Zeile 38).

Umgebungsvariable gemäß Konvention: `Jwt__LifetimeMinutes` — ebenfalls nirgends gelesen.

## `Docs/configuration.md`
Datei: `Docs/configuration.md`

- Zeile 10: `Jwt:Key` — ausführlich dokumentiert (Pflicht außerhalb Development, ≥ 32 Zeichen, Rotation via `Docs/install.md`).
- Zeile 11: `| Jwt:Issuer, Jwt:Audience, Jwt:LifetimeMinutes | JWT-Basiskonfiguration. Issuer und Audience werden zum Ausstellen und Validieren der Tokens verwendet (Standard: rezepte bzw. rezepte.api). |` — `LifetimeMinutes` steht zwar in der Schlüsselliste, die Beschreibung nennt aber nur Issuer/Audience; Einheit, Default und Wirkung des Lifetime-Schlüssels sind **nicht** beschrieben. Einheit „Minuten" ergibt sich nur aus dem Schlüsselnamen.

## `Docs/help/auth-windows.md`
Datei: `Docs/help/auth-windows.md`

- Zeile 26: verweist auf `Rezepte.Web/Security/JwtSigningKeyProvider.cs` — „löst `Jwt:Key`/`Jwt:Issuer`/`Jwt:Audience` auf und leitet den Signaturschlüssel für die API-Tokens ab". Keine Erwähnung von `LifetimeMinutes`.
- Zeile 34: `ApiAuthHandler` als nicht mehr verwendet markiert.
- Zeile 35: dokumentiert `Jwt:Key`-Bereitstellung und Rotation; kein Lifetime-Bezug.

## `Docs/Anforderungskatalog.md`

- FR-004: JWT-Bearer-Auth für API, `ITokenService` erzeugt HS256-Token.
- NFR-002: Schlüsselstärke (SHA-256 → 256 Bit).
- AUTH-004/INF-001: Token-Ausstellung beim Login / Token für Browser-Uploads.
- Kein Eintrag zur Token-Lebensdauer.

## Weitere Feststellungen

- `JwtOptions` existiert nicht. Vorhandene Optionsklassen (`Rezepte.Web/Configuration/`): `AIOptions`, `ApplicationUpdateOptions`, `GoogleCredentialsOptions`, `ImageOptions`, `LoadingBarOptions`, `LoadingBarSettings`, `PluginIntegrityOptions`, `PluginUpdateOptions`, `RestoreValidationOptions`, `UpdateBackupOptions` — alle über `services.Configure<T>(configuration.GetSection("…"))` in `AddRezepteServices` gebunden.
- `Rezepte.Tests/TestSupport/SqliteFileWebApplicationFactory.cs` Zeile 38 setzt für Integrationstests `Jwt:Key` (Production-Umgebung); `Jwt:LifetimeMinutes` wird nicht gesetzt.
- Suche nach `LifetimeMinutes` im gesamten Repository: nur `appsettings.json`, `Docs/configuration.md`, Issue-/Anforderungsdokumente. Kein C#-Code liest den Schlüssel.
