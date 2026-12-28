# Dokumentation: Ablage und Strukturdokument

Stand: 2026-12-28.

## Bestehendes Strukturdokument: `Docs/project-structure.md`

Vorhanden (getrackt). Der Inhalt beschreibt:
- Projektbaum mit Projekten `Rezepte.sln`, `Rezepte.Web/`, `Rezepte.Import.Abstractions/`, `Rezepte.Import.PluginSdk/`, `Rezepte.Import.Plugins.Backup/`, `Rezepte.Import.Plugins.AIFoto/`, `Rezepte.Import.Plugins.AIUrl/`, `Rezepte.Tests/`, `Rezepte.Tests.Browser/`, `Rezepte.Tests.PluginFixture/`, `.githooks/`, `docs/`.
- Abschnitt „Wichtige Bereiche in `Rezepte.Web`“: `Components/Pages`, `Components/Shared`, `Controllers`, `Services`, `Services/Import`, `Data`/`Entities`/`Migrations`, `Resources`, `wwwroot`.

Abgleich mit dem Bestand (Fakten):
- **Nicht beschrieben (vorhandene Top-Level-Einträge):** `Rezepte.Tests.PhotoImportPlugin/`, `Rezepte.Updater.TestHost/`, `contract-baselines/`, `lib/`, `scripts/`, `site/`, `changes.log`, `Directory.Build.props`, `global.json`, `NuGet.config`, `issue.md` (nicht getrackt), `package.json`, `release.config.js`, `THIRD-PARTY-NOTICES.md`, `.github/`, `.editorconfig`, `.gitattributes`.
- **Nicht beschrieben (Ordner in `Rezepte.Web`):** `Dto/`, `Dtos/`, `Contracts/`, `Models/`, `ViewModels/`, `Configuration/`, `Security/`, `Extensions/`, `Health/`, `Middleware/`, `Telemetry/`, `DemoData/`, `Assets/`, `Properties/`, `Components/Settings/`, `Components/Layout/`, `Services/BackgroundJobs/`, `Services/Updates/`, `Services/Validation/`, `Services/Http/`.
- **Beschrieben, aber nicht vorhanden oder nicht passend:** Der Eintrag „`Components/Pages`“ und „`Components/Shared`“ passt. Der Eintrag `docs/` steht in Kleinschreibung, im Repository heißt der Ordner `Docs/`. Die Beschreibung von `Rezepte.Tests/` lautet „Unit-Tests für zentrale Services“, die Verzeichnisse `Rezepte.Tests/Components`, `Controllers`, `Deployment`, `ContractExport`, `Scripts`, `Security` usw. sind nicht erwähnt.
- **Beschrieben als Projektbeschreibung:** `Rezepte.Import.Abstractions/` → „Gemeinsame Verträge und DTOs für Import-Plugins“ (passt zum Inhalt).
- Das Dokument enthält keine Aussagen zu Ablagekonventionen (Regeln „neue X gehören nach Y“). Dies ist ein Fakt zum Inhalt, keine Bewertung.

Weitere Strukturaussagen im Repository:
- `README.md` Zeile 86: Link `[Projektstruktur](Docs/project-structure.md)` (Großschreibung, passt zum Git-Pfad).
- `.github/copilot-instructions.md`, Abschnitte 4.1/4.2: beschreibt Verzeichnisstruktur (`/Pages`, `/Shared`, `/Services`, `/Data`, `/ViewModels`, `/wwwroot`; für APIs `/Controllers`, `/Services`, `/Data`, `/Dtos`, `/Mappings`, `/Infrastructure`). Im Bestand existieren `Components/Pages` und `Components/Shared`; `Mappings/` und `Infrastructure/` existieren in `Rezepte.Web` nicht.
- `CLAUDE.md` (Root, 714 B): Regeln zu Code-Sprache und Faktenarbeit; kein Strukturabschnitt.
- `AGENTS.md`: nicht vorhanden (`ls AGENTS.md` → No such file or directory).
- `Docs/testing.md`, `Docs/development-guide.md`, `Docs/configuration.md`, `Docs/dependencies.md`: enthalten laut Dateinamen Betriebs-/Entwicklungsinhalte; ihr Inhalt zur Struktur wurde nicht vollständig gelesen (nur `testing.md`).

## Dokumentationsablage

`Docs/` (getrackt, 15 Dateien direkt auf oberster Ebene plus Unterordner):
- Top-Level-Dateien (Auswahl): `index.md`, `install.md`, `features.md`, `Anforderungskatalog.md`, `RELEASE_NOTES.md`, `configuration.md`, `dependencies.md`, `deployment-guide.md`, `development-guide.md`, `github-pages.md`, `google-credentials-security.md`, `project-structure.md`, `screenshot-generation.md`, `security.md`, `testing.md`.
- `Docs/help/` (18 Dateien): Hilfeseiten, u. a. `index.md`, `import-plugins.md`, `os-interface-tests` (Datei `os-interface-tests.md`), `git-hooks/` (5 Dateien), `security-txt/` (6 Dateien).
- `Docs/images/` (1 SVG), `Docs/screenshots/` (8 Dateien).
- `Docs/features/` (Feature-Artefakte, siehe unten), `Docs/projects/` (Projekt-Artefakte).

Feature- und Projekt-Artefakte:
- Top-Level in `Docs/features/` (11 Dateien mit Präfix `task-issue-…-tasks.md`), dazu Unterordner `Docs/features/task/` (12 Dateien und 6 Ordner: `issue-139-…`, `issue-177-…-schritt-1-…`, `issue-177-…-schritt-2-…`, `issue-189-…`, `issue-212-…`, `issue-288-…` (dieses Issue, untracked)).
- `Docs/projects/task/` enthält nur `issue-177-280a0a2130b7488bbf6a95f3291b7e6f-code-review-orchestrierung-meh/` (10 getrackte Dateien).
- Pfadvorgabe in der Inventur-Anweisung und im Lifecycle-Auftrag: `docs/features/{branchname}/` (Kleinschreibung). Git-Pfad ist `Docs/…`.

## Sonstige Dokumente außerhalb `Docs/`

- Root: `README.md`, `CLAUDE.md`, `THIRD-PARTY-NOTICES.md`, `LICENSE`, `changes.log`.
- `.github/`: `copilot-instructions.md`, `ISSUE_TEMPLATE/` (3 Dateien), `actions/*/action.yml`.
- `site/`: `index.html`, `assets/css/site.css`, `assets/js/demo.js`, `assets/js/theme.js` (statische Projektseite).
- `Rezepte.Web/Resources/UiStrings.resx` (Lokalisierung, keine Doku).
