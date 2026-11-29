# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

Zweite Prüfungsrunde: Beide Befunde aus Runde 1 sind verifiziert geschlossen —
Akzeptanzszenario 5 (`release gate` rot → Promotion-Merge blockiert) plus
Blockade-Verifikation in Umsetzungsschritt 8 für die Fehlschlaghälfte von
Kriterium 3; Umsetzungsschritt 6 (XML-Wohlgeformtheit + Sichtprüfung +
Pfadauflösung) plus Akzeptanzszenario 9 für Kriterium 4.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. `ci gate` einziger required Check auf PRs → `staging`; grün nur bei `success` von `static checks`, `build & test`, `no pending backmerge` | `ci-gate`-Job (Umsetzung Schritt 1): `needs: [detect-backmerge, static-checks, build-and-test, no-pending-backmerge]`, `if: always()`, `name: ci gate`, Bash-Auswertung der drei `result`-Werte; Protection-Eintrag `[ci gate]` (Schritt 8). Alle vier Vorgänger und `is_backmerge`-Output gegen `pr-staging-ci.yml` verifiziert (Z. 30–33, 64, 103, 328); `browser-tests` korrekt außerhalb der Aggregation | Szenarien 1 (Happy Path grün) + 2 (roter Check → Merge blockiert, natürlich oder per Test-PR mit Formatverstoß); Beobachtung auf echtem PR (Schritt 7) | Abgedeckt |
| 2. Backmerge-PR `main` → `staging`: `ci gate` ohne Lauf der Checks trivial grün | `is_backmerge == 'true'`-Frühausstieg vor der `result`-Prüfung (Ablauf „Backmerge-PR"); Erzeugungskette `sync-staging-with-main.yml` → PR → `detect-backmerge` gegen echte Dateien verifiziert | Szenario 3 (Beobachtung auf echtem Backmerge-PR, Schritt 7) | Abgedeckt |
| 3. Promotion-PR `staging` → `main`: `verify-source` + `release gate` required; `release gate` spiegelt Erfolg **und Fehlschlag** von `static checks`, `build & test`, `version` und (bei `changed == 'true'`) `prerelease` auf demselben SHA | `release-gate`-Job (Umsetzung Schritt 2): `needs: [detect-backmerge, static-checks, build-and-test, version, prerelease]`, `if: always()`, vier Auswertungsfälle inkl. `version.result`-Fail-safe vor der `changed`-Auswertung; Protection-Eintrag `[verify-source, release gate]`; SHA-Mechanismus verifiziert (`staging-to-main-promotion.yml` Z. 72 `--head staging`; `version`-Outputs Z. 312–316; `prerelease`-Guard Z. 374–377) | Szenarien 4 (Erfolg), 5 (Fehlschlag → `release gate` rot → Promotion-Merge blockiert, natürlich oder künstlich herbeigeführt), 6 (`changed == 'false'` → grün); Beobachtung + Blockade-Verifikation in Schritten 7–8 | Abgedeckt |
| 4. SVG-Diagramm der drei PR-Phasen in `Docs/help/github-actions.md` eingebunden | Umsetzungsschritte 4–5: `Docs/images/pr-pipeline-checks.svg` neu anlegen (Nichtexistenz von `Docs/images/` verifiziert), Einbindung per `../images/pr-pipeline-checks.svg` (relativer Pfad aus `Docs/help/` korrekt), Einfügestelle zwischen „Synchronisation staging mit main" (Z. 66–68) und „Zeitgesteuerte Review-Workflows" (Z. 70) gegen die echte Datei verifiziert | Umsetzungsschritt 6: XML-Parse (`ElementTree.parse`/`xmllint --noout`) + Browser-Sichtprüfung + Pfadauflösung per Markdown-Vorschau/gerenderter GitHub-Ansicht; Szenario 9 | Abgedeckt |

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kriterien 1–3 (Check-Verhalten auf PRs/Promotion-PR inkl. Fehlschlagfälle) | Keine klassischen E2E-Tests — sichtbare Wirkung ist GitHub-Plattform-Verhalten (Status-Checks auf PRs), in keinem lokalen Browser-/Test-Harness reproduzierbar; der Plan begründet das nachvollziehbar (Abschnitt „E2E-Tests") und setzt als funktionale Entsprechung die Beobachtung auf echten PRs ein — jetzt einschließlich der Fehlschlagfälle und der Merge-Blockade (Schritte 7–8, Szenarien 2, 3, 5) | Nicht erforderlich mit Begründung |
| Kriterium 4 (Doku/Diagramm) | Kein UI-Fluss betroffen; Nachweis über Schritt 6 (Parse + gerenderte Ansicht) und Szenario 9 | Nicht erforderlich mit Begründung |

## Hinweise

- **Runde-1-Befunde verifiziert geschlossen:** (1) Fehlschlag-Szenario für `release gate` — Szenario 5 benennt Auslöser (fehlschlagender Vorgänger auf `staging`-Push), Ausgangszustand (required Checks eingetragen, Draft-Promotion-PR offen), sichtbare Wirkung (roter required Check, gesperrter Merge-Button nach „Ready for review") und Nachweisweg (natürlicher Fehlschlag oder künstlich herbeigeführt, Schritt 8). (2) SVG-Verifikation — Schritt 6 prüft Existenz, XML-Wohlgeformtheit und Pfadauflösung; Szenario 9 macht das gerenderte Diagramm zur sichtbaren Wirkung.
- **Auswertungssemantik korrekt:** Die geplante Reihenfolge `version.result`-Prüfung vor `changed`-Auswertung ist fail-safe — ein fehlgeschlagener `version`-Job hinterlässt leeres `changed`, das ohne die `result`-Prüfung als „nichts zu releasen" grün durchginge (echte Lücke der Referenzimplementierung, im Plan begründet geschlossen). `skipped`/`cancelled`/`failure` werden durch `!= 'success'` alle abgedeckt.
- **Scope-Klärung vollständig:** Alle vier Felder gefüllt; alle sechs Scope-Ausschlüsse tragen Begründung und Status `bestätigt`; die `cancelled`-Recovery (nächster Lauf / Re-Run) ist als Wiederaufnahmeweg benannt.
- **Rollout-Reihenfolge eingehalten:** Gates mergen → Status auf echten PRs beobachten (Schritt 7) → Protection-Einträge + Blockade-Verifikation + Auto-Merge-Aktivierung (Schritt 8); der „Expected"-Fall auf einer bereits offenen Promotion-PR hat einen dokumentierten Wiederaufnahmeweg (Szenario 7).
- **Kleinigkeit (kein Befund):** Die YAML-Syntaxprüfung per PyYAML `safe_load` (Schritt 3) trifft bei unquotiertem `on:` die YAML-1.1-Bool-Falle — für reine Syntaxvalidierung unkritisch; `actionlint` ist nicht im Repo eingerichtet, der Plan deklariert die Prüfung korrekt als manuellen Verifikationsschritt.
