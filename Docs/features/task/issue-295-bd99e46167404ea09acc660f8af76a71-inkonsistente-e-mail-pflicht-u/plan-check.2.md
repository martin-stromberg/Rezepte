# Plan-Gegenprüfung

## unbewiesen

- Migration auf Bestandsdaten, Wiederherstellung eines echten Alt-Exports und Trefferquote des erweiterten Hooks. Der Plan nennt dafür Nachweise; ausgeführt ist noch keiner.
- Die Auditzahl „rund 570 Kandidaten in 55 Dateien“ wurde nicht nachgezählt.

## kaputt

- Zwei Lücken im Plan: ein nicht erfüllbares Prüfkriterium in Schritt 6 (N1) und ein fehlender E2E-Test für Fehleingaben in der Benutzerverwaltung (N2). Details stehen unten.

## unbekannt

- Ob außerhalb des Repositorys API-Aufrufer das Feld `email` auswerten (so auch im Plan genannt).

| Snapshot | Stand | Umgebung | Konfiguration, Dienste, Daten, Rechte | Zielabweichung | Umgebungsbeschreibung |
|---|---|---|---|---|---|
| S1 | Commit `9cc7651`, `plan.md` in der überarbeiteten Fassung vom 2026-12-28 | Entwicklungsmaschine, Windows 11, `dotnet-ef` 11.0.1 | Nicht anwendbar: Anwendung und Testprojekte liefen nicht | Kein Laufzeitnachweis, nur statische Prüfung | Revision r2, erreichbar, geprüft am 2026-12-28 |

Ausgeführt wurden nur `razor-l10n-check.py --all` (44 Dateien, 0 Treffer), `translation-check.py --all` (354 Schlüssel, OK) und Suchläufe im Quelltext. Alle Befunde beziehen sich auf S1.

## Ergebnis

**Status:** Plan lückenhaft

Die sechs früheren Lücken L1 bis L6 sind geschlossen. N1 ist ein Widerspruch zwischen Schritt 6 und dem übrigen Plan. N2 bestand schon in der vorigen Fassung und wurde damals nicht gemeldet.

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| E-Mail aus UI, API, DTOs, ViewModels, Services und Entity entfernt | Alle per Suche gefundenen Fundstellen sind abgedeckt, einschließlich Tests, Browser-Fixtures und Screenshot-Skript | Tests 1, 5, 8, 21, E2E 1, 3, 6 | Abgedeckt |
| Profil lässt sich ohne Validierungsfehler speichern | Schritte 1 und 2 | Test 1, E2E 3 | Abgedeckt |
| Admin-Benutzerverwaltung ohne E-Mail, deutsche Meldungen | `UserAdmin.razor`, `UserAdminViewModel`, `AdminUsersController` | E2E 6 und 7 für die Erfolgsfälle; Fehleingaben nur in `UserAdminViewModelTests` | Lücke (N2) |
| Bestandsinstallation wird beim Start migriert, übrige Daten bleiben | `RemoveUserEmail`, Schritt 3 | Test 9, Akzeptanzszenario 5 | Abgedeckt |
| Alte Exportdateien bleiben wiederherstellbar | Feld entfällt, `FormatVersion` bleibt | Test 10, E2E 8, reale Abnahme | Abgedeckt |
| Neuer Export enthält keine E-Mail | `ExportUserDto`, `ExportService` | Test 11 | Abgedeckt |
| „Profile saved.“ und „Password changed.“ auf Deutsch | `ProfileSaved`, `PasswordChanged` | Tests 2, 3, E2E 3, 4 | Abgedeckt |
| Projektweiter Audit, Befunde im festgelegten Umfang behoben | Kriterien K1/K2 mit Entscheidung je Fundort | Tests 4, 6, 7, 19, 20, E2E 2, 5 | Abgedeckt; Abschlussprüfung in Schritt 6 widersprüchlich (N1) |
| Git-Hook erkennt neue feste Texte, Altbestand löst nichts aus | Vergleich mit `HEAD`, drei neue Regeln, `l10n-ignore`, Umbenennungen, Prüfbereich `Rezepte.Web/` | Tests 12 bis 18 | Abgedeckt |
| Dokumentation (R27, FR-010, Hilfe, A14, A17) | Schritte 7 und 9 | Sichtprüfung | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **N2 – E2E „Fehleingabe in der Benutzerverwaltung“:** Ein Klick auf „+ Anlegen“ ohne Benutzername oder Passwort zeigt eine Meldung, die der Plan neu lokalisiert (`UsernameRequired`, `PasswordRequired`). Geprüft wird das nur auf ViewModel-Ebene. Das Kommando verlangt für sichtbare, über die Oberfläche auslösbare Fehlerfälle ein E2E-Szenario. Für Registrierung (E2E 2) und Passwortwechsel (E2E 5) ist es geplant, hier nicht. Es genügt, E2E 6 zu erweitern: erst leer absenden, deutsche Meldung sehen, dann gültig anlegen. Akzeptanzszenario 3 ist entsprechend zu ergänzen.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Registrieren ohne E-Mail und anmelden | E2E 1 | Abgedeckt |
| Abgelehnte Registrierung mit deutscher Meldung | E2E 2 | Abgedeckt |
| Profil speichern | E2E 3 | Abgedeckt |
| Passwort ändern, gültig und ungültig | E2E 4 und 5 | Abgedeckt |
| Admin: Benutzer anlegen und löschen | E2E 6 | Abgedeckt |
| Admin: Rolle ändern und speichern | E2E 7 | Abgedeckt |
| Admin: Anlegen mit fehlenden Angaben | keiner | Lücke (N2) |
| Alten Export wiederherstellen | E2E 8 | Abgedeckt |
| Fehlerseite und Fehlerleiste | keiner; Tests 19 und 20 prüfen das ausgelieferte HTML | Nicht erforderlich: reine Textausgabe ohne Benutzeraktion |
| Update einer Bestandsinstallation | keiner; Test 9 und reale Abnahme | Nicht erforderlich: Auslöser ist der Anwendungsstart. Die Anmeldung danach prüft Akzeptanzszenario 5. |
| Hook bei `git commit` | keiner; Tests 12 bis 18 und realer Hook-Lauf | Nicht erforderlich: Kommandozeilenwerkzeug ohne Oberfläche |
| Geometrische Prüfung | keine | Nicht erforderlich: kein Dialog, Overlay oder Panel wird geändert |

## Fehlende oder unvollständige Planbestandteile

- [ ] **N1 – Prüfkriterium in Schritt 6 ist nicht erfüllbar:** Nach der Hook-Erweiterung soll `razor-l10n-check.py --all` „die nach Audit umgestellten Dateien nicht mehr“ melden. Zwei dieser Dateien wird es nach den eigenen Festlegungen des Plans weiterhin melden:
  - `MainLayout.razor`: Nur die zwei Texte der Fehlerleiste werden umgestellt. Einzelwörter wie „Kochbücher“, „Kalender“ und „Abmelden“ bleiben stehen und fallen unter Regel 1.
  - `UserAdminViewModel.cs`: `[Required]` und `[Required, MinLength(6)]` in `NewUserModel` und `UserRow` bleiben laut Plan ohne Ressourcenverweis. Regel 3 trifft sie; das Skript kann nicht erkennen, dass kein `EditForm` sie anzeigt.

  Wer Schritt 6 ausführt, müsste ihn als fehlgeschlagen werten oder den Umfang eigenmächtig erweitern. Der Plan muss das erwartete Ergebnis je Datei nennen. Für die Attribute muss er entscheiden: im Bericht hinnehmen, mit `l10n-ignore: <Grund>` kennzeichnen oder entfernen.

## Hinweise

**Schließung der früheren Lücken**

| Lücke | Nachweis im überarbeiteten Plan | Bewertung |
|-------|---------------------------------|-----------|
| L1 Rolle ändern | E2E 7 mit Neuladen und Anmeldung des geänderten Benutzers. Der Menüpunkt „Sicherung“ ist im Code nur für Administratoren sichtbar. | Geschlossen |
| L2 Alt-Export | E2E 8, `LegacyExportArchive`, eigene Fixture und Collection. Die beschriebene Zuordnung über gleichen Namen bei anderer Id stimmt mit `RestoreFromZipAsync` überein. | Geschlossen |
| L3 `MainLayout.razor`, `Error.razor` | Tests 19 und 20 über `SqliteFileWebApplicationFactory`. `MainLayout` ist das Standardlayout. | Geschlossen |
| L4 Hook-Tests | Tests 15 bis 18; Regressionstests laufen zuerst gegen die unveränderten Skripte | Geschlossen |
| L5 Umbenennungen | Filter `ACMR`, `-M`, Vergleich mit dem alten Pfad; Test 13 mit Gegenfall | Geschlossen |
| L6 Eigene Testdaten | Prüfbereich `Rezepte.Web/`, Fixtures als Zeichenketten, Test 14a. Außerhalb von `Rezepte.Web/` gibt es heute keine Localizer-Verwendung, es geht also keine Prüfung verloren. | Geschlossen |

**Ohne Lücke geprüft:** Scope-Klärung, die fünf bestätigten Scope-Ausschlüsse, Akzeptanzszenarien mit Happy Path, Systemform (Stufe 3), Stabilitätsbilanz und Reihenfolge der Schritte. `inventory/querschnitt.md` existiert nicht; die Begründung in `inventory.md` ist schlüssig.

**Für die Nachplanung, nicht statusrelevant**

- Der Hook vergleicht je Datei. Wird ein Alt-Text in eine andere Datei verschoben, etwa beim Herauslösen einer Komponente, gilt er dort als neu. Das sollte unter „Bekannte Grenzen“ stehen, denn „Verschieben … löst nichts aus“ gilt nur innerhalb einer Datei oder bei Umbenennung.
- Der Plan legt nur für `razor-l10n-check.py` fest, dass der gestagte Inhalt gelesen wird. `translation-check.py` liest heute die Arbeitskopie; ob das so bleibt, sollte der Plan sagen.
- Den leeren Benutzernamen im Profil prüft nur der Komponententest 4. E2E 5 belegt denselben Mechanismus für das Passwortformular und ließe sich leicht darum ergänzen.
- In Schritt 3 fehlt ein Komma zwischen `RemoveUserEmailMigrationTests` und `LegacyExportArchive`.
