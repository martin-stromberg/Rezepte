# Plan-Gegenprüfung (2. Durchlauf)

## unbewiesen

- Die Freigabe des Regelabschnitts und der 27 IDs durch den Repository-Inhaber liegt nicht vor. Der Plan führt das korrekt als Sperre; es ist keine Lücke.
- Build, Tests und Laufzeitverhalten nach den Verschiebungen sind geplant, nicht ausgeführt. Diese Prüfung hat keine Builds oder Tests gestartet.
- Die Verträglichkeit extern gepflegter Import-Plugins ist nur gegen die Plugins dieses Repositorys geprüft.
- Diese Prüfung hat alle Regeln R1–R29 gegen den Bestand gehalten, zum Teil nur per Textsuche. Weitere Abweichungen sind nicht ausgeschlossen, vor allem bei R9 und R18.

## kaputt

- Der Regelabgleich des Plans ist nicht lückenlos. Mehrere Regeln treffen nach ihrem Wortlaut Bestandsdateien, die weder als K-/A-ID noch unter „Geprüft, keine Abweichung“ stehen (L10–L16).
- K11 erzeugt eine neue Doppelzuordnung für `ExportJobFileStore` (L17).
- **Vor dem Planungscommit zu klären, unabhängig vom Plan:** `inventory/test-results/run2-oSinterface-lane.trx` und `run3-browser-lane.trx` enthalten den Rechnernamen und Angaben zum lokalen Benutzerkonto. Sie sind nicht ignoriert. Der Planungscommit würde sie mit `git add` in das öffentliche Repository aufnehmen, und das spätere Löschen des Verzeichnisses entfernt sie nicht aus der Historie. Der Betriebsvertrag verbietet reale Hostnamen in Repo-Artefakten. Die Dateien sind vorher zu bereinigen oder nicht einzuchecken. Derselbe Rechnername steht bereits in drei eingecheckten `.trx`-Dateien zu Issue #212; das ist ein Altbestand außerhalb dieses Plans.

## unbekannt

- Ob der Repository-Inhaber die Regeln enger fassen oder die zusätzlichen Fälle als Ausnahmen führen will. Dafür müssen sie in der Vorlage stehen.

## Ergebnis

**Status:** Plan lückenhaft

10 Lücken: 9 Planbestandteile (L10–L18) und 1 Testanforderung (T4). Die Nummerierung setzt `plan-check.1.md` fort.

Die Nachbesserung ist weitgehend gelungen: Von den 12 früheren Lücken sind 9 vollständig und 3 teilweise behoben. Alle neuen IDs sind richtig hergeleitet. L11, L12, L14 und L15 sind Wortlautfragen und lassen sich ohne neue ID durch engere Regeltexte schließen.

### Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S2 (gilt für alle Befunde) | Commit `890af6b`, Plan-Stand 2026-12-28 | Windows, statische Prüfung aller 841 getrackten Dateien mit `git ls-files`, `git grep` und eigenen Prüfskripten für Namespaces, Interfaces, Typen und Verwender | `.gitignore` des Commits | keine | keine | lesend, geschrieben wurde nur dieser Bericht | Linux-CI nicht geprüft | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27), geprüft am 2026-12-28 |

### Stand der 12 früheren Lücken

| Lücke | Ergebnis der eigenen Prüfung | Stand |
|---|---|---|
| L1 | Eigener Abgleich findet genau 13 Interfaces in fremd benannten Dateien: die 12 aus A3 und `IRecipeService` (K4) | Behoben |
| L2 | K8 erfasst `UserStatsController.cs`; insgesamt weichen genau drei Dateien mit eigenen Typen vom Ordnerpfad ab, wie im Plan angegeben | Behoben |
| L3 | K9, K10, K11; dazu neu A15 | Behoben, aber siehe L17 |
| L4 | K12, K13, Sonderfall `Use…` in R14 | Behoben |
| L5 | K14; R20 regelt Testbasisklassen; K3 widerspricht R20 nicht mehr | Behoben |
| L6 | R5 gegen R11 und R9 gegen R15 sind für die früher genannten Typen eindeutig. R5 überschneidet sich jetzt mit anderen Regeln | Teilweise, siehe L10 |
| L7 | P9 und P18 stehen einzeln unter „Geprüft, keine Abweichung“ | Behoben |
| L8 | Eigener Commit, Status bei Teilentscheidung und Wiedereinstieg sind geregelt | Teilweise, siehe L18 |
| L9 | Schritt 19 bezieht Abschnitt 4.3 ein; die Suchbegriffe aus Szenario 6 kommen nur in den geänderten Abschnitten 4.1–4.3 vor | Behoben |
| T1 | Regelabgleich ist als Verfahren an drei Zeitpunkten verankert, seine Prüfwege sind aber zum Teil zu eng | Teilweise, siehe T4 |
| T2 | Dateisystemprüfung und `git status --ignored` ergänzt; `AGENTS.md` und die Zielordner fehlen heute wie gefordert. Punkt 2 schlägt wörtlich genommen an, solange `.claude/` als unbekannter Eintrag erscheint | Behoben bis auf diesen Eintrag, siehe „Kleinere Punkte“ |
| T3 | Alle K1–K14 stehen in der Stabilitätsbilanz, die Restlücken bei Profil und Nutzungsstatistik sind benannt | Behoben |

### Prüfung der neuen und geänderten IDs

| ID | Eigene Zählung | Ergebnis |
|---|---|---|
| K8 | Kein anderer Verwender, `using Rezepte.Web.Controllers` überflüssig | Stimmt |
| K9 / K10 / K11 | 7 / 3 / 9 Verwender, Aufwand 12 / 5 / 19 Dateien | Stimmt |
| K12 | Einzige Komponente ohne `@page` in `Pages/`; `Home.razor` bindet `Components.Shared` ein; ein Dateipfad als Text im Test | Stimmt |
| K13 | 3 Testdateien, keine Verwender | Stimmt |
| K14 | 4 Hilfsklassen, 14 Verwender | Stimmt |
| K3, K7 | 4 Verwender; `exports/` und `update-backups/` sind laut `git check-ignore` nicht ignoriert | Stimmt |
| A3, A6, A7, A12 | 12 Interfaces, 35 Dateien, 3 Dateien, 11 Listen | Stimmt |
| A14 | Einziges `DbSet` außerhalb von `Entities/`; Typname in 6 Designern und im Snapshot | Stimmt |
| A15 | `IRecipeService` in beiden KI-Handlern, `RecipeCreateIngredient` in `BaseImportHandler` | Stimmt |
| A16 | 20 Dateien einschließlich Definition, davon 12 Tests | Stimmt |
| A5, A8, A13 entfallen | Verletzen keine Ablageregel | Richtig |

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. `AGENTS.md` enthält den freigegebenen preskriptiven Regelabschnitt | Schritte 1–5, R1–R29, Aufhebung der Ignorierung | Szenarien 1, 4, 5, 10; Abgleich mit `approval.md` in Schritt 20 | Lücke (L10, L13, L17: Ablageort nicht immer eindeutig; L18) |
| 2. Freigegebene Konsolidierungen sind umgesetzt | Schritte 6–18, ein Commit je ID, Namespace-Tabelle | Bestehende Testreihen, manueller Aufruf, Szenarien 1, 3, 7 | Abgedeckt |
| 3. Nicht konsolidierte Abweichungen sind als Ausnahmen dokumentiert | A-Liste, Übernahme in Schritt 5, Regelabgleich in Schritt 1 und 20 | Szenarien 3, 9 | Lücke (L10–L17, T4) |
| 4. Strukturdokumente sind synchronisiert oder verweisen auf die Konvention | Schritt 19, Verweise in Schritt 5 | Szenario 6 | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

- [ ] **T4 – Die Prüfwege im Regelabgleich sind enger als die Regeln (Akzeptanzkriterium 3).** Schritt 1 und Schritt 20 wiederholen dieselben Prüfwege und würden L10–L16 deshalb erneut übersehen. Anzupassen sind:

  | Regel | Geplanter Prüfweg | Was fehlt |
  |---|---|---|
  | R2 | Gleichnamige Dateien | Host-Typen, die Import-Plugins verwenden |
  | R5 | Typdeklarationen, `Ok(…)`, `[FromBody]` | Der Weg ist richtig, das Ergebnis unvollständig (L10); das Backup-Plugin fehlt im Suchraum |
  | R10 | Interface gegen Dateiname | Interface gegen Ordner der Implementierung |
  | R13, R14 | Klassennamen, Erweiterungsmethoden | Ort von DI-Registrierungen und Startkonfiguration |
  | R16 | Alle `*.resx` | Fest eingetragene Texte in Razor-Dateien |
  | R17 | `wwwroot/`, `Assets/`, `DemoData/`, Binärdateien | Browser-Assets außerhalb davon (`*.razor.css`) |
  | R19 | Tests mit Zugriff auf Repository-Dateien | Gegenrichtung: Gehört jeder Test in `Deployment/` dorthin? |

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Registrierung mit und ohne Demo-Daten (K1, K3, K6) | `RegisterTests` (bestehend) | Abgedeckt |
| security.txt einrichten und abrufen (K9) | `SecurityTxtBrowserTests` (bestehend) | Abgedeckt |
| Kalender und geplante Rezepte auf der Startseite (K1, K12) | Browser-Testreihe (bestehend), Komponententests, manueller Aufruf | Abgedeckt |
| Profil und Nutzungsstatistik (K1, K8) | Kein Browser-Test; manueller Aufruf ist Pflicht | Nicht erforderlich: Nur Ordner und Namespace ändern sich, die Restlücke ist benannt |
| Export, Wiederherstellung, Sicherung vor dem Update (K10, K11) | Kein Browser-Test; Unit-Tests und App-Start | Nicht erforderlich: wie oben, die Restlücke ist benannt |
| Akzeptanzkriterien 1, 3 und 4 | Keiner | Nicht erforderlich: Dokumentation ohne Benutzerfluss |

## Fehlende oder unvollständige Planbestandteile

### Regeln treffen Bestand, der nicht erfasst ist

Der Regelentwurf lässt Abweichungen nur zu, wenn sie unter „Dokumentierte Ausnahmen“ stehen. Jeder Fall braucht deshalb einen engeren Regeltext, eine ID oder einen Eintrag unter „Geprüft, keine Abweichung“.

- [ ] **L10 – R5 (HTTP-Körper gehören nach `Dtos/`) trifft vier weitere Fälle.** Der Vorrang ist nur gegenüber R11 geregelt.
  - `UserAdminViewModel.UserRow` (`ViewModels/UserAdminViewModel.cs:215`) wird als Antwort gelesen (Zeilen 80, 123) und als Request gesendet (Zeile 155). Die Ausnahme in R5 gilt nur für Razor-Komponenten.
  - Die Entities `Cookbook` (`CookbooksController.cs:43, 63, 99`) und `CalendarEvent` (`CalendarController.cs:88`) werden direkt als Antwort ausgegeben. R5 und R7 nennen dafür verschiedene Orte.
  - `ExportJobPayload` liest den Request-Körper in `JobsController.cs:166`. R11 nennt Job-Payloads ausdrücklich, R5 geht R11 aber vor.
  - `BackupImportPlugin.cs:164–185` enthält vier private `Export*Dto`, die das eigene Exportformat abbilden. Der Plan erwähnt sie nur unter „Risiken“.
- [ ] **L11 – R2 trifft die Host-Typen der KI-Plugins.** R2 verlangt Verträge und Datenmodelle zwischen Host und Plugins in `Rezepte.Import.Abstractions/`. Beide KI-Plugins verwenden aus `Rezepte.Web` unter anderem `IRecipeService`, `ISettingsService`, `IAiUsageService`, `IGeminiClient`, `AIRecipe` und `BaseAIImportHandler`. Als Abweichung zu R2 ist nur A4 geführt.
- [ ] **L12 – `IBackgroundJobHandler` liegt nicht im Ordner seiner Implementierungen (R10).** Das Interface steht in `Services/BackgroundJobs/`, alle drei Implementierungen in `Handlers/`. Es ist der einzige Fall innerhalb von `Rezepte.Web`.
- [ ] **L13 – R13 und R14 passen nicht zu drei Dateien in `Extensions/`.**
  - R14 verlangt DI-Registrierungen in `*ServiceCollectionExtensions.cs`. `HealthCheckExtensions.cs:36` und `TelemetryExtensions.cs:57` registrieren Dienste in anders benannten Dateien.
  - R13 verlangt die Startkonfiguration von Bibliotheken in `Configuration/`. `LoggingExtensions.cs` (Serilog) und `TelemetryExtensions.cs` (OpenTelemetry) liegen in `Extensions/`, `QuestPdfConfiguration` dagegen in `Configuration/`. Für neue Fälle gibt es damit zwei Orte.
- [ ] **L14 – R16 (UI-Texte gehören in `UiStrings.resx`) ist im Bestand vielfach nicht eingehalten.** Eine Textsuche findet in 29 Razor-Dateien fest eingetragene Texte, z. B. `ApplicationUpdates.razor:21` („Zustand“) und `CalendarEventDialog.razor:48` („Entfernen“). Der Plan meldet „Keine Abweichung“. Naheliegend ist, R16 auf den Ort der Ressourcendateien zu begrenzen oder eine Sammelausnahme aufzunehmen.
- [ ] **L15 – Für komponentenbezogenes CSS fehlt eine Regel.** 15 `*.razor.css` liegen neben ihrer Komponente. R17 verlangt Browser-Assets in `wwwroot/`, R12 nennt nur C#-Hilfstypen. Ein Zusatz in R12 genügt.
- [ ] **L16 – `Rezepte.Tests/Deployment/LoadingBarWiringTests.cs` liegt nach R18/R19 falsch.** Die Tests prüfen `MainLayout.razor`, `App.razor`, die Konfigurationsbindung und die DI-Registrierung, also weder Build noch Deployment, Assets oder Dokumentation. Zu klären sind außerdem zwei Grenzfälle: `ChromiumLaunchGuardTests` (prüft Testinfrastruktur und Skripte) und `CalendarDateTimeWireFormatTests` (liegt in `Services/`, sichert laut Kommentar `Calendar.razor` ab).

### Folgen der Nachbesserung

- [ ] **L17 – K11 macht den Ablageort von `ExportJobFileStore` mehrdeutig (R9).** Mit `Services/Export/` entsteht ein Themenordner, in den neue Export-Services gehören. `Services/BackgroundJobs/ExportJobFileStore.cs` ist weder Job noch Handler noch Payload, sondern ein Dateispeicher, den `ExportCleanupService`, `JobsController` und `UserExportFilesController` nutzen. Entweder in K11 aufnehmen oder den Verbleib begründen. Für die Demo-Daten hat der Plan die entsprechende Aussage bereits.

### Freigabenachweis

- [ ] **L18 – Die Sicherung der Freigabe hat zwei offene Stellen.** Der eigene Commit vor Phase B ist schlüssig und verträgt sich mit der Lifecycle-Regel, das Verzeichnis erst nach Abschluss aller Einträge in `todo.md` zu löschen. Das Repository verwendet Merge-Commits; der Freigabe-Commit bleibt damit in der Historie.
  - **Abschnitt „Freigabe“ kann verloren gehen.** Nach der Umsetzung überschreibt `/review-plan` die Aufgabenliste vollständig. Die Prüfung in Schritt 20 läuft vorher und bemerkt das nicht. Außerdem hat Commit `7d7a8da` die Aufgabenliste zu Issue #287 beim Aufräumen mitgelöscht, obwohl sie erhalten bleiben sollte. Nötig ist eine Prüfung unmittelbar vor dem Löschen des Verzeichnisses und eine nach dem Löschen.
  - **Nachträge an `approval.md` haben keinen Commit.** „Fehlgeschlagene Konsolidierung“ (Punkt 3) und Szenario 9 ergänzen die Datei nach Schritt 4. Schritt 20 prüft nur, dass sie committet ist, nicht dass der letzte Stand committet ist.

## Hinweise

### Geprüft und in Ordnung

- **Umsetzungsreihenfolge:** Die 20 Schritte sind widerspruchsfrei. Gemeinsam geänderte Dateien sind berücksichtigt (K1 vor K8 und K2, K2 vor K12, K14 vor K3, K3 vor K13, K13 vor K10, K10 vor K11), die Schrittverweise im Text stimmen.
- **Namespace-Tabelle:** vollständig für alle verschiebenden IDs. K2, K4 und K7 sind zu Recht ausgenommen.
- **Ausnahmepfade:** K10 und K11 sind die einzigen Konsolidierungen, die Dateien aus der Ausnahmeliste verschieben.
- **Zählung:** 14 K-IDs und 13 A-IDs ergeben 27. Plan und Aufgabenliste stimmen überein.
- **Fest eingetragene Pfade:** Außer dem genannten Test zu K12 wurde keiner gefunden (ohne Feature- und Projektartefakte).
- **Pflichtstufe 3, Scope-Klärung, Status der Ausschlüsse und Happy Path** sind vollständig. `querschnitt.md` existiert nicht.
- Für R1, R3, R4, R6–R8, R11, R12, R15 und R20–R29 fand diese Prüfung über die Liste des Plans hinaus nichts.

### Kleinere Punkte (keine Lücken)

- **Nachweis der Sperre:** `.claude/` ist nicht ignoriert und erscheint zeitweise in `git status`. Es gehört in Punkt 2 zu den bekannten Einträgen. In Punkt 4 fehlen die neuen Testordner `Services/Updates/` und `Services/BackgroundJobs/Handlers/`.
- **K10:** Die Stabilitätsbilanz stützt sich auf den App-Start, Schritt 16 verlangt aber keine Browser-Tests. Belegt wird das erst in Schritt 20.
- **Schritt 5** erwähnt nicht, dass dort die Commit-ID der Freigabe nachgetragen wird (angekündigt in Schritt 4).
- **Schritt 1** ergänzt gegebenenfalls `plan.md` nach dem Planungscommit. Schritt 4 committet „sonst nichts“; die Ergänzung bliebe ohne Commit.
- **R26** sagt „Im Root liegen nur …“ und nennt nur Dokumente. Gemeint ist offenbar nur Dokumentation, sonst widerspricht es R25.
- **R14** gilt dem Wortlaut nach auch für Erweiterungsklassen in Testprojekten, z. B. `ContractExportPathExtensions`. Eine Begrenzung auf `Rezepte.Web` genügt.
