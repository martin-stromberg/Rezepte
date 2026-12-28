# Anforderungsübersetzung: Issue #288 – Bootstrap: Preskriptive Strukturkonvention erstellen und Bestand konsolidieren

### Anforderungstyp
`Feature-Wunsch`

### Fachliche Zusammenfassung
Das Repository besitzt bisher keine preskriptive Projektstrukturkonvention. Es wird ein verbindlicher Regelabschnitt „Projektstruktur und Ablagekonventionen“ in `AGENTS.md` eingeführt, der pro Artefaktart den verbindlichen Ablageort festlegt („Neue X gehören nach Y“). Ausgehend von einer Ist-Analyse der Projektstruktur werden Abweichungen des Bestands gegen diese Zielstruktur erfasst und je Abweichung zur sofortigen Konsolidierung oder zur dokumentierten Ausnahme vorgeschlagen. Die Umsetzung erfolgt ausschließlich nach ausdrücklicher Freigabe durch den Repository-Inhaber. Die Konvention dient als Prüfgrundlage für den Lifecycle (Implementierung/Code-Review) und für das monatliche Architekturreview.

### Fachlicher Scope
- **Verarbeitungseinheit:** Verzeichnislayout des Repositorys sowie die Ablageorte aller Artefaktarten (Komponenten, Services, DTOs, Entities, Tests, Konfiguration, Skripte) als Ist- und Zielzustand.
- **Auslösende Ereignisse:** Manuell angestoßene Bearbeitung dieses Issues in drei aufeinanderfolgenden Phasen: (1) Ist-Analyse, (2) Konventions- und Konsolidierungsvorschlag, (3) Freigabe durch den Repository-Inhaber. Erst nach Freigabe startet Phase (4) Umsetzung.
- **Erwartete Wirkung:**
  - Analysebericht als Kommentar im Issue #288.
  - Vorschlag des Regelabschnitts und der Abweichungsliste mit je Abweichung der Entscheidung „sofort konsolidieren (mit Aufwandsschätzung)“ oder „als dokumentierte Ausnahme bestehen lassen“, zur Freigabe im Issue.
  - Nach Freigabe: Regelabschnitt in `AGENTS.md`, freigegebene Konsolidierungen in eigenen Commits getrennt vom Regel-Commit, nicht freigegebene Abweichungen als dokumentierte Ausnahmen im Regelabschnitt, sodass der monatliche Review sie nicht als Verstoß meldet.
  - Nachgelagert für den Lifecycle und das monatliche Architekturreview: Die Konvention ist als Prüfmaßstab in `AGENTS.md` verfügbar.
- **Umgang mit fehlenden Objekten:**
  - `AGENTS.md`: nicht vorhanden → erzeugen; mit Verweis aus `CLAUDE.md` bzw. `README` (wo üblich) auf `AGENTS.md`.
  - Freigabe durch den Repository-Inhaber: Vor der Umsetzung nicht vorhanden → Umsetzung blockiert (kein Verwerfen, kein Vorwegnehmen der Freigabe).
  - Vorab-Analyse-Startmenge: Sie ist eine zu verifizierende Startmenge und keine abgeschlossene Analyse; sie wird in Phase (1) verifiziert bzw. ergänzt.
- **Scope-Ausschlüsse:**
  - Keine Umsetzung (keine Verschiebung, Zusammenführung oder Löschung von Dateien und Ordnern, keine Änderung am Regelabschnitt) vor ausdrücklicher Freigabe durch den Repository-Inhaber.
  - Keine Anpassung von Code-Logik; die Umsetzung beschränkt sich auf Strukturänderungen und Dokumentation.
  - Keine Ausweitung auf andere Projekte oder Repositorys; betroffen ist dieses Repository.
  - Keine Automatisierung der Strukturprüfung (keine Lint-Regeln, keine CI-Prüfung) in diesem Issue.
  - Die Lifecycle-Erweiterung (KI-Agenten) ist nicht Gegenstand dieses Issues.

### Betroffene Klassen und Komponenten
Die Liste ist eine Annahme auf Basis der Vorab-Analyse und muss in Phase (1) verifiziert werden.

- **Datenmodellklassen:** keine.
- **Logikklassen / Services:** keine Änderung an Logik vorgesehen. Betroffen sind voraussichtlich die Ablageorte folgender Dateien in `Rezepte.Web`:
  - DTO-Verzeichnisse `Rezepte.Web/Contracts/` (`AuthDtos`, `UserDtos`), `Rezepte.Web/Dto/` (`UserStatsDto`), `Rezepte.Web/Dtos/` (`ScheduledRecipeDto`, `SecurityTxtSettings`), `Rezepte.Web/Models/` (`CalendarEventDto`).
  - Demo-Daten-Logik in `Rezepte.Web/Services/` (`DemoRecipe.cs`, `DemoCookbook.cs`, `DemoDataSeeder.cs`, `DemoDataSource.cs`); `Rezepte.Web/DemoData/` enthält nur das Bilder-ZIP.
- **Interfaces:** keine Änderung vorgesehen; ggf. Verschiebung von `IDemoDataSeeder` und `ISecurityTxtSettingsService`, falls deren Ablageort konsolidiert wird.
- **Enums:** keine.
- **UI-Komponenten / Controller:** nicht vorab bekannt; in Phase (1) zu erfassen (z. B. `Rezepte.Web/Components/Settings/` als möglicher Prüfgegenstand).
- **Tests:** nicht vorab bekannt; Ablageorte der Testprojekte sind in Phase (1) zu erfassen. Bei Verschiebungen sind Namespace- und Projektreferenzen mit zu prüfen.
- **Dokumentation:**
  - `AGENTS.md` (neu zu erstellen bzw. zu erweitern).
  - `CLAUDE.md` bzw. `README` (Verweis auf `AGENTS.md`, sofern üblich).
  - `docs/project-structure.md` (beschreibendes Strukturdokument; ist mit der Konvention zu synchronisieren oder verweist auf sie).

### Implementierungsansatz
- **Phase 1 – Ist-Analyse:** Vollständige Erfassung des Verzeichnislayouts und der Ablageorte aller Artefaktarten. Die Vorab-Punkte werden gegen das Dateisystem und `git` verifiziert. Ergebnis: Analysebericht als Kommentar im Issue #288.
- **Phase 2 – Vorschlag:** Entwurf des Regelabschnitts „Projektstruktur und Ablagekonventionen“ für `AGENTS.md` (verbindlich, je Artefaktart eindeutig) sowie Abweichungsliste mit Konsolidierungs- oder Ausnahmevorschlag je Abweichung.
- **Phase 3 – Freigabe (Pflicht):** Der Repository-Inhaber prüft den Vorschlag im Issue. Anpassungswünsche fließen in den Regelabschnitt ein. Ohne ausdrückliche Freigabe erfolgt keine Umsetzung.
- **Phase 4 – Umsetzung:**
  - Regelabschnitt in `AGENTS.md` einfügen (bzw. `AGENTS.md` erstellen).
  - Freigegebene Konsolidierungen in eigenen Commits umsetzen, getrennt vom Regel-Commit.
  - Nicht freigegebene Abweichungen als dokumentierte Ausnahmen im Regelabschnitt aufnehmen.
  - Beschreibende Strukturdokumente (`docs/project-structure.md`) synchronisieren oder auf die Konvention verweisen.
- **Abhängigkeiten:** Konsolidierungen von DTO- und Demo-Daten-Ablagen berühren Namespaces und Referenzen in `Rezepte.Web`; Build und Tests sind nach jeder Verschiebung zu prüfen.
- **Erweiterungspunkte:** Keine Events, Hooks oder Erweiterungspunkte im Code erforderlich.

### Konfiguration
Keine Konfiguration erforderlich. Die Konvention ist ein Dokumentations- und Prüfstandard im Repository.

### Akzeptanzkriterien
- [ ] `AGENTS.md` enthält den freigegebenen preskriptiven Regelabschnitt
- [ ] Freigegebene Konsolidierungen sind umgesetzt
- [ ] Nicht konsolidierte Abweichungen sind als Ausnahmen dokumentiert
- [ ] Bestehende beschreibende Strukturdokumente (z. B. `Docs/project-structure.md`) sind entweder mit der Konvention synchronisiert oder verweisen auf sie

### Offene Fragen
- Welche Abweichungen der Vorab-Analyse sind zu verifizieren bzw. zu ergänzen? Die Existenz der genannten Ordner ist teilweise bestätigt (`Contracts/`, `Dto/`, `Dtos/`, `Models/`, `DemoData/` existieren; `Services/Plugins/` und `Services/Settings/` existieren in `Rezepte.Web/Services/` nicht, Plugin-Infrastruktur liegt unter `Services/Import/Plugins/`). Der Inhalt der Ordner und Dateien sowie die vollständige Analyse sind unverifiziert.
- Soll `AGENTS.md` im Repository-Root angelegt werden, und in welcher Form soll `CLAUDE.md` bzw. `README` darauf verweisen?
- Gibt es weitere Artefaktarten oder Ablageorte (z. B. Testprojekte, Skripte, Konfiguration), die in der Konvention verbindlich geregelt werden sollen?
- Welche Abweichungen sollen konsolidiert und welche als dokumentierte Ausnahme bestehen bleiben? Die Entscheidung erfolgt durch den Repository-Inhaber in Phase 3.
- Wie ist der Aufwand je Konsolidierung zu schätzen (Phase 2 liefert die Schätzung)?
- Wer prüft den monatlichen Architekturreview gegen die Konvention, und in welcher Form wird die Ausnahmeliste dort berücksichtigt?
