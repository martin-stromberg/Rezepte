# Konfiguration — JWT-Secret und verwandte Schlüssel

## `Rezepte.Web/appsettings.json` (Zeilen 9–14)

| Schlüssel | Wert | Gelesen von | Anmerkung |
|-----------|------|-------------|-----------|
| `Jwt:Key` | `""` (leer, Zeile 10) | `JwtSigningKeyProvider` Zeile 51 | Kein Secret im Repository; leerer Wert löst in Production den Fail-fast aus |
| `Jwt:Issuer` | `"rezepte"` (Zeile 11) | `JwtSigningKeyProvider` Zeile 46 | Default identisch (`DefaultIssuer`, Zeile 33) |
| `Jwt:Audience` | `"rezepte.api"` (Zeile 12) | `JwtSigningKeyProvider` Zeile 47 | Default identisch (`DefaultAudience`, Zeile 34) |
| `Jwt:LifetimeMinutes` | `43200` (Zeile 13) | **wird im Code nicht gelesen** | Nebenbefund: `TokenService` nutzt hart codierte 8 h (Zeile 74); der Wert ist in `Docs/configuration.md` Zeile 11 dokumentiert, hat aber keine Wirkung |

`Rezepte.Web/appsettings.Development.json` enthält keine `Jwt`-Sektion — Development erzeugt den ephemeralen Schlüssel.

## Umgebungsvariablen / Secret-Bereitstellung

| Variable | Verwendet an | Zweck |
|----------|--------------|-------|
| `Jwt__Key` | Fehlermeldung des Providers (Zeile 57), `Docs/install.md` (systemd-Units), `RezepteAppFixture` Zeile 229, `scripts/screenshots/generate-screenshots.js` Zeile 95 | Standard-Bereitstellungsweg des Secrets über die ASP.NET-Core-Umgebungsvariablen-Konfigurationsquelle |
| `Jwt:Key` via `UseSetting` | `SqliteFileWebApplicationFactory` Zeile 38 | Test-Secret für In-Process-Integrationstests (`"integration-test-signing-key-0123456789"`) |

Test-/Tool-Secrets im Repository (bekannte, nicht produktive Werte — kein Fallback im Produktivpfad):
- `integration-test-signing-key-0123456789` — `SqliteFileWebApplicationFactory` Zeile 38
- `browser-test-signing-key-0123456789` — `RezepteAppFixture` Zeile 27 (`TestJwtSigningKey`)
- `screenshots-signing-key-0123456789` — `scripts/screenshots/generate-screenshots.js` Zeile 95
- `unit-test-signing-secret-0123456789` — `TokenServiceTests` Zeile 19 (`ConfiguredKey`)
- `new string('k', 32)` / `another-secret` — `JwtSigningKeyProviderTests` Zeile 58, `TokenServiceTests` Zeile 138

## Gültigkeitsregeln des Secrets (Stand im Code)

- Pflicht außerhalb Development (`!IsDevelopment()`): Fehlen/Ungültigkeit → `InvalidOperationException` beim Start.
- Abgelehnte Werte: `null`, leer/Whitespace, `JWT_KEY` (Groß-/Kleinschreibung egal), Länge < 32 Zeichen.
- Akzeptierte Werte werden per `SHA256.HashData(UTF8)` auf einen 256-Bit-`SymmetricSecurityKey` abgebildet (Signatur `HmacSha256`).

## Konfigurationsquellen mit Bezug zur Anforderung

- Generische Secret-Store-Optionen (Kubernetes Secrets, Vault, Cloud-Secret-Manager, systemd-Umgebungsvariablen) sind in `Docs/deployment-guide.md` Zeilen 9–14 benannt; `EnvironmentFile=` dort Zeilen 50–64.
- Keine konfigurierbare Übergangs-/Grace-Period-Validierung vorhanden (`IssuerSigningKey` einzeln gesetzt) — entspricht dem Scope-Ausschluss.
