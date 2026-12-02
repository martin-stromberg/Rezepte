# Bestandsaufnahme: `Jwt:LifetimeMinutes` wird konfiguriert, aber im Code nicht gelesen

Bestandsaufnahme der JWT-Token-Erzeugung und -Konfiguration in `Rezepte.Web` bezogen auf Issue #249 (Nebenbefund aus #57, Security F-01).

## Zusammenfassung

- `Jwt:LifetimeMinutes` ist in `Rezepte.Web/appsettings.json` auf `43200` gesetzt und in `Docs/configuration.md` dokumentiert, wird aber **im gesamten Produktivcode nicht gelesen** — eine Suche nach `LifetimeMinutes` findet außer `appsettings.json` und Dokumentation keine Fundstelle.
- `TokenService.CreateToken` (`Rezepte.Web/Services/TokenService.cs`) kodiert die Token-Lebensdauer an **zwei** Stellen hart auf 8 Stunden: `expires: DateTime.UtcNow.AddHours(8)` (JWT-`exp`-Claim, Zeile 74) und `_cache.Set(..., TimeSpan.FromHours(8))` (`IMemoryCache`-TTL, Zeile 78).
- `JwtSigningKeyProvider` löst nur `Jwt:Key`, `Jwt:Issuer` und `Jwt:Audience` auf; `IJwtSigningKeyProvider` hat keine Lifetime-Eigenschaft. Eine `JwtOptions`-Klasse existiert nicht; das Options-Muster (`services.Configure<…>(configuration.GetSection(…))` in `AddRezepteServices`) ist für andere Sektionen etabliert.
- Weitere Aufrufer von `ITokenService.CreateToken`/`GetToken`: `SessionTokenController.GetToken`, `SessionController.Login`, `CircuitAuthHandler.SendAsync`, `ImageCropper.razor`. `ApiAuthHandler` nutzt `GetToken`, ist laut `Docs/help/auth-windows.md` nicht mehr in Verwendung.
- `IJwtSigningKeyProvider` hat genau drei Implementationsstellen: `JwtSigningKeyProvider` (Produktivcode), `StubJwtSigningKeyProvider` (privat in `TokenServiceTests`), `Mock<ITokenService>`-basierte Stubs in `CircuitAuthHandlerTests` betreffen nur `ITokenService`, nicht den Provider.
- Die JWT-Bearer-Validierung in `ServiceCollectionExtensions` setzt `ValidateLifetime` nicht explizit (Default: aktiv) und definiert kein `ClockSkew`.
- Nebenbefund außerhalb des Scope: `SessionController.Login` setzt für persistente Cookies `ExpiresUtc = UtcNow.AddDays(8)` (Zeile 53); Cookie-`ExpireTimeSpan` 8 h in `ServiceCollectionExtensions` Zeile 105 — beide sind laut Anforderung explizit nicht Teil der Änderung.
- Dokumentationsinkonsistenz bestätigt: `Docs/configuration.md` Zeile 11 führt `Jwt:LifetimeMinutes` in einer gemeinsamen Zeile mit Issuer/Audience, beschreibt aber nur deren Wirkung.

Test-Ausgangszustand: Alle drei Testsuiten sind grün — `Rezepte.Tests` deterministische Lane 850/852 bestanden (2 unter Windows übersprungene Unix-Modus-Tests), OsInterface-Lane 15/15, `Rezepte.Tests.Browser` 51/51. Keine nachgewiesenen bestehenden Testfehler. Nachweis: [Tests](inventory/tests.md).

## Details

- [Interfaces](inventory/interfaces.md)
- [Logik und Aufrufer](inventory/logic.md)
- [Konfiguration und Dokumentation](inventory/configuration.md)
- [Tests](inventory/tests.md)
