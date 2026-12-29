# Plan-Gegenprüfung

## unbewiesen

- Migration auf Bestandsdaten, Wiederherstellung eines echten Alt-Exports und Trefferquote des erweiterten Hooks. Der Plan nennt dafür Nachweise; ausgeführt ist noch keiner.
- Die Auditzahl „rund 570 Kandidaten in 55 Dateien“ wurde nicht nachgezählt. Eine eigene Stichprobe über `Rezepte.Web/Components` fand keine englischen Oberflächentexte außerhalb der im Plan genannten Fundorte.

## kaputt

- Vier Lücken im Plan: zwei fehlende E2E-Tests, ein fehlender Komponententest und mehrere offene Punkte beim Git-Hook. Details stehen unten.

## unbekannt

- Ob außerhalb des Repositorys API-Aufrufer das Feld `email` auswerten (so auch im Plan genannt).

Prüfstand (S1): Commit `9cc7651`, statische Prüfung von Plan und Quelltext am 2026-12-28 auf der Entwicklungsmaschine, laut deren Umgebungsbeschreibung Revision r2 (vorhanden, Gate erfüllt). Ausgeführt wurden nur `razor-l10n-check.py --all` (44 Dateien, 0 Treffer), `translation-check.py --all` (354 Schlüssel, OK) und eine Prüfung des Schlüssel-Regex. Die Anwendung und die Testprojekte liefen nicht. Alle Befunde beziehen sich auf S1.

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| E-Mail aus UI, DTOs, ViewModels, Services, Controllern und Entity entfernt | Alle per Suche gefundenen Fundstellen sind abgedeckt, einschließlich Tests, Browser-Fixtures und Screenshot-Skript | Tests 1, 5, 8, E2E 1, 3, 6 | Abgedeckt |
| Profil lässt sich ohne Validierungsfehler speichern | Schritte 1 und 2 | Test 1, E2E 3 | Abgedeckt |
| Admin-Benutzerverwaltung ohne E-Mail, deutsche Meldungen | `UserAdmin.razor`, `UserAdminViewModel`, `AdminUsersController` | E2E 6 deckt Anlegen und Löschen ab, nicht das Speichern | Lücke (L1) |
| Bestandsinstallation wird beim Start migriert, übrige Daten bleiben | `RemoveUserEmail`, Schritt 3 | Test 9, Akzeptanzszenario 5 | Abgedeckt |
| Downgrade-Verhalten | `Down` legt Spalte und Index leer an; Hinweis in den Release Notes | `Migration_Down_ShouldRestoreEmptyColumn` | Abgedeckt |
| Alte Exportdateien bleiben wiederherstellbar | Feld entfällt, `FormatVersion` bleibt | Test 10 und reale Abnahme, kein E2E-Test | Lücke (L2) |
| Neuer Export enthält keine E-Mail | `ExportUserDto`, `ExportService` | Test 11 | Abgedeckt |
| „Profile saved.“ und „Password changed.“ auf Deutsch | `ProfileSaved`, `PasswordChanged` | Tests 2, 3, E2E 3, 4 | Abgedeckt |
| Projektweiter Audit, Befunde im festgelegten Umfang behoben | Kriterien K1/K2 mit Entscheidung je Fundort | Für `MainLayout.razor` und `Error.razor` kein Test | Lücke (L3) |
| Git-Hook erkennt neue feste Texte, Altbestand löst nichts aus | Vergleich mit `HEAD`, drei neue Regeln, `l10n-ignore` | Tests 12 bis 14 | Lücke (L4 bis L6) |
| Dokumentation (R27, FR-010, Hilfe, A17) | Schritte 7 und 9 | Sichtprüfung | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **L1 – E2E „Benutzer speichern“:** Akzeptanzszenario 3 enthält „Rolle ändern“, E2E 6 aber nur Anlegen und Löschen. Als Nachweis ist nur `UserAdminViewModelTests` genannt. Es fehlt ein E2E-Test: Rolle ändern, speichern, „Benutzer gespeichert.“ sehen, Wert nach Neuladen erhalten.
- [ ] **L2 – E2E „Alten Export wiederherstellen“:** Der Ablauf wird in `BackupRestore.razor` ausgelöst (Datei wählen, Rückfrage bestätigen). Test 10 prüft nur den Service, die reale Abnahme ist kein E2E-Test. Es fehlen ein E2E-Test mit einer Exportdatei, die `email` enthält, die Testdatei dazu und eine eigene Fixture, weil die Wiederherstellung Bestandsdaten überschreibt.
- [ ] **L3 – `MainLayout.razor` und `Error.razor`:** Beide werden lokalisiert, aber kein geplanter Test prüft die deutschen Texte. Mindestens ein Komponententest je Datei fehlt.
- [ ] **L4 – Hook-Tests:** Nicht geplant sind:
  - `l10n-ignore` ohne Grund (laut Plan wirkungslos, also Exit 1)
  - `--all` mit Altbestand (Bericht, Exit 0)
  - die bisherigen Regeln beider Skripte. Die Stabilitätsbilanz nennt dafür `LocalizationHookScriptTests`, die Tests 12 bis 14 prüfen aber nur neues Verhalten.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Registrieren ohne E-Mail und anmelden | E2E 1 | Abgedeckt |
| Abgelehnte Registrierung mit deutscher Meldung | E2E 2 | Abgedeckt |
| Profil speichern | E2E 3 | Abgedeckt |
| Passwort ändern, gültig und ungültig | E2E 4 und 5 | Abgedeckt |
| Admin: Benutzer anlegen und löschen | E2E 6 | Abgedeckt |
| Admin: Benutzer bzw. Rolle speichern | keiner | Lücke (L1) |
| Alten Export wiederherstellen | keiner | Lücke (L2) |
| Update einer Bestandsinstallation | keiner; Test 9 und reale Abnahme | Nicht erforderlich: Auslöser ist der Anwendungsstart, kein Benutzerfluss. Die Anmeldung danach prüft Akzeptanzszenario 5. |
| Hook bei `git commit` | keiner; Tests 12 bis 14 und realer Hook-Lauf | Nicht erforderlich: Kommandozeilenwerkzeug ohne Oberfläche |
| Geometrische Prüfung | keine | Nicht erforderlich: kein Dialog, Overlay oder Panel wird geändert |

## Fehlende oder unvollständige Planbestandteile

- [ ] **L5 – Umbenannte Dateien im Hook:** Der Plan ordnet Umbenennungen der alten Datei zu. `staged_files()` filtert in beiden Skripten aber mit `--diff-filter=ACM` und lässt umbenannte Dateien (`R`) ganz weg. Neue Texte in einer umbenannten Datei blieben unbemerkt, und Test 13 („umbenannte Datei“, Exit 0) bestünde ohne Prüfung. Der Plan muss die Filteränderung nennen und einen Gegentest vorsehen: umbenannte Datei mit neuem Text, Exit 1.
- [ ] **L6 – Fehlalarm durch die eigenen Testdaten:** `translation-check.py` prüft alle `.cs`-Dateien, auch Tests. Enthält `LocalizationHookScriptTests` für Test 14 einen fehlenden Schlüssel wörtlich als `Localizer["…"]` oder `nameof(UiStrings.…)`, blockiert der Hook den eigenen Commit. Durch die neue Vollprüfung träfe das auch jeden späteren Commit mit geänderter `.resx`. Der Schlüssel-Regex trifft solche Zeichenketten nachweislich. Der Plan muss festlegen, wie das vermieden wird.

## Hinweise

**Ohne Lücke geprüft**

- **Migration:** Entfernen, `Down`, Alt-Exporte und Datenverlust sind widerspruchsfrei beschrieben, der Datenverlust ist vom Anwender bestätigt.
- **Audit:** K1 und K2 sind nachvollziehbar und decken beide gemeldeten Erfolgsmeldungen ab.
- **Systemform:** Stufe 3 ist für Migration und Hook schlüssig. Der Betriebsvertrag nennt einmalige Migrationen und Build-/Testwerkzeuge ausdrücklich als nicht dienstförmig.
- **Scope-Klärung und Ausschlüsse:** vollständig; alle fünf Ausschlüsse sind bestätigt.

**Für die Nachplanung, nicht statusrelevant**

- Veraltete Aussagen: `plan.md` führt die Bestätigung der Ausschlüsse unter „unbekannt“ und „Offene Punkte“ noch als ausstehend, ebenso `requirement.md` im Fachlichen Scope.
- Laut Plan wird `email` in Alt-Anfragen überall ignoriert. Getestet wird das nur für die Registrierung, nicht für Profil- und Admin-API.
- E2E 3 bis 6 brauchen eigene Benutzer. Die Registrierung ist gesperrt, sobald ein Benutzer existiert. Der Plan sollte nennen, wie sie angelegt werden, etwa über die Admin-API.
- Die neue Vollprüfung in `translation-check.py` greift bei einer gelöschten `.resx` nicht, weil `ACM` auch Löschungen ausfiltert.
- Ausnahme A14 in `AGENTS.md` nennt 6 Migrations-Designer mit dem Typnamen `BackgroundJob`. Mit `RemoveUserEmail` kommt voraussichtlich ein siebter hinzu; Schritt 7 sollte die Zahl anpassen.
