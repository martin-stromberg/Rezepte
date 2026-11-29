# Bestandsaufnahme: GitHub-Actions-Workflows

Analysierte Workflow-Dateien unter `.github/workflows/` (Stand Commit `bf5a8d0`, Branch
`task/issue-242-b21c52274d894cfda085a6b5a9b3c55e-feat-ci-gaterelease-gate-fuer`).
Es existiert aktuell **kein** `ci-gate`- oder `release-gate`-Job; ein Repo-weiter
Grep nach `ci gate|release gate|ci-gate|release-gate` in `.github/` findet nur den
Schrittnamen „Release gate - tests" in `release.yml` (kein Job, kein Check-Kontext).

## `pr-staging-ci.yml` — „PR CI for Staging"

Datei: `.github/workflows/pr-staging-ci.yml` (359 Zeilen)

- **Trigger:** `pull_request` auf `staging`, Typen `opened`, `synchronize`, `reopened` (Z. 11–18)
- **Concurrency:** `pr-staging-${{ github.event.pull_request.number }}`, `cancel-in-progress: true` (Z. 20–22)
- **Permissions:** `contents: read`, `checks: write`, `pull-requests: read` (Z. 24–27)

| Job-ID | `name:` (Check-Kontext) | `needs:` | `if:` | Rolle |
|--------|------------------------|----------|-------|-------|
| `detect-backmerge` (Z. 30) | – (Kontext = Job-ID) | – | – | Erkennt Backmerge `main`→`staging` via Merge-Parent + Tree-Diff; Output `is_backmerge` (Z. 32–33, 40–62) |
| `static-checks` (Z. 64) | `static checks` | `detect-backmerge` | `is_backmerge != 'true'` | Format-Check (`dotnet format --verify-no-changes --severity error`, Gate 1), Security-Scan (Composite Action, Gate 2), Static Analysis mit `TreatWarningsAsErrors` (Gate 3); `timeout-minutes: 15` |
| `build-and-test` (Z. 103) | `build & test` | `detect-backmerge` | `is_backmerge != 'true'` | Build Web + Tests, `dotnet test --filter "Category!=OsInterface"` mit Coverage (Gate 4), Coverage-Threshold 70 % (Gate 5), Import-Contract-Export, Artefakt-Uploads; `timeout-minutes: 30` |
| `browser-tests` (Z. 207) | `browser tests` | `detect-backmerge` | `is_backmerge != 'true'` | Best-effort-Lane: Playwright/Chromium + `Rezepte.Tests.Browser` + `Category=OsInterface`-Subset; **`continue-on-error: true`** (Z. 217), `timeout-minutes: 45`, Flaky-Retry + Analyzer-Schritte |
| `no-pending-backmerge` (Z. 328) | `no pending backmerge` | `detect-backmerge` | `is_backmerge != 'true'` | Rezepte-spezifischer Blocker: schlägt fehl, solange ein offener Backmerge-PR `main`→`staging` existiert (`gh pr list --base staging --head main`, Z. 346–351); `timeout-minutes: 5` |
| `back-merge-skip` (Z. 353) | – (Kontext = Job-ID) | `detect-backmerge` | `is_backmerge == 'true'` | Reiner Sichtbarkeitsjob („Redundant checks are skipped.") |

**Befund:** Kein Aggregations-/Gate-Job vorhanden. Alle fachlich blockierenden Jobs
(`static-checks`, `build-and-test`, `no-pending-backmerge`) werden bei Backmerge-PRs
per `if:` übersprungen — ein direkt darauf gerichteter required Check würde dort nie
einen Status melden (genau das in der Anforderung beschriebene „Expected"-Problem).

## `staging-ci.yml` — „Pre-Release"

Datei: `.github/workflows/staging-ci.yml` (427 Zeilen)

- **Trigger:** `push` auf `staging` (Z. 14–17)
- **Concurrency:** `staging-ci`, `cancel-in-progress: true` (Z. 19–21)
- **Permissions:** `contents: write`, `pull-requests: write` (Z. 23–25)

| Job-ID | `name:` (Check-Kontext) | `needs:` | `if:` | Rolle |
|--------|------------------------|----------|-------|-------|
| `detect-backmerge` (Z. 28) | – | – | – | Gleiche Merge-Parent-/Tree-Diff-Logik wie im PR-Workflow; Output `is_backmerge` (Z. 30–31, 38–60) |
| `static-checks` (Z. 62) | `static checks` | `detect-backmerge` | `is_backmerge != 'true'` | Wie PR-Workflow (Gates 1–3); `timeout-minutes: 15` |
| `build-and-test` (Z. 92) | `build & test` | `detect-backmerge` | `is_backmerge != 'true'` | Wie PR-Workflow (Gates 4–5 + Contract-Export); `timeout-minutes: 30` |
| `browser-tests` (Z. 192) | `browser tests` | `detect-backmerge` | `is_backmerge != 'true'` | Best-effort-Lane, **`continue-on-error: true`** (Z. 200); bewusst **nicht** in `needs:` von `version` |
| `version` (Z. 306) | `version` | `detect-backmerge`, `static-checks`, `build-and-test` | `is_backmerge != 'true'` | semantic-release-Dry-Run (`--branches staging`), Outputs `changed`, `version`, `rc_tag`, `rc_version` (Z. 312–316); `timeout-minutes: 10` |
| `prerelease` (Z. 374) | `prerelease` | `detect-backmerge`, `version` | `is_backmerge != 'true' && version.outputs.changed == 'true'` | Build/Package via Composite Action, Contract-Export (nur Validierung), `gh release create --prerelease` des RC-Tags; `timeout-minutes: 30` |

**Befund:** Kein `release-gate`-Job vorhanden. `version`/`prerelease` werden in zwei
Fällen übersprungen (Backmerge und `changed != 'true'`) — ein direkt auf `prerelease`
gerichteter required Check bliebe in beiden Fällen ohne Status.

## `sync-staging-with-main.yml` — „Backmerge Main to Staging"

Datei: `.github/workflows/sync-staging-with-main.yml` (71 Zeilen)

- **Trigger:** `push` auf `main` (Z. 12–14); Concurrency `sync-staging-with-main`, `cancel-in-progress: false`
- **Job `backmerge`:** erstellt (idempotent, Label `automated-backmerge`) einen PR
  `main`→`staging`, sofern `staging` hinter `main` liegt (`commits_behind != '0'`, Z. 41–71).
  PR-Body verlangt Merge per „Create a merge commit" (Konvention, nicht erzwungen, Z. 8–10, 66).
- Dieser PR löst `pr-staging-ci.yml` aus; `detect-backmerge` erkennt ihn und überspringt
  die Checks — der künftige `ci-gate`-Job muss hier trivial grün werden.

## `staging-to-main-promotion.yml` — „Staging to Main Promotion"

Datei: `.github/workflows/staging-to-main-promotion.yml` (80 Zeilen)

- **Trigger:** `push` auf `staging` (Z. 14–16); Concurrency `staging-to-main-promotion`, `cancel-in-progress: false`
- **Job `promote`:** erstellt (idempotent, Label `automated-promotion`) einen **Draft**-PR
  `staging`→`main` mit `--head staging` (Z. 63–80). Bei zu `main` identischem Tree
  (`commits_ahead=0`, Z. 43–54) wird kein PR erzeugt.
- Kopf-Branch `staging` ⇒ der Check-Status eines `staging-ci`-Laufs auf dem Push-SHA
  erscheint auf demselben Commit-SHA wie der PR-Head — Mechanismus, auf dem das
  künftige `release gate` aufbaut.

## `verify-pr-source.yml` — „Verify PR Source"

Datei: `.github/workflows/verify-pr-source.yml` (20 Zeilen)

- **Trigger:** `pull_request` auf `main` (Z. 3–5); `permissions: {}`
- **Job `verify-source`** (kein `name:` ⇒ Check-Kontext = Job-ID `verify-source`):
  schlägt fehl, wenn `github.head_ref != 'staging'` (Z. 13–19).
- Ist aktuell der **einzige** required Check auf `main` (verifiziert, siehe
  [branch-protection.md](branch-protection.md)) und bleibt laut Anforderung erhalten.

## Peripher betroffene / nicht betroffene Workflows

| Datei | Bezug |
|-------|-------|
| `release.yml` („Release") | `push` auf `main` + Tags `v*.*.*`; Job `release` mit Schritt „Release gate - tests" (Z. 132) — nur Schrittname, kein Check-Kontext, kein Bezug zum neuen `release gate`-Job. Nicht im Änderungsscope. |
| `security-scan.yml` | Wöchentlicher Scan (`schedule` + `workflow_dispatch`); nutzt dieselbe Composite Action wie `static-checks`. Nicht betroffen. |
| `pages.yml` | Pages-Build/Deploy; PR-Trigger auf `staging`/`main`, aber rein seitenbezogen. Nicht betroffen. |
| `review-architecture-security.yml`, `review-nuget-packages.yml`, `review-compliance.yml` | Zeitgesteuerte Issue-Erzeugung. Nicht betroffen. |

## Composite Actions (von den Gate-Vorgängern genutzt)

| Action | Zweck |
|--------|-------|
| `.github/actions/security-scan` | `dotnet list package --vulnerable --include-transitive`, Gate 2 in `static-checks` beider CI-Workflows |
| `.github/actions/build-and-package` | Self-contained-Publish + ZIP/`update.json`-Erzeugung; genutzt von `prerelease` (staging-ci) und `release` (release.yml) |
| `.github/actions/create-review-issue` | Nur Review-Workflows; nicht betroffen |

## `1.x`-Maintenance-Linie

Der Branch `1.x` besitzt eine eigene Workflow-Kopie (verifiziert via
`gh api .../contents/.github/workflows?ref=1.x`: gleiche Dateiliste inkl.
`pr-staging-ci.yml`/`staging-ci.yml`; dort **kein** `ci-gate`/`release-gate`).
Laut Anforderung bleibt `1.x` ohne Gate-Struktur (Scope-Ausschluss 4).

## Referenzimplementierung (Softwareschmiede, bereits gemergt)

PR [#505](https://github.com/martin-stromberg/Softwareschmiede/pull/505) (gemergt
2026-11-28): `ci-gate`-Job in `pr-staging-ci.yml` + `docs/CI_CD.md` +
`docs/images/pr-pipeline-checks.svg`.
PR [#506](https://github.com/martin-stromberg/Softwareschmiede/pull/506) (gemergt
2026-11-28): `release-gate`-Job in `staging-ci.yml` + Doku/SVG-Erweiterung.

Ist-Stand der dortigen Jobs (abgerufen via GitHub-API, Default-Branch):

```yaml
  ci-gate:
    name: ci gate
    needs: [detect-backmerge, static-checks, build-and-test]
    if: always()
    runs-on: ubuntu-latest
    steps:
      - name: Evaluate result
        run: |
          if [[ "${{ needs.detect-backmerge.outputs.is_backmerge }}" == "true" ]]; then
            echo "Back-merge - static checks/build & test were skipped by design, nothing to gate on."
            exit 0
          fi
          if [[ "${{ needs.static-checks.result }}" != "success" || "${{ needs.build-and-test.result }}" != "success" ]]; then
            echo "::error::static checks or build & test did not succeed."
            exit 1
          fi
          echo "static checks and build & test both succeeded."
```

```yaml
  release-gate:
    name: release gate
    needs: [detect-backmerge, static-checks, build-and-test, version, prerelease]
    if: always()
    runs-on: ubuntu-latest
    steps:
      - name: Evaluate result
        run: |
          if [[ "${{ needs.detect-backmerge.outputs.is_backmerge }}" == "true" ]]; then
            echo "Back-merge - nothing to gate on."
            exit 0
          fi
          if [[ "${{ needs.static-checks.result }}" != "success" || "${{ needs.build-and-test.result }}" != "success" ]]; then
            echo "::error::static checks or build & test did not succeed."
            exit 1
          fi
          if [[ "${{ needs.version.outputs.changed }}" != "true" ]]; then
            echo "No release-worthy changes in this push - nothing to gate on."
            exit 0
          fi
          if [[ "${{ needs.prerelease.result }}" != "success" ]]; then
            echo "::error::prerelease did not succeed."
            exit 1
          fi
          echo "Pre-release succeeded."
```

**Rezepte-Abweichungen gegenüber der Vorlage (für die Übertragung relevant):**

- Rezepte hat den zusätzlichen blockierenden Job `no-pending-backmerge`
  (Softwareschmiede nicht) — muss in die `ci-gate`-Aggregation aufgenommen werden.
- Rezepte nutzt `ubuntu-latest` + `pwsh`-/bash-Schritte; Softwareschmiede läuft auf
  `windows-latest` — die Gate-Auswertung ist dort wie hier Bash.
- Rezeptes best-effort-Job heißt `browser-tests` (Softwareschmiede:
  `os-interface-tests`) — bleibt in beiden Fällen außerhalb der Aggregation.
