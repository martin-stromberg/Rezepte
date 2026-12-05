# Tests: Bestandsaufnahme und Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt der Ausgangszustandserfassung: 2026-12-05T10:26:17+01:00; konsolidierte Umgebungs-/Statusdatei während desselben unveränderten Arbeitsstands: 2026-12-05T10:37:03+01:00 ([environment.txt](test-results/environment.txt)).
- Branch und Commit-ID: `task/issue-254-534c3d9fe60a4302b26e1820c6e0d1da-dateiupload-hinter-reverse-pro`, `f188c578b5662c6fd5aa944af5e9fcd7b8208e2b` (Basis `staging`).
- Uncommittete Änderungen im getesteten Stand: ausschließlich das untracked Verzeichnis `Docs/features/task/issue-254-534c3d9fe60a4302b26e1820c6e0d1da-dateiupload-hinter-reverse-pro/` mit den Lifecycle-Dokumenten/Nachweisen; keine Produktiv- oder Testcodeänderungen.
- Testumgebung und Runtime-/SDK-Versionen: Windows 11 (`win-x64`, MSYS/Git Bash), .NET SDK 11.0.100, .NET Runtime/ASP.NET Core 11.0.0, PowerShell 7.6.10, Node.js v24.15.0; Details in [environment.txt](test-results/environment.txt). Die CI-Workflows laufen dagegen auf `ubuntu-latest`.
- Ermittelte Testsuiten und Quellen der Testbefehle:
  - `Docs/testing.md` Zeilen 11-23 und `Docs/help/os-interface-tests.md` Zeilen 34-48 beschreiben die Trennung in blockierende deterministische Lane und best-effort-`OsInterface`-/Browser-Lane.
  - `.github/workflows/pr-staging-ci.yml` und `.github/workflows/staging-ci.yml` enthalten die konkreten CI-Befehle für `Rezepte.Tests` (`Category!=OsInterface` mit Coverage), `Rezepte.Tests.Browser` und die `Category=OsInterface`-Teilmenge.
  - `Rezepte.Tests` ist ein xunit.v3-Projekt für `net11.0`; `Rezepte.Tests.Browser` nutzt Microsoft.Playwright 1.65.1 und einen echten Kestrel-Kindprozess der publizierten Anwendung.

## Wiederherstellung, Build und Voraussetzungen

| Schritt | Befehl | Arbeitsverzeichnis | Exit-Code | Ergebnis | Nachweis |
|---------|--------|--------------------|-----------|----------|----------|
| Restore | `dotnet restore Rezepte.sln` | Repositorywurzel | 0 | alle Projekte wiederhergestellt | [restore.log](test-results/restore.log) |
| Build | `dotnet build Rezepte.sln --configuration Release --no-restore` | Repositorywurzel | 0 | erfolgreich, 0 Warnungen, 0 Fehler | [build-release.log](test-results/build-release.log) |
| Publish für Browser-Tests | `dotnet publish Rezepte.Web/Rezepte.Web.csproj --configuration Release --no-restore` | Repositorywurzel | 0 | Publish nach `Rezepte.Web/bin/Release/net11.0/publish/` | [publish-web.log](test-results/publish-web.log) |
| Playwright-Chromium | `pwsh Rezepte.Tests.Browser/bin/Release/net11.0/playwright.ps1 install chromium` | Repositorywurzel | 0 | erfolgreich; keine Konsolenausgabe, Browser war offensichtlich bereits verfügbar bzw. Installation endete still | [playwright-install.log](test-results/playwright-install.log) |

## Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Deterministische Lane | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface" --collect:"XPlat Code Coverage" --logger "trx;LogFileName=inventory-baseline-deterministic.trx" --logger "console;verbosity=normal"` | Repositorywurzel | 0 | 850 | 0 | 2 | [test-deterministic.log](test-results/test-deterministic.log), [TRX](test-results/inventory-baseline-deterministic.trx), [Coverage](test-results/coverage-deterministic.cobertura.xml) |
| Browser-Lane | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build --logger "trx;LogFileName=inventory-baseline-browser.trx" --logger "console;verbosity=normal"` | Repositorywurzel | 0 | 51 | 0 | 0 | [test-browser.log](test-results/test-browser.log), [TRX](test-results/inventory-baseline-browser.trx) |
| `OsInterface`-Teilmenge von `Rezepte.Tests` | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category=OsInterface" --logger "trx;LogFileName=inventory-baseline-os-interface.trx" --logger "console;verbosity=normal"` | Repositorywurzel | 0 | 15 | 0 | 0 | [test-os-interface.log](test-results/test-os-interface.log), [TRX](test-results/inventory-baseline-os-interface.trx) |

Ergänzende Messgröße: Die Cobertura-Datei der deterministischen Lane meldet `line-rate=0.7583` (19.580 von 25.818 Zeilen); die CI-Schwelle von 70 % wäre mit diesem Lauf erreicht. Die Coverage-Zahl ist Windows-lokal ermittelt und nicht mit einem CI-Artefakt identisch.

## Nachgewiesene bestehende Testfehler

Es wurden keine bestehenden Testfehler nachgewiesen: Alle ausgeführten Tests in allen drei Läufen waren erfolgreich. Die Tabelle bleibt daher leer.

| Test-ID inkl. Testfall | Suite / Dateipfad | Fehlerbild / Fehlermeldung | Lauf und Nachweis |
|-----------------------|------------------|---------------------------|-------------------|
| — | — | — | — |

## Aktualisierung nach Fast-forward auf `5ef2712`

Alle oben dokumentierten Läufe, Zahlen und Nachweisdateien stammen vom Baseline-Commit `f188c57` und wurden nach dem Fast-forward auf `5ef2712` nicht erneut erzeugt. Das Delta erweiterte `Rezepte.Tests/Services/TokenServiceTests.cs` und `Rezepte.Tests/Security/JwtSigningKeyProviderTests.cs` um neue Testfälle zur konfigurierbaren Token-Lebensdauer (`Jwt:LifetimeMinutes`); die dokumentierte Zahl von 850 deterministischen Tests ist daher auf dem aktualisierten Stand nicht mehr exakt. Eine inhaltliche Änderung der Testinfrastruktur (Lanes, Fixtures, Factory, Browser-Setup) fand nicht statt; die unten genannten Testlücken bestehen unverändert fort.

## Testlücken und Ausführungsprobleme

- Zwei deterministische Tests wurden zur Laufzeit übersprungen bzw. im TRX als `NotExecuted` geführt, weil Unix-Dateimodi unter Windows nicht unterstützt werden:
  - `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable`
  - `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive`
  Nachweis: [inventory-baseline-deterministic.trx](test-results/inventory-baseline-deterministic.trx). Sie sind weder Erfolg noch Fehler.
- Das Konsolenlog der deterministischen Lane enthält mehrere `TempDirectoryCleanup`-Warnungen zu nicht löschbaren DLL-Dateien unter Windows. Diese Warnungen sind best-effort-Cleanup-Meldungen und veränderten den erfolgreichen Testausgang nicht; Nachweis: [test-deterministic.log](test-results/test-deterministic.log).
- Das Browser-Log enthält eine `TempDirectoryCleanup`-Warnung zu einer noch verwendeten SQLite-Datei; ebenfalls ohne Einfluss auf den erfolgreichen Testausgang; Nachweis: [test-browser.log](test-results/test-browser.log).
- Es existiert kein automatisierter Test, der `POST api/cookbooks/import-session/start-file` oder `POST api/cookbooks/{cookbookId}/import-session/start-file` mit einem Multipart-Body aufruft.
- Es existiert kein automatisierter Test der Anwendung mit gesetztem `PathBase` gegen `UsePathBase`; die Factory `SqliteFileWebApplicationFactory` setzt nur Environment, JWT-Key und Connection-String (`Rezepte.Tests/TestSupport/SqliteFileWebApplicationFactory.cs:35-40`). Die Browser-Fixtures können prinzipiell Environment-Overrides in den Kindprozess geben (`ConfiguredRezepteAppFixture.cs:8-23`), aber keine vorhandene Fixture nutzt `PathBase`.
- Die Browser-Suite enthält Rendering-/Dialog-Smoke-Tests, aber keinen End-to-end-Test des dateibasierten Imports über den `CreateRecipeDialog`; insbesondere wird kein Import-Multipart-Request an `start-file` ausgelöst.
- Es gibt keinen Browser- oder Integrationstest hinter einem echten Reverse-Proxy mit Pfad-Präfix. Die produktive Caddy-Konfiguration ist nur in `Docs/install.md` dokumentiert, nicht in der Testsuite abgebildet.

## Testklassen

### `Rezepte.Tests.Services.Import.ImportOrchestratorTests`

Datei: `Rezepte.Tests/Services/Import/ImportOrchestratorTests.cs`

- `StartImportAsync_ShouldUseActivePluginsInConfiguredOrder` — prüft Plugin-Reihenfolge beim Start.
- `StartImportAsync_ShouldStoreInitiatorUserId` — prüft die initiierende Benutzer-ID in der Session.
- `GetSessionForUser_ShouldHideSessionFromDifferentUser` — prüft nutzerbezogene Session-Isolation.
- `StartImportAsync_ShouldSupportInteractivePluginConfirmation` — prüft interaktive Bestätigungslogik.
- `Confirm_ShouldHideWaitingSessionFromDifferentUser` — prüft Zugriffsschutz bei Bestätigung.
- `StartImportAsync_ShouldStopAfterFailingMatchingPlugin` — prüft Abbruch nach fehlschlagendem passendem Plugin.
- `StartImportAsync_ShouldWaitForCollectionSelectionAndImportSelectedItems` — prüft Sammlungsvorschau und Auswahlimport.
- `StartImportAsync_ShouldTrackPendingAndImportingItemStates` — prüft Zustandsverfolgung von Sammlungselementen.
- `SubmitSelection_ShouldHideSelectionSessionFromDifferentUser` — prüft nutzerbezogenen Schutz der Auswahl.
- `CancelSelection_ShouldHideSelectionSessionFromDifferentUser` — prüft nutzerbezogenen Schutz beim Abbrechen.
- `SubmitSelection_ShouldStillWorkAfterSelectionWasLeftOpen` — prüft erneute/offene Auswahlverarbeitung.
- `StartImportAsync_ShouldFailCollectionPreviewWithDuplicateItemIds` — prüft Ablehnung doppelter Sammlungs-IDs.
- `SubmitSelection_ShouldAcceptOnlyOneConcurrentSelection` — prüft einmalige Auswahlübernahme.
- `StartImportAsync_ShouldReportCancellationWhenTokenIsCancelledBeforeProcessingStarts` — prüft Abbruchverhalten vor Verarbeitungsbeginn.
- `StartImportAsync_ShouldPassUriToHandler` — prüft Weitergabe der Quell-URI.
- `ImportAndWaitAsync_ShouldReturnResult_WhenHandlerSucceeds` — prüft synchrones Warten bei Erfolg.
- `ImportAndWaitAsync_ShouldReturnError_WhenNoPluginCanHandle` — prüft Fehlermeldung ohne passendes Plugin.
- `ImportAndWaitAsync_ShouldAbortAndReturnInteractionError_WhenConfirmationRequired` — prüft Abbruch bei interaktiver Bestätigung im nichtinteraktiven Endpunkt.
- `ImportAndWaitAsync_ShouldAbortAndReturnInteractionError_WhenSelectionRequired` — prüft Abbruch bei Auswahlpflicht im nichtinteraktiven Endpunkt.
- `ImportAndWaitAsync_ShouldHonorCancellation` — prüft Cancellation beim synchronen Warten.

Diese Tests arbeiten direkt gegen `ImportOrchestrator` und gemockte/angelesene Handler. Sie testen nicht die ASP.NET-Pipeline, kein Multipart-Model-Binding und kein `PathBase`.

### `Rezepte.Tests.Services.CircuitAuthHandlerTests`

Datei: `Rezepte.Tests/Services/CircuitAuthHandlerTests.cs`

- `Sets_authorization_header_from_http_context` — prüft Bearer-Token aus einem authentifizierten `HttpContext`.
- `Falls_back_to_authentication_state_provider_when_http_context_is_null` — prüft den Circuit-Fallback über `AuthenticationStateProvider`.
- `Does_not_set_authorization_for_anonymous_user` — prüft anonyme Aufrufe ohne Authorization-Header.
- `Caches_new_token_for_authenticated_user` — prüft Erzeugung/Caching-Verhalten des Tokens.

Diese Unit-Tests verwenden einen inneren Test-`HttpMessageHandler`; sie prüfen nicht die reale Factory-Pipeline, keine `BaseAddress`/`PathBase`-Auflösung, kein Multipart und keinen Reverse-Proxy.

### `Rezepte.Tests.Extensions.FormFileExtensionsTests`

Datei: `Rezepte.Tests/Extensions/FormFileExtensionsTests.cs`

- `ReadToMemoryStreamAsync_ShouldReturnRewoundCopyOfUploadedFile` — prüft, dass `ReadToMemoryStreamAsync` den Inhalt kopiert und den Stream auf Position 0 zurücksetzt.

### `Rezepte.Tests.Components.RecipeSearchComponentTests`

Datei: `Rezepte.Tests/Components/RecipeSearchComponentTests.cs`

Relevant für `PathBase` ist nur die Infrastruktur: Die Tests verwenden einen `PathBaseNavigationManager` mit Base-URI `http://localhost/sub/` (Zeilen 23, 30, 324-343), um bUnit-Navigation mit Unterpfad zu simulieren. Die Testmethoden prüfen Such-/UI-Verhalten, nicht den Import-Upload und nicht die Server-Middleware `UsePathBase`.

### Controller-Integrationstests mit `SqliteFileWebApplicationFactory`

- `Rezepte.Tests.Controllers.SecurityTxtControllerTests_Authentication` — nutzt `CreateAnonymousClient` für einen öffentlichen Endpunkt.
- `Rezepte.Tests.Controllers.SettingsControllerShareLinkValidityTests` — nutzt die Factory und Bearer-Tokens für Authentifizierungs-/Admin-Verhalten.
- `Rezepte.Tests.Controllers.ShareEndpointAuthenticationTests` — nutzt die Factory und seedet Rezepte/Shares direkt im DbContext.

Diese Klassen zeigen vorhandene Integrationsmechanismen, decken aber weder `CookbooksController` noch Multipart-Uploads ab.

### Browser-Tests mit indirektem Bezug

- `Rezepte.Tests.Browser.BlazorCleanupSmokeTests.CreateRecipeDialog_Opens_AndPhotoInputWorks` — öffnet den Create-Recipe-Dialog und prüft das Dateieingabeelement; kein Import-Start und kein Multipart-API-Nachweis.
- `Rezepte.Tests.Browser.BlazorCleanupSmokeTests.RecipePage_ImageUpload_ViaImageCropper_ShowsImage` — prüft den ausdrücklich out-of-scope befindlichen Rezeptbild-Upload über Browser-JS/`api/recipes/{id}/image`.
- `Rezepte.Tests.Browser.RecipeSearchBrowserTests` — prüft die Suche, die produktiv bewusst keine HTTP-Self-Calls verwendet.
- Weitere Browser-Tests decken Login/Registrierung, LoadingBar, security.txt, ShareLinks und Plugin-Settings ab, nicht den Import-Upload und nicht `PathBase`.

## Hilfsmethoden und Testinfrastruktur

### `Rezepte.Tests.ViewModels.ApiClientTestFactory`

Datei: `Rezepte.Tests/ViewModels/ApiClientTestFactory.cs`

- Erzeugt einen `ApiClient` mit einem delegierbaren Test-`HttpMessageHandler`; Antworten werden vollständig im Testprozess bestimmt.
- Wird u. a. von ViewModel-/Komponententests für ShareLinks, UserAdmin/UserProfile und SecurityTxt verwendet.
- Es handelt sich nicht um einen HTTP-Integrationstest: keine echte Socket-Verbindung, keine Factory-Handler-Pipeline, kein `PathBase`, kein Reverse-Proxy, kein Multipart-Framing.

### `Rezepte.Tests.TestSupport.SqliteFileWebApplicationFactory`

Datei: `Rezepte.Tests/TestSupport/SqliteFileWebApplicationFactory.cs`

- `CreateAnonymousClient()` — erzeugt einen `HttpClient` ohne Redirect-Verfolgung.
- `ConfigureWebHost(IWebHostBuilder)` — setzt Environment `Production`, Test-JWT-Key und SQLite-Datei; kein `PathBase`-Hook.
- `Dispose(bool)` — räumt SQLite-Pools und die temporäre Datenbank best-effort auf.
- Da die Factory von `WebApplicationFactory<Program>` ohne Socket-/Kestrel-Konfiguration ableitet, laufen ihre Clients über die ASP.NET-TestServer-/In-memory-Infrastruktur. Damit sind zwar Routing, Model Binding und Controller testbar, aber nicht reale Netzwerkübertragung, Kestrel-Transportabbrüche, Hairpin-NAT oder ein Reverse-Proxy.

### `Rezepte.Tests.Browser.Infrastructure.RezepteAppFixture`

Datei: `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`

- `InitializeAsync()` — startet die publizierte Anwendung als eigenen `dotnet`-Kindprozess mit freiem Loopback-Port, wartet maximal 120 s und registriert optional den Shared-Testuser.
- `RestartWithEmptyDatabaseAsync()` — stoppt den Prozess und startet ihn mit neuer leerer SQLite-Datenbank.
- `GetEnvironmentOverrides()` — virtuelle Erweiterungsstelle für Umgebungsvariablen des Kindprozesses.
- `RegisterTestUserAsync()` — registriert den Testuser per HTTP gegen `api/auth/register` relativ zur lokalen Basisadresse.
- `ResolveApplicationDllPath()` — verlangt ein Publish oder `REZEPTE_PUBLISH_DIR`; ein reines Build-Output genügt wegen statischer Assets nicht.
- Der Kindprozess erhält `ASPNETCORE_URLS`, `ASPNETCORE_ENVIRONMENT=Production`, SQLite-Connection-String, JWT-Key und erhöhtes Auth-Rate-Limit (Zeilen 227-233).

### `Rezepte.Tests.Browser.Infrastructure.ConfiguredRezepteAppFixture`

Datei: `Rezepte.Tests.Browser/Infrastructure/ConfiguredRezepteAppFixture.cs`

- Konstruktor mit `IReadOnlyDictionary<string,string?>` — reicht feste Environment-Overrides an `RezepteAppFixture` weiter. Dadurch wäre `PathBase` technisch konfigurierbar, wird aber gegenwärtig von keiner Fixture gesetzt.

### `Rezepte.Tests.Browser.Infrastructure.PlaywrightBrowserFixture`

Datei: `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs`

- `InitializeAsync()` — startet headless Chromium und markiert fehlende Browserbinärdateien als nicht verfügbar statt sie als Produktfehler zu behandeln.
- `DisposeAsync()` — schließt Browser und Playwright.
