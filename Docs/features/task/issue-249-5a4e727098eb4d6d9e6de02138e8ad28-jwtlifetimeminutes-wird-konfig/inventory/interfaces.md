# Interfaces

## `IJwtSigningKeyProvider`
Datei: `Rezepte.Web/Security/JwtSigningKeyProvider.cs` (Zeilen 9–19)

Zentrale Auflösungsstelle für `Jwt:*`-Konfiguration. Wird in `ServiceCollectionExtensions.AddRezepteServices` (Zeile 71) einmalig instanziiert und als Singleton registriert (Zeile 72); Konsumenten sind `TokenService` (per DI) und die JWT-Bearer-Validierung (direkt, Zeilen 135–139).

| Member | Typ | Zweck |
|--------|-----|-------|
| `Key` | `byte[]` | Abgeleiteter 256-Bit-Signaturschlüssel (SHA-256 über `Jwt:Key`-Secret). |
| `Issuer` | `string` | Token-Aussteller; wird für Ausstellung (`TokenService`) und Validierung (`TokenValidationParameters.ValidIssuer`) verwendet. |
| `Audience` | `string` | Token-Zielgruppe; ebenfalls für Ausstellung und Validierung. |

Hinweis: Es existiert **keine** Lifetime-Eigenschaft — weder im Interface noch in der Implementierung.

Implementierungen/Verwendungen:
- `JwtSigningKeyProvider` — einzige Produktiv-Implementierung (`sealed`).
- `StubJwtSigningKeyProvider` — private Test-Implementierung in `Rezepte.Tests/Services/TokenServiceTests.cs` (Zeilen 162–169), implementiert `Key`/`Issuer`/`Audience`.
- `TokenValidationParameters` in `ServiceCollectionExtensions` (Zeilen 132–140) liest `Issuer`, `Audience`, `Key` direkt beim Start.
- `TokenService` erhält den Provider per Konstruktorinjektion.

## `ITokenService`
Datei: `Rezepte.Web/Services/TokenService.cs` (Zeilen 12–28)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CreateToken` | `string userId`, `string username`, `bool isAdmin = false` | `string` | Erstellt signiertes JWT, legt es im `IMemoryCache` unter `token:{userId}` ab und gibt es zurück. |
| `GetToken` | `string userId` | `string?` | Liest das gecachte JWT für einen Benutzer; `null` bei Cache-Miss. |

Implementierung: `TokenService` (Singleton, `services.AddSingleton<ITokenService, TokenService>()` in `ServiceCollectionExtensions` Zeile 153).

Aufrufer: `SessionTokenController.GetToken`, `SessionController.Login`, `CircuitAuthHandler.SendAsync`, `ApiAuthHandler.SendAsync` (nur `GetToken`; laut `Docs/help/auth-windows.md` nicht mehr in Verwendung), `ImageCropper.razor`, `SettingsControllerShareLinkValidityTests` (Integrationstest-Hilfsmethode).
