# Skripte, Konfiguration und Tooling

Stand: 2026-12-28. Quelle: `git ls-files` und Dateisystem.

## Skripte (`scripts/`, 16 Dateien)

| Datei | Typ | Referenziert von (Stichprobe per `git grep`, nur getrackte Dateien) |
|---|---|---|
| `scripts/Analyze-FlakyTestResults.ps1` | PowerShell | `.github/workflows/pr-staging-ci.yml`, `staging-ci.yml`; `Docs/help/os-interface-tests.md`; `scripts/lib/Trx.ps1` (Nutzung) |
| `scripts/Build-Site.ps1` | PowerShell | `.github/workflows/pages.yml`; `Docs/github-pages.md`; `Docs/help/github-actions.md` |
| `scripts/Export-ImportContract.ps1` | PowerShell | `Rezepte.Tests/ContractExport/ContractExportScriptTests.cs` (testet das Skript) |
| `scripts/Retry-FlakyTests.ps1` | PowerShell | `.github/workflows/pr-staging-ci.yml`, `staging-ci.yml`; `Docs/help/os-interface-tests.md` |
| `scripts/Test-ActionPinning.ps1` | PowerShell | `.github/dependabot.yml`, `pr-staging-ci.yml`, `staging-ci.yml`; `Docs/security.md` |
| `scripts/Test-RuntimePatchLevel.ps1` | PowerShell | `Rezepte.Tests/Scripts/RuntimePatchLevelScriptTests.cs` (testet das Skript) |
| `scripts/Update-FrontendAssets.ps1` | PowerShell | `Docs/dependencies.md`; Konfiguration `scripts/frontend-assets.json`; getestet in `Rezepte.Tests/Deployment/FrontendAssetsTests.cs` |
| `scripts/check-site.mjs` | Node | `.github/workflows/pages.yml`; `Docs/github-pages.md` |
| `scripts/resolve-release-version.mjs` | Node | `.github/workflows/release.yml`; `release.config.js` |
| `scripts/frontend-assets.json` | JSON (Konfiguration für `Update-FrontendAssets.ps1`) | `scripts/Update-FrontendAssets.ps1`, `Rezepte.Tests/Deployment/FrontendAssetsTests.cs` |
| `scripts/lib/TestDiscovery.ps1` | PowerShell-Hilfsmodul | `scripts/Retry-FlakyTests.ps1` |
| `scripts/lib/Trx.ps1` | PowerShell-Hilfsmodul | `scripts/Analyze-FlakyTestResults.ps1`, `scripts/Retry-FlakyTests.ps1` |
| `scripts/screenshots/generate-screenshots.js` | Node | `Docs/screenshot-generation.md` |
| `scripts/screenshots/make-gif.js` | Node | `Docs/screenshot-generation.md` |
| `scripts/screenshots/chromium-launcher.js` | Node-Launcher | `Docs/testing.md` (Chromium-Launch-Standard) |
| `scripts/screenshots/package.json` | npm-Manifest für Screenshot-Skripte | — |

Befunde: Die Skripte liegen in einem Ordner ohne Sprachtrennung (PowerShell, Node) und mit gemischter Benennung (`PascalCase.ps1` vs. `kebab-case.mjs`/`.js`). `scripts/lib/` enthält nur PowerShell-Module. Es existieren zusätzlich Prüfskripte in `.githooks/` (siehe unten).

## Git-Hooks (`.githooks/`, 11 Dateien)

`pre-commit`, `pre-push`, `install-hooks.cmd`, `install-hooks.sh`, `check-encoding.ps1`, `csproj-xmldoc-check.py`, `enum-coverage-check.py`, `no-notimplemented-check.py`, `razor-l10n-check.py`, `razor-usage-check.py`, `translation-check.py`.

## CI-Workflows und Actions (`.github/`)

- Workflows (11): `pages.yml`, `pr-staging-ci.yml`, `release.yml`, `review-architecture-security.yml`, `review-compliance.yml`, `review-nuget-packages.yml`, `security-scan.yml`, `staging-ci.yml`, `staging-to-main-promotion.yml`, `sync-staging-with-main.yml`, `verify-pr-source.yml`.
- Actions (3 Verzeichnisse mit `action.yml`): `build-and-package`, `create-review-issue`, `security-scan`.
- Weitere: `dependabot.yml`, `copilot-instructions.md`, `ISSUE_TEMPLATE/` (3).

## Build- und Paketkonfiguration

- Root: `Directory.Build.props` (u. a. `TargetFramework net11.0`, `ImportContractVersion 0.3.0`), `global.json` (SDK `11.0.101`, `rollForward latestFeature`), `NuGet.config`, `Rezepte.sln`, `.editorconfig`, `.gitattributes`.
- Projekt: `Rezepte.Web/Rezepte.Web.csproj` (u. a. Content-Eintrag `DemoData\demo-images.zip`, `Assets\Fonts\**`, `ImportPluginProject`-Einträge für die drei Plugins, Abhängigkeit `ExternalImportPluginsPath`).
- Root-Node-Tooling: `package.json`, `package-lock.json`, `release.config.js` (semantic-release-Konfiguration).
- Ablage von Binärpaketen: `lib/nuget/msTools.Updater.0.10.4.nupkg` (Root). Die PackageReference `msTools.Updater 0.10.4` steht in `Rezepte.Web.csproj` und `Rezepte.Tests.csproj`; ob `lib/nuget` als Paketquelle dient, ist in `NuGet.config` nicht geprüft.
- Vertragsbaselines: `contract-baselines/import-contract/0.2.0/` und `0.3.0/` (je `Rezepte.Import.Abstractions.dll`, `Rezepte.Import.PluginSdk.dll`), zugeordnet zu `ImportContractVersion` in `Directory.Build.props` (0.3.0).

## Laufzeitkonfiguration

- `Rezepte.Web/appsettings.json`, `Rezepte.Web/appsettings.Development.json`, `Rezepte.Web/Properties/launchSettings.json`.
- `Rezepte.Updater.TestHost/appsettings.json`.
- Konfigurationsklassen: `Rezepte.Web/Configuration/` (14 Dateien).
- `Rezepte.Web/appsettings.json` Zeile 49: `"DownloadPath": "updates"` (Update-Ordner, siehe [verzeichnislayout.md](verzeichnislayout.md)).

## Statische Website (`site/`, 10 Dateien)

`site/index.html`, `site/assets/css/site.css`, `site/assets/js/demo.js`, `site/assets/js/theme.js`, `site/screenshots/*.webp` (6). `.github/workflows/pages.yml` referenziert `scripts/Build-Site.ps1` und `scripts/check-site.mjs` (per `git grep`); die Skriptinhalte wurden nicht gelesen.

## Frontend-Vendor

`Rezepte.Web/wwwroot/lib/` (bootstrap, bootstrap-icons, cropperjs) und `Rezepte.Web/wwwroot/js/` (8 Dateien), `Rezepte.Web/wwwroot/icons/` (4 Dateien). Aktualisierung über `scripts/Update-FrontendAssets.ps1` mit `scripts/frontend-assets.json`.

## Lizenz- und Notizdateien

`LICENSE`, `THIRD-PARTY-NOTICES.md` (Root), `Docs/dependencies.md`, `Docs/google-credentials-security.md`.
