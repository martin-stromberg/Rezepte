# Bestandsaufnahme: Vermeidung von Chromium-Jumplist-Artefakten bei automatisierten Browsern

Analysiert wurden alle Chromium-Starts des Repositories (.NET-Browsertests über `PlaywrightBrowserFixture`, JavaScript-Screenshotskript), die vorhandenen Playwright-Versionen, die CI-Browser-Lanes sowie die bestehenden Guard-Test-Konventionen. Grundlage ist [requirement.md](requirement.md). Es wurde kein Produktivcode und keine Testkonfiguration verändert.

## Zusammenfassung

- **Direkte Chromium-Starts im Repository: 2 Stellen.**
  - .NET: `Rezepte.Tests.Browser/Infrastructure/PlaywrightBrowserFixture.cs:38` (`_playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true })`, ohne `Args`).
  - JavaScript: `scripts/screenshots/generate-screenshots.js:112` (`chromium.launch({ headless: true })`, ohne `args`).
  - Keine weiteren Stellen: kein `LaunchPersistentContext`, kein `--user-data-dir`, kein `--test-type`, kein `--disable-custom-jumplist` im Quellcode (Treffer nur in `requirement.md` und `todo.md`).
- **Nur die Fixture ist die .NET-Stelle.** 15 Testklassen erhalten die Browser-Instanz per Konstruktorinjektion von `PlaywrightBrowserFixture`; 6 Collection-Definitionen nutzen `ICollectionFixture<PlaywrightBrowserFixture>`; 2 Session-Helfer (`LoadingBarBrowserSession`, `ImportFileUploadBrowserSession`) nehmen sie als Parameter entgegen. Eine Launch-Umgehung außerhalb der Fixture existiert derzeit nicht.
- **Paketversionen und Chromium-Builds:**
  - .NET: `Microsoft.Playwright` 1.65.2 → Chromium-Revision 1255 (Chrome for Testing 159.0.8154.6).
  - JavaScript: `playwright` 1.62.0 (`scripts/screenshots/package.json`) → Chromium-Revision 1234 (151.0.7922.34). Dies ist aus dem NuGet-Paket derselben Playwright-Version abgeleitet, nicht aus dem npm-Paket selbst gelesen.
  - Beide Revisionen sind im lokalen Playwright-Cache (`%LOCALAPPDATA%\ms-playwright`) installiert.
- **Kein Lockfile für das Screenshot-Skript:** `scripts/screenshots/` hat weder `package-lock.json` noch `node_modules`. Die Version ist nur über `package.json` fixiert. Das Root-`package-lock.json` enthält kein `playwright`.
- **Keine bestehende zentrale Launch-Konfiguration** für Chromium, weder in .NET noch in JavaScript. Die .NET-Seite hat aber ein Präzedenz-Muster für zentrale Konstanten (`Rezepte.Tests.Browser/Infrastructure/BrowserTimeouts.cs`; Datei vorhanden, nicht inhaltlich ausgewertet).
- **Guard-Konventionen vorhanden:** Quelltext-Prüfungen über `RepositoryPaths.ReadRepositoryFile(...)` mit FluentAssertions/Regex (z. B. `Rezepte.Tests/Deployment/LoadingBarWiringTests.cs`, `FrontendAssetsTests.cs`), Lane-Steuerung über `TestCategories` (`Category`/`OsInterface`). `TestCategories.cs` und `RepositoryPaths.cs` sind zusätzlich in das Browser-Projekt eingebunden. Eine Regressionssicherung kann daher in beiden Projekten liegen.
- **Test-Ausgangszustand (serieller Lauf, siehe [inventory/tests.md](inventory/tests.md)):**
  - Unit-Tests ohne `OsInterface`: 1053 Tests, 1043 bestanden, **8 fehlgeschlagen** (`HealthEndpointTests`/`HealthEndpointPathBaseTests`, HTTP 503 statt 200), 2 übersprungen.
  - `OsInterface`-Lane: 25/25 bestanden.
  - Browser-Lane: 58 Tests, 57 bestanden, **1 fehlgeschlagen** (`PluginWorkspaceBrowserTests.CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback`, „Zugriff verweigert“ auf eine DLL).
  - Ein früherer paralleler Lauf wurde als ungültig verworfen (siehe unten). Seine Logs liegen unverändert in `inventory/test-results/verworfen-parallel/`.
- **CustomDestinations-Messung:** Vor und nach dem seriellen Browser-Lauf jeweils 69 Einträge, 0 neue Dateien. Der im Issue genannte Bestand von 1.984 Dateien war zum Messzeitpunkt nicht vorhanden. Eine Reproduktion der Dateiflut ist daher in diesem Lauf **nicht** nachgewiesen (Messgrenze, siehe Tests-Dokument).
- **Querschnittsanalyse entfällt:** Die Anforderung ändert keine projektweite Konvention (URL-, Auth-, Serialisierungs- oder Konfigurationsmuster). Es wird nur der Launch-Aufruf der zwei Stellen geändert.
- **Offene Fragen aus `requirement.md`:** Der wirksame Schalter (`--test-type` vs. `--disable-custom-jumplist`) ist nicht verifiziert und bleibt Aufgabe 1 der Umsetzung. Die Nebenwirkungen von `--test-type` sind ebenfalls offen.

## Details

- [Logik und Startstellen](inventory/logic.md) — `PlaywrightBrowserFixture`, Collections, JavaScript-Screenshotskript, Paketversionen, CI-Lanes
- [Tests und Test-Ausgangszustand](inventory/tests.md) — ausgeführte Läufe, Fehlschläge, Lücken, Guard-Konventionen
- Datenmodell, Enums, Interfaces: keine relevanten Funde, daher keine Detaildatei.
- Querschnitt: entfällt (keine projektweite Konventionsänderung).
- Nachweise (Logs, TRX-Reports, CustomDestinations-Listen): [inventory/test-results/](inventory/test-results/)
