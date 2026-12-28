# Parallelstrukturen, Inkonsistenzen und Auffälligkeiten

Stand: 2026-12-28. Jeder Befund ist mit Pfaden und Beleg versehen. Bewertung erfolgt nicht (das ist Aufgabe der Planung).

## Vorab-Analyse aus issue.md

Die drei Behauptungen der Vorab-Analyse sind in [vorab-analyse.md](vorab-analyse.md) einzeln geprüft (alle drei bestätigt).

## P1: Vier (plus eins) DTO-/Contract-Verzeichnisse in `Rezepte.Web`

| Verzeichnis | Dateien | Namespace |
|---|---|---|
| `Rezepte.Web/Contracts/` | `AuthDtos.cs`, `UserDtos.cs` | `Rezepte.Web.Contracts` |
| `Rezepte.Web/Dto/` | `UserStatsDto.cs` | `Rezepte.Web.Dto` |
| `Rezepte.Web/Dtos/` | `ScheduledRecipeDto.cs`, `SecurityTxtSettings.cs` | `Rezepte.Web.Dtos` |
| `Rezepte.Web/Models/` | `CalendarEventDto.cs` | `Rezepte.Web.Models` |
| `Rezepte.Import.Abstractions/` (Projekt) | 14 Dateien, u. a. `ImportedRecipe.cs` | `Rezepte.Import.Abstractions` |

Beleg: `ls` auf allen Verzeichnissen; Namespaces via `grep -n "^namespace"`.
Zusätzlich: `Rezepte.Web/ViewModels/` (3 Dateien) mit Verweisen auf Contracts-Typen.

Auffälligkeiten innerhalb dieser Gruppe:
- `Dto/` (Singular) und `Dtos/` (Plural) nebeneinander.
- `Dtos/ScheduledRecipeDto.cs`: **keine Referenz** außerhalb der Definitionsdatei (Suche über `*.cs` und `*.razor` nach `ScheduledRecipeDto`).
- `Contracts/AuthDtos.cs` → `LoginRequest`: **keine Referenz** außerhalb der Definitionsdatei.
- `Dtos/ScheduledRecipeDto.cs` verwendet Block-Namespace (`namespace Rezepte.Web.Dtos { … }`); alle anderen DTO-Dateien verwenden File-Scoped-Namespaces.
- `Dtos/SecurityTxtSettings.cs` ist ein Record, der in Services, Controllers und Razor-Komponenten verwendet wird (siehe [artefakt-ablageorte.md](artefakt-ablageorte.md)).

## P2: Demo-Daten (Logik vs. Daten)

- Logik: `Rezepte.Web/Services/DemoRecipe.cs`, `DemoCookbook.cs`, `DemoDataSeeder.cs`, `DemoDataSource.cs`, `IDemoDataSeeder.cs` (5 Dateien flach in `Services/`).
- Daten: `Rezepte.Web/DemoData/demo-images.zip` (einzige Datei). Verwendet in `Services/DemoDataSeeder.cs:32` (`Path.Combine(AppContext.BaseDirectory, "DemoData", "demo-images.zip")`) und `Rezepte.Web.csproj:42` (`<Content Include="DemoData\demo-images.zip">`).
- Weitere Demo-Artefakte: `Services/BackgroundJobs/DemoDataSeedPayload.cs` und `Services/BackgroundJobs/Handlers/DemoDataSeedingJobHandler.cs`.

## P3: Nicht existierende Ordner (Negativbefund)

- `Rezepte.Web/Services/Plugins/` — existiert weder auf Platte noch in `git ls-files`.
- `Rezepte.Web/Services/Settings/` — existiert weder auf Platte noch in `git ls-files`.
- Plugin-Infrastruktur liegt unter `Rezepte.Web/Services/Import/Plugins/` (49 getrackte Dateien).

## P4: Doppelte Klassen in Host und SDK (identischer Code)

| Host | SDK | Befund |
|---|---|---|
| `Rezepte.Web/Services/Import/ImportParserBase.cs` (Namespace `Rezepte.Web.Services.Import`) | `Rezepte.Import.PluginSdk/ImportParserBase.cs` (Namespace `Rezepte.Import.PluginSdk`) | Code identisch bis auf Namespace (Diff ohne `///`-Kommentarzeilen: einzige Abweichung Zeile 4). Nur XML-Dokumentationskommentare unterscheiden sich. |
| `Rezepte.Web/Services/Import/ParsedIngredient.cs` | `Rezepte.Import.PluginSdk/ParsedIngredient.cs` | Code identisch bis auf Namespace. |

Verwendung:
- Host: `Rezepte.Web/Services/Import/BaseImportHandler.cs` leitet von der Host-Version `ImportParserBase` ab.
- Tests: `Rezepte.Tests/Services/Import/ImportParserBaseTests.cs` testet beide Varianten über Aliase (`SdkParserBase`, `WebParserBase`, Zeilen 5–6).
- Kommentar in `Docs/project-structure.md`: `Rezepte.Import.PluginSdk` ist „Isoliert baubare Parser- und URL-Hilfen für externe Import-Plugins“.

## P5: Leere Datei mit falschem Namen

- `Rezepte.Web/Services/IRecipeService.cs` (29 Byte) enthält nur `using Rezepte.Web.Entities;`. Das Interface `IRecipeService` ist in `Rezepte.Web/Services/RecipeService.cs:16` definiert.

## P6: Zwei Feature-Ablagebäume für Branch-Artefakte

- `Docs/features/task/<branch>/` (Branch-Ordner, 6 Ordner mit Artefakten; daneben 12 Dateien direkt in `Docs/features/task/`).
- `Docs/projects/task/<branch>/` (Projekt-Artefakte; einziger Eintrag ist `issue-177-…-code-review-orchestrierung-meh/`).
- Parallele Doppelung desselben Issues: `issue-177-280a0a2130b7488bbf6a95f3291b7e6f` existiert als `Docs/features/task/issue-177-…-schritt-1-import-pfad/`, `…-schritt-2-demo-data-seeder/` **und** als `Docs/projects/task/issue-177-…-meh/`.
- Der Pfad `Docs/projects/task/…/inventory.md` enthält eine eigene Bestandsaufnahme (`inventory/demo-seeding.md`, `inventory/import-pfade.md`, `inventory/tests-und-build.md`), die dem Feature-Ablagebaum ähnelt.

## P7: Feature-Dateien in zwei Namensmustern

- Flach in `Docs/features/` (Top-Level, 11 Dateien): `task-issue-<n>-<hash>-<slug>-tasks.md` (Präfix `task-`).
- In `Docs/features/task/` (12 Dateien): `issue-<n>-<hash>-<slug>-tasks.md` (Präfix `issue-`) sowie `2ff15e0f9ea54f65a333c149df0c1a86-autorisierungsproblem-in-windo-tasks.md` (ohne Präfix).

## P8: Zwei Test-Hilfsordner und Page-Objects an zwei Stellen

- `Rezepte.Tests/TestHelpers/` (16 Dateien) und `Rezepte.Tests/TestSupport/` (3 Dateien) — beide enthalten Test-Infrastruktur (z. B. `FixedTimeProvider.cs` in `TestSupport/`, `TempDirectoryCleanup.cs` in `TestHelpers/`).
- `Rezepte.Tests.Browser/Auth/` (`LoginPage.cs`, `RegisterPage.cs`) und `Rezepte.Tests.Browser/Infrastructure/` (u. a. `SecurityTxtPageObject.cs`, `ShareLinkPageObject.cs`, `PluginSettingsPageObject.cs`, `LoadingBarPageObject.cs`) enthalten Page-Objects.

## P9: Mehrere `lib`-/Vendor-/Baseline-Orte im Root

- `lib/nuget/msTools.Updater.0.10.4.nupkg` (Root).
- `Rezepte.Web/wwwroot/lib/` (Frontend-Vendor: bootstrap, bootstrap-icons, cropperjs).
- `contract-baselines/import-contract/{0.2.0,0.3.0}/` (Root, Binär-DLLs).
- `Rezepte.Web/Services/Import/Plugins/` ist keine `lib`-Ablage, aber Plugin-Binaries werden über `Rezepte.Web.csproj` (`ImportPluginProject`) gebaut.

## P10: Screenshots und Medien an drei Orten

- `Docs/screenshots/` (8 getrackte Dateien: `.png`, `demo.gif`).
- `site/screenshots/` (6 `.webp`-Dateien; Namen überschneiden sich mit Docs: calendar, cookbooks, home, recipe-detail, recipes, shopping-list).
- `scripts/screenshots/` (Node-Skripte `generate-screenshots.js`, `make-gif.js`, `chromium-launcher.js`, `package.json`).
- `Docs/images/pr-pipeline-checks.svg` (Docs, separater Unterordner `images/`).

## P11: Changelog-Dateien an zwei Orten

- `changes.log` (Root, 44,7 KB, getrackt).
- `Docs/RELEASE_NOTES.md` (Docs).

## P12: Schreibweise des Dokumentationsordners

- Git trackt den Ordner als `Docs/` (Großschreibung). `Docs/project-structure.md` zeigt in seinem Baum `docs/` (Kleinschreibung). Die Anforderungs- und Lifecycle-Pfade verwenden `docs/features/…`. Auf Windows ist die Schreibweise nicht unterscheidbar; `git` unterscheidet sie.

## P13: Test-Ordner ohne Entsprechung und Quellordner ohne Test-Ordner

- Quelle ohne eigenen Test-Ordner: `Rezepte.Web/Components/Settings/` (12 Razor-Komponenten) — in `Rezepte.Tests/Components/` liegen Settings-bezogene Tests flach (z. B. `SecurityTxtSettingsTests_ErrorHandling.cs`, `ShareLinkSettingsTests.cs`, `PluginSettingsComponentTests.cs`), kein `Components/Settings/`-Unterordner.
- Test-Ordner ohne eigene Quelle: `Rezepte.Tests/Deployment/`, `ContractExport/`, `Scripts/` (testen Dateien aus `.github`/`scripts/`/Build).

## P14: Klassen in ungewohnten Ablagen

- `Rezepte.Web/Components/Shared/CollectionImportSelectionState.cs` und `ImageCropperUploadResult.cs` (C#-Klassen im Razor-Komponentenordner).
- `Rezepte.Web/Configuration/LoadingBarOptions.cs` und `LoadingBarSettings.cs` (zwei Typen gleichen Themas im selben Ordner).
- `Rezepte.Web/Controllers/ImportTestController.cs` (Controller mit Testcharakter, Route `api/import`, im Produktivcontroller-Ordner).

## P15: Mehrere Ordner für UI-Modelle

- `Rezepte.Web/ViewModels/` (3 Dateien) neben `Rezepte.Web/Models/` (1 Datei `CalendarEventDto.cs`).

## P16: Dokumente über Struktur, die nicht mit dem Bestand übereinstimmen

- `.github/copilot-instructions.md` (Abschnitt 4.1/4.2) nennt Ordner `/Pages`, `/Shared`, `/Services`, `/Data`, `/ViewModels`, `/Controllers`, `/Dtos`, `/Mappings`, `/Infrastructure`. Im Repository existieren `Components/Pages` und `Components/Shared` (nicht `Pages`/`Shared` direkt), kein `Mappings/` und kein `Infrastructure/` in `Rezepte.Web`. `/Dtos` existiert, ist aber nur eine von vier DTO-Ablagen (P1).
- `Docs/project-structure.md` — siehe [dokumentation.md](dokumentation.md).
- `CLAUDE.md` (Root) enthält keinen Strukturabschnitt; `AGENTS.md` existiert nicht.

## P17: Runtime- und Laufzeitordner im Arbeitsverzeichnis

- `Rezepte.Web/plugins/` (ignoriert, `.gitignore:418`), enthält nach dem Testlauf `.install-state.json` und mehrere `.install-state.json.*.tmp`-Dateien (siehe [tests.md](tests.md)).
- `Rezepte.Web/updates/` (ignoriert, `.gitignore:412`) mit leeren Ordnern `pending/` und `staging/`.
- `Rezepte.Web/exports/` (leer, nicht in `.gitignore`, Laufzeitordner laut `Services/BackgroundJobs/ExportJobFileStore.cs`).
- `issue.md` (Root, ignoriert durch `.gitignore:409`, nicht getrackt).
- `.claude/` (Root, untracked; enthält `.locks/`).

## P18: Ungewöhnliche Wurzel-Dateien/Ordner

- `site/` (Projektseite mit `index.html`, `assets/`, `screenshots/`) und `Docs/` nebeneinander als Dokumentations-/Web-Ablagen.
- `package.json`, `package-lock.json`, `release.config.js` im Root (Node-Tooling); eine zweite `package.json` liegt in `scripts/screenshots/package.json`.
- `THIRD-PARTY-NOTICES.md` (Root) neben `Docs/dependencies.md`.

## Hinweis zu Namensmustern in Projekten

- Projekte folgen dem Präfix `Rezepte.` (z. B. `Rezepte.Tests.PhotoImportPlugin`, `Rezepte.Tests.PluginFixture`, `Rezepte.Updater.TestHost`). `Rezepte.Import.Plugins.*` (Produktiv-Plugins) und `Rezepte.Tests.PhotoImportPlugin` (Testplugin) verwenden dasselbe Präfix-Muster `Import.Plugins`/`Tests.*Plugin`.
