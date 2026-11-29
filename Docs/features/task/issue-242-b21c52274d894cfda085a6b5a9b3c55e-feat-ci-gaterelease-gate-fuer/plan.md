# Umsetzungsplan: ci-gate/release-gate für sicheres Auto-Merge gegen staging/main

## Übersicht

Die GitHub-Actions-Pipeline erhält zwei aggregierende Gate-Jobs, die als required
Status-Checks in der Branch-Protection dienen: `ci gate` in
`.github/workflows/pr-staging-ci.yml` bündelt die blockierenden PR-Checks
(`static checks`, `build & test`, `no pending backmerge`) und wird auf
Backmerge-PRs trivial grün; `release gate` in `.github/workflows/staging-ci.yml`
bescheinigt auf dem `staging`-Head-SHA den Erfolg des Pre-Release-Laufs und
erscheint damit als Check auf der automatischen Draft-Promotion-PR gegen `main`.
Ergänzend wird `Docs/help/github-actions.md` um einen Abschnitt zu required
Checks inklusive SVG-Phasen-Diagramm erweitert. Reines CI-/Infrastruktur-Feature
ohne Anwendungscode.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen bzw.
konkretisiert aus dem Abschnitt `Fachlicher Scope` der `requirement.md`:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Der aggregierte Check-Run-Status auf dem Head-SHA einer Pull Request: `ci gate` für PRs gegen `staging` (PR-CI-Lauf in `pr-staging-ci.yml`), `release gate` auf dem `staging`-Commit-SHA (Pre-Release-Lauf in `staging-ci.yml`), der zugleich Head der automatischen Draft-Promotion-PR `staging` → `main` ist |
| Auslösende Ereignisse | `pull_request` (`opened`, `synchronize`, `reopened`) gegen `staging` → Lauf von `pr-staging-ci.yml` inklusive `ci-gate`-Job; `push` auf `staging` → Lauf von `staging-ci.yml` inklusive `release-gate`-Job; Maintainer-Aktion außerhalb der Workflows: Eintrag der Check-Kontexte in den Branch-Protection-Einstellungen |
| Erwartete Wirkung | Auf PRs gegen `staging` ist `ci gate` der einzige required Check: grün nur bei `success` von `static checks`, `build & test` und `no pending backmerge`; beim Backmerge-PR `main` → `staging` trivial grün. Auf der Promotion-PR gegen `main` sind `verify-source` (bestehend) und `release gate` (neu) required. `browser tests` bleibt sichtbar, aber nicht-blockierend |
| Umgang mit fehlenden Objekten | Required-Check-Eintrag auf `staging` (Ist: leer) und `release gate`-Eintrag auf `main`: **erzeugen** — Admin-Schritt in den Repo-Einstellungen, einzutragender Kontextname ist der `name:`-Wert des Gate-Jobs. `verify-source` auf `main`: **wiederverwenden** — bleibt required. Fehlender `release gate`-Status auf einer zum Aktivierungszeitpunkt offenen Promotion-PR: **erzeugen** durch erneuten `staging-ci`-Lauf auf dem Head-SHA (Push auf `staging` oder Workflow-Re-Run). Durch `cancel-in-progress` abgebrochener Gate-Lauf (`cancelled`): **erzeugen** durch nächsten Lauf — akzeptiertes Restrisiko |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | `browser tests` wird nicht in die Gate-Aggregation aufgenommen — ein Fehlschlag der umgebungssensitiven Lane verhindert kein Auto-Merge | Dokumentierte Design-Entscheidung (best-effort, `continue-on-error`, bis ~45 min Laufzeit, siehe `Docs/help/os-interface-tests.md`); per Issue-Vorgabe bestätigt | bestätigt |
| 2 | `back-merge-skip` bleibt reiner Sichtbarkeitsjob und ist nicht Teil der Aggregation | Per Issue-Vorgabe bestätigt — der Job existiert nur zur Sichtbarkeit des Backmerge-Falls | bestätigt |
| 3 | Die Merge-Methode des Backmerge-PRs („Create a merge commit") wird durch das Gate nicht technisch erzwungen | Bleibt dokumentierte Konvention; Release-Tags müssen auf `staging` erreichbar bleiben | bestätigt |
| 4 | Keine Gate-Struktur für die `1.x`-Maintenance-Linie | `1.x` besitzt eigene Workflow-Kopien; falls dort required Checks gewünscht sind, ist das ein separates Vorhaben. Per Issue-Vorgabe bestätigt | bestätigt |
| 5 | Keine Änderung an der Backmerge-Erkennung (`detect-backmerge`: Merge-Parent + Tree-Diff), an den Test-Lanes, am Coverage-Gate oder an der bestehenden Job-Logik der beiden Workflows | `detect-backmerge` ist die Vorlage, die andere Projekte kopieren — explizit nicht anzufassen | bestätigt |
| 6 | Fehlschlag-Semantik von `detect-backmerge` bleibt fail-safe | Fällt `detect-backmerge` selbst aus, ist `is_backmerge` leer (≠ `true`), die Downstream-Jobs werden `skipped` und das Gate schlägt über die `result`-Prüfung fehl — kein stilles Durchwinken | bestätigt |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|------------------|------------|
| Check-Kontextnamen | Job-IDs `ci-gate`/`release-gate` mit `name: ci gate` bzw. `name: release gate` | Der von GitHub gemeldete Check-Kontext ist der `name:`-Wert; er muss exakt mit dem Branch-Protection-Eintrag übereinstimmen. Namen per Issue-Vorgabe aus der Softwareschmiede-Referenz |
| `ci-gate`-Aggregation | `needs: [detect-backmerge, static-checks, build-and-test, no-pending-backmerge]` | Rezepte-Abweichung zur Referenz: `no-pending-backmerge` existiert nur hier; ohne ihn in der Aggregation würde ein roter `no pending backmerge` kein Merge mehr verhindern. Per Issue-Vorgabe |
| `release-gate`-Auswertung | Zusätzliche Prüfung `needs.version.result == 'success'` vor der `changed`-Auswertung | Schließt eine Lücke der Referenzimplementierung: dort würde ein fehlgeschlagener `version`-Job über leeres `changed`-Output (`!= 'true'`) als „nichts zu releasen" grün durchgehen. Die Anforderung verlangt explizit `success` für `version` — die Prüfung ist fail-safe |
| Auswerteschritt | Ein Bash-`run:`-Schritt ohne Checkout, der `needs.*.result` und `needs.*.outputs` auswertet; `if: always()` auf Job-Ebene | Referenzmuster (Softwareschmiede PRs #505/#506): `if: always()` hebt das implizite `success()`-Gating von `needs:` auf, sodass der Gate-Job auch bei fehlgeschlagenen oder übersprungenen Vorgängern läuft und selbst immer einen Status meldet. Kein Checkout nötig — der Job liest nur Job-Metadaten |
| Runner/Timeout | `runs-on: ubuntu-latest`, `timeout-minutes: 5` | Folgt der Repo-Konvention (alle bestehenden Jobs tragen `timeout-minutes`; Workflows laufen auf `ubuntu-latest`) |
| SVG-Diagramm | Neue Datei `Docs/images/pr-pipeline-checks.svg` (Verzeichnis `Docs/images/` ist neu anzulegen) | Analog zur Softwareschmiede-Vorlage `docs/images/pr-pipeline-checks.svg`; Rezepte nutzt `Docs/` (Großschreibung) als Dokumentationswurzel. Einbindung aus `Docs/help/github-actions.md` per relativem Pfad `../images/pr-pipeline-checks.svg` |

## Programmabläufe

### PR-CI-Lauf mit `ci-gate` (regulärer PR gegen `staging`)

1. `pull_request` (`opened`/`synchronize`/`reopened`) gegen `staging` startet `pr-staging-ci.yml`; die `concurrency`-Gruppe `pr-staging-<nr>` bricht veraltete Läufe ab.
2. `detect-backmerge` ermittelt `is_backmerge` (Merge-Parent + Tree-Diff) → für reguläre PRs `false`.
3. `static-checks`, `build-and-test`, `no-pending-backmerge` und `browser-tests` laufen parallel (`browser-tests` best-effort mit `continue-on-error`).
4. `ci-gate` läuft wegen `if: always()` in jedem Fall und wertet aus:
   - `needs.detect-backmerge.outputs.is_backmerge == 'true'` → `exit 0` (nichts zu gaten).
   - Sonst: `exit 1` mit `::error::`, sobald `needs.static-checks.result`, `needs.build-and-test.result` oder `needs.no-pending-backmerge.result` ≠ `success` (deckt `failure`, `cancelled` und `skipped` ab).
   - Sonst → `exit 0`.
5. GitHub meldet den Check-Kontext `ci gate` auf dem PR-Head-SHA; mit aktivem required Check ist der Merge erst nach grünem Gate möglich.

Beteiligte Artefakte: `.github/workflows/pr-staging-ci.yml` (Jobs `detect-backmerge`, `static-checks`, `build-and-test`, `no-pending-backmerge`, neu `ci-gate`).

### Backmerge-PR `main` → `staging` (Gate trivial grün)

1. `push` auf `main` triggert `sync-staging-with-main.yml` → erstellt idempotent PR `main` → `staging`.
2. `pr-staging-ci.yml` läuft auf diesem PR; `detect-backmerge` meldet `is_backmerge == 'true'`.
3. `static-checks`, `build-and-test`, `no-pending-backmerge`, `browser-tests` werden per `if:` übersprungen (`skipped`); `back-merge-skip` läuft als Sichtbarkeitsjob.
4. `ci-gate` läuft (`if: always()`), erkennt `is_backmerge == 'true'` → `exit 0`, ohne auf die übersprungenen Ergebnisse zu warten.
5. Der required Check `ci gate` wird grün und blockiert den Backmerge-Merge nicht.

Beteiligte Artefakte: `.github/workflows/sync-staging-with-main.yml` (unverändert), `.github/workflows/pr-staging-ci.yml` (neu `ci-gate`).

### Pre-Release-Lauf mit `release-gate` (Push auf `staging`)

1. `push` auf `staging` startet `staging-ci.yml`; `concurrency`-Gruppe `staging-ci` bricht veraltete Läufe ab.
2. `detect-backmerge` ermittelt `is_backmerge` (Backmerge-Push: Tree identisch zu `main` → `true`).
3. `static-checks` und `build-and-test` laufen parallel; `version` (needs beider) führt den semantic-release-Dry-Run aus und setzt Output `changed`; `prerelease` läuft nur bei `changed == 'true'`.
4. `release-gate` läuft wegen `if: always()` immer und wertet aus:
   - `is_backmerge == 'true'` → `exit 0` (trivial).
   - `static-checks.result`, `build-and-test.result` oder `version.result` ≠ `success` → `exit 1` mit `::error::`.
   - `needs.version.outputs.changed != 'true'` → `exit 0` (`prerelease` per Design `skipped` — nichts zu releasen ist nicht „unsafe").
   - `needs.prerelease.result != 'success'` → `exit 1`.
   - Sonst → `exit 0`.
5. GitHub ordnet den Check-Kontext `release gate` dem Push-SHA zu. `staging-to-main-promotion.yml` erstellt parallel die Draft-PR `staging` → `main` mit `--head staging` — derselbe SHA trägt den `release gate`-Status, der darum auf der Promotion-PR erscheint.

Beteiligte Artefakte: `.github/workflows/staging-ci.yml` (Jobs `detect-backmerge`, `static-checks`, `build-and-test`, `version`, `prerelease`, neu `release-gate`), `.github/workflows/staging-to-main-promotion.yml` (unverändert), `.github/workflows/verify-pr-source.yml` (unverändert).

### Fail-safe bei `detect-backmerge`-Fehlschlag

1. Schlägt `detect-backmerge` selbst fehl, bleibt `is_backmerge` leer (≠ `'true'`).
2. Alle downstream Jobs werden `skipped`; die Gate-Jobs laufen trotzdem (`if: always()`).
3. Die `result`-Prüfung wertet `skipped` als ≠ `success` → Gate schlägt fehl. Kein stilles Durchwinken (Scope-Festlegung 6).

## Neue Klassen

Keine — das Feature enthält keinen Anwendungscode. Neu angelegte Artefakte:

| Artefakt | Typ | Zweck |
|----------|-----|-------|
| Job `ci-gate` in `pr-staging-ci.yml` | Workflow-Job | Aggregierender required Check `ci gate` auf PRs gegen `staging` |
| Job `release-gate` in `staging-ci.yml` | Workflow-Job | Aggregierender required Check `release gate` auf dem `staging`-Push-SHA |
| `Docs/images/pr-pipeline-checks.svg` | SVG-Diagramm | Phasen-Diagramm der drei PR-Phasen mit ihren Checks (Stilvorlage: Softwareschmiede `docs/images/pr-pipeline-checks.svg`) |

## Änderungen an bestehenden Klassen

Es werden keine Klassen geändert; die Änderungen betreffen zwei Workflow-Dateien und ein Dokumentationsdokument.

### `.github/workflows/pr-staging-ci.yml` (Workflow)

- **Neuer Job `ci-gate`** (am Ende des `jobs:`-Blocks, nach `back-merge-skip`):
  - `name: ci gate` — legt den Check-Kontext für die Branch-Protection fest.
  - `needs: [detect-backmerge, static-checks, build-and-test, no-pending-backmerge]`
  - `if: always()` — hebt das implizite `success()`-Gating von `needs:` auf.
  - `runs-on: ubuntu-latest`, `timeout-minutes: 5`.
  - Ein Bash-Schritt `Evaluate result` (kein Checkout): Backmerge → `exit 0`; sonst `exit 1` mit `::error::`, wenn eines der drei `result`-Werte ≠ `success`; sonst `exit 0`.
- Keine sonstigen Änderungen — Trigger, `concurrency`, `permissions` und alle bestehenden Jobs bleiben unverändert.

### `.github/workflows/staging-ci.yml` (Workflow)

- **Neuer Job `release-gate`** (am Ende des `jobs:`-Blocks, nach `prerelease`):
  - `name: release gate`.
  - `needs: [detect-backmerge, static-checks, build-and-test, version, prerelease]`
  - `if: always()`, `runs-on: ubuntu-latest`, `timeout-minutes: 5`.
  - Ein Bash-Schritt `Evaluate result` (kein Checkout) mit den vier Auswertungsfällen aus dem Ablauf „Pre-Release-Lauf mit `release-gate`" (inkl. `version.result`-Prüfung).
- Keine sonstigen Änderungen.

### `Docs/help/github-actions.md` (Dokumentation)

- **Neuer Abschnitt „Required Status Checks und Auto-Merge"** zwischen „Synchronisation staging mit main" (Z. 66–68) und „Zeitgesteuerte Review-Workflows" (Z. 70):
  - Einbindung des SVG: `![Ablaufdiagramm der drei PR-Phasen (PR → staging, PR → main, PR Backmerge) mit ihren Checks; required sind verify-source, release gate und ci gate](../images/pr-pipeline-checks.svg)`.
  - Liste der required Checks je Branch: `staging` → nur `ci gate`; `main` → `verify-source` + `release gate` (Dokumentationsstand „nach Admin-Eintrag", mit Hinweis auf den Maintainer-Schritt).
  - Begründung, warum `static checks`/`build & test`/`no pending backmerge`/`version`/`prerelease` nicht einzeln required sein können (`if:`-Guards → übersprungene Jobs melden keinen Status → „Expected"-Blockade).
  - Fall-Tabelle für `ci-gate` (Feature-PR grün / Feature-PR rot / Backmerge-PR trivial — analog Softwareschmiede-Vorlage, ergänzt um `no pending backmerge`).
  - Fall-Tabelle für `release-gate` (Backmerge-Push / Push ohne release-relevante Commits / Pre-Release-Erfolg / Fehlschlag).
  - Hinweis: `browser tests` ist bewusst nicht Teil der `needs:` (best-effort, `continue-on-error`, bis ~45 min Laufzeit).
  - Hinweis zum Mechanismus: `release gate` läuft auf `push` → `staging`, erscheint aber auf der Promotion-PR, weil deren Head `staging` ist (gleicher SHA; GitHub ordnet Status-Checks dem SHA zu, nicht dem Workflow-Lauf).
  - Hinweis zum Restrisiko `cancel-in-progress`: Ein Abbruch durch die `concurrency`-Gruppe kann auch einen `staging-ci`-Lauf abbrechen, sodass der Push-SHA — und damit die Promotion-PR — ohne `release gate`-Status bleibt; Abhilfe: Workflow-Re-Run oder nächster Push.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine — es gibt keine neuen oder geänderten Eingaben. Die einzige Konsistenzbedingung (Job-`name:`-Wert = Branch-Protection-Kontext) ist keine Laufzeit-Validierung, sondern eine dokumentierte Konvention; ein Tippfehler äußert sich als dauerhaft „Expected"-Status und wird im Maintainer-Schritt durch Beobachtung des ersten echten Laufs abgesichert.

## Konfigurationsänderungen

Keine Anwendungs- oder Laufzeitkonfiguration. Die fachlich verbindlichen „Konfigurationswerte":

| Eintrag | Typ | Wert | Zweck |
|---------|-----|------|-------|
| `name:` des Jobs `ci-gate` | Check-Kontext | `ci gate` | Required-Check-Name für `staging` — muss exakt zum Protection-Eintrag passen |
| `name:` des Jobs `release-gate` | Check-Kontext | `release gate` | Required-Check-Name für `main` — muss exakt zum Protection-Eintrag passen |
| Branch-Protection `staging` → `required_status_checks.contexts` | Externe Repo-Einstellung (kein Datei-Artefakt) | `[ci gate]` | Maintainer-/Admin-Schritt nach dem Merge; Ist-Stand: `[]` |
| Branch-Protection `main` → `required_status_checks.contexts` | Externe Repo-Einstellung (kein Datei-Artefakt) | `[verify-source, release gate]` | Maintainer-/Admin-Schritt nach dem Merge; `verify-source` bleibt bestehen |

## Seiteneffekte und Risiken

- **`pages.yml`-Checks:** Der Pages-Build läuft ebenfalls auf PRs gegen `staging`/`main` und erscheint weiterhin als zusätzlicher nicht-required Check — kein Eingriff, aber bewusst außerhalb der Aggregation.
- **Sichtbares rotes Signal bei `browser tests`:** Der Job bleibt best-effort; ein roter `browser tests`-Check blockiert weiterhin nicht, steht aber sichtbar auf dem PR — Verhalten unverändert, durch das Gate nicht verschlechtert.
- **Cancelled-Runs:** `cancel-in-progress: true` kann einen laufenden Gate auf `cancelled` setzen; der required Check blockiert dann, bis ein neuer Lauf ihn ersetzt (automatisch beim nächsten Push/PR-Update) — akzeptiertes Restrisiko.
- **Edge-Case Backmerge-Erkennung:** Ein regulärer PR mit zufällig zu `main` identischem Tree würde als Backmerge gewertet und das Gate trivial passieren — praktisch irrelevant.
- **Namensgleichheit:** Ein Tippfehler im Protection-Eintrag relativ zu `name:` erzeugt einen dauerhaften „Expected"-Status ohne Statusquelle; Abhilfe: Eintrag korrigieren. Wird im Maintainer-Schritt durch Beobachtung des ersten Laufs abgesichert.
- **Bereits offene Promotion-PR zum Aktivierungszeitpunkt:** Hat der `staging`-Head-SHA noch keinen `release gate`-Status, bleibt der required Kontext auf „Expected" und blockiert; Abhilfe: erneuter `staging-ci`-Lauf (Push oder Workflow-Re-Run). Im Maintainer-Schritt dokumentiert.

## Umsetzungsreihenfolge

1. **`ci-gate`-Job in `.github/workflows/pr-staging-ci.yml` ergänzen**
   - Voraussetzungen: Keine — alle referenzierten Jobs (`detect-backmerge`, `static-checks`, `build-and-test`, `no-pending-backmerge`) existieren bereits mit `outputs`/`result`-Kontexten.
   - Beschreibung: Neuen Job `ci-gate` am Ende des `jobs:`-Blocks einfügen (`name: ci gate`, `needs:` aller vier Vorgänger, `if: always()`, `runs-on: ubuntu-latest`, `timeout-minutes: 5`, Bash-Auswerteschritt ohne Checkout).

2. **`release-gate`-Job in `.github/workflows/staging-ci.yml` ergänzen**
   - Voraussetzungen: Keine — alle referenzierten Jobs (`detect-backmerge`, `static-checks`, `build-and-test`, `version` mit Output `changed`, `prerelease`) existieren bereits.
   - Beschreibung: Neuen Job `release-gate` am Ende des `jobs:`-Blocks einfügen (`name: release gate`, `needs:` aller fünf Vorgänger, `if: always()`, Bash-Auswerteschritt mit vier Fällen inkl. `version.result`-Prüfung).

3. **YAML-Syntax der geänderten Workflows lokal prüfen**
   - Voraussetzungen: Schritte 1–2.
   - Beschreibung: Beide Dateien parsen lassen (z. B. `python -c "import yaml,sys; yaml.safe_load(open(f))"` je Datei oder `npx yaml-lint`). Es existiert kein `actionlint`-Setup im Repo — die Syntaxprüfung ist manueller Verifikationsschritt, kein neuer CI-Schritt.

4. **`Docs/images/` anlegen und `pr-pipeline-checks.svg` erstellen**
   - Voraussetzungen: Schritte 1–2 (für korrekte Job-Namen/needs im Diagramm).
   - Beschreibung: SVG nach Stilvorlage der Softwareschmiede (`viewBox 0 0 1800 1060`, `.panel-box`-Phasen-Panels, `.job-box`-Check-Rechtecke, `.job-box.required` mit rundem `!`-Badge `.badge-circle` oben rechts, `.job-box.skip` gestrichelt/blass, `.job-box.besteffort` gestrichelt, Pills für Branches, Merge-Schleife zurück zu `staging`). Rezepte-Abweichungen: Check `no pending backmerge` in Phase 1 und 3 (statt wegzulassen), `browser tests` statt `os-interface tests`, `ci gate`-needs-Text mit drei Vorgängern, `release gate`-needs-Text `static checks, build & test, version, prerelease`.

5. **Abschnitt „Required Status Checks und Auto-Merge" in `Docs/help/github-actions.md` einfügen**
   - Voraussetzungen: Schritt 4 (SVG existiert).
   - Beschreibung: Neuen Abschnitt zwischen „Synchronisation staging mit main" und „Zeitgesteuerte Review-Workflows" einfügen — SVG-Einbindung, required-Check-Liste je Branch, Begründung gegen Einzel-required-Checks, beide Gate-Falltabellen, Hinweise zu `browser tests` (best-effort), zum SHA-Mechanismus von `release gate` und zum `cancel-in-progress`-Restrisiko, dokumentierter Maintainer-Schritt.

6. **SVG-Wohlgeformtheit und Doku-Pfad-Auflösung verifizieren**
   - Voraussetzungen: Schritte 4–5 (SVG angelegt und im neuen Abschnitt referenziert).
   - Beschreibung: (a) `Docs/images/pr-pipeline-checks.svg` existiert und ist wohlgeformtes XML — Parse ohne Fehler, z. B. `python -c "import xml.etree.ElementTree as ET; ET.parse('Docs/images/pr-pipeline-checks.svg')"` oder `xmllint --noout`; ergänzend Sichtprüfung durch direktes Öffnen der Datei im Browser. (b) Der in `Docs/help/github-actions.md` referenzierte relative Pfad `../images/pr-pipeline-checks.svg` löst von `Docs/help/` aus auf die angelegte Datei auf — Nachweis per Markdown-Vorschau (VS Code) oder gerenderter GitHub-Dateiansicht des Feature-Branch, in der das Diagramm tatsächlich angezeigt wird.

7. **(Maintainer, außerhalb des Repos — nach Merge in `staging`) Gate-Status auf echten PRs beobachten**
   - Voraussetzungen: Schritte 1–6 gemergt auf `staging`.
   - Beschreibung: **Grün-Fälle:** Auf einem echten PR → `staging` den Check `ci gate` beobachten (grün bei erfolgreichen Vorgängern); auf dem nächsten `staging`-Push den Check `release gate` auf dem Commit-SHA bzw. der Draft-Promotion-PR beobachten; beim nächsten Backmerge-PR `main` → `staging` prüfen, dass `ci gate` trivial grün wird. **Rot-Fälle:** `ci gate` rot bei fehlschlagendem Vorgänger auf einem PR — natürlich auftretend oder über einen nicht zu mergenden Test-PR mit absichtlichem Verstoß (z. B. `dotnet format`-Verletzung → `static checks` rot); `release gate` rot beim nächsten fehlschlagenden `staging-ci`-Lauf (z. B. fehlschlagendes `prerelease`). Der rote Check-Status ist bereits vor dem Protection-Eintrag auf dem SHA sichtbar; die Merge-Blockade wirkt erst danach (Schritt 8).

8. **(Maintainer, außerhalb des Repos — nach Schritt 7) Required Checks in der Branch-Protection eintragen und Blockade verifizieren**
   - Voraussetzungen: Schritt 7 (Gate-Jobs haben mindestens einmal Status gemeldet — GitHub listet nur bereits gesehene Kontexte bzw. der Eintrag soll verifiziert sein).
   - Beschreibung: `staging` → required context `ci gate` eintragen; `main` → required context `release gate` hinzufügen (`verify-source` behalten). Existiert zum Aktivierungszeitpunkt eine offene Promotion-PR ohne `release gate`-Status auf ihrem Head-SHA: `staging-ci`-Lauf erneut anstoßen (Push auf `staging` oder Workflow-Re-Run). **Blockade-Verifikation (Nachweis der Fehlschlaghälfte von Kriterium 3):** Beim nächsten fehlschlagenden `staging-ci`-Lauf beobachten, dass `release gate` auf dem Push-SHA rot wird und der Merge der Promotion-PR nach `main` blockiert bleibt — die Draft-PR zeigt den fehlschlagenden required Check, nach „Ready for review" bliebe der Merge-Button gesperrt. Soll kein natürlicher Fehlschlag abgewartet werden, kann der Fall künstlich herbeigeführt werden (z. B. direkter Push eines garantiert fehlschlagenden Commits auf `staging`, sofern die Protection Admin-Pushes zulässt); danach Fix-Push oder Re-Run, bis das Gate wieder grün ist. Erst anschließend Auto-Merge auf `staging` aktivieren.

## Tests

### Neue Tests

Keine Testmethoden erforderlich — das Feature enthält keinen Anwendungscode und
das Repo besitzt keine Testsuite für Workflow-YAMLs (kein `actionlint`, keine
Hook-Prüfung unter `.githooks/`). Der Funktionsnachweis erfolgt gemäß
Anforderung über YAML-Korrektheit (lokale Syntaxprüfung, Schritt 3),
Dokumentations-Verifikation (SVG-Wohlgeformtheit und Bildpfad-Auflösung,
Schritt 6) und beobachtetes Check-Verhalten auf echten PRs inklusive der
Fehlschlagfälle (Schritte 7–8).

### Betroffene bestehende Tests

Keine — alle drei Testsuiten (831 Tests) bleiben inhaltlich unberührt. Die
Workflow-Änderungen fügen ausschließlich lesende Aggregationsjobs hinzu und
verändern keine Test-Lane, keinen Filter und keinen Schritt der Vorgänger-Jobs.

### E2E-Tests (primärer Funktionsnachweis)

Es sind **keine E2E-Tests erforderlich**: Die Anforderung berührt keinen über UI
oder Nutzeraktion in der Anwendung erreichbaren Ablauf. Das Feature ändert
ausschließlich GitHub-Actions-Workflows; seine sichtbare Wirkung sind
Status-Checks auf Pull Requests — ein Verhalten der GitHub-Plattform, das in
keinem lokalen Browser-/Test-Harness reproduzierbar ist und nur auf echten PRs
(regulärer PR, Backmerge-PR, Promotion-PR) beobachtet werden kann. Diese
Beobachtung ist als Maintainer-Verifikationsschritt (Umsetzungsreihenfolge
Schritte 7–8, inklusive der Fehlschlagfälle und der Merge-Blockade) eingeplant
— sie ist die funktionale Entsprechung des E2E-Nachweises für dieses
Infrastruktur-Feature. Unit-/Integrationstests wären zudem gar nicht
adressierbar, da es keinen Anwendungscode gibt.

Welche bestehenden E2E-Tests müssen angepasst werden?

Keine.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: regulärer PR → `staging` mit grünem Gate | `pull_request` (`opened`/`synchronize`) gegen `staging` | Gate-Jobs gemergt; required Check `ci gate` auf `staging` eingetragen; kein offener Backmerge-PR | `detect-backmerge` → `false`; `static checks`, `build & test`, `no pending backmerge` laufen; `ci-gate` läuft (`if: always()`) und wertet Ergebnisse aus | Check `ci gate` auf dem PR wird grün, sobald alle drei Vorgänger `success` sind; Merge/Auto-Merge erst danach möglich | Beobachtung auf echtem PR (Maintainer-Schritt 7) |
| 2 | Feature-PR mit fehlschlagendem Check | Commit auf Feature-Branch → `synchronize` auf PR gegen `staging` | Wie Szenario 1 | Einer der Vorgänger (z. B. `static checks`) schlägt fehl; `ci-gate` läuft trotzdem und wertet `result ≠ success` | Check `ci gate` rot mit `::error::`-Meldung; Merge bleibt blockiert | Beobachtung auf echtem PR (natürlich auftretend oder nicht zu mergender Test-PR, Maintainer-Schritt 7) |
| 3 | Backmerge-PR `main` → `staging` | `push` auf `main` → `sync-staging-with-main.yml` erstellt PR | Wie Szenario 1; `staging` liegt hinter `main` | `detect-backmerge` → `true`; alle Check-Jobs `skipped`; `ci-gate` läuft und erkennt Backmerge | Check `ci gate` sofort grün, ohne auf übersprungene Checks zu warten; Backmerge-Merge unblockiert | Beobachtung auf echtem Backmerge-PR |
| 4 | Promotion-PR `staging` → `main` trägt `release gate` | `push` auf `staging` (Merge eines Feature-PRs) | Gate-Jobs gemergt; required Checks `verify-source` + `release gate` auf `main` eingetragen | `staging-ci.yml` läuft auf Push-SHA; `release-gate` wertet aus; `staging-to-main-promotion.yml` erstellt/aktualisiert Draft-PR mit `--head staging` | Check `release gate` erscheint auf der Draft-Promotion-PR (gleicher SHA) und spiegelt den Pre-Release-Erfolg | Beobachtung auf echter Promotion-PR |
| 5 | Pre-Release-Fehlschlag: `release gate` rot → Promotion-Merge blockiert | `push` auf `staging`, bei dem ein blockierender Vorgänger fehlschlägt (z. B. `build & test` `failure` oder `prerelease` `failure` bei `changed == 'true'`) | Wie Szenario 4 — required Checks eingetragen, Draft-Promotion-PR offen mit dem Push-SHA als Head | `staging-ci` läuft; der fehlschlagende Job meldet `failure`; `release-gate` läuft (`if: always()`) und wertet `result ≠ success` → `exit 1` mit `::error::` | Check `release gate` rot auf dem Push-SHA und damit als fehlschlagender required Check auf der Promotion-PR sichtbar; Merge nach `main` bleibt blockiert (nach „Ready for review" wäre der Merge-Button gesperrt), bis ein grüner Lauf einen neuen Head-SHA bescheinigt | Beobachtung auf echter Promotion-PR beim nächsten `staging-ci`-Fehlschlag oder künstlich herbeigeführt (Maintainer-Schritt 8) |
| 6 | Push auf `staging` ohne release-relevante Commits | `push` auf `staging` (z. B. `docs:`-Commit) | Wie Szenario 4 | `version.changed == 'false'` → `prerelease` `skipped`; `release-gate` prüft `static checks`/`build & test`/`version` = `success` | `release gate` grün — „nichts zu releasen" blockiert nicht | Beobachtung |
| 7 | Offene Promotion-PR ohne `release gate`-Status zum Aktivierungszeitpunkt | Eintrag des required Checks, während Promotion-PR schon offen ist | Promotion-PR existiert, deren Head-SHA vor dem Merge der Gate-Jobs gepusht wurde; required Check `release gate` neu eingetragen | Kontext bleibt auf „Expected" → Maintainer stößt `staging-ci`-Lauf erneut an (Push oder Re-Run) | `release gate`-Status erscheint nachträglich auf dem SHA; Blockade gelöst | Maintainer-Schritt (dokumentiert, manuell) |
| 8 | `detect-backmerge` schlägt selbst fehl | Infrastrukturfehler im Job (z. B. `git fetch` schlägt fehl) | Wie Szenario 1 | `is_backmerge` leer; Downstream-Jobs `skipped`; Gate läuft (`if: always()`) und wertet `skipped ≠ success` | Gate rot — fail-safe, kein stilles Durchwinken | Code-Review der Auswertelogik; optional beobachtbar bei echtem Fehlerfall |
| 9 | SVG-Phasen-Diagramm eingebunden und Bildpfad auflösbar | Review bzw. Render der Doku-Änderung (lokale Vorschau oder GitHub-Dateiansicht des Feature-Branch) | `Docs/images/` existierte vorher nicht; `Docs/help/github-actions.md` ohne Diagramm-Abschnitt | `Docs/images/pr-pipeline-checks.svg` angelegt; XML-Parse der Datei fehlerfrei; Bildpfad `../images/pr-pipeline-checks.svg` im neuen Abschnitt referenziert; Markdown gerendert | Das Diagramm der drei PR-Phasen erscheint im Abschnitt „Required Status Checks und Auto-Merge" der gerenderten `github-actions.md` | Lokaler Verifikationsschritt (Schritt 6: XML-Parse + Browser-/Vorschau-Sichtprüfung) plus Sichtprüfung der gerenderten GitHub-Seite |

## Offene Punkte

Keine — die vier offenen Fragen der `requirement.md` wurden in diesem Durchlauf
per Issue-Vorgabe beantwortet und sind eingearbeitet: Check-Run-Namen
(`ci gate`/`release gate`), `browser tests` bleibt nicht-blockierend, der
Admin-Schritt ist als Maintainer-/Nach-Merge-Schritt dokumentiert (keine
Repo-Änderung), der SVG-Pfad ist als Designentscheidung festgelegt
(`Docs/images/pr-pipeline-checks.svg`).
