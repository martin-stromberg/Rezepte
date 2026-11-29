# Bestandsaufnahme: Dokumentation

## `Docs/help/github-actions.md`

Datei: `Docs/help/github-actions.md` (133 Zeilen) — zentrale CI/CD-Doku des Repos.

Vorhandene Abschnitte:

| Abschnitt | Zeilen | Inhalt |
|-----------|--------|--------|
| Branch-Modell | 5–16 | Staging-Flow, `1.x`-Maintenance-Linie |
| Pull-Request-Prüfung auf staging | 18–54 | `pr-staging-ci.yml`-Ablauf, `detect-backmerge`, `no pending backmerge`, beide Test-Lanes, Vulnerability-Gate, ApiCompat |
| Staging-Branch-CI | 56–60 | `staging-ci.yml`-Ablauf, Promotion-PR |
| Quellenprüfung für main | 62–64 | `verify-pr-source.yml` |
| Synchronisation staging mit main | 66–68 | `sync-staging-with-main.yml`, Merge-Commit-Konvention |
| Zeitgesteuerte Review-Workflows | 70–88 | Review-Issue-Automatisierung |
| Release-Build | 90–105 | `release.yml`, Artefakte, Contract-Export |
| Versionierung | 107–117 | SemVer-Tag-Regeln |
| GitHub Pages | 119–133 | `pages.yml` |

**Befund:** Es existiert **kein** Abschnitt zu required Status-Checks,
Branch-Protection, Auto-Merge oder Gate-Jobs. Die Doku beschreibt die Lane-
Blockierung nur implizit („blockierende Lane mit Coverage-Gate", Z. 29; „ein
blockierendes Gate", Z. 45). Es wird kein SVG- oder sonstiges Diagramm eingebunden.

## `Docs/help/os-interface-tests.md`

- Lane-Tabelle (Z. 38–41) dokumentiert: `build-and-test` = blockierende Lane,
  `browser-tests` = best-effort (`continue-on-error: true`, „kein `needs:`-Eintrag
  in `version` — ein Fehlschlag blockiert weder Merge noch Gate").
- Enthält die Rerun-Regel `gh run rerun --job <id>` ausschließlich für
  `browser-tests` (Z. 150–158) sowie Flaky-/OsInterface-Konventionen.
- Bestätigt den Status quo, den die Anforderung beibehält (`browser tests`
  nicht-blockierend, außerhalb der Aggregation).

## Bilder/Diagramme

- `Docs/images/`: **existiert nicht** (verifiziert via `ls`).
- Repo-weiter `find` nach `*.svg` (ohne `node_modules`): **kein Treffer** — das
  Repo enthält aktuell keine SVG-Dateien; Diagramm-Stil ist also komplett neu
  anzulegen.
- Stilvorlage existiert extern: `docs/images/pr-pipeline-checks.svg` im Repo
  `martin-stromberg/Softwareschmiede` (via GitHub-API eingesehen:
  1800×1060-viewBox, umrandete Phasen-Panels `.panel-box`, Check-Rechtecke
  `.job-box`, required-Markierung `.job-box.required` + rundes `!`-Badge
  `.badge-circle`, gestrichelt/blass `.job-box.skip` für per Backmerge
  übersprungene Checks, `.job-box.besteffort` gestrichelt). In der
  Softwareschmiede-Doku eingebunden als
  `![Ablaufdiagramm der drei PR-Phasen ...](images/pr-pipeline-checks.svg)`
  (`docs/CI_CD.md`, Abschnitt „Required Status Checks und Auto-Merge").
- Die Softwareschmiede-`CI_CD.md` enthält zudem das dokumentarische Muster:
  Auflistung der required Checks je Branch (`main`: `verify-source` +
  `release gate`; `staging`: nur `ci gate`), Begründung warum Einzel-Jobs nicht
  required sein können, und Fall-Tabellen für beide Gate-Auswertungen.

## Sonstige Doku-Referenzen

- `Docs/testing.md` (Z. 11–23): dokumentiert die Test-Lane-Trennung und die
  lokalen Filterbefehle — konsistent mit den Workflows.
- `Docs/github-pages.md`, `Docs/RELEASE_NOTES.md`, `Docs/dependencies.md`:
  enthalten Bezüge zu Workflows/Releases, aber nichts zu required Checks oder
  Gates — nicht betroffen.
