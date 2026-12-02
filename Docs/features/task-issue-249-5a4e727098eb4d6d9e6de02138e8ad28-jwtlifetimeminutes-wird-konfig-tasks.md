# Tasks: `Jwt:LifetimeMinutes` wird konfiguriert, aber im Code nicht gelesen

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Interface | `IJwtSigningKeyProvider` um `TimeSpan TokenLifetime { get; }` erweitern (`Rezepte.Web/Security/JwtSigningKeyProvider.cs`) | Offen | — |
| 2 | Logik | `JwtSigningKeyProvider`: `DefaultTokenLifetimeMinutes`-Konstante (480), `TokenLifetime`-Eigenschaft und Auflösung von `Jwt:LifetimeMinutes` im Konstruktor implementieren (Default bei fehlendem Wert) | Offen | — |
| 3 | Validierung | `JwtSigningKeyProvider`: ungültiger `Jwt:LifetimeMinutes`-Wert (nicht ganzzahlig oder ≤ 0) → `InvalidOperationException` beim Start, in allen Umgebungen | Offen | — |
| 4 | Logik | `TokenService.CreateToken`: `expires` (Zeile 74) und `IMemoryCache`-TTL (Zeile 78) auf `_signingKeyProvider.TokenLifetime` umstellen | Offen | — |
| 5 | Konfiguration | `Rezepte.Web/appsettings.json`: `Jwt:LifetimeMinutes` von `43200` auf `480` setzen | Offen | — |
| 6 | Kommentar | `SessionTokenController` (Zeile 26): Kommentar „kurzlebiges JWT" neutral korrigieren (Lebensdauer konfigurierbar) | Offen | — |
| 7 | Tests | `StubJwtSigningKeyProvider` in `TokenServiceTests` um setzbare `TokenLifetime`-Eigenschaft erweitern (Default 480 min) | Offen | — |
| 8 | Tests | `TokenServiceTests`: neuen Test für konfigurierte Lebensdauer (`exp`-Claim + Cache-TTL via `MemoryCache` mit `FixedTimeProvider`) hinzufügen | Offen | — |
| 9 | Tests | `JwtSigningKeyProviderTests`: Tests für konfigurierten Wert, Default bei fehlendem Schlüssel und Theory für ungültige Werte (Fail-fast) hinzufügen; `BuildConfiguration`-Helper um `lifetimeMinutes`-Parameter erweitern | Offen | — |
| 10 | Tests | `TokenServiceTests.CreateToken_ShouldIssueSignedTokenWithIdentityClaims`: 8-h-Assertion gegen die Stub-Lifetime (480 min) asserten statt Literal | Offen | — |
| 11 | Doku | `Docs/configuration.md` (Zeile 11): `Jwt:LifetimeMinutes` präzisieren — Einheit Minuten, Default 480, Wirkung auf `exp` + Cache-TTL, Fehlverhalten, `Jwt__LifetimeMinutes` | Offen | — |
| 12 | Doku | `Docs/help/auth-windows.md` (Zeile 26): Provider-Beschreibung um `Jwt:LifetimeMinutes` ergänzen | Offen | — |
| 13 | Verifikation | Build (Release) + deterministische Testlane `dotnet test Rezepte.Tests --filter "Category!=OsInterface"` ausführen | Offen | — |
