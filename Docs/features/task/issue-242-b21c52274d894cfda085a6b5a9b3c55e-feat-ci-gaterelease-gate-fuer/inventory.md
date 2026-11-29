# Bestandsaufnahme: ci-gate/release-gate für sicheres Auto-Merge gegen staging/main

Bestandsaufnahme der GitHub-Actions-Pipeline (Workflows unter `.github/workflows/`),
der Branch-Protection-Einstellungen und der CI/CD-Doku `Docs/help/github-actions.md`
bezogen auf Issue #242 — ein reines CI-/Infrastruktur-Feature ohne Anwendungscode.

## Zusammenfassung

- **Kein Gate-Job vorhanden:** Weder `pr-staging-ci.yml` noch `staging-ci.yml`
  enthalten einen `ci-gate`-/`release-gate`-Job oder eine sonstige
  Status-Aggregation. Alle blockierenden Jobs (`static-checks`, `build-and-test`,
  `no-pending-backmerge`, `version`, `prerelease`) hängen an `detect-backmerge`
  und werden per `if:` übersprungen — sie können daher nicht direkt als required
  Checks dienen ([Details](inventory/workflows.md)).
- **Branch-Protection verifiziert** (GitHub-API, 2026-11-29): `staging` ist
  protected mit **leerer** `required_status_checks.contexts`-Liste; `main` ist
  protected mit genau einem required Check: **`verify-source`** (Job in
  `verify-pr-source.yml`, prüft nur `head_ref == 'staging'`). Keine Rulesets —
  klassische Branch-Protection. Die Anforderungsangaben sind bestätigt
  ([Details](inventory/branch-protection.md)).
- **Promotion-/Backmerge-Mechanik vorhanden:** `staging-to-main-promotion.yml`
  erstellt die Draft-PR `staging`→`main` mit `--head staging` (Check-Status des
  `staging-ci`-Laufs landet auf dem PR-Head-SHA — Voraussetzung für
  `release gate`); `sync-staging-with-main.yml` erstellt den Backmerge-PR
  `main`→`staging`, den `detect-backmerge` zuverlässig erkennt (Merge-Parent +
  Tree-Diff) und auf dem der künftige `ci gate` trivial grün werden muss.
- **Rezepte-Abweichung zur Softwareschmiede-Vorlage (PRs #505/#506, gemergt
  2026-11-28):** Der blockierende Job `no-pending-backmerge` existiert nur hier
  und muss in die `ci-gate`-Aggregation aufgenommen werden; die Gate-Jobs der
  Referenz (`name: ci gate` / `name: release gate`, `if: always()`, Bash-Auswertung
  über `needs.*.result`/`.outputs`) sind als Muster abrufbar dokumentiert
  ([Details](inventory/workflows.md)).
- **Doku:** `Docs/help/github-actions.md` beschreibt Workflows und Lanes, enthält
  aber noch keinen Abschnitt zu required Checks/Gates; `Docs/images/` existiert
  nicht, das Repo enthält keine einzige SVG — das Phasen-Diagramm ist komplett
  neu anzulegen (Stilvorlage: Softwareschmiede `docs/images/pr-pipeline-checks.svg`)
  ([Details](inventory/docs.md)).
- **Test-Ausgangszustand:** Alle drei Testsuiten lokal vollständig grün —
  779 + 15 + 37 = **831 Tests, 0 Fehlschläge, 0 übersprungen** (Exit 0, TRX-
  Nachweise). Es existiert keine Testsuite für Workflow-YAMLs; Coverage-Gate und
  Contract-Export sind CI-Schritte ohne lokale Suite
  ([Details](inventory/tests.md)).

## Details

- [Workflows und Job-Struktur](inventory/workflows.md) — alle fünf betroffenen
  Workflows mit Triggern, `needs:`/`if:`-Kanten, Check-Kontextnamen,
  Referenzimplementierung und `1.x`-Stand
- [Branch-Protection und Check-Kontexte](inventory/branch-protection.md) —
  verifizierter Protection-Ist-Stand und aktuell gemeldete Check-Kontexte
- [Dokumentation](inventory/docs.md) — Stand von `Docs/help/github-actions.md`,
  `os-interface-tests.md`, Bilder/Diagramme
- [Tests](inventory/tests.md) — Test-Ausgangszustand mit Lauf-Nachweisen,
  relevante Testklassen und Hilfsmittel
