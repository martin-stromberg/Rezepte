# Logik und Aufrufer

## `TokenService`
Datei: `Rezepte.Web/Services/TokenService.cs`

Implementiert `ITokenService`; Singleton. Abhängigkeiten: `IMemoryCache`, `IJwtSigningKeyProvider` (Konstruktorinjektion).

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `TokenService(IMemoryCache, IJwtSigningKeyProvider)` | public | Konstruktor, speichert Cache und Signing-Key-Provider. |
| `CreateToken(string, string, bool)` | public | Erstellt JWT (HS256) mit `nameid`-, `unique_name`- und optional `role=Admin`-Claim; legt JWT im `IMemoryCache` ab. **Zeile 74:** `expires: DateTime.UtcNow.AddHours(8)` (hart kodiert, steuert `exp`-Claim). **Zeile 78:** `_cache.Set(TokenKey(userId), jwt, TimeSpan.FromHours(8))` (hart kodiert, Cache-TTL). `notBefore`/`issuedAt` = `UtcNow`. Issuer/Audience/Key kommen aus `IJwtSigningKeyProvider`. |
| `GetToken(string)` | public | Cache-Lesezugriff auf `token:{userId}`; `null` bei Miss. |
| `TokenKey(string)` | private static | Cache-Schlüsselschema `token:{userId}`. |

Keine Events abonniert oder publiziert.

## `JwtSigningKeyProvider`
Datei: `Rezepte.Web/Security/JwtSigningKeyProvider.cs` (Zeilen 25–81)

`sealed`, implementiert `IJwtSigningKeyProvider`. Wird **nicht per DI erzeugt**, sondern in `AddRezepteServices` (Zeile 71) direkt mit `IConfiguration` + `IHostEnvironment` instanziiert — die Fail-fast-Prüfung läuft damit beim Anwendungsstart.

| Member | Sichtbarkeit | Kurzbeschreibung |
|--------|-------------|------------------|
| `PlaceholderKey` (`"JWT_KEY"`) | public const | Marker-Wert für „nicht konfiguriert". |
| `MinimumKeyLength` (`32`) | public const | Mindestlänge des konfigurierten Secrets. |
| `JwtSigningKeyProvider(IConfiguration, IHostEnvironment)` | public | Liest `Jwt:Issuer`/`Jwt:Audience` (Defaults `rezepte`/`rezepte.api` bei leerem Wert) und `Jwt:Key`. Ungültiger Key → `InvalidOperationException` außerhalb Development (Fail-fast); in Development ephemerer Zufallsschlüssel. **`Jwt:LifetimeMinutes` wird nicht gelesen.** |
| `Key`, `Issuer`, `Audience` | public get | Siehe Interface-Dokumentation. |
| `IsUsableSecret(string?)` | private static | Prüft Secret auf nicht-leer, nicht-Platzhalter, Mindestlänge. |

## `ServiceCollectionExtensions`
Datei: `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `AddRezepteServices(IServiceCollection, IConfiguration, IHostEnvironment)` | public static | Zentrale DI-Registrierung, aufgerufen aus `Program.cs` Zeile 75. JWT-relevant: Zeilen 42–49 binden Optionsklassen via `services.Configure<…>(configuration.GetSection(…))` — **keine `Jwt`-Sektion gebunden, keine `JwtOptions`** (Muster für eine mögliche `JwtOptions`-Bindung ist vorhanden: `ImageOptions`, `AIOptions`, `PluginUpdateOptions` u. a. unter `Rezepte.Web/Configuration/`). Zeile 71 instanziiert `JwtSigningKeyProvider`, Zeile 72 registriert ihn als Singleton. Zeilen 130–141: `AddJwtBearer` mit `ValidateIssuer`/`ValidateAudience`/`ValidateIssuerSigningKey = true`; **`ValidateLifetime` nicht gesetzt (Default: aktiv), kein `ClockSkew`**. Zeile 105: Cookie-`ExpireTimeSpan = 8 h` + `SlidingExpiration` (Website-Session, laut Anforderung außerhalb des Scope). Zeile 151: `AddMemoryCache()`. Zeile 153: `AddSingleton<ITokenService, TokenService>()`. |

## `SessionTokenController`
Datei: `Rezepte.Web/Controllers/SessionTokenController.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SessionTokenController(ITokenService)` | public | Konstruktor mit Null-Check. |
| `GetToken()` | public | `GET /api/session/token`, `[Authorize]` (Cookie-Auth). Ruft `_tokenService.CreateToken(userId, username, isAdmin)` auf — **jeder Aufruf erzeugt ein neues Token** und ersetzt den Cache-Eintrag. Zeile 26 enthält den deutschen Inline-Kommentar „Liefert ein kurzlebiges JWT für clientseitige Uploads" — bei 30-Tage-Laufzeit fachlich falsch. |

## `SessionController`
Datei: `Rezepte.Web/Controllers/SessionController.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Login(...)` | public | `POST /api/session/login`, Rate-Limited. Ruft nach erfolgreicher Anmeldung `tokens.CreateToken(user.Id, user.Username, user.IsAdmin)` auf (Zeile 57) und setzt das Website-Cookie (`ExpiresUtc = UtcNow.AddDays(8)` bei `IsPersistent`, Zeile 53 — Cookie-Lebensdauer, außerhalb des Scope). |
| `Logout(...)` | public | `POST /api/session/logout`; entfernt nur das Cookie, **nicht** den Cache-Eintrag oder das JWT. |

## `CircuitAuthHandler`
Datei: `Rezepte.Web/Services/CircuitAuthHandler.cs`

Scoped `DelegatingHandler` des internen `ApiClient`. `SendAsync` (Zeilen 36–69) ermittelt den Benutzer aus `HttpContext.User` oder `AuthenticationStateProvider` (BL0013-Fallback), ruft `ITokenService.GetToken(userId)` auf und erzeugt bei Cache-Miss per `CreateToken` ein neues Token; hängt `Authorization: Bearer` an.

## `ApiAuthHandler`
Datei: `Rezepte.Web/Services/ApiAuthHandler.cs`

`DelegatingHandler`, der nur `GetToken` nutzt (kein `CreateToken`-Fallback). Laut `Docs/help/auth-windows.md` Zeile 34 nicht mehr in Verwendung; in `ServiceCollectionExtensions` nicht registriert (nur `CircuitAuthHandler`, Zeile 157).

## `ImageCropper` (Blazor-Komponente)
Datei: `Rezepte.Web/Components/Shared/ImageCropper.razor` (Zeilen 110–139)

Ruft im `@code`-Block `TokenService.GetToken`/`CreateToken` auf, um ein Upload-JWT für den clientseitigen Fetch zu erzeugen (mit Kommentar „CreateToken caches token in TokenService", Zeile 124). Bei Fehler Fallback auf Client-Storage.
