# Usability-Review

## unbewiesen

- Die unveränderte Darstellung im laufenden Browser. Die Anwendung wurde für dieses Review nicht gestartet; die Aussagen unten beruhen auf dem Vergleich der Quelltexte (Snapshot S1).

## kaputt

- Keine. Im Vergleich der UI-Dateien wurde keine Änderung an Bedienelementen, Texten oder Abläufen gefunden.

## unbekannt

- Keine.

## Ergebnis

**Status:** Keine Befunde

Keine UI-Änderungen bzw. keine Benutzerinteraktion in der Anforderung — Review nicht anwendbar.

Begründung: Die Anforderung beschreibt eine Ablagekonvention für das Repository, ihre Freigabe durch den Repository-Inhaber und das Verschieben von Dateien. Eine Aufgabe, die Anwender in der Oberfläche der Anwendung erledigen, kommt darin nicht vor. Der Branch ändert zwar UI-Dateien, aber nur ihren Ablageort und Namespace-Verweise.

## Befunde

Keine.

## Geprüfte Interaktionen

Liste der aus der Anforderung geprüften Benutzerinteraktionen:

- Keine Interaktion mit der Anwendungsoberfläche in der Anforderung beschrieben → nicht anwendbar
- Freigabe des Vorschlags durch den Repository-Inhaber → findet im Issue statt, nicht in der Anwendung; nicht anwendbar

Zusätzlich wurde geprüft, ob die Verschiebungen sichtbare Folgen haben:

- „Geplante Rezepte“ auf der Startseite → unauffällig. Die Komponente liegt jetzt in `Components/Shared/`; `Home.razor` bindet diesen Namespace ein. Das zugehörige CSS ist inhaltlich unverändert mit umgezogen.
- Kalendereintrag anlegen und bearbeiten (Kalender, Rezeptseite) → unauffällig, nur Namespace-Verweise geändert
- Nutzungsstatistik in den Einstellungen → unauffällig, nur ein Namespace-Verweis geändert; die Einbindung in `Settings.razor` ist unverändert
- Benutzerprofil → unauffällig, nur ein Namespace-Verweis geändert
- Oberflächentexte (`Resources/`) und Browser-Assets (`wwwroot/`) → keine Änderung

## Geprüfte Dateien

Liste aller geprüften UI-Dateien. Geprüft wurde jeweils der vollständige Diff gegen den Fork-Punkt; `ScheduledRecipes.razor` und `Home.razor` wurden ganz gelesen.

- `Rezepte.Web/Components/Pages/Calendar.razor`
- `Rezepte.Web/Components/Pages/RecipePage.razor`
- `Rezepte.Web/Components/Settings/UsageStats.razor`
- `Rezepte.Web/Components/Shared/CalendarEventDialog.razor`
- `Rezepte.Web/Components/Shared/ScheduledRecipes.razor` (verschoben aus `Components/Pages/`)
- `Rezepte.Web/Components/Shared/ScheduledRecipes.razor.css` (verschoben aus `Components/Pages/`, Inhalt identisch)
- `Rezepte.Web/ViewModels/UserProfileViewModel.cs`
- `Rezepte.Web/Components/Pages/Home.razor` (im Branch unverändert; als einbettende Seite geprüft)

Die beiden verschobenen Dateien erscheinen nicht in der Liste des vorgegebenen Befehls (`--diff-filter=AM`), weil Git sie als Umbenennung führt. Sie wurden deshalb ergänzt.

## Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S1 (gilt für alle Aussagen) | Commit `501262f`, verglichen mit Fork-Punkt `890af6b` (`origin/staging`); keine uncommitteten Änderungen in `Rezepte.Web/` | keine, reiner Quelltextvergleich mit Git | nicht anwendbar | keine | keine | keine | Anwendung nicht ausgeführt | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27); Prüfdatum 2026-12-28 |
