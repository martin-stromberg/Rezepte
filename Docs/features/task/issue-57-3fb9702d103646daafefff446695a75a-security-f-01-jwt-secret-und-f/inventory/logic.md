# Logik — JWT-Signierschlüssel und Token-Lebenszyklus

## `JwtSigningKeyProvider`
Datei: `Rezepte.Web/Security/JwtSigningKeyProvider.cs` (Zeilen 25–81, `sealed`, implementiert `IJwtSigningKeyProvider`)

| Member | Sichtbarkeit | Kurzbeschreibung |
|--------|-------------|------------------|
| `PlaceholderKey` (Konstante, Zeile 28) | `public const string` | Wert `"JWT_KEY"` — Platzhalter aus `appsettings.json`, wird als „nicht konfiguriert" behandelt |
| `MinimumKeyLength` (Konstante, Zeile 31) | `public const int` | `32` — Mindestlänge eines konfigurierten Secrets in Zeichen |
| `JwtSigningKeyProvider(IConfiguration, IHostEnvironment)` (Zeilen 41–64) | `public` ctor | Liest `Jwt:Issuer`/`Jwt:Audience` (Defaults `rezepte`/`rezepte.api`, Zeilen 33–34, 46–49) und `Jwt:Key` (Zeile 51). Ungültiges Secret: außerhalb Development `InvalidOperationException` (Zeilen 54–58), in Development ephemeraler 32-Byte-Schlüssel via `RandomNumberGenerator` (Zeile 60). Leitet den Signaturschlüssel per `SHA256.HashData(UTF8(secret))` ab (Zeile 63) |
| `Key` (Zeile 67) | `public` | Abgeleiteter 256-Bit-Signaturschlüssel (`byte[]`) |
| `Issuer` (Zeile 70) | `public` | Token-Aussteller |
| `Audience` (Zeile 73) | `public` | Token-Empfänger |
| `IsUsableSecret(string?)` (Zeilen 75–80) | `private static` | Lehnt `null`/leer/Whitespace, `PlaceholderKey` (OrdinalIgnoreCase) und Werte `< MinimumKeyLength` ab |

Aufgerufen von: `ServiceCollectionExtensions.AddRezepteServices` (Zeile 70) — direkt bei der Service-Registrierung, dadurch Fail-fast beim Anwendungsstart vor `app.Run()`.

## `TokenService`
Datei: `Rezepte.Web/Services/TokenService.cs` (Zeilen 33–93, implementiert `ITokenService`; registriert als Singleton in `ServiceCollectionExtensions` Zeile 152)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `TokenService(IMemoryCache, IJwtSigningKeyProvider)` (Zeilen 43–47) | `public` ctor | Speichert Cache und Signing-Key-Provider |
| `CreateToken(string userId, string username, bool isAdmin = false)` (Zeilen 56–80) | `public` | Erzeugt JWT mit `SigningCredentials(new SymmetricSecurityKey(_signingKeyProvider.Key), SecurityAlgorithms.HmacSha256)` (Zeile 59); Claims: `NameIdentifier`, `Name`, optional `Role = "Admin"` (Zeilen 60–68); `expires` = `UtcNow + 8 h` (Zeile 74), Issuer/Audience aus dem Provider; JWT per `IMemoryCache` unter `token:{userId}` für 8 h abgelegt (Zeile 78) |
| `GetToken(string userId)` (Zeilen 87–90) | `public` | Liest den gecachten JWT des Benutzers |
| `TokenKey(string userId)` (Zeile 92) | `private static` | Cache-Schlüssel `token:{userId}` |

Aufgerufen von: `SessionController.Login`, `SessionTokenController.GetToken`, `CircuitAuthHandler`, `ApiAuthHandler` (siehe unten).

## `ServiceCollectionExtensions.AddRezepteServices`
Datei: `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` (Zeilen 39–247)

JWT-relevante Abschnitte:

| Zeilen | Inhalt |
|--------|--------|
| 70–71 | Konstruktion von `JwtSigningKeyProvider` und Registrierung als `IJwtSigningKeyProvider`-Singleton — hier schlägt der Produktivstart ohne gültiges Secret fehl |
| 93–128 | `AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(...)` — Cookie-Schema ist Default; API-Pfade antworten 401/403 statt Redirect |
| 129–140 | `AddJwtBearer(JwtBearerDefaults.AuthenticationScheme)` mit `TokenValidationParameters`: `ValidateIssuer`/`ValidateAudience`/`ValidateIssuerSigningKey = true`, `ValidIssuer`/`ValidAudience` aus dem Provider, einzelner `IssuerSigningKey = new SymmetricSecurityKey(provider.Key)` (Zeile 138) — Single-Key-Validierung, kein `IssuerSigningKeyResolver`, keine Dual-Key-Phase |
| 152 | `AddSingleton<ITokenService, TokenService>()` |

## Token-Aussteller und -Verwender (Kontext, kein Schlüsselzugriff)

| Klasse | Datei | Rolle |
|--------|-------|-------|
| `SessionController.Login` | `Rezepte.Web/Controllers/SessionController.cs` Zeilen 30–60 | `POST /api/session/login`: Cookie-SignIn + `tokens.CreateToken(...)` (Zeile 57) — JWT wird im Cache abgelegt |
| `SessionController.Logout` | `Rezepte.Web/Controllers/SessionController.cs` Zeilen 70–74 | `POST /api/session/logout`: Cookie-SignOut; Cache-Eintrag des JWT verfällt mit dem Prozess/der Cache-Laufzeit |
| `SessionTokenController.GetToken` | `Rezepte.Web/Controllers/SessionTokenController.cs` Zeilen 31–46 | `GET /api/session/token` (Cookie-autorisiert): stellt neuen JWT aus und gibt ihn im JSON-Body zurück |
| `ApiAuthHandler` | `Rezepte.Web/Services/ApiAuthHandler.cs` Zeilen 31–44 | `DelegatingHandler`: setzt `Authorization: Bearer` aus `ITokenService.GetToken(userId)` für serverseitige API-Aufrufe im HttpContext |
| `CircuitAuthHandler` | `Rezepte.Web/Services/CircuitAuthHandler.cs` Zeilen 36–69 | `DelegatingHandler` für Blazor-Circuits: holt gecachtes Token oder erzeugt eines via `CreateToken` (Zeilen 58–62) und setzt den Bearer-Header |
| `AuthController.Register` | `Rezepte.Web/Controllers/AuthController.cs` Zeilen 33–96 | `POST /api/auth/register`: Registrierung ohne Token-Ausstellung |

## JWT-geschützte Controller (Verwender der Validierung)

Alle API-Controller nutzen `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]` (teils kombiniert mit Cookie-Schema, teils mit `Roles = "Admin"`): `AdminExportCleanupController`, `AdminExportsController`, `AdminUsersController`, `CalendarController`, `CookbooksController`, `ExportsController`, `ImportTestController`, `JobsController`, `RecipesController`, `SettingsController`, `UpdatesController`, `UserExportFilesController`, `UserStatsController`, `UsersController` (Dateien unter `Rezepte.Web/Controllers/`).

## `Program.cs`
Datei: `Rezepte.Web/Program.cs`

| Zeile | Inhalt |
|-------|--------|
| 75 | `builder.Services.AddRezepteServices(builder.Configuration, builder.Environment)` — der `InvalidOperationException`-Wurf des Providers bricht den Start hier ab, vor `builder.Build()` (Zeile 77) und `app.Run()` (Zeile 153) |

Abonnierte/publizierte Events: Keine domain-Events im JWT-Pfad; `TokenService` publiziert keine Events, `JwtSigningKeyProvider` abonniert keine.
