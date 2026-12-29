# Plan-Gegenprüfung

## unbewiesen

- Migration auf Bestandsdaten, Wiederherstellung eines echten Alt-Exports und Trefferquote des erweiterten Hooks. Der Plan nennt dafür Nachweise; ausgeführt ist noch keiner.
- Die Auditzahl „rund 570 Kandidaten in 55 Dateien“ wurde nicht nachgezählt.
- Das erwartete `--all`-Ergebnis je Datei wurde nur am Quelltext nachvollzogen. Die neuen Regeln gibt es noch nicht.

## kaputt

- Keine Lücke im Plan gefunden. Die Fehler im heutigen Code führt `plan.md` auf.

## unbekannt

- Ob außerhalb des Repositorys API-Aufrufer das Feld `email` auswerten (so auch im Plan genannt).
- In welcher Sprache Blazor bei unterbrochener Verbindung seine Standardmeldung zeigt (siehe Hinweise).

| Snapshot | Stand | Umgebung | Konfiguration, Dienste, Daten, Rechte | Zielabweichung | Umgebungsbeschreibung |
|---|---|---|---|---|---|
| S1 | Commit `9cc7651`, `plan.md` in der dritten Fassung vom 2026-12-28 | Entwicklungsmaschine, Windows 11 | Nicht anwendbar: Anwendung und Testprojekte liefen nicht | Kein Laufzeitnachweis, nur statische Prüfung | Revision r2, erreichbar, geprüft am 2026-12-28 |

Ausgeführt wurden nur `razor-l10n-check.py --all` (44 Dateien, 0 Treffer), `translation-check.py --all` (354 Schlüssel, OK) und Suchläufe im Quelltext. Alle Befunde beziehen sich auf S1.

## Ergebnis

**Status:** Plan vollständig

Die früheren Lücken L1 bis L6, N1 und N2 sind geschlossen. Die letzte Überarbeitung hat keine neuen Widersprüche erzeugt.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| E-Mail aus UI, API, DTOs, ViewModels, Services und Entity entfernt | Alle per Suche gefundenen Fundstellen sind abgedeckt, einschließlich Tests, Browser-Fixtures und Screenshot-Skript | Tests 1, 5, 8, 21, E2E 1, 3, 6 | Abgedeckt |
| Profil lässt sich ohne Validierungsfehler speichern | Schritte 1 und 2 | Test 1, E2E 3 | Abgedeckt |
| Admin-Benutzerverwaltung ohne E-Mail, deutsche Meldungen | `UserAdmin.razor`, `UserAdminViewModel`, `AdminUsersController` | `UserAdminViewModelTests`, Tests 5 und 21, E2E 6 (Fehleingaben, anlegen, löschen), E2E 7 (Rolle ändern) | Abgedeckt |
| Bestandsinstallation wird beim Start migriert, übrige Daten bleiben | `RemoveUserEmail`, Schritt 3 | Test 9, Akzeptanzszenario 5 | Abgedeckt |
| Alte Exportdateien bleiben wiederherstellbar | Feld entfällt, `FormatVersion` bleibt | Test 10, E2E 8, reale Abnahme | Abgedeckt |
| Neuer Export enthält keine E-Mail | `ExportUserDto`, `ExportService` | Test 11 | Abgedeckt |
| „Profile saved.“ und „Password changed.“ auf Deutsch | `ProfileSaved`, `PasswordChanged` | Tests 2, 3, E2E 3, 4 | Abgedeckt |
| Projektweiter Audit, Befunde im festgelegten Umfang behoben | Kriterien K1/K2 mit Entscheidung je Fundort; erwartetes `--all`-Ergebnis je Datei | Tests 4, 6, 7, 19, 20, E2E 2, 5, 6, Prüfkriterium in Schritt 6 | Abgedeckt |
| Git-Hook erkennt neue feste Texte, Altbestand löst nichts aus | Vergleich mit `HEAD`, drei neue Regeln, `l10n-ignore`, Umbenennungen, Prüfbereich `Rezepte.Web/` | Tests 12 bis 18 | Abgedeckt |
| Dokumentation (R27, FR-010, Hilfe, A14, A17) | Schritte 7 und 9 | Sichtprüfung | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Registrieren ohne E-Mail und anmelden | E2E 1 | Abgedeckt |
| Abgelehnte Registrierung mit deutscher Meldung | E2E 2 | Abgedeckt |
| Profil speichern, gültig und ohne Benutzernamen | E2E 3 und 5 | Abgedeckt |
| Passwort ändern, gültig und ungültig | E2E 4 und 5 | Abgedeckt |
| Admin: Anlegen mit fehlenden Angaben, danach anlegen und löschen | E2E 6 | Abgedeckt |
| Admin: Rolle ändern und speichern | E2E 7 | Abgedeckt |
| Alten Export wiederherstellen | E2E 8 | Abgedeckt |
| Fehlerseite und Fehlerleiste | keiner; Tests 19 und 20 prüfen das ausgelieferte HTML | Nicht erforderlich: reine Textausgabe ohne geänderte Benutzeraktion |
| Update einer Bestandsinstallation | keiner; Test 9 und reale Abnahme | Nicht erforderlich: Auslöser ist der Anwendungsstart. Die Anmeldung danach prüft Akzeptanzszenario 5. |
| Hook bei `git commit` | keiner; Tests 12 bis 18 und realer Hook-Lauf | Nicht erforderlich: Kommandozeilenwerkzeug ohne Oberfläche |
| Geometrische Prüfung | keine | Nicht erforderlich: kein Dialog, Overlay oder Panel wird geändert |

## Fehlende oder unvollständige Planbestandteile

Keine.

## Hinweise

**Prüfung der letzten Überarbeitung**

| Änderung | Abgleich mit dem Quelltext | Bewertung |
|----------|----------------------------|-----------|
| `MainLayout.razor` als bekannter Rest | Die Liste im Plan enthält alle festen Markup-Texte der Datei außer der Fehlerleiste, die umgestellt wird. „Angemeldeter Benutzer“ und „Benutzer“ stehen in einem `@{ }`-Block und fallen unter keine der neuen Regeln. | Schlüssig |
| `Error.razor` ohne Treffer | Ohne die inneren `<strong>`-Elemente bleibt kein fester Text im Markup. | Schlüssig |
| `l10n-ignore` in `UserAdminViewModel.cs` | Nach dem Wegfall von `[EmailAddress]` bleiben genau drei Attributzeilen. `UserAdmin.razor` hat kein `EditForm`, und kein Code ruft die Validierung direkt auf; die Begründung im Kommentar stimmt. | Schlüssig |
| E2E 6 mit Fehleingaben | Reihenfolge und Texte entsprechen `CreateAsync`: erst Benutzername, dann Passwort, ohne Anfrage und ohne Leeren der Felder. Akzeptanzszenario 3 und die Validierungsregeln stimmen damit überein. | Schlüssig |

Weitere Formularmodelle mit Validierungsattributen gibt es in `Rezepte.Web` nicht; der Audit übersieht hier nichts.

**Ohne Lücke geprüft:** Scope-Klärung, die fünf bestätigten Scope-Ausschlüsse, Akzeptanzszenarien mit Happy Path, Systemform (Stufe 3), Stabilitätsbilanz und Reihenfolge der Schritte. `inventory/querschnitt.md` existiert nicht; die Begründung in `inventory.md` ist schlüssig.

**Für die Umsetzung, nicht statusrelevant**

- **Schlüsselnamen im Hook:** Regel 2 meldet Zeichenketten in `Ok(…)` und `Fail(…)`. Nach der Umstellung steht dort der Ressourcenschlüssel, etwa `Fail(_localizer["UserSaveFailed"])`. Die Regel muss Localizer-Zugriffe ausnehmen, sonst meldet sie die umgestellten ViewModels. Das Prüfkriterium von Schritt 6 deckt einen solchen Fehler auf; ein Gegenfall in Test 13a wäre direkter.
- **Text neben Razor-Ausdruck:** Für diesen Teil von Regel 1 nennt Test 12 keinen eigenen Fall. Belegt wird er bisher nur dadurch, dass „ID:“ und die Fußzeile von `MainLayout.razor` im Bericht erscheinen müssen.
- **Zweiter Absatz in `Error.razor`:** Er beginnt mit dem vorhandenen Schlüssel `DevEnvironmentWarning` in `<strong>`. Der Plan sagt nicht eindeutig, ob dieser bleibt oder in `DevEnvironmentDetails` aufgeht. Entfällt er, ist auch der Schlüssel zu entfernen.
- **Verbindungsabbruch:** Die Anwendung nutzt Blazor Server und gestaltet die Meldung bei unterbrochener Verbindung nicht selbst. Der Standardtext von Blazor ist vermutlich englisch; geprüft wurde das nicht. Er steht nicht im Projektcode und fällt daher nicht unter K2, gehört aber als Kandidat ins Folge-Issue.
