# Tests — Bestand und Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): 2026-11-30, ca. 04:55–05:10 Uhr (+01:00, CET)
- Branch und Commit-ID: `task/issue-57-3fb9702d103646daafefff446695a75a-security-f-01-jwt-secret-und-f` @ `a6c3a7f2f9c8726c4b4a483fae88222985ca4038` („fix: Blazor-Analyseregeln BL0010/BL0012/BL0013/BL0016 bereinigen und NoWarn-Unterdrückung entfernen (#246)")
- Uncommittete Änderungen im getesteten Stand: nur das untracked Verzeichnis `Docs/features/task/issue-57-3fb9702d103646daafefff446695a75a-security-f-01-jwt-secret-und-f/` (requirement.md, todo.md, inventory-Artefakte) — keine Änderungen an Produktivcode oder Tests
- Testumgebung und Runtime-/SDK-Versionen: Windows (Git Bash), .NET SDK `11.0.100` (global.json: `11.0.100`, rollForward `latestFeature`), installierte SDKs 10.0.404 + 11.0.100, Playwright-Browser lokal installiert (`~/AppData/Local/ms-playwright`: chromium-1200/1228/1234/1248/1255)
- Ermittelte Testsuiten und Quellen der Testbefehle: `Docs/testing.md` und `.github/workflows/pr-staging-ci.yml`. Drei automatisierte Suiten: `Rezepte.Tests` in zwei Lanes (deterministisch `Category!=OsInterface`; umgebungssensitiv `Category=OsInterface`) und `Rezepte.Tests.Browser` (Playwright gegen publishte Anwendung). `Rezepte.Tests.PluginFixture` ist eine Hilfs-Plugin-Assembly (keine eigene Suite), `Rezepte.Updater.TestHost` ist ein manueller Test-Host (Exe, kein Testprojekt).

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Deterministische Lane | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --logger "trx;LogFileName=inventory-baseline-deterministic.trx" --logger "console;verbosity=normal"` | Repository-Root | 0 | 779 | 0 | 0 | [TRX](test-results/inventory-baseline-deterministic.trx) |
| OsInterface-Teilmenge | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category=OsInterface" --logger "trx;LogFileName=inventory-baseline-osinterface.trx" --logger "console;verbosity=normal"` | Repository-Root | 0 | 15 | 0 | 0 | [TRX](test-results/inventory-baseline-osinterface.trx) |
| Browser-Suite | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build --logger "trx;LogFileName=inventory-baseline-browser.trx" --logger "console;verbosity=normal"` | Repository-Root | 0 | 45 | 0 | 0 | [TRX](test-results/inventory-baseline-browser.trx) |

Vorbereitende Build-Schritte (alle Exit-Code 0): `dotnet build Rezepte.Web/Rezepte.Web.csproj --configuration Release`, `dotnet build Rezepte.Tests/Rezepte.Tests.csproj --configuration Release`, `dotnet publish Rezepte.Web/Rezepte.Web.csproj --configuration Release` (Voraussetzung der Browser-Fixture), `dotnet build Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release`.

TRX-Zähler (maschinell aus den Berichten): deterministisch `total=779 executed=779 passed=779`, OsInterface `total=15 executed=15 passed=15`, Browser `total=45 executed=45 passed=45` — keine `notExecuted`-Einträge.

### Nachgewiesene bestehende Testfehler

Keine. Alle 839 ausgeführten Tests bestanden; es wurden keine fehlgeschlagenen Tests nachgewiesen.

### Testlücken und Ausführungsprobleme

- Erster Build-Versuch von `Rezepte.Tests` ohne vorherigen `Rezepte.Web`-Build schlug fehl (`ISettingsService` nicht gefunden in `Rezepte.Import.Plugins.AIFoto`) — dokumentierte Build-Order-Falle: Die AI-Plugin-Projekte referenzieren `Rezepte.Web.dll` per `HintPath` (`Rezepte.Import.Plugins.AIFoto.csproj` Zeilen 27–31); die CI baut `Rezepte.Web` daher zuerst. Nach dem `Rezepte.Web`-Build lief alles durch. Kein Produktiv-/Testcode-Fehler.
- `TempDirectoryCleanup`-Warnungen im Lauf (Temp-Plugin-Verzeichnisse ließen sich wegen geladener Assemblies nicht sofort löschen) — bekannte Best-Effort-Cleanup-Meldungen, kein Test schlug deshalb fehl.
- Kein Test wurde übersprungen oder abgebrochen; keine deaktivierten Tests in den JWT-relevanten Suiten festgestellt.

## Testklassen (JWT-bezogen)

### `JwtSigningKeyProviderTests`
Datei: `Rezepte.Tests/Security/JwtSigningKeyProviderTests.cs`

- `Constructor_ThrowsOutsideDevelopment_WhenSecretIsMissingOrWeak` (Theory, Zeilen 18–31) — Fail-fast in `Environments.Production` für `null`, `""`, `JWT_KEY`, `too-short-secret` → `InvalidOperationException`
- `Constructor_GeneratesEphemeralKeyInDevelopment_WhenSecretIsMissing` (Zeilen 36–47) — Dev-Schlüssel: 32 Byte, zwei Provider-Instanzen erzeugen verschiedene Schlüssel (ephemer)
- `Constructor_UsesConfiguredSecretIssuerAndAudience` (Zeilen 52–69) — konfiguriertes Secret/Issuer/Audience werden übernommen, `Key` hat 32 Byte

### `TokenServiceTests`
Datei: `Rezepte.Tests/Services/TokenServiceTests.cs`

- `CreateToken_ShouldIssueSignedTokenWithIdentityClaims` (Zeilen 46–59) — Token validierbar, Issuer/Audience/`nameid`/`unique_name`-Claims, `ValidTo` ≈ +8 h
- `CreateToken_ShouldNotAddAdminRoleByDefault` (Zeilen 64–72)
- `CreateToken_ShouldAddAdminRoleForAdmins` (Zeilen 77–85)
- `CreateToken_ShouldCacheTokenPerUser` (Zeilen 90–101)
- `CreateToken_ShouldReplaceCachedTokenForSameUser` (Zeilen 106–115)
- `GetToken_ShouldReturnNullForUnknownUser` (Zeilen 121–126)
- `CreateToken_ShouldSignWithDerivedKeyOnly` (Zeilen 131–140) — Token unter `ConfiguredKey` wird bei Validierung mit `another-secret` abgelehnt (`SecurityTokenException`). **Abdeckung „falscher Schlüssel" vorhanden**; der Rotation-Fall (unter altem Schlüssel signiert → Validierung mit neuem Schlüssel schlägt fehl) ist mechanisch identisch, aber nicht als Rotationsszenario benannt — Lücke zu Akzeptanzkriterium 4.

### `SettingsControllerShareLinkValidityTests` (Integration der Bearer-Validierung)
Datei: `Rezepte.Tests/Controllers/SettingsControllerShareLinkValidityTests.cs`

- `CreateAuthenticatedClient` (Zeilen 130–137) — erzeugt über das `ITokenService` der `SqliteFileWebApplicationFactory` einen echten JWT und ruft die Admin-API mit `Bearer`-Header auf; deckt die `AddJwtBearer`-Validierungskette integrativ ab (403 für Nicht-Admin, 204/200 für Admin)

### `CircuitAuthHandlerTests`
Datei: `Rezepte.Tests/Services/CircuitAuthHandlerTests.cs`

- `GetToken`/„Caches new token"-Tests (Zeilen 58–128) — `ITokenService` gemockt; prüft Token-Nutzung/-Erzeugung im Circuit-Auth-Handler, kein Signaturbezug

### `FlakyConventionTests` / `DeploymentDocumentationTests`
- `DeploymentDocumentationTests.InstallDocumentation_ShouldDescribeRuntimeRequirementsAndCorrectEntrypoint` (`Rezepte.Tests/Deployment/DeploymentDocumentationTests.cs` Zeilen 20–35) — sichert Inhalte von `Docs/install.md` ab; relevant, wenn die Rotationsdoku dort ergänzt wird (Test benennt Pflichtinhalte, blockiert Ergänzungen nicht)

## Hilfsmethoden / Testinfrastruktur

### `SqliteFileWebApplicationFactory`
Datei: `Rezepte.Tests/TestSupport/SqliteFileWebApplicationFactory.cs`
- `ConfigureWebHost` (Zeilen 35–40) — Environment `Production`, `Jwt:Key` = `"integration-test-signing-key-0123456789"` per `UseSetting` (Zeile 38): belegt, dass In-Process-Tests in Production-Umgebung ein explizites Secret setzen
- `CreateAnonymousClient` (Zeilen 31–32) — Client ohne Redirect-Folge für Auth-Checks

### `RezepteAppFixture` (Browser-Suite)
Datei: `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`
- `TestJwtSigningKey` (Zeile 27) — `"browser-test-signing-key-0123456789"`
- `StartApplicationProcess` (Zeilen 211–258) — startet `Rezepte.Web` als Kindprozess mit `ASPNETCORE_ENVIRONMENT=Production` und `Jwt__Key`-Umgebungsvariable (Zeile 229): der Produktiv-Startpfad inkl. Fail-fast-Prüfung wird real durchlaufen
- `GetEnvironmentOverrides` (Zeilen 147–150) — Erweiterungspunkt für Fixture-Varianten (`ConfiguredRezepteAppFixture`, `PluginSettingsAppFixture`, `PluginWorkspaceAppFixture`, `RegisterTestsAppFixture`)
- `ResolveApplicationDllPath` (Zeilen 446–488) — erwartet Publish unter `Rezepte.Web/bin/<Configuration>/<tfm>/publish/`, sonst Skip/Abbruch

### `StubJwtSigningKeyProvider`
Datei: `Rezepte.Tests/Services/TokenServiceTests.cs` (Zeilen 142–149)
- `private sealed` Implementierung von `IJwtSigningKeyProvider`; `Key` = `SHA256(UTF8(secret))` — bildet die Produktiv-Ableitung nach, Issuer/Audience fest `rezepte`/`rezepte.api`

### `TestHostEnvironment`
Datei: `Rezepte.Tests/Security/JwtSigningKeyProviderTests.cs` (Zeilen 78–85)
- `private sealed` `IHostEnvironment`-Stub zur Steuerung von `EnvironmentName` (Production/Development) in Provider-Tests

### Weitere relevante Test-Assets
- `Rezepte.Tests/TestHelpers/EnvironmentVariableScope.cs`, `RepositoryPaths.cs`, `TempDirectoryCleanup.cs` — generische Helfer (Env-Vars scoped setzen, Repo-Pfade, Temp-Bereinigung)
- `Rezepte.Tests.Browser/Infrastructure/ConfiguredRezepteAppFixture.cs` — Fixture-Basis für Env-Overrides (z. B. könnte ein Rotationsszenario über Kindprozess-Neustart mit anderem `Jwt__Key` abgebildet werden; Stand jetzt: kein solcher Test)

## Sonstige Belege für Secret-Setzung

- `scripts/screenshots/generate-screenshots.js` Zeile 95 — setzt `Jwt__Key` für den Screenshot-Kindprozess (`ASPNETCORE_ENVIRONMENT=Production`)
