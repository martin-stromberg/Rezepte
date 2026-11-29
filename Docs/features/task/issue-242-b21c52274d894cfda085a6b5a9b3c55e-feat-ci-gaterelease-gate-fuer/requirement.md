# Anforderungsübersetzung

## Metadaten

- Aufgaben-ID: `b21c5227-4d89-4cfd-a085-a6b5a9b3c55e`
- Branch: `task/issue-242-b21c52274d894cfda085a6b5a9b3c55e-feat-ci-gaterelease-gate-fuer`
- Issue: [#242](https://github.com/martin-stromberg/Rezepte/issues/242) — „feat: ci-gate/release-gate für sicheres Auto-Merge gegen staging/main"
- Referenzimplementierung: Softwareschmiede PRs [#505](https://github.com/martin-stromberg/Softwareschmiede/pull/505) und [#506](https://github.com/martin-stromberg/Softwareschmiede/pull/506) (bereits gemergt)

## Fachliche Zusammenfassung

Die GitHub-Actions-Pipeline erhält zwei neue aggregierende Gate-Jobs, die als required Status-Checks in der Branch-Protection dienen: `ci gate` in `.github/workflows/pr-staging-ci.yml` bündelt die blockierenden PR-Checks (`static checks`, `build & test`, `no pending backmerge`) zu einem einzigen Check-Kontext und wird auf automatischen Backmerge-PRs (`main` → `staging`) trivial grün; `release gate` in `.github/workflows/staging-ci.yml` bescheinigt auf dem `staging`-Head-SHA den Erfolg des Pre-Release-Laufs (`static checks`, `build & test`, `version`, ggf. `prerelease`) und erscheint — weil die automatische Promotion-PR `staging` als Head-Branch hat — als Check auf der Promotion-PR gegen `main`. Erst damit können required Checks bzw. sicheres Auto-Merge auf `staging` und `main` aktiviert werden, ohne dass per `detect-backmerge` übersprungene Jobs den Merge dauerhaft auf „Expected" blockieren. Ergänzend wird die CI/CD-Dokumentation um ein SVG-Phasen-Diagramm der Checks erweitert.

## Fachlicher Scope

- **Verarbeitungseinheit:** Der aggregierte Check-Status (Check-Run) auf dem Head-SHA einer Pull Request — einerseits `ci gate` für PRs gegen `staging` (PR-CI-Lauf), andererseits `release gate` auf dem `staging`-Commit-SHA, der zugleich Head der automatischen Draft-Promotion-PR `staging` → `main` ist (Pre-Release-Lauf).
- **Auslösende Ereignisse:**
  - `pull_request` (`opened`, `synchronize`, `reopened`) gegen `staging` → Lauf von `pr-staging-ci.yml` inklusive neuem `ci-gate`-Job.
  - `push` auf `staging` → Lauf von `staging-ci.yml` inklusive neuem `release-gate`-Job; GitHub ordnet den Check dem Commit-SHA zu, nicht dem auslösenden Workflow-Lauf.
  - Maintainer-Aktion außerhalb der Workflows: Eintrag der Check-Kontexte in den Branch-Protection-Einstellungen des Repos (Voraussetzung für die eigentliche Wirkung).
- **Erwartete Wirkung:**
  - Auf PRs gegen `staging` ist `ci gate` der einzige required Check: Bei regulären PRs wird er nur grün, wenn `static checks`, `build & test` und `no pending backmerge` alle `success` sind; beim automatischen Backmerge-PR `main` → `staging` wird er ohne Lauf der eigentlichen Checks sofort grün und blockiert den Merge nicht. Auto-Merge gegen `staging` mergt dadurch nie vor grünem Gate.
  - Auf der Promotion-PR gegen `main` sind `verify-source` (bestehend) und `release gate` (neu) required; `release gate` spiegelt Erfolg/Fehlschlag des Pre-Release-Laufs auf genau dem Head-SHA der PR.
  - `browser tests` bleibt sichtbar, aber nicht-blockierend (best-effort, `continue-on-error`).
- **Umgang mit fehlenden Objekten:**
  - Required-Check-Eintrag auf `staging` (Ist-Stand: `required_status_checks.contexts` leer) und `release gate`-Eintrag auf `main`: **erzeugen** — Admin-Schritt in den Repo-Einstellungen, nicht per Workflow möglich; der einzutragende Kontextname ist der `name:`-Wert des Gate-Jobs.
  - `verify-source` auf `main`: **wiederverwenden** — bleibt als required Check bestehen.
  - Fehlender `release gate`-Status auf einer zum Aktivierungszeitpunkt bereits offenen Promotion-PR: **erzeugen** durch erneuten `staging-ci`-Lauf auf dem Head-SHA (Push auf `staging` oder Workflow-Re-Run) — sonst bleibt der Kontext auf „Expected" und blockiert.
  - Durch `concurrency: cancel-in-progress` abgebrochener Gate-Lauf (`cancelled`-Status): **erzeugen** durch den nächsten Lauf (neuer Push triggert automatisch); bis dahin blockiert der required Check — akzeptiertes Restrisiko.
- **Scope-Ausschlüsse:**
  1. `browser tests` wird nicht in die Gate-Aggregation aufgenommen — ein Fehlschlag der umgebungssensitiven Lane (Browser + `Category=OsInterface`-Subset) verhindert kein Auto-Merge. Dokumentierte Design-Entscheidung (best-effort, `continue-on-error`, bis ~45 min Laufzeit), kein Sicherheitsverlust gegenüber dem Status quo, aber ein bewusster Kompromiss.
  2. `back-merge-skip` bleibt reiner Sichtbarkeitsjob und ist nicht Teil der Aggregation.
  3. Die Merge-Methode des Backmerge-PRs („Create a merge commit" statt Rebase/Squash, damit Release-Tags auf `staging` erreichbar bleiben) wird durch das Gate nicht technisch erzwungen — bleibt dokumentierte Konvention.
  4. Keine Gate-Struktur für die `1.x`-Maintenance-Linie — sie besitzt eine eigene Workflow-Kopie; falls dort künftig required Checks gewünscht sind, ist das ein separates Vorhaben.
  5. Keine Änderung an der Backmerge-Erkennung (`detect-backmerge`: Merge-Parent + Tree-Diff), an den Test-Lanes, am Coverage-Gate oder an der bestehenden Job-Logik der beiden Workflows.
  6. Fehlschlag-Semantik von `detect-backmerge` bleibt fail-safe: Fällt `detect-backmerge` selbst aus, schlägt auch das Gate fehl (kein stilles Durchwinken).

## Betroffene Klassen und Komponenten

Es handelt sich um ein reines CI-/Infrastruktur-Feature ohne Anwendungscode; betroffen sind Workflow- und Dokumentationsartefakte:

- `.github/workflows/pr-staging-ci.yml` — neuer Job `ci-gate` mit `name: ci gate` (Vorschlag), `needs: [detect-backmerge, static-checks, build-and-test, no-pending-backmerge]`, `if: always()`, plus Auswerteschritt.
- `.github/workflows/staging-ci.yml` — neuer Job `release-gate` mit `name: release gate` (Vorschlag), `needs: [detect-backmerge, static-checks, build-and-test, version, prerelease]`, `if: always()`, plus Auswerteschritt.
- `Docs/help/github-actions.md` — Ergänzung der CI/CD-Dokumentation um die Gate-Logik und Einbindung des SVG-Diagramms.
- Neue SVG-Datei mit dem Phasen-Diagramm der drei PR-Phasen (PR → `staging`, PR → `main` als Draft, Backmerge-PR), voraussichtlich unter `Docs/images/` (Stilvorlage: Softwareschmiede `docs/images/pr-pipeline-checks.svg` — umrandete Phasen-Flächen, Rechtecke je Check, rundes „!"-Badge bei required Checks, gestrichelt/blass bei per Backmerge übersprungenen Checks).
- Branch-Protection-Einstellungen des Repos (kein Datei-Artefakt; Maintainer-Schritt mit Admin-Rechten).
- Tests: keine Anwendungstests betroffen; Verifikation erfolgt über YAML-Korrektheit und beobachtetes Check-Verhalten auf echten PRs (regulärer PR, Backmerge-PR, Promotion-PR).

## Implementierungsansatz

- **`ci-gate` in `pr-staging-ci.yml`:** `needs` auf `detect-backmerge` und alle drei blockierenden Jobs inklusive `no-pending-backmerge` — dieser Rezepte-spezifische Job existiert in der Softwareschmiede-Vorlage nicht; ohne ihn in der Aggregation würde ein roter `no pending backmerge` kein Merge mehr verhindern. `if: always()` hebt das implizite `success()`-Gating von `needs:` auf, sodass der Job auch bei fehlgeschlagenen oder übersprungenen Vorgängern läuft. Ein Shell-Schritt wertet `needs.<job>.result` aus:
  - `needs.detect-backmerge.outputs.is_backmerge == 'true'` → Erfolg (Checks sind per Design übersprungen).
  - Sonst Fehlschlag, sobald eines der Resultate von `static-checks`, `build-and-test`, `no-pending-backmerge` nicht `success` ist.
- **`release-gate` in `staging-ci.yml`:** analog mit `needs: [detect-backmerge, static-checks, build-and-test, version, prerelease]` und drei Auswertungsfällen:
  - Backmerge → Erfolg.
  - `needs.version.outputs.changed != 'true'` → Erfolg, sofern `static-checks`, `build-and-test` und `version` `success` sind; `prerelease` ist dann per Design `skipped` (nichts zu releasen ist nicht „unsafe").
  - Sonst zusätzlich `prerelease` == `success` erforderlich.
- Der von GitHub gemeldete Check-Kontext ist der `name:`-Wert des Jobs (`ci gate` / `release gate`) — er muss exakt mit dem Branch-Protection-Eintrag übereinstimmen.
- Funktionsweise auf `main`: `staging-ci.yml` läuft auf `push` nach `staging`; da die Promotion-PR über `staging-to-main-promotion.yml` mit `--head staging` erzeugt wird, erscheint `release gate` als Check auf dem PR-Head-SHA.
- Abhängigkeiten: keinerlei neue Laufzeit- oder Paketabhängigkeiten; die Auswertung erfolgt über `needs.*`-Kontexte (`result`, `outputs`) in einem Bash-Step. Referenzmuster: Softwareschmiede PRs #505/#506 — übernehmen, aber Rezepte-Abweichungen (`no-pending-backmerge`, Job-Namen) berücksichtigen.
- Rollout-Reihenfolge (verbindlich): erst die Gate-Jobs mergen und einmal Status melden lassen, danach die required Checks in den Repo-Einstellungen eintragen.

## Konfiguration

Keine Anwendungs- oder Laufzeitkonfiguration erforderlich. Die einzige fachliche „Konfiguration" sind die Job-`name:`-Werte (Festlegung der Check-Kontextnamen) sowie die manuell zu pflegenden Einträge in den Branch-Protection-Einstellungen — deren Übereinstimmung ist verbindlich.

## Akzeptanzkriterien

1. Bei regulären PRs gegen `staging` ist `ci gate` der einzige required Check und wird erst grün, wenn `static checks`, `build & test` und `no pending backmerge` erfolgreich waren.
2. Beim automatischen Backmerge-PR `main` → `staging` wird `ci gate` ohne Lauf der eigentlichen Checks grün und blockiert den Merge nicht.
3. Auf der Promotion-PR `staging` → `main` sind `verify-source` und `release gate` required; `release gate` spiegelt Erfolg/Fehlschlag von `static checks`, `build & test`, `version` und (bei `changed == 'true'`) `prerelease` auf demselben SHA.
4. Das SVG-Diagramm der drei PR-Phasen mit den jeweiligen Checks ist in `Docs/help/github-actions.md` eingebunden.

## Bekannte Restrisiken (aus der Anforderung übernommen)

- **Best-effort vs. Absicherung:** `browser tests` bleibt nicht-blockierend — ein dortiger Fehlschlag verhindert kein Auto-Merge (dokumentierte Design-Entscheidung, bewusster Kompromiss).
- **Cancelled-Runs:** `cancel-in-progress: true` kann einen laufenden Gate auf `cancelled` setzen; der required Check blockiert dann bis ein neuer Lauf ihn ersetzt.
- **Merge-Methode:** „Create a merge commit" für den Backmerge-PR ist Konvention, wird nicht technisch erzwungen.
- **Edge-Case Backmerge-Erkennung:** Ein regulärer PR mit zufällig zu `main` identischem Tree würde als Backmerge gewertet und das Gate trivial passieren — praktisch irrelevant.

## Offene Fragen

1. Finale Check-Run-Namen für die Branch-Protection-Einträge bestätigen (`name:` der Gate-Jobs; Vorschlag aus dem Issue: `ci gate` / `release gate`).
2. Bestätigen, dass `browser tests` nicht-blockierend bleibt (Status quo, dokumentiert in `Docs/help/os-interface-tests.md`); andernfalls wäre der Job in die `ci-gate`-Aggregation aufzunehmen.
3. Wer führt den Admin-Schritt (Eintrag der required Checks in den Repo-Einstellungen) aus und zu welchem Zeitpunkt — inklusive der Frage, ob eine zum Aktivierungszeitpunkt offene Promotion-PR per Re-Run/Push einen `release gate`-Status erhält.
4. Pfad und Dateiname des SVG-Diagramms festlegen (Vorschlag: `Docs/images/pr-pipeline-checks.svg` analog zur Softwareschmiede-Vorlage).
