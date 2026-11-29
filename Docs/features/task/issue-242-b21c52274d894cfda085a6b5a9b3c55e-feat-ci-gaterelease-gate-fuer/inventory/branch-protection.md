# Bestandsaufnahme: Branch-Protection und Check-Kontexte

Die Branch-Protection-Einstellungen sind **kein Datei-Artefakt** im Repo; der
Ist-Stand wurde per GitHub-API verifiziert (2026-11-29, Account `martin-stromberg`).

## Verifizierter Ist-Stand

| Branch | `protected` | `required_status_checks.contexts` | Nachweis |
|--------|-------------|-----------------------------------|----------|
| `staging` | `true` | `[]` (leer) | `gh api repos/martin-stromberg/Rezepte/branches/staging/protection` |
| `main` | `true` | `["verify-source"]` | `gh api repos/martin-stromberg/Rezepte/branches/main/protection` |
| `1.x` | `false` | – | `gh api repos/martin-stromberg/Rezepte/branches` |

- Rulesets: `gh api repos/martin-stromberg/Rezepte/rulesets` → `[]` — die
  Protection ist klassische Branch-Protection, kein Ruleset.
- Die Anforderungsangaben (leere `contexts` auf `staging`, `verify-source` auf
  `main`) sind damit **bestätigt**.
- Hinweis zur Reproduktion: Mit dem Token des Accounts `softwarewerkstatt`
  (`GH_TOKEN`-Login) liefert die Protection-API `404 Not Found` — Lesen der
  Protection-Details erfordert das `martin-stromberg`-Token (Repo-Owner).
  `protected: true` auf beiden Branches ist aber auch für den anderen Account
  über die Branches-Listen-API sichtbar.

## Aktuell auf den PRs erscheinende Check-Kontexte

Aus den Job-Definitionen (Job-`name:`-Wert, sonst Job-ID — siehe
[workflows.md](workflows.md)):

- **PR gegen `staging`** (`pr-staging-ci.yml`): `static checks`, `build & test`,
  `browser tests` (wegen `continue-on-error` immer grünes Workflow-Signal),
  `no pending backmerge`, `detect-backmerge`, `back-merge-skip`
- **PR gegen `main`** (`verify-pr-source.yml`): `verify-source`
- **Push auf `staging`** (`staging-ci.yml`): `static checks`, `build & test`,
  `browser tests`, `version`, `prerelease` (letztere zwei ggf. `skipped`) —
  erscheinen als Checks auf dem Commit-SHA und damit auf der Promotion-PR,
  deren Head `staging` ist.

## Konsequenz des Ist-Stands (festgestellt, nicht geplant)

- Auf `staging` ist kein Check required: Auto-Merge würde — sofern aktiviert —
  ohne abgeschlossene CI mergen.
- Auf `main` prüft `verify-source` nur die PR-Herkunft (`github.head_ref ==
  'staging'`), nicht den Pre-Release-Erfolg auf dem SHA.
- `static checks`/`build & test`/`no pending backmerge`/`version`/`prerelease`
  können wegen ihrer `if:`-Backmerge-/Changed-Guards nicht direkt required
  werden (übersprungene Jobs melden keinen abschließenden Status).
- Der von GitHub gemeldete Check-Kontext neuer Gate-Jobs ist deren
  `name:`-Wert; er muss exakt zum künftigen Protection-Eintrag passen
  (Vorschlag aus Issue/Referenz: `ci gate` / `release gate`).
