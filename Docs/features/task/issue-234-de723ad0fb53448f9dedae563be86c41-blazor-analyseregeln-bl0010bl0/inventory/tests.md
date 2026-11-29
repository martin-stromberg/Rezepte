# Tests und Test-Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- **Zeitpunkt:** 2026-11-29, 21:59–22:08 UTC+01:00 (lokale Zeitzone des Rechners)
- **Branch:** `task/issue-234-de723ad0fb53448f9dedae563be86c41-blazor-analyseregeln-bl0010bl0`
- **Commit:** `aa738e82a88db32e493d044ed09c7e88475017a6` („feat: ci-gate/release-gate für sicheres Auto-Merge gegen staging/main (#243)")
- **Uncommittete Änderungen im getesteten Stand:** keine Quelländerungen; nur das untracked Verzeichnis `Docs/features/task/issue-234-…/` mit dieser Bestandsaufnahme. `browser-app-logs/` und `playwright-traces/` entstanden als gitignorierte Testartefakte des Browser-Laufs.
- **Testumgebung:** Windows (Git Bash), .NET SDK **11.0.100** (global.json pinnt 11.0.100, rollForward `latestFeature`; zusätzlich SDK 10.0.404 installiert), `TargetFramework net11.0`, Playwright-Browser in `%LOCALAPPDATA%\ms-playwright` installiert (chromium-1200…1255 inkl. headless shells; Suite lief mit dem Paket Microsoft.Playwright 1.65.1).
- **Ermittelte Testsuiten und Quellen der Testbefehle:**
  - `Rezepte.Tests` (xunit.v3, VSTest-Pfad): deterministische Lane `dotnet test --filter "Category!=OsInterface"` sowie OsInterface-Teilmenge — Befehle aus `.github/workflows/pr-staging-ci.yml` (Jobs `build-and-test`/`browser-tests`) und `Docs/help/os-interface-tests.md` („Lokale Befehle").
  - `Rezepte.Tests.Browser` (Playwright-E2E): komplette Suite — alle Klassen `[Trait(Category, OsInterface)]`; benötigt veröffentlichte App (`bin/Debug/net11.0/publish/Rezepte.Web.dll`, automatisch erzeugt durch das csproj-Target `PublishRezepteWebForBrowserTests` beim `dotnet build` des Testprojekts) und installierte Playwright-Browser. App-Start aus dem Prozess heraus via `RezepteAppFixture` (freier Port, temp SQLite-DB, Seed-User `browsertest`).

## Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| Baseline-Build (mit NoWarn) | `dotnet build Rezepte.Web/Rezepte.Web.csproj --no-incremental` | Repo-Root | 0 | — (Build, 0 Warnungen) | 0 Fehler | — | [baseline-build.log](test-results/baseline-build.log) |
| Probe-Build ohne Unterdrückung | `dotnet build Rezepte.Web/Rezepte.Web.csproj -p:NoWarn= --no-incremental` | Repo-Root | 0 | — (Build) | 0 Fehler, **43 Warnungen** | — | [probe-build-nowarn-override.log](test-results/probe-build-nowarn-override.log), [bl-warnings-unique.txt](test-results/bl-warnings-unique.txt) |
| Unit-Tests, deterministische Lane | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category!=OsInterface" --logger trx` | Repo-Root | 0 | 779 | 0 | 0 | [unit-tests-non-osinterface.log](test-results/unit-tests-non-osinterface.log), [TRX](test-results/test-results-inventory-baseline.trx) |
| Unit-Tests, OsInterface-Lane | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category=OsInterface" --logger trx` | Repo-Root | 0 | 15 | 0 | 0 | [unit-tests-osinterface.log](test-results/unit-tests-osinterface.log), [TRX](test-results/test-results-inventory-osinterface.trx) |
| Browser-E2E, komplette Suite | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --no-build --logger trx` (nach `dotnet build`, siehe unten) | Repo-Root | 0 | 37 | 0 | 0 | [browser-tests.log](test-results/browser-tests.log), [TRX](test-results/test-results-inventory-browser.trx) |
| Browser-Testprojekt-Build + App-Publish | `dotnet build Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj` | Repo-Root | 0 | — | 0 | — | [browser-tests-build.log](test-results/browser-tests-build.log) |
| Format-Gate | `dotnet format Rezepte.sln --verify-no-changes --severity error` | Repo-Root | 0 | — | 0 | — | [format-check.log](test-results/format-check.log) (leer) |
| Static-Analysis-Gate (Release) | `dotnet build Rezepte.sln -c Release --no-restore -p:TreatWarningsAsErrors=true` | Repo-Root | 0 | — (0 Warnungen) | 0 | — | [release-build-warnaserror.log](test-results/release-build-warnaserror.log) |

Hinweis zum ersten Probe-Build: schlug zusätzlich mit `NETSDK1004` fehl, weil die
Import-Plugin-Projekte (`BuildImportPlugins`-Target) noch nicht wiederhergestellt
waren. `dotnet restore Rezepte.sln` behob das; `Rezepte.Web.dll` inkl. aller 43
Warnungen wurde bereits im ersten Lauf emittiert. Kein Code-/Testproblem.

## Nachgewiesene bestehende Testfehler

Keine. Alle drei ausgeführten Läufe (779 + 15 + 37 Tests) waren vollständig
erfolgreich; es existiert kein nachgewiesener Preexisting-Fehler.

Nicht-fehlschlagende Auffälligkeit im deterministischen Lauf: wiederholte
`TempDirectoryCleanup`-Hinweise („could not be deleted after 5 attempts: Access
to the path '….dll' is denied") im Umfeld `PluginManagerTests` — reine
Cleanup-Diagnostik, die bewusst nie wirft (`TempDirectoryCleanup.DeleteBestEffort`);
die betroffenen Tests bestanden.

## Testlücken und Ausführungsprobleme

- **Keine nicht ausgeführten oder übersprungenen Suiten.** Alle drei
  CI-Test-Lane-Inhalte wurden lokal vollständig ausgeführt.
- Die Browser-Suite ist per Definition umgebungssensitiv (`OsInterface`,
  best-effort in der CI); lokal lief sie in ~1,1 min stabil durch. Der
  dokumentierte Baseline-Flake `RecipeSearchBrowserTests.DirectUrl_WithQuery_ShowsResults`
  (`Flaky`-markiert, 30-s-Goto-Timeout) trat in diesem Lauf **nicht** auf.
- Direkte E2E-Abdeckung der meisten BL-betroffenen Dialoge fehlt:
  `CreateRecipeDialog` (URL-/KI-Foto-Import), `ImageCropper`-Upload,
  `CalendarEventDialog`, `AddRecipeToShoppingListDialog`, `CookbookPage`-Import,
  `BackupRestore`/`ExportData`/`AiSettings` haben **keine** dedizierten
  Browser- oder bUnit-Tests — Regressionssicherung für diese Stellen läuft über
  Build + manuellen Smoke-Test (Akzeptanzkriterium 3 des Requirements).

## Testklassen (für den Bereich relevant)

### `Rezepte.Tests/Components/RecipeSearchComponentTests.cs`
bUnit-Komponententests der BL0013-betroffenen Seite `RecipeSearch`:
- `RunSearchAsync_WhenCancelled_ShowsSearchFailed` u. a. — Cancel-/Fehlerpfade, Query-Restore-Verhalten des Suchfelds.
- Auth-Setup via `_context.AddAuthorization()` / `SetAuthorized("testuser")` (Zeilen 297–300) — bleibt bei Umstellung auf `[CascadingParameter] Task<AuthenticationState>` nutzbar.

### `Rezepte.Tests/Components/Shared/CollectionImportSelectionStateTests.cs`
4 Facts zur Collection-Auswahl-Logik des `CreateRecipeDialog`-Importpfads (reine Zustandslogik, keine Render-Asserts).

### `Rezepte.Tests/Components/SharedRecipePageTests.cs`
bUnit-Tests der öffentlichen Share-Seite (nur indirekt verwandt: `RecipePage` ist BL-betroffen, die Share-Variante aber nicht).

### `Rezepte.Tests/Components/MainLayoutSearchTests.cs`, `PluginSettingsComponentTests.cs`, `ShareRecipeDialogTests.cs`, `SecurityTxtSettingsTests_*`
bUnit-Tests benachbarter Komponenten (Settings-Bereich, Share-Dialog) — nicht direkt BL-betroffen.

### `Rezepte.Tests/Services/CircuitAuthHandlerTests.cs`
4 Facts zur BL0013-Nicht-Komponente `CircuitAuthHandler`:
- `Sets_authorization_header_from_http_context` — Bearer aus HttpContext.User.
- `Falls_back_to_authentication_state_provider_when_http_context_is_null` — genau der gemeldete Fallback-Pfad (Zeile 41); nutzt `FakeAuthStateProvider`.
- `Does_not_set_authorization_for_anonymous_user`, `Caches_new_token_for_authenticated_user`.
- Hilfsklassen: `FakeAuthStateProvider` (fixer `AuthenticationState`), `TestHandler` (Request-Capture).

### `Rezepte.Tests.Browser` (Playwright, alle `OsInterface`, je Klasse Collection-Fixture)
- `RecipeSearchBrowserTests` (7) — `/recipes/search` inkl. SSR/Prerender-Pfad (`DirectUrl_WithQuery_ShowsResults`, `Flaky`-markiert).
- `ShareLinkBrowserTests` (7) — Rezept-Teilen via `RecipePage`-ShareDialog + anonymer Lesezugriff.
- `PluginSettingsBrowserTests` (5), `PluginWorkspaceBrowserTests` (2), `SecurityTxtBrowserTests` (4) — Settings-Bereich (Admin-Sichtbarkeit, u. a. `RegularUser_DoesNotSeePublicLinksSettings` = Auth-Abhängigkeit).
- `RegisterTests` (2), `LoadingBar*BrowserTests` (9) — Registrierung/Login und Navigations-/Loading-Bar-Verhalten über mehrere Seiten.
- Infrastruktur: `RezepteAppFixture` (App-Prozess + Temp-DB + Seed-User), `PlaywrightBrowserFixture`, `LoginPage`/`RegisterPage`-Page-Objects, `RecipeSeedHelper`, `PlaywrightTraces`.

## Hilfsmethoden

### `Rezepte.Tests/TestHelpers/TestCategories.cs`
- `TestCategories.Category`/`OsInterface`/`Flaky` — Trait-Konstanten der Lane-Trennung.

### `Rezepte.Tests/TestHelpers/TempDirectoryCleanup.cs`
- `DeleteBestEffort`/`DeleteFileBestEffort` — nie werfendes Teardown (Kill vor Delete, Retry/Backoff); per Compile-Link im Browser-Projekt.

### `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs`
- `InitializeAsync`/`RestartWithEmptyDatabaseAsync` — startet publizierte App auf freiem Port, registriert `browsertest`-User; `REZEPTE_PUBLISH_DIR`-Override möglich.
