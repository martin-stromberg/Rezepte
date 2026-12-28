# Bestandsaufnahme: Bootstrap – Preskriptive Strukturkonvention erstellen und Bestand konsolidieren (Issue #288)

Analysiert wurde die gesamte Repository-Struktur (alle 11 Projekte der Solution sowie Root-, `Docs/`-, `scripts/`-, `site/`-, `.github/`- und `.githooks/`-Bereiche), bezogen auf die Anforderung in [requirement.md](requirement.md). Bewertet wird nichts; die Befunde sind Fakten mit Belegen.

Stand: 2026-12-28, Branch `task/issue-288-29b30b543dec4896a0f541dce7b7c520-bootstrap-preskriptive-struktu`, Commit `890af6b`. Einziger uncommitteter Inhalt: dieses Verzeichnis.

## Zusammenfassung

**Repository-Umfang**
- 841 getrackte Dateien, 11 Projekte in `Rezepte.sln`, alle flach in der Repository-Wurzel (kein `src/`- oder `tests/`-Ordner). Details: [verzeichnislayout.md](inventory/verzeichnislayout.md).
- Keine Projekte außerhalb der Solution, die diesen Bestand betreffen; `Rezepte.Web` ist mit 367 Dateien der größte Bereich.

**Vorab-Analyse aus issue.md (verifiziert)**
- Alle drei Behauptungen stimmen mit dem Repository-Stand überein: vier DTO-Ordner in `Rezepte.Web` (`Contracts/`, `Dto/`, `Dtos/`, `Models/`), Demo-Logik in `Services/` mit `DemoData/` nur als ZIP, und `Services/Plugins/` sowie `Services/Settings/` existieren nicht. Details: [vorab-analyse.md](inventory/vorab-analyse.md).

**Befunde über die Vorab-Analyse hinaus** (Details in [parallelstrukturen.md](inventory/parallelstrukturen.md)):
- DTO-Ablage hat fünf Orte: zusätzlich `Rezepte.Import.Abstractions/` (Projekt) und `ViewModels/` (als UI-Modelle). `Dto/` und `Dtos/` existieren parallel.
- `Dtos/ScheduledRecipeDto.cs` und `Contracts/AuthDtos.cs` → `LoginRequest` werden außerhalb ihrer Definitionsdatei nicht referenziert.
- Doppelte Klassen: `Rezepte.Web/Services/Import/ImportParserBase.cs` und `ParsedIngredient.cs` sind bis auf den Namespace identisch mit `Rezepte.Import.PluginSdk/ImportParserBase.cs` und `ParsedIngredient.cs`. Die Tests vergleichen beide Varianten.
- `Rezepte.Web/Services/IRecipeService.cs` enthält nur ein `using`; das Interface liegt in `Services/RecipeService.cs`.
- Zwei Feature-Ablagebäume: `Docs/features/task/…` und `Docs/projects/task/…`. Das Issue 177 existiert in beiden.
- Drei Namensmuster für Feature-Dateien (`task-issue-…`, `issue-…`, nackte Hash-Präfixe).
- Zwei Test-Hilfsordner (`TestHelpers/`, `TestSupport/`); Page-Objects in `Auth/` und `Infrastructure/`.
- Screenshots an drei Orten (`Docs/screenshots/`, `site/screenshots/`, `scripts/screenshots/`); Changelog an zwei Orten (`changes.log`, `Docs/RELEASE_NOTES.md`).
- Mehrere Ablagen für Konfigurations-Typen: `Configuration/LoadingBarOptions.cs` und `LoadingBarSettings.cs` im selben Ordner.
- `Docs/project-structure.md` beschreibt den Bestand unvollständig (fehlende Projekte und Top-Level-Ordner, Schreibweise `docs/`); `.github/copilot-instructions.md` nennt Ordner (`Mappings/`, `Infrastructure/`), die in `Rezepte.Web` nicht existieren.
- `AGENTS.md` existiert nicht (Pfad im Root geprüft).
- Laufzeitordner und Ignorierungen: `Rezepte.Web/exports/` (leer, nicht ignoriert), `Rezepte.Web/updates/` (ignoriert, leere Unterordner), `Rezepte.Web/plugins/` (ignoriert; durch Tests befüllt), `issue.md` (ignoriert, nicht getrackt).
- Git-Ignorierung betrifft Nachweise: `.gitignore:92` (`*.log`) schließt Testlogs aus Git aus.

**Test-Ausgangszustand**: Alle drei Testlanes des Repositorys laufen ohne Fehlschlag. Nachweis: [tests.md](inventory/tests.md).
- Blockierende Lane (`Category!=OsInterface`): 1173 erfolgreich, 0 fehlgeschlagen, 2 übersprungen (Unix-Dateimodi-Tests unter Windows), Exit 0.
- Umgebungssensitive Lane (`Category=OsInterface`): 25 erfolgreich, 0 fehlgeschlagen, Exit 0.
- Browser-Tests (`Rezepte.Tests.Browser`): 60 erfolgreich, 0 fehlgeschlagen, Exit 0.
- Bekannte Testfehler: keine. Testlücken: Coverage-Gate, Release-Build und `dotnet list … --vulnerable` wurden nicht ausgeführt; die Ergebnisse gelten nur für Windows.

## Details

- [Verzeichnislayout](inventory/verzeichnislayout.md): Projekte, Top-Level-Ordner, Unterordner von `Rezepte.Web` und `Rezepte.Tests`, Laufzeitordner.
- [Ablageorte der Artefaktarten](inventory/artefakt-ablageorte.md): DTOs/Contracts, Services/Interfaces, Import-Pipeline, Entities, Controller, UI-Komponenten, Konfiguration, Sicherheit, Tests, Skripte, Dokumentation.
- [Parallelstrukturen und Inkonsistenzen](inventory/parallelstrukturen.md): 18 Befunde P1–P18 mit Belegen.
- [Verifikation der Vorab-Analyse](inventory/vorab-analyse.md): drei Behauptungen aus `issue.md`, je mit Befund.
- [Dokumentation](inventory/dokumentation.md): `Docs/project-structure.md` gegen den Bestand, weitere Strukturaussagen, Ablage der Dokumente.
- [Skripte, Konfiguration und Tooling](inventory/skripte-konfiguration.md): `scripts/`, `.githooks/`, `.github/`, Build-/Paketkonfiguration, `site/`.
- [Tests](inventory/tests.md): Test-Ausgangszustand, Testläufe, Nachweise, Testlücken. Nachweise: [run1-blocking-lane.log](inventory/test-results/run1-blocking-lane.log), [run2-osinterface-lane.log](inventory/test-results/run2-osinterface-lane.log), [run3-browser-lane.log](inventory/test-results/run3-browser-lane.log). Die ursprünglich erzeugten `.trx`-Dateien enthielten Rechnername und lokale Benutzerkontoangaben und wurden deshalb gelöscht, nicht eingecheckt.

Nicht angelegt, weil nicht zutreffend:
- `models.md`, `logic.md`, `enums.md`, `interfaces.md`: Die Anforderung betrifft Verzeichnisse und Ablageorte, keine Klassenlogik. Ablageorte von Interfaces und Entitäten sind in [artefakt-ablageorte.md](inventory/artefakt-ablageorte.md) erfasst.
- `querschnitt.md`: Die Anforderung ändert keine im Code gelebte Verhaltens- oder Musterkonvention; sie ist ein Dokumentations- und Prüfstandard.
