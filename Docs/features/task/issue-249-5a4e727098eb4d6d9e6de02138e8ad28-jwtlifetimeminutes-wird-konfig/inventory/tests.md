# Tests

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-12-02 19:21:06 +0100 (2026-12-02T18:21:06Z) — Testläufe bis ca. 19:26 +0100
- Branch und Commit-ID: `task/issue-249-5a4e727098eb4d6d9e6de02138e8ad28-jwtlifetimeminutes-wird-konfig` @ `f188c578b5662c6fd5aa944af5e9fcd7b8208e2b` („Security F-03: Integritaet geladener Import-Plugins sicherstellen (#250)")
- Uncommittete Änderungen im getesteten Stand: nur das neue (untracked) Verzeichnis `Docs/features/task/issue-249-…-jwtlifetimeminutes-wird-konfig/` mit `requirement.md` — keine Quellcode-Änderungen
- Testumgebung und Runtime-/SDK-Versionen: Windows (DESKTOP-CM8OBSG), .NET SDK 11.0.100 (`global.json` pinnt 11.0.100), net11.0, xUnit.v3 4.0.3 über VSTest (`IsTestingPlatformApplication=false`), Release-Konfiguration, Playwright-Chromium lokal gecacht
- Ermittelte Testsuiten und Quellen der Testbefehle: `.github/workflows/staging-ci.yml` / `pr-staging-ci.yml` und `Docs/help/os-interface-tests.md` — deterministische Lane `Rezepte.Tests --filter "Category!=OsInterface"` (blockierend), Umgebungslane `Rezepte.Tests --filter "Category=OsInterface"` + `Rezepte.Tests.Browser` (best-effort). `README.md` Zeile 68 nennt generisch `dotnet test`.

### Testläufe

Vorbereitung (alle erfolgreich, Exit 0): `dotnet restore Rezepte.sln`, `dotnet build Rezepte.Web/Rezepte.Web.csproj --configuration Release --no-restore`, `dotnet build Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-restore`, `dotnet build Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-restore` (publiziert `Rezepte.Web` als MSBuild-Nebeneffekt).

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Unit-Tests (deterministisch) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface"` | Repo-Root | 0 | 850 | 0 | 2 | [baseline-unittests-nosi.trx](test-results/baseline-unittests-nosi.trx) |
| Unit-Tests (OsInterface) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category=OsInterface"` | Repo-Root | 0 | 15 | 0 | 0 | [baseline-unittests-osinterface.trx](test-results/baseline-unittests-osinterface.trx) |
| Browser-Tests | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build` | Repo-Root | 0 | 51 | 0 | 0 | [baseline-browser.trx](test-results/baseline-browser.trx) |

### Nachgewiesene bestehende Testfehler

Keine — in allen drei Läufen ist kein Test fehlgeschlagen (`failed="0"` im TRX-Counter des deterministischen Laufs; die anderen TRX enthalten ausschließlich `Passed`).

### Testlücken und Ausführungsprobleme

- 2 übersprungene Tests im deterministischen Lauf (xUnit-`Assert.SkipUnless`): `PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive` und `…_ShouldWarn_WhenGroupOrOthersWritable` — Grund: „Unix file modes are not supported on Windows." (reine Unix-Berechtigungstests, auf dieser Windows-Umgebung per Konvention nicht ausführbar).
- Nebenläufige Logmeldungen „TempDirectoryCleanup: … could not be deleted … Access denied" in beiden `Rezepte.Tests`-Läufen — betreffen nur die Aufräumroutine, nicht die Testergebnisse.
- Coverage-Gate (CI: ≥ 70 % Linienabdeckung via `--collect:"XPlat Code Coverage"` + ReportGenerator) wurde lokal nicht erhoben; für die Bestandsaufnahme nicht erforderlich, im CI-Lauf aber Teil des Gates.
- Keine Infrastruktur-/Build-Fehler; alle drei Suiten vollständig ausgeführt.

## Testklassen

### `TokenServiceTests` (`Rezepte.Tests/Services/TokenServiceTests.cs`)
- `CreateToken_ShouldIssueSignedTokenWithIdentityClaims` — Signatur, Issuer `rezepte`, Audience `rezepte.api`, Identity-Claims; **`ValidTo ≈ UtcNow + 8h` (Zeile 63) — die einzige Stelle, die die hart kodierte Lebensdauer explizit assertet.**
- `CreateToken_ShouldNotAddAdminRoleByDefault` — kein `role`-Claim ohne `isAdmin`.
- `CreateToken_ShouldAddAdminRoleForAdmins` — `role=Admin` bei `isAdmin: true`.
- `CreateToken_ShouldCacheTokenPerUser` — Ablage unter `token:{userId}`, `GetToken`-Abruf.
- `CreateToken_ShouldReplaceCachedTokenForSameUser` — Cache-Überschreibung bei erneutem Aufruf.
- `GetToken_ShouldReturnNullForUnknownUser` — `null` bei Cache-Miss.
- `CreateToken_ShouldSignWithDerivedKeyOnly` — Token mit anderem Secret nicht validierbar.
- `CreateToken_TokenSignedWithRotatedOutKey_ShouldBeRejected` — Rotationstest aus #57.
- Kein Test prüft die Cache-TTL von `IMemoryCache` (nur Vorhandensein des Eintrags) und kein Test bezieht `Jwt:LifetimeMinutes` ein.

### `JwtSigningKeyProviderTests` (`Rezepte.Tests/Security/JwtSigningKeyProviderTests.cs`)
- `Constructor_ThrowsOutsideDevelopment_WhenSecretIsMissingOrWeak` (Theory: `null`, `""`, `"JWT_KEY"`, `"too-short-secret"`) — Fail-fast für `Jwt:Key`.
- `Constructor_GeneratesEphemeralKeyInDevelopment_WhenSecretIsMissing` — ephemerer 32-Byte-Schlüssel, pro Instanz neu.
- `Constructor_UsesConfiguredSecretIssuerAndAudience` — konfigurierte `Jwt:Issuer`/`Jwt:Audience` werden übernommen.
- Keine Tests für `Jwt:LifetimeMinutes` (Parsing, Default, Fehlverhalten).

### `JwtSecretHygieneTests` (`Rezepte.Tests/Security/JwtSecretHygieneTests.cs`)
- `ShippedAppSettings_ShouldNotContainAUsableJwtKey` — parst die eingecheckte `appsettings.json`; prüft nur `Jwt:Key`, nicht `LifetimeMinutes`. **Achtung:** Entfernen/Ändern des `Jwt`-Abschnitts ist von diesem Test indirekt betroffen, da er die Datei einliest.

### `CircuitAuthHandlerTests` (`Rezepte.Tests/Services/CircuitAuthHandlerTests.cs`)
- Nutzt `Mock<ITokenService>` (Zeilen 58, 80, 119) mit `CreateToken`-Setups; testet das Bearer-Header-Verhalten, nicht die Token-Lebensdauer.

### `SettingsControllerShareLinkValidityTests` (`Rezepte.Tests/Controllers/SettingsControllerShareLinkValidityTests.cs`)
- Hilfsmethode `CreateAuthenticatedClient` (Zeilen 130–137) holt `ITokenService` aus dem Factory-DI-Container und erzeugt ein JWT für authentifizierte Requests — indirekt von der tatsächlichen Token-Lebensdauer abhängig (kurze Testlaufzeiten, keine Lifetime-Assertion).

## Hilfsmethoden

### `TokenServiceTests` (private Helfer, `Rezepte.Tests/Services/TokenServiceTests.cs`)
- `CreateSut(out IMemoryCache cache, string key)` — baut `MemoryCache` + `TokenService` mit `StubJwtSigningKeyProvider`.
- `ReadValidatedToken(string jwt, string signingKey)` / `ReadValidatedToken(string jwt, IJwtSigningKeyProvider)` — validiert das JWT mit `TokenValidationParameters` (`ValidateLifetime = true`, `ClockSkew = Zero`) und liefert `JwtSecurityToken`.
- `StubJwtSigningKeyProvider(string secret)` — private Klasse (Zeilen 162–169), implementiert `IJwtSigningKeyProvider` mit `Key` (SHA-256 des Secrets), `Issuer = "rezepte"`, `Audience = "rezepte.api"`. **Müsste bei Interface-Erweiterung um eine Lifetime-Eigenschaft mit angepasst werden.**

### `JwtSigningKeyProviderTests` (private Helfer, `Rezepte.Tests/Security/JwtSigningKeyProviderTests.cs`)
- `BuildConfiguration(string? secret)` — `IConfiguration` via `AddInMemoryCollection` mit `Jwt:Key`.
- `TestHostEnvironment` — private `IHostEnvironment`-Implementierung mit setzbarem `EnvironmentName`.

### `SqliteFileWebApplicationFactory` (`Rezepte.Tests/TestSupport/SqliteFileWebApplicationFactory.cs`)
- `WebApplicationFactory` für Integrationstests; `ConfigureWebHost` setzt Environment `Production`, `Jwt:Key = "integration-test-signing-key-0123456789"` und eine Temp-SQLite-Connection. `Jwt:LifetimeMinutes` wird nicht gesetzt.
