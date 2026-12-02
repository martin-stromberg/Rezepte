# Übersetzte Anforderung: `Jwt:LifetimeMinutes` wird konfiguriert, aber im Code nicht gelesen

Issue: martin-stromberg/Rezepte#249 — Nebenbefund aus #57 (Security F-01).

## Fachliche Zusammenfassung

Der Konfigurationsschlüssel `Jwt:LifetimeMinutes` ist in `Rezepte.Web/appsettings.json` gesetzt (43200 Minuten = 30 Tage) und in `Docs/configuration.md` dokumentiert, wird aber im Code nirgends gelesen. `TokenService.CreateToken` codiert die Token-Lebensdauer hart auf 8 Stunden — sowohl für den JWT-`exp`-Claim als auch für die TTL des Token-Eintrags im `IMemoryCache`. Konfiguration, Dokumentation und tatsächliches Verhalten sind damit inkonsistent und müssen in Einklang gebracht werden: entweder durch Verdrahten des konfigurierten Werts oder durch Entfernen/Kennzeichnen des wirkungslosen Schlüssels.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein ausgestelltes API-Zugangstoken (JWT) inklusive seines Cache-Eintrags — erzeugt in `TokenService.CreateToken`, abrufbar u. a. über `SessionTokenController.GetToken` (`GET /api/session/token`) und validiert durch die JWT-Bearer-Authentifizierung in `ServiceCollectionExtensions.AddRezepteServices` (`ValidateLifetime` ist per Default aktiv).
- **Auslösende Ereignisse:** Authentifizierter Aufruf von `SessionTokenController.GetToken` (Cookie-Auth) sowie jeder weitere Aufrufer von `ITokenService.CreateToken`; die Validierung greift bei jedem API-Request mit Bearer-Token.
- **Erwartete Wirkung:** Der in `Jwt:LifetimeMinutes` konfigurierte Wert bestimmt die Gültigkeitsdauer ausgestellter Tokens — sichtbar als `exp`-Claim des JWT und als Lebensdauer des gecachten Tokens. Alternativ (Option B): Der Schlüssel ist aus Konfiguration und Dokumentation entfernt, sodass keine wirkungslose Konfiguration suggeriert wird. In beiden Fällen stimmen Doku, Konfiguration und Verhalten überein.
- **Umgang mit fehlenden Objekten:** `Jwt:LifetimeMinutes` kann zur Laufzeit fehlen oder ungültig sein. Umgang ist vor Umsetzung zu klären (siehe Offene Fragen): Default auf die bisherigen 8 Stunden oder Fail-fast analog `Jwt:Key`. Fehlende/ungültige Werte dürfen auf keinen Fall stillschweigend zu einer anderen als der dokumentierten Lebensdauer führen.
- **Scope-Ausschlüsse:**
  - Keine Änderung der Cookie-Authentifizierung (`ExpireTimeSpan` 8 Stunden, `SlidingExpiration` in `ServiceCollectionExtensions`) — die betrifft nur die Weboberflächen-Session, nicht das API-JWT.
  - Keine Änderung an Signaturschlüssel, Issuer oder Audience (`Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` — behandelt in #57).
  - Kein Token-Refresh-, Revocation- oder mehrstufiges Token-Lifetime-Konzept (z. B. unterschiedliche Lebensdauer für `exp` und Cache-TTL) — beide Stellen nutzen denselben Wert.
  - Keine Änderung der tatsächlichen Ziel-Lebensdauer ohne explizite Entscheidung (siehe Offene Fragen) — ein reines Verdrahten auf 43200 Minuten verlängert die Token-Gültigkeit von 8 Stunden auf 30 Tage und ist eine sicherheitsrelevante Verhaltensänderung, kein reiner Bugfix.

## Betroffene Klassen und Komponenten

- **Interfaces:**
  - `IJwtSigningKeyProvider` (`Rezepte.Web/Security/JwtSigningKeyProvider.cs`) — ggf. um eine Lifetime-Eigenschaft zu erweitern (Option A/C).
  - Alternativ neu: `JwtOptions`-Bindung über `IOptions<JwtOptions>` im bestehenden Muster der Optionsklassen unter `Rezepte.Web/Configuration/` (z. B. `ImageOptions`, `PluginUpdateOptions`).
- **Logikklassen / Services:**
  - `TokenService` (`Rezepte.Web/Services/TokenService.cs`) — `CreateToken`: `expires: DateTime.UtcNow.AddHours(8)` und `_cache.Set(..., TimeSpan.FromHours(8))` auf den konfigurierten Wert umstellen.
  - `JwtSigningKeyProvider` (`Rezepte.Web/Security/JwtSigningKeyProvider.cs`) — ggf. Auflösung/Validierung von `Jwt:LifetimeMinutes` (analog der bestehenden Fail-fast-Logik für `Jwt:Key`).
  - `ServiceCollectionExtensions` (`Rezepte.Web/Extensions/ServiceCollectionExtensions.cs`) — ggf. Options-Registrierung (`services.Configure<JwtOptions>(configuration.GetSection("Jwt"))`).
- **Konfiguration:**
  - `Rezepte.Web/appsettings.json` — `Jwt:LifetimeMinutes` (aktuell 43200); Wert ggf. auf die fachlich gewünschte Dauer setzen oder Schlüssel entfernen (Option B).
- **UI-Komponenten / Controller:**
  - `SessionTokenController` (`Rezepte.Web/Controllers/SessionTokenController.cs`) — kein Code-Eingriff erwartet; konsumiert `ITokenService`. Achtung: Der Inline-Kommentar „kurzlebiges JWT" wird bei 30-Tage-Laufzeit fachlich falsch — ggf. präzisieren.
- **Tests:**
  - `Rezepte.Tests/Services/TokenServiceTests.cs` — Erwartung `ValidTo ≈ UtcNow + 8h` anpassen; neuer Test für konfigurierte Lebensdauer (inkl. Übereinstimmung von `exp` und Cache-TTL); `StubJwtSigningKeyProvider` ggf. um Lifetime erweitern.
  - `Rezepte.Tests/Security/JwtSigningKeyProviderTests.cs` — ggf. Tests für Parsing/Validierung/Default/Fehlverhalten von `Jwt:LifetimeMinutes`.
- **Dokumentation:**
  - `Docs/configuration.md` — Tabelleneintrag `Jwt:Issuer`, `Jwt:Audience`, `Jwt:LifetimeMinutes` präzisieren (Einheit Minuten, Default, Wirkung auf `exp` und Cache) oder Eintrag streichen/als ungenutzt kennzeichnen (Option B).
  - `Docs/help/auth-windows.md` — verweist auf `JwtSigningKeyProvider`; bei Erweiterung des Providers ggf. um Lifetime ergänzen.

## Implementierungsansatz

- **Option A — Konfiguration verdrahten:** `Jwt:LifetimeMinutes` beim Anwendungsstart einmalig auflösen (der Provider ist Singleton; TokenService ist Singleton) und als `TimeSpan` bereitstellen — entweder als neue Eigenschaft auf `IJwtSigningKeyProvider`/`JwtSigningKeyProvider` oder als eigene `JwtOptions`-Klasse via `services.Configure<JwtOptions>(configuration.GetSection("Jwt"))` nach dem bestehenden Options-Muster. In `TokenService.CreateToken` denselben Wert für `expires` und die `IMemoryCache`-TTL verwenden, damit der Cache-Eintrag weder vor noch nach Ablauf der JWT-Gültigkeit verschwindet.
- **Option B — Bereinigen:** `Jwt:LifetimeMinutes` aus `appsettings.json` entfernen und den Tabelleneintrag in `Docs/configuration.md` streichen oder als derzeit ungenutzt kennzeichnen; 8 Stunden bleiben Code-Default.
- **Option C — Verdrahten mit verhaltenserhaltendem Wert:** Wie Option A, aber den konfigurierten Wert auf 480 Minuten setzen, damit sich das bisherige Verhalten (8 Stunden) nicht ändert, die Konfigurierbarkeit aber wirksam ist.
- **Abhängigkeiten:** Kein neuer Mechanismus nötig — `JwtSigningKeyProvider` ist bereits die zentrale Auflösungsstelle für `Jwt:*`-Konfiguration und wird beim Start in `AddRezepteServices` instanziiert; `TokenService` erhält ihn per DI. Eine `JwtOptions`-Variante würde dem etablierten `IOptions`-Muster folgen.
- **Relevante Erweiterungspunkte:** `IJwtSigningKeyProvider` (Interface + einzige Implementierung + `StubJwtSigningKeyProvider` in Tests) oder neue Optionsklasse; `TokenService.CreateToken` (zwei Stellen); `Docs/configuration.md`.

## Konfiguration

Anwendungseinstellung (serverseitig, `appsettings.json` bzw. Umgebungsvariable `Jwt__LifetimeMinutes`), Abschnitt `Jwt` — konsistent zu den bestehenden Schlüsseln `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`. Einheit: Minuten. Eine Änderung wirkt auf neu ausgestellte Tokens; bereits ausgestellte Tokens behalten ihre ursprüngliche Gültigkeit. Bei Option A/C ist zu dokumentieren, dass der Wert sowohl den `exp`-Claim als auch die Cache-TTL des Session-Tokens steuert.

## Offene Fragen

- **Ziel-Lebensdauer:** Soll die effektive Token-Lebensdauer tatsächlich 43200 Minuten (30 Tage) betragen — oder ist der konfigurierte Wert selbst fraglich und die gewünschte Dauer eher die bisherigen 8 Stunden? Ein reines Verdrahten würde die Lebensdauer von 8 Stunden auf 30 Tage verlängern und ist damit eine sicherheitsrelevante Verhaltensänderung, kein reiner Bugfix.
- **Einbindungsweg:** Erweiterung von `IJwtSigningKeyProvider` (z. B. Eigenschaft `Lifetime`) oder neue `JwtOptions`-Bindung (`IOptions<…>`)? `JwtOptions` existiert aktuell nicht.
- **Fehlverhalten:** Wie soll mit einem fehlenden oder ungültigen Wert umgegangen werden — Default auf die bisherigen 8 Stunden oder Fail-fast analog `Jwt:Key`?
- **Optionswahl:** Welche der Optionen A (verdrahten, konfigurierter Wert bleibt), B (Schlüssel entfernen, 8 h fest) oder C (verdrahten mit 480 Minuten als verhaltenserhaltendem Wert) soll umgesetzt werden?

## Akzeptanzkriterien (aus dem Issue)

- Konfiguration, Dokumentation und tatsächliches Verhalten sind konsistent: Entweder wirkt `Jwt:LifetimeMinutes` auf die ausgestellten Tokens, oder der Schlüssel ist nicht mehr konfiguriert und dokumentiert.
- Bei Verdrahtung (Option A/C): JWT-`exp` und Memory-Cache-TTL nutzen denselben konfigurierten Wert; Tests belegen die konfigurierte Lebensdauer; `Docs/configuration.md` beschreibt Einheit und Wirkung korrekt.
