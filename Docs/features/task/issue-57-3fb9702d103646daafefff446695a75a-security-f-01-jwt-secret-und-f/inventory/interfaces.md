# Interfaces — JWT-Signierschlüssel und Token-Dienst

## `IJwtSigningKeyProvider`
Datei: `Rezepte.Web/Security/JwtSigningKeyProvider.cs` (Zeilen 9–19)

| Member | Parameter | Rückgabewert | Zweck |
|--------|-----------|--------------|-------|
| `Key` | — (Property) | `byte[]` | Abgeleiteter 256-Bit-Signaturschlüssel (SHA256-Hash des Secrets) |
| `Issuer` | — (Property) | `string` | Token-Aussteller |
| `Audience` | — (Property) | `string` | Token-Empfänger |

Implementiert von: `JwtSigningKeyProvider` (Produktivcode), `StubJwtSigningKeyProvider` (privat in `Rezepte.Tests/Services/TokenServiceTests.cs` Zeilen 142–149).
Verwendet von: `TokenService` (Konstruktor-Injektion), `ServiceCollectionExtensions.AddRezepteServices` (Validierungs-Setup).

## `ITokenService`
Datei: `Rezepte.Web/Services/TokenService.cs` (Zeilen 12–28)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CreateToken` | `string userId`, `string username`, `bool isAdmin = false` | `string` | Erzeugt signierten JWT (HS256) und legt ihn pro Benutzer im Cache ab |
| `GetToken` | `string userId` | `string?` | Liefert den gecachten JWT des Benutzers oder `null` |

Implementiert von: `TokenService` (Singleton, `ServiceCollectionExtensions` Zeile 152); in Tests per Moq gemockt (`CircuitAuthHandlerTests`).
Verwendet von: `SessionController`, `SessionTokenController`, `ApiAuthHandler`, `CircuitAuthHandler` sowie integrativ in `SettingsControllerShareLinkValidityTests` (über `factory.Services` aufgelöst).
