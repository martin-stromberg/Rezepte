# Bestandsaufnahme: Blazor-Analyseregeln BL0010/BL0012/BL0013/BL0016 — NoWarn-Unterdrückung entfernen und Altbestand bereinigen

Bestandsaufnahme zu Issue #234 (`martin-stromberg/Rezepte`): die projektweite `<NoWarn>`-Zeile für die Blazor-Analyseregeln `BL0010`, `BL0012`, `BL0013` und `BL0016` in `Rezepte.Web/Rezepte.Web.csproj` (Zeile 13, mit Hinweiskommentar Zeilen 9–12) soll entfernt und der Altbestand regelweise bereinigt werden. Analysiert wurden der verifizierte Warnungsbestand per Probe-Build, die Auth-/JS-Interop-/Logging-Infrastruktur als Fix-Grundlage, der Test-Ausgangszustand und die CI-Gates.

## Zusammenfassung

- **Verifiziertes Inventar (Probe-Build, SDK 11.0.100):** exakt **43 Warnungen in 15 Dateien** — identisch mit dem Issue-Inventar, keine Verschiebung. Verteilung: `BL0010` = 1, `BL0012` = 23, `BL0013` = 11, `BL0016` = 8. Detailtabelle mit Datei:Zeile und Methodenkontext in [warnungen.md](inventory/warnungen.md), Rohauszug in [bl-warnings-unique.txt](inventory/test-results/bl-warnings-unique.txt).
- **`<CascadingAuthenticationState>` existiert:** `Rezepte.Web/Components/App.razor` Zeilen 34–36 umschließt `<Routes />`; `AuthorizeRouteView` in `Routes.razor` und `<AuthorizeView>` in `MainLayout`/`Settings`/`UserProfile` sind aktiv im Einsatz. `[CascadingParameter] Task<AuthenticationState>` wird damit für alle gerouteten Komponenten und deren Dialoge beliefert. Es gibt **keinen** expliziten `AddCascadingAuthenticationState()`-Aufruf und **keinen** eigenen `AuthenticationStateProvider` — der Framework-Default kommt über `AddInteractiveServerComponents()` (ServiceCollectionExtensions.cs:50–57). Details: [auth-infrastruktur.md](inventory/auth-infrastruktur.md).
- **BL0013-Befund feiner als das Issue:** es gibt **12 physische `GetAuthenticationStateAsync()`-Aufrufstellen** (11 Warnungen) — `RecipeEdit.razor` enthält zwei Aufrufe (Zeilen 440 und 462), der Analyzer meldet pro Klasse nur die erste. `CircuitAuthHandler` und `SettingsViewModel` sind wie beschrieben Nicht-Komponenten ohne Cascading-Zugriff.
- **JS-Interop-Fehlerbehandlung hat Bestandsmuster:** `catch (JSException)`, `catch (JSDisconnectedException)` und `catch (Exception ex)` + `Logger.LogWarning/LogError` existieren bereits an mehreren Stellen (`ImageCropper`, `LatestRecipes`, `ShareRecipeDialog`, `Cookbooks`, `RecipeSearch`). Es gibt **keinen** zentralen Interop-Helper. `ILogger<T>` wird per `@inject` geholt; vier betroffene Dateien (`ShoppingList`, `BackupRestore`, `ExportData`, `AddRecipeToShoppingListDialog`) haben **keine** Logger-Injection. `imageCropper.js#uploadCroppedBlob` liefert verifiziert `{ ok, status }` und wirft nie. Keine `[SuppressMessage]`/`#pragma`-Unterdrückungen im App-Code (nur generierte EF-Migrationen). Details: [js-interop-und-logging.md](inventory/js-interop-und-logging.md).
- **CI-Relevanz:** PRs gegen `staging` laufen durch `pr-staging-ci.yml`; das Gate „static analysis" baut `Rezepte.sln` Release mit `-p:TreatWarningsAsErrors=true` — nach NoWarn-Entfernung werden unbereinigte BL-Warnungen zu **Build-Fehlern**. Die Browser-Test-Lane ist `continue-on-error` (best-effort). Details: [ci-checks.md](inventory/ci-checks.md).

**Test-Ausgangszustand:** vollständig grün. `Rezepte.Tests` (Category!=OsInterface): 779/779 bestanden; `Rezepte.Tests` (Category=OsInterface): 15/15 bestanden; `Rezepte.Tests.Browser` (Playwright, komplette Suite): 37/37 bestanden. `dotnet format --verify-no-changes --severity error` und Release-Build mit `TreatWarningsAsErrors` ohne Befund. Nachweis: [tests.md](inventory/tests.md).

## Details

- [Warnungsinventar (43 Fundstellen)](inventory/warnungen.md)
- [Auth-Infrastruktur / Cascading Authentication State](inventory/auth-infrastruktur.md)
- [JS-Interop-Muster, Logging und Unterdrückungs-Mechanismen](inventory/js-interop-und-logging.md)
- [CI-Checks und Gates](inventory/ci-checks.md)
- [Tests und Test-Ausgangszustand](inventory/tests.md)
