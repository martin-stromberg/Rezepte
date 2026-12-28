# Plan-Gegenprüfung (4. Durchlauf)

## unbewiesen

- Die Freigabe des Regelabschnitts und der 30 IDs durch den Repository-Inhaber liegt nicht vor. Der Plan führt das richtig als Sperre; es ist keine Lücke.
- Build, Tests und Laufzeitverhalten nach den Verschiebungen sind geplant, nicht ausgeführt. Diese Prüfung hat keine Builds oder Tests gestartet. Die Testzahlen des Ausgangszustands sind aus dem Plan übernommen.
- Die Verträglichkeit extern gepflegter Import-Plugins ist nur gegen die Plugins dieses Repositorys geprüft.
- Die Verwenderzahlen beruhen auf einer Textsuche nach ganzen Typnamen ohne Kommentarzeilen, nicht auf einer Auswertung durch den Compiler.

## kaputt

- Die Aussage des Plans zu R5, alle Übertragungstypen seien zugeordnet, stimmt in einem Fall nicht: `RecipeSelectDialog.RecipeListItem` fehlt (L23).

## unbekannt

Keine. Alle Fragen dieses Durchlaufs ließen sich am Bestand und am Plantext beantworten.

## Ergebnis

**Status:** Plan lückenhaft

1 Lücke: Planbestandteil L23. Neue Testanforderungen gibt es nicht. Die Nummerierung setzt `plan-check.3.md` fort.

L19–L22 und T5 sind behoben. L23 betrifft einen einzigen Typ und lässt sich mit einem Halbsatz in R5 und einem Eintrag unter „Geprüft, keine Abweichung“ schließen. Es braucht keine Verschiebung, keine neue ID und keine Änderung an Umsetzungsschritten. Danach genügt ein Blick auf diese beiden Textstellen; ein weiterer vollständiger Durchlauf ist aus Sicht dieser Prüfung nicht nötig.

### Nachweisumgebung

| Snapshot | Anwendung / Version oder Commit | Betriebs-/Laufzeitumgebung | relevante Konfiguration | externe Dienste | Test-/Seed-Daten | Rechte / Kontenrollen | Zielabweichungen | lokale Beschreibungsrevision / Zeitpunkt |
|---|---|---|---|---|---|---|---|---|
| S4 (gilt für alle Befunde) | Commit `890af6b`, Plan-Stand nach der dritten Nachbesserung | Windows, statische Prüfung: eigene Prüfskripte über alle 841 getrackten Dateien, `git grep`, Lesen einzelner Dateien | `.gitignore` des Commits | keine | keine | lesend, geschrieben wurde nur dieser Bericht | Linux-CI nicht geprüft | laut Umgebungsbeschreibung der Entwicklungsmaschine, r2 (2026-12-27), geprüft am 2026-12-28 (Angabe aus dem Plan übernommen) |

### Stand der 5 Lücken aus dem 3. Durchlauf

| Lücke | Ergebnis der eigenen Prüfung | Stand |
|---|---|---|
| L19 (R13) | R13 trennt nach der Herkunft der Werte. Alle gebundenen Klassen liegen in `Configuration/`. Außerhalb liegen nur `PluginPackageInstallOptions`, `ExportCleanupSettings` und `OtlpSettings` (alle unter „Geprüft“) sowie `SecurityTxtSettings` (R5) | Behoben |
| L20 (R26) | R26 nimmt Entwicklerdokumentation in `Docs/help/` auf. Alle 15 Dateien direkt in `Docs/` stehen in der Liste, in `Docs/help/` liegen 29 Dateien, beide Unterordner haben eine `index.md` | Behoben |
| L21 (`TelemetryTests`) | R18 regelt nach einem Thema benannte Tests. Nachgezählt: fünf Testmethoden zu `TelemetryExtensions`, drei zu `TelemetryRedactionProcessor`, wie im Plan angegeben | Behoben |
| L22 (F3 bis F5) | Die Erinnerung steht im Kopf von `approval.md`, der nie auf erledigt gesetzt wird. F3 bis F5 schützen beide Abschnitte der Aufgabenliste | Behoben |
| T5 (Prüfwege) | Die Prüfwege zu R7, R13, R15, R16, R18 und R26 sind erweitert. Punkt 6 des Verfahrens verlangt zusätzlich den ganzen Regeltext Satz für Satz | Behoben |

### R13 gegenüber R9 und R11

Kein Widerspruch. Die Herkunft der Werte entscheidet: Anwendungskonfiguration oder feste Grenzwerte gehören nach `Configuration/`, Aufrufparameter und gespeicherte Einstellungen nach R11. Der Zusatz „feste Grenzwerte eines Service“ trifft im Bestand genau `RestoreValidationOptions`, und diese Klasse liegt richtig. R9 regelt Services und berührt Options-Klassen nicht.

### Statusfeld in `approval.md`

Das Konzept ist robust genug.

- **Neu geschriebene `todo.md`:** Sie schadet nicht mehr, weil sie keine Quelle für F3 und F4 ist.
- **Auffindbarkeit:** Der Abschnitt „Wiedereinstieg“ steht am Anfang von `plan.md`. Der Lifecycle öffnet den Plan beim Ermitteln des Einstiegspunkts, `/implement` und `/review-plan` bekommen ihn ebenfalls. Die Aufgabenliste wiederholt den Hinweis.
- **Unteragent bei der Fortsetzung:** Der feste Auftrag des Lifecycles nennt nur `continue.md`. Der Plan verlangt deshalb, den Hinweis mitzugeben. Wird das vergessen, trifft der Unteragent beim Lesen des Plans trotzdem darauf.
- **Restrisiko:** Die Löschregel des Lifecycles prüft `approval.md` nicht; F4 ist eine Anweisung, keine Sperre. Der Plan benennt das. Eine Freigabe ginge dabei nicht verloren, weil jeder Stand committet ist, die Aufgabenliste außerhalb des Verzeichnisses liegt und F5 danach greift.

### Suche nach nicht zugeordneten Verstößen

| Suchweg | Umfang | Ergebnis |
|---|---|---|
| Vom Ort zur Regel | Jede der 841 getrackten Dateien nach ihrem Pfad einer Regel zugeordnet | Alle haben genau eine Regel |
| Vom Inhalt zum Ort | Alle Typdeklarationen, HTTP-Übertragungen, `DbSet`, Enums, Interfaces mit Implementierungen, Options-Bindungen, Erweiterungsmethoden, Schutzfunktionen und zur Laufzeit angelegten Ordner | L23, sonst nur bekannte Fälle |
| Von der Nutzung zum Ort | Verwendung verschachtelter Komponententypen in anderen Dateien, Host-Typen in Plugins, Testdateien gegen ihren Quellordner, Hilfsklassen ohne Testmethode | L23 bestätigt, sonst nur bekannte Fälle |

Die Regeln, die bisher nur anhand der Dateiliste beurteilt waren:

| Regel | Eigene Prüfung | Ergebnis |
|---|---|---|
| R3 | Alle Typen der drei Plugin-Projekte und alle von ihnen genutzten Host-Typen | Kein Host-Typ dient nur einem Plugin; das Backup-Plugin und die Test-Plugins nutzen keinen |
| R11 | Alle Typen je Service-Ordner, dazu Rückgaben und Request-Körper der Controller | Keine Abweichung |
| R17 | Alle CSS- und JavaScript-Dateien, Bilder, Schriften und Archive | Keine Abweichung |
| R22 | Alle 11 Projekte gegen `Rezepte.sln` und ihren Zweck | Nur A11 |
| R23, R24 | Alle Dateien in `scripts/`, `.githooks/` und `.github/`; Skripte außerhalb davon (ohne `wwwroot/` und `site/`) | Ort und Name passen. Außerhalb liegt nur `release.config.js` (R25) |
| R25 | 15 Root-Dateien, `lib/nuget/`, `contract-baselines/`, alle `*.dll` und `*.nupkg` | Keine Abweichung |
| R27 | Änderungsprotokolle im ganzen Repository | Nur `changes.log` und `Docs/RELEASE_NOTES.md` |
| R28 | Alle Einträge in `Docs/features/` und `Docs/projects/` | Nur A12 (11 Dateien) |

### Zählung der Verwender

„Dateien“ meint alle berührten Dateien: verschobene, geänderte und gelöschte.

| ID | Verschoben | Verwender | Dateien | Angabe im Plan |
|---|---|---|---|---|
| K9 | 4 Quellen, 1 Test | 7 | 12 | Stimmt |
| K10 | 1 Quelle, 1 Test | 3 | 5 | Stimmt |
| K11 | 5 Quellen, 6 Tests | 12 | 23 | Stimmt. Der Treffer in `BackupImportPlugin.cs` betrifft dessen eigene private Typen |
| K12 | `.razor` und `.razor.css` | 2 Testdateien | 4 | Stimmt. `Home.razor` bindet `Components.Shared` schon ein |
| K13 | 3 Tests | 0 | 3 | Stimmt |
| K14 | 4 Hilfsklassen | 14 (6 in `Components/`, 2 in `ViewModels/`, 4 in `Services/Import/`, 2 `DemoDataSeederTests_*`) | 18 | Stimmt |
| K1, K2, K3, K5, K6, K15, K16 | – | 10, 1, 4, 19, 0, 1, 0 | 14, 3, 11, 22, 3, 2, 1 | Stimmt |
| A6, A16 | – | – | 35 und 20 (davon 12 Tests) | Stimmt |

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. `AGENTS.md` enthält den freigegebenen preskriptiven Regelabschnitt | Schritte 1–5, R1–R29, Aufhebung der Ignorierung, Freigabenachweis mit F1–F5 | Szenarien 1, 2, 4, 5, 8, 10, 11, 12; Abgleich mit `approval.md` in Schritt 20 | Abgedeckt |
| 2. Freigegebene Konsolidierungen sind umgesetzt | Schritte 6–18, ein Commit je ID, Namespace-Tabelle | Bestehende Testreihen, manueller Aufruf, Szenarien 1, 3, 7 | Abgedeckt |
| 3. Nicht konsolidierte Abweichungen sind als Ausnahmen dokumentiert | A-Liste, Übernahme in Schritt 5, Regelabgleich in Schritt 1 und 20 | Szenarien 3, 9 | Lücke (L23: ein Treffer zu R5 ohne Zuordnung) |
| 4. Strukturdokumente sind synchronisiert oder verweisen auf die Konvention | Schritt 19, Verweise in Schritt 5 | Szenario 6 | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Keine. Der Prüfweg zu R5 verfolgt Client-Aufrufe schon bis zum Zieltyp und verlangt den Ablageort; damit findet er auch L23.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Registrierung mit und ohne Demo-Daten (K1, K3, K6, K15) | `RegisterTests` (bestehend) | Abgedeckt |
| security.txt einrichten und abrufen (K9) | `SecurityTxtBrowserTests` (bestehend) | Abgedeckt |
| Kalender und geplante Rezepte auf der Startseite (K1, K12) | Browser-Testreihe (bestehend), Komponententests, manueller Aufruf | Abgedeckt |
| Profil und Nutzungsstatistik (K1, K8) | Kein Browser-Test; manueller Aufruf ist Pflicht | Nicht erforderlich: Nur Ordner und Namespace ändern sich, die Restlücke ist benannt |
| Export, Exportliste, Download (K11, K15) | Kein Browser-Test; Unit-Tests, App-Start, manueller Aufruf | Nicht erforderlich: wie oben |
| Sicherung vor dem Update (K10) | Kein Browser-Test; Unit-Tests und App-Start | Nicht erforderlich: wie oben |
| Akzeptanzkriterien 1, 3 und 4 | Keiner | Nicht erforderlich: Dokumentation ohne Benutzerfluss |

## Fehlende oder unvollständige Planbestandteile

- [ ] **L23 – `RecipeSelectDialog.RecipeListItem` hat keine Zuordnung (R5, Akzeptanzkriterium 3).**
  - **Befund:** `Rezepte.Web/Components/Shared/RecipeSelectDialog.razor:138` deklariert die öffentliche Klasse `RecipeListItem`. Zeile 100 liest sie aus dem Körper einer API-Antwort. `Components/Pages/CookbookPage.razor:251` verwendet denselben Typ, weil der Dialog die Auswahl über `OnConfirm` zurückgibt.
  - **Warum das zählt:** R5 nimmt Abbilder eines HTTP-Körpers nur aus, wenn eine Komponente sie „nur für sich deklariert“. Das trifft hier nicht zu. Nach dem Wortlaut gehörte der Typ nach `Dtos/`, nach R12 bleibt er bei seiner Komponente. Weder die K- und A-IDs noch „Geprüft, keine Abweichung“ nennen ihn. Nach der Bestehensregel des Plans ist das ein Befund.
  - **Einziger Fall:** Von allen in Razor-Dateien deklarierten Typen nutzen andere Dateien nur diesen und `CreateRecipeDialog.DialogResult`. Der zweite wird nicht über HTTP übertragen und folgt R12.
  - **Empfohlene Abhilfe:**
    1. In R5 „nur für sich deklariert (sie bleiben dort)“ ersetzen durch „in der eigenen Datei deklariert (sie bleiben dort, auch wenn eine einbettende Komponente sie über einen Parameter oder Rückruf erhält)“. Das entspricht der Designentscheidung zu R5, die schon von Abbildern „innerhalb einer Komponente oder eines ViewModels“ spricht.
    2. Unter „Geprüft, keine Abweichung“ einen Eintrag zu `RecipeSelectDialog.RecipeListItem` ergänzen und den Typ in der Ergebnisspalte zu R5 nennen.

## Hinweise

Diese Punkte sind keine Lücken. Sie lassen sich zusammen mit L23 erledigen.

- **R18, Ergebnisspalte:** Dort steht, nach einem Thema benannte Tests stünden unter „Geprüft“. Acht solche Dateien fehlen in der Liste. Alle liegen richtig: in `Controllers/` `SessionInvalidationTests`, `ShareEndpointAuthenticationTests`, `CookbooksImportSessionFileTests` und `SettingsCredentialAvailabilityTests`; in `Extensions/` `FileSinkMigrationSmokeTests` und `TraceContextLoggingTests`; in `Services/Import/` `AIImportHandlerActivationTests` und `ProductiveImportPluginParserTests`. Eine Sammelzeile würde Rückfragen in Schritt 20 vermeiden, vor allem zu `SessionInvalidationTests`, das auch zu `Security/` passen könnte.
- **R16, Prüfweg:** `wwwroot/` ist nicht genannt. Dort stehen feste Texte in `app.css:64` („Es ist ein Fehler aufgetreten.“) und `js/auth.js:12` und `:14` („Login failed“). Beide erscheinen nach der Textsuche heute nicht in der Oberfläche: Es gibt keine `ErrorBoundary` und keinen Aufruf von `window.auth`. Punkt 6 des Verfahrens würde sie erfassen, ein ausdrücklicher Eintrag wäre klarer.
- **R13 und R15:** Eine künftige Options-Klasse mit festen Rate-Limit-Werten könnte unter beide Regeln fallen. Im Bestand gibt es keinen solchen Fall.
- **`PluginStatus`, `PluginIntegrityKind`, `PluginSourceReleaseStatus`:** `PluginSetting` und `PluginSourceRelease` verwenden sie als Standardwert oder nennen sie in Kommentaren. Es sind Klassen mit Konstanten, keine Enums; R7 trifft sie nicht, sie folgen R11.
- **Nebenbefund außerhalb des Scopes:** `Rezepte.Updater.TestHost.csproj:15` bindet eine `appsettings.Production.json` von außerhalb des Repositorys ein. Das verletzt keine Ablageregel.
- **Testprotokolle:** In `inventory/test-results/` liegen nur noch `.log`-Dateien. `.gitignore` schließt sie aus, sie gelangen nicht in den Planungscommit.
- **Zählung der IDs:** 16 K-IDs und 14 A-IDs ergeben 30. Scope-Klärung, Status der Ausschlüsse, Akzeptanzszenarien mit Happy Path und Querschnittsliste sind vollständig; `querschnitt.md` existiert nicht.
