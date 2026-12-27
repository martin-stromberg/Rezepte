# Logik und Chromium-Startstellen

## Direkte Chromium-Starts (vollständige Suche)

| # | Datei:Zeile | Technologie | Aufruf | Launch-Argumente heute |
|---|-------------|-------------|--------|------------------------|
| 1 | `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs:38` | .NET (`Microsoft.Playwright` 1.65.2) | `_playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true })` | keine (`Args` nicht gesetzt) |
| 2 | `scripts/screenshots/generate-screenshots.js:112` | JavaScript (`playwright` 1.62.0) | `chromium.launch({ headless: true })` | keine (`args` nicht gesetzt) |

Suchmuster: `chromium\.launch`, `LaunchAsync`, `BrowserTypeLaunchOptions`, `playwright\.chromium`, `launchPersistentContext`, `\.chromium\b`, `custom-jumplist`, `test-type`, `--disable`, `jumplist`, `CustomDestinations` über das gesamte Repository (ohne `node_modules`, `bin`, `obj`). Der Treffer `Playwright.CreateAsync()` in Zeile 37 der Fixture startet den Playwright-Treiber, nicht Chromium, und ist deshalb nicht als Start gezählt.

Keine weiteren Stellen gefunden in: `Rezepte.Tests/`, `Rezepte.Web/`, `scripts/screenshots/make-gif.js` (kein Playwright), CI-Workflows.

## `PlaywrightBrowserFixture`

Datei: `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs`

| Mitglied | Sichtbarkeit | Kurzbeschreibung |
|----------|--------------|------------------|
| `BrowsersAvailable` | `public bool { get; private set; }` | `true`, wenn Chromium gestartet werden konnte |
| `UnavailableReason` | `public string? { get; private set; }` | Fehlermeldung bei `PlaywrightException` |
| `Browser` | `public IBrowser? { get; private set; }` | gestartete Chromium-Instanz |
| `InitializeAsync()` | `public async ValueTask` | erstellt `IPlaywright` und startet Chromium headless (Startstelle 1); `PlaywrightException` → `BrowsersAvailable = false` |
| `DisposeAsync()` | `public async ValueTask` | schließt Browser, disposed `IPlaywright` |

Implementiert `IAsyncLifetime` (xUnit). Die Klasse ist `sealed`. Ein Kommentar im Quelltext dokumentiert, dass fehlende Browser-Binaries zum Überspringen der Tests führen (keine Fehler).

### Abhängige Collections (ICollectionFixture)

Definiert in `Rezepte.Tests.Browser/Infrastructure/`:

- `BrowserTestCollection.cs` (`ICollectionFixture<PlaywrightBrowserFixture>`, `ICollectionFixture<RezepteAppFixture>`)
- `RegisterTestCollection.cs`
- `ImportFileUploadTestCollection.cs`
- `PluginIntegrityTestCollection.cs`
- `PluginSettingsTestCollection.cs`
- `PluginWorkspaceTestCollection.cs`

Nutzung über Konstruktorinjektion (`PlaywrightBrowserFixture browserFixture`) in 15 Testklassen: `Auth/RegisterTests.cs`, `BlazorCleanupSmokeTests.cs`, `ImportFileUploadPathBaseTests.cs`, `ImportFileUploadTests.cs`, `LoadingBarColorBrowserTests.cs`, `LoadingBarDisabledBrowserTests.cs`, `LoadingBarFormNavigationBrowserTests.cs`, `LoadingBarSafetyTimeoutBrowserTests.cs`, `LoadingBarVisibilityBrowserTests.cs`, `PluginIntegrityBrowserTests.cs`, `PluginSettingsBrowserTests.cs`, `PluginWorkspaceBrowserTests.cs`, `RecipeSearchBrowserTests.cs`, `SecurityTxtBrowserTests.cs`, `ShareLinkBrowserTests.cs`.

Session-Helfer mit Parameter `PlaywrightBrowserFixture`: `Infrastructure/LoadingBarBrowserSession.cs`, `Infrastructure/ImportFileUploadBrowserSession.cs`.

Verwandte Browser-Infrastruktur (ohne Chromium-Start): `Infrastructure/PlaywrightTraces.cs` (Traces, `playwright-traces/` im Repository-Root), `Infrastructure/BrowserTimeouts.cs` (zentrale Konstanten, Präzedenz für eine zentrale Konfiguration).

Hinweis: Die App-Fixtures (`RezepteAppFixture` u. a.) starten Kestrel als Kindprozess, nicht Chromium.

## JavaScript-Screenshotskript

Datei: `scripts/screenshots/generate-screenshots.js`

- Top-Level-Konstanten: `repoRoot`, `outputDir` (`Docs/screenshots`), `releaseDir`, `appDll`, `tempDbDir` (`os.tmpdir()`-basiert), `tempDb`.
- Hilfsfunktionen: `getFreePort()`, `waitFor(predicate, timeoutMs, intervalMs)`.
- Ablauf: startet die App als Kindprozess (`child_process.spawn`), wartet auf HTTP-Antwort, startet Chromium (Startstelle 2) und erzeugt Screenshots.
- Die Datei hat keine Export-Funktionen; eine zentrale Launch-Hilfsfunktion müsste in dieser Datei oder einem neuen Modul ergänzt werden. Im Verzeichnis gibt es keine weitere JS-Datei, die geteilt werden könnte (nur `make-gif.js`, ohne Playwright).

Die Anleitung dazu steht in `Docs/screenshot-generation.md`. Dort wird `npx playwright install chromium` vorausgesetzt.

## Paketversionen und Chromium-Builds

| Technologie | Paket | Version | Chromium-Revision | Chrome for Testing | Quelle |
|-------------|-------|---------|-------------------|--------------------|--------|
| .NET | `Microsoft.Playwright` | 1.65.2 (`Rezepte.Tests.Browser.csproj`) | 1255 | 159.0.8154.6 | `%USERPROFILE%\.nuget\packages\microsoft.playwright\1.65.2\.playwright\package\browsers.json` |
| JavaScript | `playwright` | 1.62.0 (`scripts/screenshots/package.json`) | 1234 | 151.0.7922.34 | `browsers.json` des NuGet-Pakets `microsoft.playwright` 1.62.0 (abgeleitet, nicht aus dem npm-Paket) |

Weitere Versionsangaben:
- `dotnet --version`: 11.0.101 (`global.json`, `rollForward: latestFeature`)
- `node --version`: v24.15.0 (`package.json` → `engines.node` 24.x)
- `npx --version`: 11.10.0

Installierte Playwright-Browser im Cache (`%LOCALAPPDATA%\ms-playwright`): `chromium-1200`, `1228`, `1234`, `1248`, `1255`, `1259`, `1260` sowie `chromium_headless_shell-*` gleicher Revisionen. Die für beide Pakete benötigten Revisionen 1255 und 1234 sind vorhanden.

Hinweis: Die CI installiert die Browser über `pwsh playwright.ps1 install --with-deps chromium` (.NET-Build-Output), nicht über `scripts/screenshots`. In keiner Workflow-Datei gibt es einen `npx playwright install` oder `npm install` im Screenshot-Verzeichnis.

## Unterschiedliche Paketstände

Die .NET- und JS-Playwright-Versionen sind nicht identisch (1.65.2 vs. 1.62.0). Die Chromium-Revisionen unterscheiden sich entsprechend (1255 vs. 1234). Für den Launch-Standard heißt das: Ein Schalter muss in beiden Builds wirken oder für beide separat verifiziert werden (siehe [tests.md](tests.md)).

## Konventionen für zentrale Hilfen

- **.NET:** statische Klassen mit `public const string` bzw. statischen Methoden im Testnamespace (`Rezepte.Tests.TestHelpers.TestCategories`, `RepositoryPaths`), XML-Doku auf allen öffentlichen Mitgliedern (`GenerateDocumentationFile` und `CS1591` als Fehler im Browser-Projekt). Browser-Infrastruktur liegt unter `Infrastructure/` und trägt in Namen und Konstanten (z. B. `BrowserTimeouts`) das Präfix `Browser`.
- **JavaScript:** Kein Modulsystem in `scripts/screenshots/`. Konstanten und Hilfsfunktionen stehen als Top-Level-Deklarationen in der einzigen Datei (CommonJS, `require`).
- Alle Code-Kommentare und Bezeichner sind auf Englisch (CLAUDE.md), Dokumentation auf Deutsch.
