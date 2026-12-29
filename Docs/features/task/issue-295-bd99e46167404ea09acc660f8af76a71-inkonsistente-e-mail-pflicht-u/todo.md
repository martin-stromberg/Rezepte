# Aufgabenliste – Anforderungsbearbeitung

Branch: `task/issue-295-bd99e46167404ea09acc660f8af76a71-inkonsistente-e-mail-pflicht-u`

| Status | Schritt | Beschreibung | Artefakt |
|--------|---------|--------------|----------|
| [x] | 1 | Branch-Name ermitteln | – |
| [x] | 2 | Verzeichnisstruktur vorbereiten | `docs/features/{branchname}/` |
| [x] | – | Einstiegspunkt ermitteln | – |
| [x] | 3 | Anforderung übersetzen (Unteragent) | `requirement.md` |
| [x] | 4 | Bestandsaufnahme (Unteragent) | `inventory.md`, `inventory/` |
| [x] | 5 | Umsetzungsplanung (Unteragent) | `plan.md` |
| [x] | 5a | Offene Punkte geprüft, Planung mit Scope-Erweiterung wiederholt (E-Mail vollständig entfernen inkl. DB; Lokalisierungs-Audit + Githook), alle 5 Scope-Ausschlüsse vom Anwender am 2026-12-28 bestätigt | `plan.md` (aktualisiert) |
| [x] | 5b | Plan gegen Anforderung und Testbedarf prüfen (Unteragent, 3 Durchläufe, zuletzt `Plan vollständig`) | `plan-check.md` |
| [x] | 5c | Planungscommit (Commit `06adf46`, nach Datenleck-Fund in Review per Amend bereinigt → `c30c8b6`) | – |
| [x] | 6 | Implementierung (Unteragent), Iteration 1 (Kern) + Iteration 2 (alle Review-Befunde geschlossen, ReadErrorAsync-Bugfix, fehlende E2E-Tests ergänzt, Hook-Fixes, Testlücken, Doku) | Codeänderungen |
| [x] | 7 | Plan-Review (Unteragent), Iteration 2 — Status „Offene Aufgaben vorhanden", aber deutlich reduziert (14 Punkte) | `review.1.md` |
| [x] | 7 | Plan-Review (Unteragent), Iteration 3 (letzte) — 102/109 Aufgaben erledigt, KEIN blockierender Punkt mehr; Szenario 5–7 real bestanden; verbleibend nur kosmetisch (Hook-Randfälle mit l10n-ignore-Ausweg, Zeilennummer-Tests, BackupRestorePageObject-Begründung, PR ausstehend) | `review.md` |
| [x] | 8 | Usability-Review (Unteragent), Iteration 2 — alle 6 Altbefunde behoben; 3 neue (1 mittel: Meldung nach Passwortwechsel auf Smartphone außerhalb Sichtbereich; 2 niedrig, vorbestehend) | `review-usability.1.md` |
| [x] | 8 | Usability-Review (Unteragent), Iteration 3 (letzte) — 2 der 3 Altbefunde behoben; verbleibend: 1 mittel (vorbestehendes Layoutproblem „Benutzer anlegen" auf Smartphone, jetzt auch unlesbare Meldung), 1 niedrig (CreateAsync ohne 401-Hinweis, geringe Auswirkung) — beide nicht blockierend für die Kernanforderung | `review-usability.md` |
| [x] | 9 | Code-Review (Unteragent), Iteration 2 — 8 Befunde, v.a. razor-l10n-check.py Parser-Lücken (CR-15/16, hoch) | `review-code.1.md` |
| [x] | 9 | Code-Review (Unteragent), Iteration 3 (letzte) — Anwendungscode ohne Befunde; CR-21/22 (hoch, durch Hook-Fix selbst verursachte neue Randfälle, im heutigen Bestand nicht auslösend) + CR-23/24/25 (mittel, Hook) + CR-26 (mittel, license-check.md enthält lokale Pfade — vor Commit zu bereinigen) | `review-code.md` |
| [x] | 9b | Lizenzprüfung der Abhängigkeiten (Unteragent) — Keine Unstimmigkeiten | `license-check.md` |
| [x] | 10 | Tests ausführen (Unteragent), Iteration 2 — Unit 1276/0/2, Browser 67/0/0 (alle E2E grün); Hook-Parserbugs bestätigt (CR-15/16); Szenario 7 real im Klon bestanden; Szenario 5/6 real-UI noch offen (curl gesperrt) | `test-results.md` |
| [x] | – | Iteration entschieden: Fortschritt erkannt (Iteration 2 < Iteration 1), weiter zu Iteration 3 (letzte erlaubte, Schritt 6) | – |
| [x] | 6 | Implementierung (Unteragent), Iteration 3 (letzte erlaubte) — Hook-Scanner CR-15/16 grundlegend korrigiert, AGENTS.md A14 selbst nachgezählt (7), changes.log/Doku korrigiert, Usability-Befunde behoben, reale Abnahme Szenario 5+6 via Playwright bestanden; offen: BackupRestorePageObject (begründet verschoben), UserAdminViewModel.CreateAsync-401, Szenario-7-Probe für neuen Hook | Codeänderungen |
| [x] | 11 | Folgeaufgaben dokumentieren (bei Schleifenabbruch) — entfällt: Schleife regulär beendet (3/3 Iterationen), keine blockierenden Punkte mehr; Nacharbeit (license-check.md, CreateAsync-401, 3 Hook-Randfälle, Begründungskorrektur, Mobile-Layout) direkt erledigt | – |
| [x] | 12 | Dokumentation erstellen (Unteragent) — geprüft, bereits vollständig/konsistent, keine Änderung nötig | `docs/help/` |
| [x] | 12b | README aktualisieren (Unteragent) — geprüft, keine E-Mail-Erwähnung, keine Änderung nötig | `README.md` |
| [x] | 12c | Release Notes aktualisieren (Unteragent) — 2 fehlende anwenderrelevante Punkte ergänzt (Lokalisierung, Fehlermeldungs-Bugfix), Githook-Punkt entfernt (reine Entwicklerinfrastruktur) | `docs/RELEASE_NOTES.md` |
| [ ] | – | Abschließendes Code-Review einschließlich Strukturprüfung des endgültigen Diffs | `review-code.md` |
| [ ] | – | Feature-Verzeichnis löschen | – |
| [ ] | – | Commit durchführen | – |
