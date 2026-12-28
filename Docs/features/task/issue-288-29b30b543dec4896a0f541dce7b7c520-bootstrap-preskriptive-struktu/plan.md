# Umsetzungsplan: Bootstrap – Preskriptive Strukturkonvention erstellen und Bestand konsolidieren (Issue #288)

## unbewiesen

- Freigabe des Regelabschnitts und der Abweichungsliste durch den Repository-Inhaber liegt nicht vor. Phase B ist bis dahin gesperrt. Die Antworten vom 2026-12-28 klären nur Freigabeweg, `.gitignore` und Scope-Ausschlüsse; sie ersetzen diese Freigabe nicht.
- Alle Aussagen zu Verschiebungen (Build, Tests, Laufzeit) sind geplant, nicht ausgeführt.
- Kompatibilität extern gepflegter Import-Plugins ist nur aus den Plugins dieses Repositorys abgeleitet; fremde Plugin-Quellen wurden nicht geprüft.
- Der Regelabgleich R1–R29 (siehe „Regelabgleich des Bestands“) ist eine statische Prüfung mit Dateiliste, Prüfskripten und Textsuche am Commit `890af6b`. Ob eine Datei thematisch richtig liegt, bleibt bei R9, R15, R18 und R26 teilweise eine Einschätzung.
- Für Auflistung, Download und Löschen von Exportdateien sowie für die Job-Endpunkte gibt es keine fachlichen Tests. Nach K11 und K15 stützt sich der Nachweis dort auf den einmaligen manuellen Aufruf.

## kaputt

- `.gitignore:415` ignoriert `/AGENTS.md`. Ohne Änderung käme die neue Datei nicht in den Commit (in der Bestandsaufnahme nicht erfasst; mit `git check-ignore` belegt). Der Repository-Inhaber hat das Entfernen des Eintrags am 2026-12-28 bestätigt; umgesetzt wird es im Regel-Commit (Schritt 5).
- `inventory/artefakt-ablageorte.md` sagt, es gebe keine Entities außerhalb von `Entities/`. Das stimmt nicht: `BackgroundJob` ist als `DbSet` in `RezepteDbContext` eingetragen und liegt in `Services/BackgroundJobs/` (A14). Der Analysebericht in Phase A muss das richtigstellen.
- Der Hook `.githooks/razor-l10n-check.py` meldet mit `--all` keinen Befund, obwohl in Razor-Dateien viele Texte fest eingetragen sind (A17). Er erkennt Einzelwörter, mehrzeilige Texte und Texte in `@code` nicht. Er taugt deshalb nicht als Nachweis für R16; der Hook selbst bleibt unverändert.

## unbekannt

- Grund der Ignorierung von `/AGENTS.md`: eingeführt mit Commit `cfc3adf` („Add git hooks from Pattern-Collection and lifecycle docs“), dessen Commit-Text sie nicht begründet. Für die Umsetzung ohne Belang, da das Entfernen bestätigt ist.

## Wiedereinstieg

**Zuerst `approval.md` lesen.** Das gilt für jeden Lifecycle-Aufruf und jede Fortsetzung, unabhängig vom Inhalt von `todo.md`. Der Kopf der Datei nennt den Stand der Freigabe und die Prüfpunkte, die vor dem Löschen des Feature-Verzeichnisses auszuführen sind. Fehlt die Datei, ist die Umsetzung gesperrt. Einzelheiten stehen unter „Freigabenachweis“.

## Übersicht

Das Repository erhält in einer neuen `AGENTS.md` den verbindlichen Abschnitt „Projektstruktur und Ablagekonventionen“. Zuerst werden Analysebericht, Regelentwurf und Abweichungsliste dem Repository-Inhaber in der Arbeitssitzung vorgelegt (Phase A). Erst nach ausdrücklicher Freigabe werden Regel, freigegebene Konsolidierungen, Ausnahmen und die Strukturdokumente umgesetzt (Phase B). Betroffen sind Ablageorte in `Rezepte.Web`, `Rezepte.Tests` und `Rezepte.Tests.Browser` sowie die Dokumentation; das Laufzeitverhalten ändert sich nicht.

## Systemform und Pflichtstufe

Grundlage: Betriebsvertrag, Abschnitt 1, und laut Umgebungsbeschreibung der Entwicklungsmaschine für dieses Repository, Revision r2 (2026-12-27), geprüft am 2026-12-28.

| Kriterium | Bewertung | Begründung |
|---|---|---|
| 1. Unbeaufsichtigter Dauerbetrieb / eigenständige Ereignisreaktion | Nein | Es entstehen Dokumente und Dateiverschiebungen, kein laufender Prozess. |
| 2. Zeitliche / umgebungsbedingte Korrektheit | Nein | Regeln und Ablageorte altern nicht durch Token, Last oder Laufzeit. |
| 3. Wiederanlauf mit belegbarem Wiederaufsetzen | Nein | Kein Laufzeitzustand. Das Warten auf die Freigabe ist ein Arbeitsschritt, kein Dienst. |
| 4. Wirkung erst durch mehrgliedrige Kette über Systemgrenzen | Nein | Die Wirkung entsteht im Repository. Lifecycle und monatliches Architekturreview lesen die Konvention nur; sie sind nicht Gegenstand der Anforderung. |

**Systemform:** Feature (Dokumentation und Strukturpflege). **Pflichtstufe 3**, 0 von 4 Kriterien erfüllt. Kettenmatrix, Fehler-Injektionen, Kalenderzeit-Gatter und Sonden sind nicht anwendbar, weil kein Bestandteil unbeaufsichtigt läuft oder eine Zuverlässigkeitsbehauptung aufstellt. K3, K10, K11 und K15 verschieben Typen, die ein Hintergrundjob, der Update-Ablauf oder ein `HostedService` nutzt. Sie ändern nur Ordner und Namespace und werden über die Stabilitätsbilanz abgesichert.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Verzeichnislayout und Ablageorte aller Artefaktarten dieses Repositorys |
| Auslösende Ereignisse | Phase A: Bearbeitung des Issues. Phase B: ausdrückliche Freigabe des Repository-Inhabers |
| Erwartete Wirkung | Freigegebener Regelabschnitt in `AGENTS.md`, umgesetzte freigegebene Konsolidierungen, dokumentierte Ausnahmen, widerspruchsfreie Strukturdokumente |
| Umgang mit fehlenden Objekten | `AGENTS.md`: erzeugen, Ignorierung aufheben. Analysebericht und Vorschlag: in Phase A als Text in der Sitzung vorlegen; Grundlage sind `inventory.md` und dieser Plan. Freigabe: in der Sitzung abwarten, nie annehmen oder selbst erzeugen. `approval.md`: mit der ersten Entscheidung erzeugen und jeden Stand sofort committen (siehe „Freigabenachweis“). Zielordner der Konsolidierungen: durch die Verschiebung erzeugen. Leere Altordner: verwerfen |

### Freigabeweg (Entscheidung des Repository-Inhabers vom 2026-12-28)

Vorlage und Freigabe erfolgen für dieses Issue ausschließlich in der Arbeitssitzung: Der Orchestrator legt die Texte vor, der Repository-Inhaber antwortet ihm direkt. Analysebericht und Vorschlag werden nicht als Kommentare in Issue #288 veröffentlicht.

Das weicht bewusst von `requirement.md` und dem Issue-Text ab, die einen Kommentar und die Prüfung im Issue vorsehen. Die Entscheidung gilt nur für dieses Mal und begründet keine allgemeine Regel. Die Pflicht zur ausdrücklichen Freigabe vor der Umsetzung bleibt unverändert. Das Issue wird weiterhin über `Closes #288` geschlossen.

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Änderung an Code-Logik; nur Verschieben, Namespace-/`using`-Anpassung, Aufteilen von Dateien und freigegebenes Entfernen unreferenzierter Typen. **Anmerkung des Repository-Inhabers:** Namespaces müssen zum Pfad passen. Wird eine Datei verschoben oder umbenannt, muss ihr Namespace mitangepasst werden (siehe „Namespace-Vorgabe“) | Vorgabe der Anforderung | bestätigt (2026-12-28) |
| 2 | Keine automatische Strukturprüfung (Lint, Hook, CI, Test) | Vorgabe der Anforderung | bestätigt (2026-12-28) |
| 3 | Keine Änderung an anderen Repositorys, auch nicht an extern gepflegten Import-Plugins | Vorgabe der Anforderung | bestätigt (2026-12-28) |
| 4 | Lifecycle-Skill und Workflow `review-architecture-security.yml` bleiben unverändert. Der Issue-Text des Workflows nennt `AGENTS.md` heute nicht; ob der monatliche Review die Konvention tatsächlich heranzieht, stellt dieses Issue nicht sicher | Die Anforderung nennt den Review nur als Konsumenten; Ergänzung des Workflow-Textes wäre ein Folge-Issue | bestätigt (2026-12-28) |
| 5 | Keine Umstellung der flachen Projektablage auf `src/` und `tests/` | Bestand ist einheitlich; kein Verstoß, hoher Eingriff in Pfade, CI und Projektverweise | bestätigt (2026-12-28) |

Der Regelabgleich wird von Hand ausgeführt, nicht automatisiert. Er steht Ausschluss 2 deshalb nicht entgegen.

### Namespace-Vorgabe (zu Ausschluss 1, entspricht R4)

Verschiebung und Namespace-Anpassung gehören in denselben Commit. Eine Verschiebung mit altem Namespace gilt als nicht umgesetzt.

| ID | Bisheriger Namespace | Namespace nach der Umsetzung |
|---|---|---|
| K1 | `Rezepte.Web.Contracts`, `Rezepte.Web.Dto`, `Rezepte.Web.Models` | `Rezepte.Web.Dtos` |
| K3 (Quelle) | `Rezepte.Web.Services` | `Rezepte.Web.Services.DemoData` |
| K3 (zwei Testklassen) | `Rezepte.Tests.Services` | `Rezepte.Tests.Services.DemoData` |
| K5 | `Rezepte.Tests.TestSupport` | `Rezepte.Tests.TestHelpers` |
| K6 (`LoginPage`, `RegisterPage`) | `Rezepte.Tests.Browser.Auth` | `Rezepte.Tests.Browser.Infrastructure` |
| K6 (`RegisterTests`) | `Rezepte.Tests.Browser` (passt heute nicht zum Ordner `Auth/`) | unverändert; passt nach der Verschiebung in die Projektwurzel |
| K8 | keiner (globaler Namespace) | `Rezepte.Web.Controllers` |
| K9 | `Rezepte.Web.Services`; Test `Rezepte.Tests.Services` | `Rezepte.Web.Services.SecurityTxt`; Test `Rezepte.Tests.Services.SecurityTxt` |
| K10 | `Rezepte.Web.Services`; Test `Rezepte.Tests.Services` | `Rezepte.Web.Services.Updates`; Test `Rezepte.Tests.Services.Updates` |
| K11 | `Rezepte.Web.Services`, `Rezepte.Web.Services.BackgroundJobs` (nur `ExportJobFileStore`); Tests `Rezepte.Tests.Services` | `Rezepte.Web.Services.Export`; Tests `Rezepte.Tests.Services.Export` |
| K12 | `Rezepte.Web.Components.Pages` (aus dem Ordner abgeleitet, keine Zeile in der Datei) | `Rezepte.Web.Components.Shared` |
| K13 | `Rezepte.Tests.Services`, `Rezepte.Tests.Services.BackgroundJobs` | `Rezepte.Tests.Services.Updates`, `Rezepte.Tests.Services.BackgroundJobs.Handlers` |
| K14 | `Rezepte.Tests.Services`, `Rezepte.Tests.Services.Import`, `Rezepte.Tests.ViewModels` | `Rezepte.Tests.TestHelpers` |
| K15 | `Rezepte.Web.Services.BackgroundJobs` | `Rezepte.Web.Services.BackgroundJobs.Handlers` |
| K16 | `Rezepte.Tests.Deployment` | `Rezepte.Tests.Components.Layout` |

Nach Umsetzung der jeweiligen ID dürfen `Rezepte.Web.Contracts`, `Rezepte.Web.Dto`, `Rezepte.Web.Models`, `Rezepte.Tests.TestSupport` und `Rezepte.Tests.Browser.Auth` in keiner Quelldatei mehr vorkommen. Die Suche muss auf ganze Wörter begrenzt sein; sonst trifft `Rezepte.Web.Dto` auch `Rezepte.Web.Dtos`. Bei den übrigen IDs bleiben die bisherigen Namespaces für andere Dateien gültig; dort zählt der Abgleich der verschobenen Dateien mit ihrem Ordnerpfad.

K2, K4 und K7 ändern keinen Namespace. Im Bestand (Commit `890af6b`) weichen drei C#-Dateien mit eigenen Typen vom Ordnerpfad ab: `RegisterTests.cs` (K6), `Controllers/UserStatsController.cs` ohne Namespace (K8) und `Services/ApiClient.cs` (A6). `ApiClient.cs` wird nicht verschoben und ist deshalb von der Vorgabe nicht erfasst; ob die Datei Ausnahme bleibt, entscheidet der Repository-Inhaber am Gate.

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Ort der Konvention | `AGENTS.md` im Repository-Root, deutsch, ein Abschnitt mit Regeltabelle und Ausnahmetabelle | Vom Issue vorgegeben; die Lifecycle-Kommandos suchen dort die Strukturquelle |
| Verhältnis der Dokumente | `AGENTS.md` ist normativ. `Docs/project-structure.md` beschreibt nur und verweist darauf. `CLAUDE.md` bindet die Datei per `@AGENTS.md` ein, `README.md` und `Docs/index.md` verlinken sie | Genau eine Quelle für Regeln verhindert erneute Drift |
| Zielordner für DTOs | `Rezepte.Web/Dtos/` statt `Contracts/` | Bereits in `.github/copilot-instructions.md` vorgesehen, enthält den am stärksten referenzierten Typ und ist nicht mit den Import-Verträgen verwechselbar |
| Abgrenzung R5 / R7 / R11 | Entscheidend ist die Übertragung: HTTP-Körper und eigenes Exportformat sind DTOs, alles andere bleibt beim Service. Vier Gruppen nimmt R5 ausdrücklich aus: Entities, Job-Payloads, Abbilder innerhalb einer Komponente oder eines ViewModels und Typen anderer Projekte | Eindeutig prüfbar. `SharedRecipeView`, `RecipeCreateStep`, `PluginSourceSaveRequest` und `ApplicationUpdateSettingsItem` liegen damit richtig. Entities und Job-Payloads haben schon einen eigenen Ort; ein zweiter wäre widersprüchlich. Ob ein Endpunkt Entities ausgeben soll, ist eine Frage des API-Entwurfs, nicht der Ablage |
| Import-Verträge (R2) | Maßstab ist der öffentliche Vertrag: Typen, die ein Plugin braucht, das ohne Verweis auf `Rezepte.Web` gebaut wird | `Docs/help/import-plugins.md` beschreibt `Rezepte.Import.Abstractions` und `Rezepte.Import.PluginSdk` als eingefrorenen Vertrag und hält fest, dass die mitgelieferten KI-Plugins Services des Hosts verwenden. Ein Umzug von `IRecipeService` und Co. in den Vertrag würde ihn unnötig vergrößern |
| `IBackgroundJobHandler` | Konsolidieren (K15) statt Ausnahme | Einziger Fall in `Rezepte.Web`; betroffen sind nur zwei Dateien |
| Startkonfiguration (R13 / R14) | Setzt sie am Host, am DI-Container oder an der Pipeline an, gehört sie nach `Extensions/`; setzt sie nur statische Werte einer Bibliothek, nach `Configuration/` | Ein prüfbares Merkmal statt zweier möglicher Orte. Alle vorhandenen Dateien passen ohne Verschiebung |
| Options-Klassen (R13) | Maßgeblich ist die Herkunft der Werte: Anwendungskonfiguration oder feste Grenzwerte eines Service gehören nach `Configuration/`, Aufrufparameter und in der Datenbank gespeicherte Einstellungen nicht | Der Namenszusatz `Options` oder `Settings` allein sagt nichts über die Verwendung. Alle vorhandenen Klassen haben damit ohne Verschiebung genau einen Ort |
| Dokumentation (R26) | Jede neue Dokumentation gehört nach `Docs/help/`, auch solche für Entwickler. Direkt in `Docs/` bleibt eine abschließende Liste von 15 Dokumenten | Eine Trennung nach Bedienung und Entwicklung widerspricht dem Bestand: Acht Entwicklerdokumente liegen schon in `Docs/help/`. Ein Ort für alles Neue ist einfacher als eine Ausnahme A18, und der Lifecycle legt Dokumentation ohnehin dort ab |
| Nach einem Thema benannte Tests (R18) | Ein gleichnamiger Quellordner geht vor, sonst zählt der Ordner, dessen Verhalten der Test prüft | `TelemetryTests` prüft Typen aus zwei Ordnern; nach einem Typnamen lässt sich die Datei nicht zuordnen |
| Fest eingetragene Anwendertexte | R16 gilt für neue Texte, der Bestand ist eine Sammelausnahme (A17) | Eine nachträgliche Lokalisierung ändert viele Komponenten und ist keine Strukturänderung. Ohne Ausnahme würde der monatliche Review jede dieser Dateien melden |
| Komponentenbezogenes CSS | Bleibt neben der Komponente (R12). JavaScript bleibt in `wwwroot/js/` (R17) | Blazor bindet `*.razor.css` über den Dateinamen neben der Komponente ein. Für JavaScript hat der Bestand genau einen Ort, auch für Skripte einzelner Komponenten |
| `ExportJobFileStore` | Geht mit K11 nach `Services/Export/` | Die Klasse verwaltet Exportdateien. Bereinigung, Exportliste und Job-Endpunkte nutzen sie ebenso wie die Job-Handler. `ExportJobPayload` bleibt als Job-Payload in `Services/BackgroundJobs/` |
| `LoadingBarWiringTests` | Konsolidieren (K16) statt Ausnahme | Eine Datei, keine Verwender; `LoadingBar.razor` liegt in `Components/Layout/` |
| Abgrenzung R9 / R15 | `Security/` umfasst Bausteine für Anmeldung, Sitzung, Passwörter, Schlüssel und Zugriffsschutz. Die HTTP-Handler des `ApiClient` sind Teil des API-Zugriffs und bleiben in `Services/` | Jede der vier strittigen Klassen hat genau einen Ort. `TokenService` weicht ab (A16) |
| Thema nach R9 | Gemeinsamer Namensstamm; das `I` von Interfaces zählt nicht | „Zusammengehörig“ war nicht nachprüfbar. Direkt in `Services/` haben genau vier Stämme mindestens drei Dateien: `Demo` (5), `SecurityTxt` (4), `Recipe` (4), `Export` (3) |
| Demo-Daten-Logik | `Rezepte.Web/Services/DemoData/`; `demo-images.zip` bleibt in `Rezepte.Web/DemoData/` | Folgt den vorhandenen Themenordnern unter `Services/`; Laufzeitpfad und `.csproj`-Eintrag bleiben unberührt |
| Test-Hilfsklassen | Alles nach `Rezepte.Tests/TestHelpers/`, auch Helfer für nur einen Testordner. Einzige Ausnahme in der Regel: Testbasisklassen `*TestsBase` | `TestHelpers/` enthält heute schon Helfer, die nur ein Ordner nutzt. `Rezepte.Tests.Browser.csproj` bindet sechs Dateien aus diesem Ordner per Link ein; umgekehrt wäre der Eingriff größer |
| `DemoDataSeederMocks` | Ziel `TestHelpers/` (K14) statt `Services/DemoData/` | Das frühere Ziel in K3 hätte eine neue Abweichung von R20 erzeugt |
| `Use…`-Erweiterungen der Middleware | Bleiben in der Datei ihrer Middleware (in R14 geregelt) | Übliches ASP.NET-Core-Muster, im Bestand einheitlich; eine Trennung brächte keinen Strukturgewinn |
| Ort von Vorlage und Freigabe | Arbeitssitzung; Nachweis siehe „Freigabenachweis“ | Entscheidung des Repository-Inhabers vom 2026-12-28, nur für dieses Issue |
| Ausnahmen | Abschließende Liste mit konkreten Pfaden; gilt nur für den Bestand. Einzig A17 ist statt über Pfade über den Commit-Stand begrenzt | Sonst würde jede Ausnahme zur zweiten Regel für neue Dateien. Bei A17 zählt der einzelne Text, nicht die Datei: Ein neuer Text in einer alten Datei fällt unter R16 |

## Vorschlag Teil 1: Regelabschnitt für `AGENTS.md`

Dieser Text ist der Entwurf, der in Phase A in der Sitzung zur Freigabe vorgelegt wird.

> ### Projektstruktur und Ablagekonventionen
>
> Diese Regeln sind verbindlich für jede neue, verschobene oder umbenannte Datei. Maßgeblich ist die Schreibweise der Pfade wie hier angegeben. Passt keine Regel, ist vor dem Anlegen zu klären, wohin die Datei gehört; die Antwort wird hier ergänzt. Bestehende Abweichungen sind nur zulässig, wenn sie unter „Dokumentierte Ausnahmen“ stehen. Ausnahmen gelten nicht für neue Dateien.

| # | Artefaktart | Regel |
|---|---|---|
| R1 | Projekte | Neue Projekte gehören in einen eigenen Ordner im Repository-Root mit dem Präfix `Rezepte.` und werden in `Rezepte.sln` aufgenommen. In der Projektwurzel von `Rezepte.Web/` liegen nur Dateien für Start, Version und Projektkonfiguration, Startprofile in `Properties/`. |
| R2 | Import-Verträge | Neue Typen des öffentlichen Plugin-Vertrags gehören nach `Rezepte.Import.Abstractions/`, Parser-Hilfen für Plugins nach `Rezepte.Import.PluginSdk/`. Zum öffentlichen Vertrag gehört, was ein Plugin braucht, das ohne Verweis auf `Rezepte.Web` gebaut wird: Erkennung, Aufruf, Rückfragen an den Benutzer, Ergebnis- und Rezeptdaten. Services, Basisklassen, Optionen und Entities von `Rezepte.Web`, die nur mitgelieferte Plugins mitbenutzen, bleiben an ihrem Ort nach R7, R9, R11 oder R13. |
| R3 | Import-Plugins | Neue mitgelieferte Plugins gehören in ein eigenes Projekt `Rezepte.Import.Plugins.<Name>/`, einschließlich aller Typen, die nur dieses Plugin braucht. |
| R4 | Namespace | Jeder Typ steht in einem Namespace, der dem Ordnerpfad ab Projektordner entspricht. `Program.cs` und `GlobalUsings.cs` brauchen keinen. |
| R5 | DTOs | Neue benannte Typen in `Rezepte.Web`, die als Körper der HTTP-API übertragen werden (Request oder Response, JSON oder Formular) oder das eigene Export- und Wiederherstellungsformat abbilden, gehören nach `Rezepte.Web/Dtos/`, auch wenn nur ein Controller sie nutzt. R5 geht R11 vor. Nicht unter R5 fallen: Entities, auch wenn ein Endpunkt sie direkt ausgibt (R7); Job-Payloads, auch wenn ein Endpunkt sie aus dem Request-Körper liest (R11); Abbilder eines HTTP-Körpers, die eine Razor-Komponente oder ein ViewModel in der eigenen Datei deklariert (sie bleiben dort, auch wenn eine einbettende Komponente sie über einen Parameter oder Rückruf mitverwendet); Typen anderer Projekte (R2, R3, R22). |
| R6 | ViewModels | Neue Klassen, die Daten und Aktionen einer Seite oder eines Einstellungsbereichs bündeln, gehören als `<Name>ViewModel.cs` nach `Rezepte.Web/ViewModels/`. Ihre Zeilen- und Eingabemodelle liegen darin verschachtelt. |
| R7 | Entities und Datenzugriff | Neue Entities (Typen mit eigenem `DbSet`) und ihre Enums gehören nach `Rezepte.Web/Entities/`, DbContext-Code nach `Rezepte.Web/Data/`, Migrationen nach `Rezepte.Web/Migrations/`. |
| R8 | Controller | Neue API-Controller gehören als `<Name>Controller.cs` nach `Rezepte.Web/Controllers/`, ebenso ihre gemeinsame Basisklasse. |
| R9 | Services | Neue Services gehören nach `Rezepte.Web/Services/<Thema>/`, sobald es für das Thema einen Ordner gibt oder drei Dateien mit demselben Namensstamm entstehen (ein führendes `I` zählt nicht mit), sonst direkt nach `Rezepte.Web/Services/`. Import-Logik gehört nach `Services/Import/`, Plugin-Infrastruktur nach `Services/Import/Plugins/`, Warteschlange, Hintergrunddienst und Payloads der Jobs nach `Services/BackgroundJobs/`, Job-Handler und ihr Interface nach `Services/BackgroundJobs/Handlers/`, Demo-Daten-Logik nach `Services/DemoData/`, Export, Exportdateien und ihre Bereinigung nach `Services/Export/`, der Abruf entfernter Inhalte nach `Services/Http/`. Ein `HostedService` liegt bei seinem Thema. Der `ApiClient` und seine HTTP-Handler (`DelegatingHandler`) liegen direkt in `Services/`. Innerhalb eines Themenordners sind weitere Unterordner nicht vorgeschrieben. |
| R10 | Interfaces | Neue Interfaces in `Rezepte.Web` gehören in eine Datei `I<Name>.cs` im Ordner ihrer Implementierung. Liegen die Implementierungen in mehreren Ordnern, zählt der unterste gemeinsame Ordner; Test-Implementierungen zählen nicht. Zugehörige Ergebnistypen dürfen in derselben Datei stehen. Interfaces des Plugin-Vertrags folgen R2. |
| R11 | Interne Service-Typen | Ergebnis-, Eingabe- und Payload-Typen, die ein Service definiert und die nicht unter R5 fallen, gehören in den Ordner dieses Service. Das gilt auch, wenn Controller, Komponenten oder andere Services sie mitbenutzen, und für Zustandsdateien, Job-Payloads und Formate fremder Dienste. |
| R12 | Razor-Komponenten | Neue Seiten mit Route (`@page`) gehören nach `Rezepte.Web/Components/Pages/`, Einstellungsbereiche und ihre Teile nach `Components/Settings/`, Layouts und nur dort verwendete Teile nach `Components/Layout/`, alle übrigen Komponenten ohne Route nach `Components/Shared/`. Direkt in `Components/` liegen nur App-Rahmen, Router, Anmelde-Umleitung und `_Imports.razor`. C#-Hilfstypen einer Komponente liegen in oder neben ihr. Komponentenbezogenes CSS (`<Name>.razor.css`) liegt immer neben seiner Komponente und zieht mit ihr um. |
| R13 | Konfiguration | Neue Options-Klassen, die an einen Abschnitt der Anwendungskonfiguration gebunden werden, und die daraus gebildeten normalisierten Werte gehören nach `Rezepte.Web/Configuration/`, ebenso Options-Klassen mit festen Grenzwerten eines Service. Die Werte stehen in `appsettings*.json` des jeweiligen Projekts. Nicht gemeint sind Parameter eines einzelnen Aufrufs und in der Datenbank gespeicherte Einstellungen (R11, bei Übertragung R5) sowie interne Hilfstypen, die eine Startkonfiguration nur für sich bildet; sie bleiben in deren Datei. Startkonfiguration, die nur statische Einstellungen einer Bibliothek setzt und weder Host noch DI-Container noch Pipeline braucht, gehört als `<Bibliothek>Configuration.cs` ebenfalls dorthin. Jede andere Startkonfiguration folgt R14. |
| R14 | Erweiterungsmethoden, DI und Start | Neue Erweiterungsklassen in `Rezepte.Web` gehören als `<Typ oder Thema>Extensions.cs` nach `Rezepte.Web/Extensions/`. Dazu zählt jede Startkonfiguration, die am Host, am DI-Container oder an der Pipeline ansetzt. DI-Registrierungen eines abgeschlossenen Themas (z. B. Logging, Telemetrie, Health Checks, Job-Warteschlange) stehen in der Klasse dieses Themas, alle übrigen in `ServiceCollectionExtensions.cs`. `Program.cs` darf Methoden von Bibliotheken direkt aufrufen. Nur die `Use…`-Methode einer eigenen Middleware steht in der Datei dieser Middleware. |
| R15 | Querschnitt | Neue Bausteine für Anmeldung, Tokens, Sitzungsprüfung, Passwörter, Schlüssel, Rate Limits und Adressprüfung gehören nach `Rezepte.Web/Security/`, Middleware nach `Middleware/`, Health Checks nach `Health/`, Telemetrie-Prozessoren, Log-Enricher und Log-Schwärzung nach `Telemetry/`. Geheimnisse eines einzelnen Themas (z. B. Plugin-Tokens) und der Zugriff auf den aktuellen Benutzer folgen R9. |
| R16 | Lokalisierung | Neue Texte, die Anwender in der Oberfläche von `Rezepte.Web` sehen, gehören nach `Rezepte.Web/Resources/UiStrings.resx`; weitere Ressourcendateien liegen im selben Ordner. Exception- und Logtexte, Demo-Inhalte und Texte der Plugins sind nicht gemeint. |
| R17 | Statische Inhalte | Neue Browser-Assets gehören nach `Rezepte.Web/wwwroot/`, JavaScript nach `wwwroot/js/`, Vendor-Bibliotheken nach `wwwroot/lib/`. Ausgenommen ist nur komponentenbezogenes CSS (R12). Serverseitig genutzte Schriften gehören nach `Rezepte.Web/Assets/Fonts/`, Demo-Bilddaten nach `Rezepte.Web/DemoData/`. |
| R18 | Unit- und Komponententests | Neue Tests gehören nach `Rezepte.Tests/` in den Ordner, der den Quellordner aus `Rezepte.Web/` spiegelt. Tests zu den Projekten `Rezepte.Import.*` gehören nach `Rezepte.Tests/Services/Import/`. Eine Testdatei zu mehreren Typen liegt bei dem Typ, nach dem sie benannt ist. Ist sie nach einem Thema benannt, liegt sie im Spiegelordner des gleichnamigen Quellordners, auch wenn sie zusätzlich Typen aus anderen Ordnern prüft (z. B. `Telemetry/` für Tests zu `TelemetryExtensions`); gibt es keinen gleichnamigen Quellordner, zählt der Ordner, dessen Verhalten sie prüft. Tests eines Vertrags, auf den sich mehrere Bereiche stützen, liegen beim Service, der ihn vorgibt. Wächtertests zu einem fachlichen Bereich liegen in dessen Spiegelordner. |
| R19 | Repository-Tests | Tests für Skripte gehören nach `Rezepte.Tests/Scripts/`, Tests für Build, Deployment, ausgelieferte Assets und Dokumentation nach `Rezepte.Tests/Deployment/`. Dorthin gehören auch Wächtertests, die Quelltexte oder Skripte mehrerer Projekte durchsuchen und zu keinem fachlichen Bereich gehören. |
| R20 | Test-Hilfsklassen | Neue Hilfsklassen, Factories und Fakes in eigener Datei gehören nach `Rezepte.Tests/TestHelpers/`; Tests dieser Hilfsklassen und in beide Testprojekte eingebundene Konventionstests liegen daneben. Testbasisklassen (`*TestsBase.cs`) liegen bei den Tests, die von ihnen erben. |
| R21 | Browser-Tests | Neue Browser-Testklassen gehören direkt nach `Rezepte.Tests.Browser/`, Page-Objects, Fixtures und Hilfen nach `Rezepte.Tests.Browser/Infrastructure/`. |
| R22 | Test-Plugins und Testhosts | Neue Plugins und Hosts, die nur Tests dienen, gehören in ein eigenes Projekt `Rezepte.Tests.<Name>/`. |
| R23 | Skripte | Neue Skripte gehören nach `scripts/`: PowerShell als `Verb-Nomen.ps1`, Node als `kebab-case`; ihre Konfigurationsdateien liegen daneben. PowerShell-Module gehören nach `scripts/lib/` und heißen nach ihrem Thema, Screenshot-Werkzeuge samt eigener `package.json` nach `scripts/screenshots/`, Git-Hooks und ihre Prüfskripte nach `.githooks/`. |
| R24 | CI | Neue Workflows gehören nach `.github/workflows/`, wiederverwendete Schritte nach `.github/actions/<name>/`. Andere von GitHub ausgewertete Dateien liegen an dem Ort in `.github/`, den GitHub vorgibt. |
| R25 | Build und Binärdateien | Repository-weite Build- und Release-Konfiguration liegt im Root. Lokale NuGet-Pakete gehören nach `lib/nuget/`, Vertragsbaselines nach `contract-baselines/import-contract/<Version>/`. |
| R26 | Dokumentation | Neue Dokumentation gehört nach `Docs/help/` (großes D), gleich ob sie Bedienung, Funktionen, Betrieb oder Entwicklung beschreibt; ein mehrteiliges Thema darf dort einen eigenen Unterordner mit `index.md` haben. Direkt in `Docs/` liegen nur die Übersichts- und Leitdokumente `index.md`, `features.md`, `project-structure.md`, `configuration.md`, `security.md`, `testing.md`, `install.md`, `deployment-guide.md`, `development-guide.md`, `google-credentials-security.md`, `dependencies.md`, `github-pages.md`, `screenshot-generation.md`, `Anforderungskatalog.md` und `RELEASE_NOTES.md`; sie werden dort fortgeschrieben. Diagramme gehören nach `Docs/images/`, Screenshots nach `Docs/screenshots/`, Arbeitsartefakte folgen R28. Von der Dokumentation liegen im Root nur `README.md`, `CLAUDE.md`, `AGENTS.md`, `LICENSE`, `THIRD-PARTY-NOTICES.md` und `changes.log`. Die Projektseite mit ihren WebP-Bildern liegt in `site/`. |
| R27 | Änderungsprotokolle | Technische Änderungen werden in `changes.log` eingetragen, anwenderrelevante in `Docs/RELEASE_NOTES.md`. |
| R28 | Arbeitsartefakte | Lifecycle-Artefakte gehören nach `Docs/features/<branch>/`, die Aufgabenliste nach `Docs/features/<branch>-tasks.md`, Projektartefakte nach `Docs/projects/<branch>/`. |
| R29 | Laufzeitdaten | Zur Laufzeit erzeugte Ordner werden nicht versioniert und stehen in `.gitignore`. |

Danach folgt im Regelabschnitt die Tabelle „Dokumentierte Ausnahmen“ (Pfad, verletzte Regel, Begründung). Sie wird aus Vorschlag Teil 2 nach der Entscheidung des Repository-Inhabers befüllt.

## Vorschlag Teil 2: Abweichungen des Bestands

Aufwand: **S** = bis etwa 10 berührte Dateien, **M** = 11 bis 30, **L** = darüber. Jede Zeile kann einzeln freigegeben, abgelehnt oder geändert werden. Die Nummern A5, A8 und A13 sind entfallen: Diese Fälle verletzen keine Ablageregel und stehen jetzt unter „Geprüft, keine Abweichung“.

### Vorschlag „sofort konsolidieren“ (K1–K16)

| ID | Abweichung | Regel | Maßnahme | Aufwand | Risiko |
|---|---|---|---|---|---|
| K1 | DTOs in `Contracts/`, `Dto/` und `Models/` neben `Dtos/` | R5 | `AuthDtos.cs`, `UserDtos.cs`, `UserStatsDto.cs`, `CalendarEventDto.cs` nach `Dtos/`, 10 Verwender anpassen, drei Altordner entfallen | M (14) | Gering; Namenskollision siehe Risiken |
| K2 | `ScheduledRecipeDto` und `LoginRequest` ohne Verwender | R5 | Datei bzw. Record löschen, überflüssiges `@using` in `ScheduledRecipes.razor` entfernen | S (3) | Gering; Löschung öffentlicher Typen, daher eigene Freigabe |
| K3 | Demo-Daten-Logik flach in `Services/` | R9, R18 | 5 Quelldateien nach `Services/DemoData/`, `DemoDataSeederTests_Errors.cs` und `DemoDataSeederTests_Sequence.cs` nach `Rezepte.Tests/Services/DemoData/`, 4 Verwender anpassen | M (11) | Gering; Browser-Test deckt den Ablauf ab |
| K4 | `Services/IRecipeService.cs` ist bis auf ein `using` leer, das Interface steht in `RecipeService.cs` | R10 | Interface in die vorhandene Datei verschieben, Namespace bleibt | S (2) | Sehr gering |
| K5 | Zwei Ordner für Test-Hilfsklassen | R20 | 3 Dateien aus `TestSupport/` nach `TestHelpers/`, 19 Testdateien anpassen | M (22) | Sehr gering, nur Testcode |
| K6 | Page-Objects und Testklasse in `Rezepte.Tests.Browser/Auth/` | R21, R4 | `LoginPage.cs`, `RegisterPage.cs` nach `Infrastructure/`, `RegisterTests.cs` in die Projektwurzel | S (3) | Sehr gering, nur Testcode |
| K7 | Laufzeitordner `exports/` und `update-backups/` unter `Rezepte.Web/` nicht ignoriert | R29 | Einträge `/Rezepte.Web/exports/` und `/Rezepte.Web/update-backups/` in `.gitignore` | S (1) | Keines; verhindert versehentliches Einchecken von Export- und Sicherungsdaten |
| K8 | `Controllers/UserStatsController.cs` ohne Namespace | R4 | `Rezepte.Web.Controllers` ergänzen, überflüssiges `using` entfernen | S (1) | Sehr gering; Route kommt aus dem Klassennamen, kein anderer Verwender |
| K9 | SecurityTxt-Services flach in `Services/` (4 Dateien) | R9, R18 | `ISecurityTxtRenderer`, `SecurityTxtRenderer`, `ISecurityTxtSettingsService`, `SecurityTxtSettingsService` nach `Services/SecurityTxt/`, `SecurityTxtRendererTests.cs` nach `Rezepte.Tests/Services/SecurityTxt/`, 7 Verwender anpassen | M (12) | Gering; Unit- und Browser-Tests vorhanden |
| K10 | `Services/UpdateBackupService.cs` außerhalb des vorhandenen Ordners `Services/Updates/` | R9, R18 | Datei dorthin, `UpdateBackupServiceTests.cs` nach `Rezepte.Tests/Services/Updates/`, 3 Verwender anpassen | S (5) | Gering; Unit-Tests vorhanden |
| K11 | Export-Services flach in `Services/` (3 Dateien), ihr PDF-Erzeuger und der Dateispeicher in `Services/BackgroundJobs/` | R9, R18 | `ExportService.cs`, `ExportCleanupService.cs`, `ExportCleanupHostedService.cs` nach `Services/Export/`. `PdfGenerator.cs` geht mit, weil `IPdfGenerator` in `ExportService.cs` steht und nur der Export ihn nutzt. `ExportJobFileStore.cs` geht mit, weil die Klasse Exportdateien verwaltet und kein Job ist. 6 Testdateien nach `Rezepte.Tests/Services/Export/`, 12 Verwender anpassen | M (23) | Gering bis mittel; größte Quelldatei des Projekts, gute Unit-Test-Abdeckung des Exports, keine Tests für Exportliste und Download |
| K12 | `Components/Pages/ScheduledRecipes.razor` hat keine Route und wird in `Home.razor` eingebettet | R12 | `.razor` und `.razor.css` nach `Components/Shared/` neben `LatestRecipes` und `RandomFromCookbooks`; 2 Testdateien anpassen (eine enthält den Dateipfad als Text) | S (4) | Gering; Komponententests und Browser-Tests vorhanden |
| K13 | Drei Testdateien nicht im Spiegelordner | R18 | `ApplicationUpdatePreInstallHandlerTests.cs` und `ApplicationUpdateSettingsServiceTests.cs` nach `Rezepte.Tests/Services/Updates/`, `DemoDataSeedingJobHandlerTests.cs` nach `Rezepte.Tests/Services/BackgroundJobs/Handlers/` | S (3) | Sehr gering, nur Testcode |
| K14 | Vier Test-Hilfsklassen außerhalb von `TestHelpers/`: `ApiClientTestFactory`, `StubWorkspaceProvider`, `ThrowingWorkspaceProvider`, `DemoDataSeederMocks` | R20 | Nach `Rezepte.Tests/TestHelpers/` verschieben, 14 Verwender anpassen | M (18) | Sehr gering, nur Testcode |
| K15 | `IBackgroundJobHandler.cs` liegt in `Services/BackgroundJobs/`, alle drei Implementierungen in `Handlers/` | R10 | Datei nach `Services/BackgroundJobs/Handlers/` verschieben, `using` in `BackgroundJobHostedService.cs` ergänzen | S (2) | Sehr gering; Auflösung über den Typ, kein Typname als Text |
| K16 | `Rezepte.Tests/Deployment/LoadingBarWiringTests.cs` prüft Einbindung, Konfiguration und Registrierung der Ladeleiste, nicht Build oder Deployment | R18, R19 | Nach `Rezepte.Tests/Components/Layout/` verschieben | S (1) | Sehr gering, nur Testcode |

Wird K9, K10 oder K11 abgelehnt, kommt die Zeile in die Ausnahmetabelle; die Regel R9 bleibt gleich. Bei K11 nennt die Ausnahme alle fünf Dateien, auch `ExportJobFileStore.cs`. Dasselbe gilt für jede andere abgelehnte ID.

### Vorschlag „als dokumentierte Ausnahme bestehen lassen“

| ID | Abweichung (abschließender Geltungsbereich) | Regel | Begründung | Aufwand bei Konsolidierung |
|---|---|---|---|---|
| A1 | 31 Records in 8 Controllern: `AdminExportCleanupController`, `AdminUsersController`, `AuthController`, `CalendarController`, `CookbooksController`, `ImportTestController`, `RecipesController`, `SessionController` | R5 | Verschachtelte API-Typen; gleichnamige Typen in Komponenten erschweren das Herauslösen. Eigenes Refactoring sinnvoller | L |
| A2 | 19 `Export*Dto` in `ExportService.cs` | R5 | Bilden das Export-/Restore-Format ab und gehören fachlich zum Service | M |
| A3 | 12 Interfaces in Dateien mit anderem Namen: `ICookbookService`, `IExportService`, `IPdfGenerator`, `IExportCleanupService`, `IRemoteContentFetcher`, `IShoppingListService`, `ITokenService`, `IUserService`, `IUpdateBackupService`, `IApplicationUpdateSettingsService`, `IJwtSigningKeyProvider`, `IUserSessionValidator` | R10 | Anders als bei K4 gibt es keine irreführende leere Datei; Nutzen gering | M |
| A4 | `ImportParserBase.cs` und `ParsedIngredient.cs` doppelt in `Services/Import/` und `Rezepte.Import.PluginSdk/` | R2 | Zusammenführung braucht eine neue Projektreferenz vom Host zum SDK und ändert die Basisklassenkette der KI-Plugins; das ist mehr als eine Strukturänderung. Folge-Issue empfohlen | M |
| A6 | `Services/ApiClient.cs` mit Namespace `Rezepte.Web` | R4 | In 35 Dateien referenziert (einschließlich der Definition) | L |
| A7 | `Extensions/TraceContextEnricher.cs`, `Extensions/LogRedaction.cs` (`LogRedaction`, `SensitiveDataRedactionEnricher`), Dateiname `Extensions/StringExt.cs` | R14, R15 | Funktionierende Logging-Bausteine mit gespiegelten Tests; geringer Nutzen | S |
| A9 | 15 Tests direkt in `Rezepte.Tests/Components/` und 26 Testdateien zur Plugin-Infrastruktur (`Plugin*`, `GitHubReleaseClientTests`) in `Rezepte.Tests/Services/Import/` statt gespiegelter Unterordner | R18 | Reine Verschiebung vieler Testdateien ohne fachlichen Nutzen; neue Tests folgen R18 | L |
| A10 | `Rezepte.Tests/ContractExport/` | R19 | Pfad ist in der Hilfe zu Import-Plugins als Arbeitsanweisung dokumentiert | S |
| A11 | `Rezepte.Updater.TestHost/` | R22 | Umbenennung beträfe Projekt, Solution und `Docs/dependencies.md`; der Name ist auch so verständlich | S |
| A12 | 11 Aufgabenlisten `Docs/features/task-issue-*-tasks.md` | R28 | Historische Nachweise abgeschlossener Aufgaben | M |
| A14 | Entity `BackgroundJob` (mit `BackgroundJobStatus`) in `Services/BackgroundJobs/BackgroundJob.cs` | R7 | Der volle Typname steht im Modell-Snapshot und in 6 Migrations-Designern. Ein Umzug berührt damit das EF-Modell und ist mehr als eine Strukturänderung | M |
| A15 | `IRecipeService.cs`, `RecipeService.cs`, `IRecipeShareService.cs`, `RecipeShareService.cs` flach in `Services/` | R9 | `IRecipeService` und `RecipeCreateIngredient` stehen in Konstruktoren und in der Basisklasse der KI-Plugins. Ein neuer Namespace bräche bereits gebaute externe Plugins | L |
| A16 | `Services/TokenService.cs` | R15 | Baustein der Anmeldung, aber in 20 Dateien referenziert (12 davon Tests); geringer Nutzen | M |
| A17 | Fest eingetragene Anwendertexte in `Rezepte.Web`, Stand Commit `890af6b`: rund 30 Razor-Dateien (z. B. `ApplicationUpdates.razor`, `CalendarEventDialog.razor`, `RecipeEdit.razor`), `UserAdminViewModel` und `UserProfileViewModel` sowie Meldungen in Controllern, Services und Sicherheitsbausteinen (z. B. `CookbooksController`, `ApplicationUpdateText`, `Security/RemoteUrlGuard.cs`). Texte, die nach diesem Stand hinzukommen, sind nicht ausgenommen | R16 | Nachträgliche Lokalisierung ändert viele Komponenten und Meldungen und ist keine Strukturänderung. Folge-Issue empfohlen | L |

### Geprüft, keine Abweichung

- **Typen, die Services, Controller und Komponenten gemeinsam nutzen** (`SharedRecipeView`, `RecipeCreateStep`, `PluginSourceSaveRequest`, `ApplicationUpdateSettingsItem`, `ShoppingListRecipeIngredientGroup`, `RemoteContentResult` u. a.): Kein HTTP-Körper, daher R11.
- **`AntiForgeryHandler`, `ApiAuthHandler`, `CircuitAuthHandler`, `ApiClient`:** API-Zugriff der Oberfläche, Ablageort nach R9 richtig. `GoogleCredentialsProvider` und `CurrentUserAccessor` folgen nach R15 ebenfalls R9.
- **`UserAdminViewModel.UserRow`:** Abbild eines HTTP-Körpers, das dieses ViewModel in der eigenen Datei deklariert (Ausnahme in R5, R6). `ProfileModel`, `PasswordModel` und `NewUserModel` sind Eingabemodelle.
- **`RecipeSelectDialog.RecipeListItem` in `Components/Shared/RecipeSelectDialog.razor`:** Abbild einer API-Antwort, das der Dialog in der eigenen Datei deklariert. `CookbookPage.razor` bettet den Dialog ein und erhält den Typ über den Rückruf `OnConfirm`. Ablageort nach R5 richtig (Ausnahme für Abbilder in der eigenen Datei, auch bei Mitverwendung durch die einbettende Komponente).
- **Entities `Cookbook` und `CalendarEvent` als Antwort von `CookbooksController` und `CalendarController`:** Ablageort nach R7 richtig (Ausnahme in R5).
- **`ExportJobPayload`, von `JobsController` aus dem Request-Körper gelesen:** Job-Payload, Ablageort nach R9 und R11 richtig (Ausnahme in R5).
- **Vier private `Export*Dto` in `BackupImportPlugin.cs`:** gehören nur zu diesem Plugin (R3); das Plugin verweist nicht auf `Rezepte.Web`.
- **Von den KI-Plugins genutzte Host-Typen:** `IRecipeService`, `ISettingsService`, `IAiUsageService`, `IGoogleCredentialsProvider` (R9, R10), `IGeminiClient`, `AIRecipe`, `BaseAIImportHandler`, `GeminiUsabilityChecks` (R9, R11), `AIOptions` (R13), `AiRequestLogType` (R7). Kein öffentlicher Vertrag nach R2. Das Backup-Plugin und beide Test-Plugins nutzen keine Host-Typen.
- **`HealthCheckExtensions`, `TelemetryExtensions`, `LoggingExtensions`, `JobQueueServiceCollectionExtensions`, `WebApplicationExtensions`:** setzen am Host, am DI-Container oder an der Pipeline an, Ort und Name nach R14 richtig. Der interne Container in `DataProtectionKeyRing.CreateLegacyProvider` ist keine Registrierung der Anwendung.
- **15 `*.razor.css` neben ihren Komponenten:** in R12 so vorgesehen.
- **`Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`:** durchsucht Quelltexte und Skripte mehrerer Projekte (R19). `Docs/testing.md` nennt diesen Pfad.
- **`Rezepte.Tests/Services/CalendarDateTimeWireFormatTests.cs`:** sichert das Datumsformat zwischen `CalendarService` und mehreren Komponenten (R18, Vertrag beim Service).
- **`Rezepte.Tests/Services/BackgroundJobs/ExportJobPayloadTests.cs`:** enthält auch einen Test zu `ExportJobFileStore`, ist aber nach `ExportJobPayload` benannt (R18) und bleibt nach K11 dort.
- **`Use…`-Erweiterungen in `Middleware/RedirectToRegisterMiddleware.cs` und `RequestLoggingMiddleware.cs`:** in R14 so vorgesehen.
- **`Dtos/SecurityTxtSettings.cs` (früher A5):** wird über die Settings-API übertragen, Ablageort nach R5 richtig. Fehlender Namenszusatz und Namensgleichheit mit der Razor-Komponente sind kein Strukturverstoß.
- **`Controllers/ImportTestController.cs` (früher A8):** Ablageort nach R8 richtig, nur der Name wirkt wie Testcode. Die Route `api/import` ist produktiv erreichbar; Umbenennen oder Entfernen wäre eine fachliche Entscheidung.
- **5 Branch-Ordner abgeschlossener Aufgaben in `Docs/features/task/` (Issues 139, 177 Schritt 1 und 2, 189, 212; früher A13)** und `Docs/features/task/2ff15e0f…-tasks.md`: liegen am Ort nach R28. Löschen wäre eine eigene Entscheidung.
- **`lib/nuget/`, `Rezepte.Web/wwwroot/lib/`, `contract-baselines/` (Befund P9):** drei verschiedene Zwecke mit je einem Ort, nämlich lokales NuGet-Paket und Vertragsbaselines (R25) sowie Browser-Bibliotheken (R17).
- **Zweite `package.json` in `scripts/screenshots/` (Befund P18):** eigenes Werkzeug mit eigenen Paketen, unabhängig vom Release-Werkzeug im Root (R23, R25).
- **`THIRD-PARTY-NOTICES.md` neben `Docs/dependencies.md` (Befund P18):** Die erste Datei enthält die Lizenzhinweise der ausgelieferten Browser-Bibliotheken und verweist für NuGet auf die zweite (R26).
- **`site/` neben `Docs/` und die Node-Dateien im Root (Befund P18):** Projektseite (R26) und Release-Konfiguration (R25).
- Screenshots in `Docs/`, `site/` und `scripts/screenshots/`: Dokumentation, Website und Erzeugungswerkzeug (R23, R26).
- `changes.log` und `Docs/RELEASE_NOTES.md`: unterschiedliche Zielgruppen (R27).
- `Docs/features/` und `Docs/projects/`: Artefakte zweier verschiedener Arbeitsabläufe (R28).
- **`PluginPackageInstallOptions` in `Services/Import/Plugins/`:** Parameter eines einzelnen Installationsaufrufs (`ReleaseTag`, `SourceKey`), nicht aus der Anwendungskonfiguration. Ablageort nach R11 richtig (R13 nimmt Aufrufparameter aus).
- **`ExportCleanupSettings` in `Services/ExportCleanupService.cs`:** wird aus der Tabelle `AppSettings` gelesen und dort gespeichert, nicht aus der Anwendungskonfiguration. Ablageort nach R11 richtig; der Typ zieht mit K11 um.
- **`OtlpSettings` in `Extensions/TelemetryExtensions.cs`:** interner Hilfstyp, den nur diese Startkonfiguration (und ihr Test) nutzt. Er ist an keinen Konfigurationsabschnitt gebunden und bleibt nach R13 in der Datei.
- **`RestoreValidationOptions` in `Configuration/`:** wird heute an keinen Abschnitt gebunden, sondern liefert `ExportService` feste Grenzwerte. Ablageort nach R13 richtig.
- `LoadingBarOptions` und `LoadingBarSettings`: gebundene Rohwerte und daraus normalisierte Werte; `QuestPdfConfiguration`: setzt nur statische Einstellungen der Bibliothek (R13).
- **Entwicklerdokumentation in `Docs/help/`** (fünf Dateien in `git-hooks/`, `github-actions.md`, `os-interface-tests.md`, `updater-requirements.md`): R26 sieht `Docs/help/` auch für Entwicklerdokumentation vor. `Docs/testing.md` steht in der Liste der Dokumente direkt in `Docs/`.
- **`Rezepte.Tests/Telemetry/TelemetryTests.cs`:** nach dem Thema benannt. Fünf Testmethoden prüfen `TelemetryExtensions` aus `Extensions/`, drei `TelemetryRedactionProcessor` aus `Telemetry/`. Der gleichnamige Quellordner `Telemetry/` geht vor (R18).
- **`Rezepte.Tests/Health/HealthEndpointTests.cs`, `Security/ApiMutationCsrfGuardTests.cs` und `Controllers/CookieApiCsrfProtectionTests.cs`:** nach einem Thema benannt. Der erste liegt im gleichnamigen Ordner, der zweite ist ein Wächtertest zum Zugriffsschutz, der dritte prüft das Verhalten der API-Endpunkte (R18).
- **Acht weitere nach einem Thema benannte Testdateien** ohne gleichnamigen Quellordner; es zählt der Ordner, dessen Verhalten sie prüfen (R18):
  - In `Rezepte.Tests/Controllers/`: `SessionInvalidationTests` (alle sechs Testmethoden laufen über Endpunkte von `SessionController` und `SessionTokenController`; keine ruft Bausteine aus `Security/` direkt auf), `ShareEndpointAuthenticationTests` (vier von sechs Testmethoden rufen API-Endpunkte auf, zwei die Freigabeseite), `CookbooksImportSessionFileTests` (Endpunkte zum Datei-Upload) und `SettingsCredentialAvailabilityTests` (`SettingsController`).
  - In `Rezepte.Tests/Extensions/`: `FileSinkMigrationSmokeTests` (Verhalten des Datei-Logs in einer nachgebildeten Konfiguration) und `TraceContextLoggingTests` (`LoggingExtensions`); das Datei-Log richtet `Extensions/LoggingExtensions.cs` ein.
  - In `Rezepte.Tests/Services/Import/`: `AIImportHandlerActivationTests` (KI-Plugins und `BaseAIImportHandler`) und `ProductiveImportPluginParserTests` (Backup-Plugin). Tests zu den Projekten `Rezepte.Import.*` gehören nach R18 dorthin.
- **Schutzfunktionen außerhalb von `Security/`:** `RemoteContentHttpClient` wendet `RemoteUrlGuard` beim Abruf an (R9, `Services/Http/`). `DataProtectionSystemSecretStore` und `PluginSecretKeyRingMigration` verwalten Geheimnisse der Plugins, `RecipeShareService` erzeugt nur die Tokens seiner Freigabelinks; beides sind Geheimnisse eines einzelnen Themas (R15 verweist auf R9). Die Registrierung der Rate Limits in `ServiceCollectionExtensions` und die bekannten Proxys in `Program.cs` sind Startkonfiguration (R14).
- **Texte in `Rezepte.Web/wwwroot/` (ohne `lib/`):** „Es ist ein Fehler aufgetreten.“ in `app.css:64` und „Login failed“ in `js/auth.js:12` und `:14` erscheinen nach der Textsuche heute nicht in der Oberfläche: Es gibt keine `ErrorBoundary` und keinen Aufruf von `window.auth`. Der App-Name in `manifest.json` ist ein Eigenname. Kein Fall von R16.
- **`PasswordVerificationResult`, `RemoteContentFailure`, `ImportSessionStartError`:** Ergebnis-Enums von Bausteinen und Services, von keiner Entity verwendet (R11, R15), daher kein Fall von R7.
- C#-Hilfstypen in `Components/Shared/`, `LoadingBar.razor` in `Components/Layout/` und die vier Dateien direkt in `Components/` (R12). Demo-Payload und -Handler in `Services/BackgroundJobs/` (R9).
- Testbasisklassen `PluginDirectoryRegistryTestsBase`, `PluginSettingsServiceTestsBase`, `PluginUpdateServiceTestsBase` und `FlakyConventionTests` in `TestHelpers/` (R20).
- Wächtertests, die Quell- oder Konfigurationsdateien lesen (`CalendarOccurrenceLocalTimeGuardTests`, `JwtSecretHygieneTests`, `LoggingSecurityTests`): liegen bei ihrem Thema (R18).
- `Services/Plugins/` und `Services/Settings/` existieren nicht; frühere Meldung war falsch.

## Regelabgleich des Bestands

Der Abgleich prüft **jede** Regel gegen den **gesamten** getrackten Bestand, nicht nur die bekannten Fälle. Er wird dreimal von Hand ausgeführt:

1. In der Planung am Commit `890af6b`; Ergebnis in der Tabelle.
2. Unmittelbar vor der Vorlage (Schritt 1), auf dem dann aktuellen Stand.
3. In der Gesamtprüfung (Schritt 20), gegen den freigegebenen Regeltext. Diese Prüfung macht ein anderer Agent als Schritt 1.

Einmalige Hilfsskripte zum Erstellen der Listen sind erlaubt. Sie werden nicht eingecheckt und nicht in Hooks, CI oder Tests eingebunden (Scope-Ausschluss 2).

### Verfahren

1. **Vollständige Zuordnung:** Jede Datei aus `git ls-files` bekommt genau eine Regel. Dateien ohne Regel und Dateien, für die zwei Regeln verschiedene Orte nennen, sind Befunde. Am Commit `890af6b` haben alle 841 Dateien eine Regel.
2. **Vom Inhalt zum Ort:** Typen und Dateien nach dem suchen, was sie tun (z. B. „wird als HTTP-Körper übertragen“), nicht nach Name oder Ordner. Danach den Ort prüfen. Gesucht wird in allen Projekten.
3. **Vom Ort zum Inhalt:** Jeden in einer Regel genannten Ordner vollständig durchgehen. Gehört jede Datei darin dorthin?
4. **Probe mit bekannten Fällen:** Die Prüfwege müssen alle bekannten Fälle wiederfinden: jede K- und A-ID und jeden Eintrag unter „Geprüft, keine Abweichung“. Fehlt einer, ist der Prüfweg zu eng und wird vor dem Weiterarbeiten erweitert. In Schritt 20 gilt das für den Ausgangsstand `890af6b`, der dafür noch einmal durchsucht wird.
5. **Ergebnis festhalten:** `structure-check.md` im Feature-Verzeichnis enthält je Regel Suchweg, Trefferzahl, jeden Treffer mit Zuordnung und die Grenzen der Suche. „Keine Abweichung“ ohne Suchweg und Trefferzahl zählt nicht als geprüft.
6. **Ganzer Regeltext:** Die Prüfwege in der Tabelle sind das Mindestmaß. Vor dem Abhaken einer Regel wird ihr Text Satz für Satz durchgegangen; jede genannte Artefaktart und jeder genannte Ort braucht einen Suchweg in `structure-check.md`.

**Bestehensregel:** Jeder Treffer muss einer Konsolidierung (vor der Freigabe vorgeschlagen, in Schritt 20 umgesetzt), einer Zeile in „Dokumentierte Ausnahmen“ oder einem begründeten Eintrag unter „Geprüft, keine Abweichung“ zugeordnet sein. Ein Treffer ohne Zuordnung ist ein Befund. Vor der Vorlage wird er in Teil 2 ergänzt; in der Gesamtprüfung wird er dem Repository-Inhaber vorgelegt und blockiert bis dahin den Abschluss. Umgekehrt wird jede Ausnahmezeile auf existierende Pfade geprüft.

### Prüfwege und Ergebnis

| Regel | Prüfweg (Grundlage `git ls-files`) | Ergebnis am Commit `890af6b` |
|---|---|---|
| R1 | Projektordner gegen `Rezepte.sln`; Dateien in der Wurzel und in `Properties/` von `Rezepte.Web/` | 11 von 11 Projekten eingetragen; keine Abweichung |
| R2 | Gleichnamige Dateien in Host, `Abstractions` und `PluginSdk`. Dazu jeder Typ aus `Rezepte.Web`, den ein Plugin-Projekt verwendet: Braucht ihn auch ein Plugin ohne Verweis auf `Rezepte.Web`? Gegenrichtung: jeder Typ in `Abstractions` und `PluginSdk` | A4; die Host-Typen der KI-Plugins stehen unter „Geprüft“ |
| R3 | Projekte mit `IImportPlugin`-Implementierung; alle Typen in `Rezepte.Import.Plugins.*` | Keine Abweichung |
| R4 | Erster Namespace jeder `*.cs` gegen Ordnerpfad; `@namespace` in `*.razor`. BOM am Dateianfang berücksichtigen, sonst entstehen Falschtreffer | K6, K8, A6 |
| R5 | Übertragungsstellen aller Projekte: Rückgaben der Controller (`Ok`, `Accepted`, `Created…`, `StatusCode`, `ActionResult<T>`), `[FromBody]`, `[FromForm]`, `Request.ReadFromJsonAsync`, `JsonElement`-Körper bis zum Zieltyp verfolgen; auf der Client-Seite `Get…`/`Post…`/`Put…`/`ReadFromJsonAsync` und `ApiClient.GetAsync<T>`. Exportformat: alle Aufrufe von `JsonSerializer`, auch in den Plugins. Je Typ den Ablageort feststellen. Gegenrichtung: alle Typen in `Dtos/`, `Dto/`, `Contracts/`, `Models/` | K1, K2, A1, A2; `UserRow`, `RecipeSelectDialog.RecipeListItem`, `Cookbook`, `CalendarEvent`, `ExportJobPayload` und die `Export*Dto` des Backup-Plugins stehen unter „Geprüft“ |
| R6 | Klassen in `ViewModels/` einschließlich verschachtelter Typen, Suche nach `ViewModel` außerhalb | Keine Abweichung |
| R7 | Jeder `DbSet<T>` gegen den Ablageort von `T`; jeder Typ in `Entities/` gegen die `DbSet`-Liste; Ablage von DbContext und Migrationen. **Enums:** jede `enum`-Deklaration in `Rezepte.Web` (`*.cs` und `*.razor`) auflisten und prüfen, ob eine Entity sie als Eigenschaft verwendet oder `RezepteDbContext` sie nennt; wenn ja, gehört sie nach `Entities/` | A14 (20 `DbSet`, 19 davon in `Entities/`; dazu `BackgroundJobStatus`). 7 Enums in `*.cs`: 3 in `Entities/`, 1 in A14, 3 von keiner Entity verwendet („Geprüft“). 3 private Enums in Razor-Komponenten folgen R12 |
| R8 | Ableitungen von `ControllerBase` / `ApiControllerBase` | Keine Abweichung |
| R9 | Dateien direkt in `Services/` nach Namensstamm gruppieren; Dateien zu Themen mit vorhandenem **oder in Teil 2 vorgesehenem** Ordner. In jedem Themenordner prüfen, ob die Datei nach Aufgabe und Verwendern zu einem anderen Thema gehört | K3, K9, K10, K11 (mit `ExportJobFileStore`), A15 |
| R10 | Jede `interface I…`-Deklaration gegen ihren Dateinamen **und** gegen die Ordner aller Implementierungen außerhalb der Tests | Name: K4, A3. Ordner: K15; drei Vertrags-Interfaces mit Implementierung in anderen Projekten folgen R2 |
| R11 | Verwender aller Service-Typen; Prüfung, ob ein Controller sie als Körper ausgibt | Keine Abweichung |
| R12 | `@page` je Komponente in `Pages/` und außerhalb; Verwender der Komponenten in `Shared/`, `Layout/`, `Settings/`; jede `*.razor.css` und `*.cs` in `Components/` gegen ihre Komponente | K12; alle 15 `*.razor.css` liegen neben ihrer Komponente |
| R13 | Alle Bindungen (`Configure<T>`, `GetSection(…).Get<T>`, `Bind`, `AddOptions`) bis zum Ablageort von `T` verfolgen; alle Zugriffe auf `IConfiguration`; `*Options`-/`*Settings`-Klassen außerhalb von `Configuration/`. Gegenrichtung: jede Datei in `Configuration/`: gebunden, daraus normalisiert, fester Grenzwert oder statische Bibliothekseinstellung? Dazu alle Stellen, die statische Einstellungen von Bibliotheken setzen | Keine Abweichung. Unter „Geprüft“ stehen `PluginPackageInstallOptions`, `ExportCleanupSettings`, `OtlpSettings` und `RestoreValidationOptions`, dazu `SecurityTxtSettings` (R5) |
| R14 | Alle Dateien mit Erweiterungsmethoden (`this`-Parameter); alle DI-Registrierungen (`Add…`, `Configure<…>`) und Startkonfigurationen unabhängig vom Dateinamen; alle Dateien in `Extensions/` | A7; die fünf Themen-Klassen passen zur Regel |
| R15 | Enricher, Prozessoren, Middleware, Health Checks. Bausteine des Zugriffsschutzes in ganz `Rezepte.Web` nach ihrer Funktion suchen: Anmeldung und Sitzung (`ClaimsPrincipal`, `SignInAsync`, `JwtSecurityToken`), Passwörter (`Pbkdf2`, `PasswordHash`), Schlüssel und Tokens (`RandomNumberGenerator`, `IDataProtect…`, `HMAC`, `SHA256`), Rate Limits (`AddRateLimiter`, `RateLimit…`), Adressprüfung (`IPAddress`, `Dns.`, `RemoteUrlGuard`). Je Treffer unterscheiden: eigener Baustein oder nur Nutzung. Gegenrichtung: alle Dateien in `Security/`, `Middleware/`, `Health/`, `Telemetry/` | A7, A16. Passwörter und Rate Limits: Bausteine nur in `Security/`. Weitere Treffer sind Nutzung oder stehen unter „Geprüft“ (Schutzfunktionen außerhalb von `Security/`) |
| R16 | Alle `*.resx`. Fest eingetragene Texte in allen Razor-Dateien: Textknoten auch mit Einzelwörtern und über mehrere Zeilen, Attribute (`title`, `placeholder`, `alt`, `aria-label`, Komponentenparameter), Zeichenketten in `@code`. Dazu Meldungen in **allen** C#-Dateien von `Rezepte.Web`, nicht nur in `ViewModels/`, `Controllers/` und `Services/`, sondern auch in `Security/`, `Middleware/`, `Extensions/`, `Health/` und der Projektwurzel. Ebenso `wwwroot/` (ohne `lib/`): `content:` in CSS, Zeichenketten in JavaScript und `manifest.json`; je Treffer prüfen, ob der Text in der Oberfläche erscheint. Vom Ausgang her prüfen: Jede Meldung in einer Controller-Antwort und jeder in der Oberfläche angezeigte Fehlertext wird bis zu der Zeichenkette zurückverfolgt, aus der er stammt. Exception- und Logtexte zählen nur, wenn sie so in die Oberfläche gelangen. Der Hook `razor-l10n-check.py` genügt nicht. In Schritt 20 zählen die seit `890af6b` hinzugekommenen Texte | A17. Außerhalb von `ViewModels/`, `Controllers/` und `Services/` fand die Suche nur in `Security/RemoteUrlGuard.cs` sichtbare Meldungen: sechs Rückgabestellen, die `CookbooksController` (Zeilen 592 und 623) als `message` weitergibt und `CreateRecipeDialog.razor` anzeigt. Die Texte in `wwwroot/` erscheinen nicht in der Oberfläche („Geprüft“) |
| R17 | Alle `*.css`, `*.js`, `*.html`, Bilder, Schriften und Archive im ganzen Repository, nicht nur in `wwwroot/`, `Assets/` und `DemoData/` | Keine Abweichung; `*.razor.css` folgt R12 |
| R18 | Jede Testklasse gegen den Ordner ihrer Quelle; bei Tests ohne namensgleiche Quelle zusätzlich Beschreibung, `using`-Zeilen und die in jeder Testmethode aufgerufenen Typen lesen und den gleichnamigen Quellordner suchen | K3, K9, K10, K11, K13, K16, A9; nach einem Thema benannte Tests stehen unter „Geprüft“ |
| R19 | Tests mit Zugriff auf Repository-Dateien. Gegenrichtung: jede Testmethode in `Deployment/`, `Scripts/` und `ContractExport/`: Prüft sie Skript, Build, Deployment, Assets, Dokumentation oder projektübergreifende Quelltexte? | K16, A10 |
| R20 | Dateien in `Rezepte.Tests/` ohne Testmethode außerhalb von `TestHelpers/`; Testklassen innerhalb davon | K5, K14 |
| R21 | Browser-Projekt: Dateien mit und ohne Testmethode je Ordner | K6 |
| R22 | Projekte, die nur Tests dienen | A11 |
| R23 | Alle `*.ps1`, `*.mjs`, `*.js`, `*.py`, `*.sh`, `*.cmd` außerhalb von `wwwroot/` und `site/` | Keine Abweichung |
| R24 | Alle Dateien in `.github/` | Keine Abweichung |
| R25 | Root-Dateien, `lib/`, `contract-baselines/`, alle `*.dll` und `*.nupkg` | Keine Abweichung |
| R26 | Alle `*.md`, Bilder und `*.html` außerhalb von `Docs/`; Ordner in `Docs/`. **Inhalt:** jede Datei direkt in `Docs/` gegen die Liste der Regel, in beide Richtungen; Überschrift und Einleitung jeder Datei in `Docs/help/`: Ist es Dokumentation (und kein Arbeitsartefakt nach R28)? Hat jeder Unterordner eine `index.md`? `Docs/images/` nur Diagramme, `Docs/screenshots/` nur Screenshots | Keine Abweichung: 15 von 15 Dateien direkt in `Docs/` stehen in der Liste, alle 29 Dateien in `Docs/help/` sind Dokumentation, davon 8 für Entwickler („Geprüft“). GitHub-Vorlagen und `copilot-instructions.md` folgen R24 |
| R27 | Änderungsprotokolle im Root und in `Docs/` | Keine Abweichung |
| R28 | Einträge in `Docs/features/` und `Docs/projects/` | A12 |
| R29 | Vom Code relativ zum Content Root angelegte Ordner, je mit `git check-ignore` | K7 |

**Grenzen der Planungsprüfung:** Die Zählung zu R16 hängt vom Suchmuster ab: Die dritte Planprüfung fand 31 Razor-Dateien, davon eine nur mit Texten in `@code`; engere Suchmuster fanden weniger. In A17 steht deshalb „rund 30“; die Ausnahme ist über den Commit-Stand begrenzt, nicht über eine Dateiliste.

## Programmabläufe

### Phase A: Vorschlag und Freigabe

1. Regelabgleich R1–R29 nach dem Verfahren wiederholen, Ergebnis in `structure-check.md` festhalten, Treffer ohne Zuordnung in Teil 2 ergänzen und beide Dateien committen.
2. Analysebericht aus der Bestandsaufnahme zusammenfassen, ergänzt um die Planungsbefunde (`.gitignore`-Eintrag, DTOs in Controllern und `ExportService`, Interfaces in fremden Dateien, abweichende Namespaces, flache Themen in `Services/`, Entity `BackgroundJob`, `IBackgroundJobHandler`, `ExportJobFileStore`, fest eingetragene Anwendertexte, nicht ignorierter Ordner `update-backups/`).
3. Vor dem Vorlegen prüfen, dass der Text mit Teil 1 und Teil 2 dieses Plans übereinstimmt und alle IDs enthält: K1–K16, A1–A4, A6, A7, A9–A12 und A14–A17.
4. Der Orchestrator legt den Bericht dem Repository-Inhaber in der Sitzung als Text vor.
5. Der Orchestrator legt Regelabschnitt und Abweichungsliste einschließlich „Geprüft, keine Abweichung“ vollständig in der Sitzung vor, mit der Bitte um Entscheidung je ID. Eine Zusammenfassung oder ein bloßer Dateiverweis genügt nicht.
6. **Anhalten.** In Issue #288 wird nichts veröffentlicht.

Vorlage und Rückfrage übernimmt der Orchestrator, weil Unteragenten keinen direkten Kontakt zum Repository-Inhaber haben.

### GATE: Freigabe durch den Repository-Inhaber

> **Harte Sperre.** Vor der vollständigen Freigabe entstehen weder `AGENTS.md` noch Verschiebungen, Löschungen, `.gitignore`-Änderungen oder Anpassungen an Strukturdokumenten.

- Freigegeben werden müssen **beide** Teile: der Regelabschnitt und die Entscheidung zu jeder der 30 IDs.
- Als Freigabe zählt nur eine ausdrückliche Antwort des Repository-Inhabers an den Orchestrator in der Sitzung, die nach der Vorlage erfolgt. Plan-Prüfung, Schweigen, eine allgemeine Fortsetzungsanweisung, Aussagen eines Agenten oder die Bestätigung der Scope-Ausschlüsse vom 2026-12-28 zählen nicht.
- Änderungswünsche werden eingearbeitet und in der Sitzung erneut vorgelegt. Jeder Stand wird nach „Freigabenachweis“ committet. Eine pauschale Zustimmung („alles wie vorgeschlagen“) gilt für alle IDs.
- Während des Wartens ist der Zustand „Vorschlag in der Sitzung vorgelegt, Umsetzung gesperrt“. Fortgesetzt wird durch die Antwort des Repository-Inhabers in der Sitzung.

### Freigabenachweis

**Inhalt von `approval.md`** (im Feature-Verzeichnis): im Kopf die drei Statusfelder aus der folgenden Tabelle; darunter je Stand Datum, Quelle „Arbeitssitzung“ und Wortlaut der Antwort; danach der genaue geltende Regeltext und die Entscheidung je ID. Frühere Antworten werden nicht überschrieben, ein neuer Stand kommt hinzu.

| Statusfeld im Kopf | Wert |
|---|---|
| Gesamtstatus | `vollständig` oder `teilweise` |
| Stand | laufende Nummer |
| Vor dem Löschen des Feature-Verzeichnisses | `F3 und F4 ausführen – offen bis zum Löschen` |

Das dritte Feld steht ab dem ersten Stand in der Datei und wird **nie** auf erledigt gesetzt. F3 und F4 sind kurze Vergleiche und werden bei jedem Anlass neu ausgeführt. So ändert sich `approval.md` nur bei einer neuen Entscheidung, und die Commit-ID im Abschnitt „Freigabe“ bleibt gültig.

**Jeder Stand wird sofort committet.** Das gilt für die erste Entscheidung, jede Nachbesserung am Gate und jeden Nachtrag in Phase B:

1. `approval.md` ändern und allein committen (`docs: record approval state <n> for project structure conventions`). Bei einem Änderungswunsch gehört der angepasste `plan.md` mit in diesen Commit.
2. Direkt danach den Abschnitt „Freigabe“ der Aufgabenliste mit Entscheidungstabelle, Nummer des Stands und Commit-ID aus Punkt 1 aktualisieren und committen (`docs: reference approval state <n>`). Die IDs früherer Stände bleiben stehen.
3. Erst danach darf eine Änderung folgen, die sich auf diesen Stand stützt.

Während der Sperre sind diese Commits erlaubt, weil sie nur Feature-Verzeichnis und Aufgabenliste betreffen.

**Letzter Stand ist committet, wenn alle drei Punkte zutreffen:**

- `git status --porcelain -- <Pfad zu approval.md>` gibt nichts aus.
- `git log -1 --format=%H -- <Pfad zu approval.md>` nennt die letzte Commit-ID im Abschnitt „Freigabe“.
- `git show <ID>:<Pfad zu approval.md>` zeigt dieselbe Stand-Nummer und den Status `vollständig`.

Pfade immer mit `Docs/` schreiben; `docs/` liefert in Git keine oder falsche Treffer.

**Teilentscheidungen:**

- `approval.md` entsteht mit der ersten Entscheidung. Nicht entschiedene IDs und ein nicht freigegebener Regeltext stehen darin ausdrücklich als `offen – gesperrt`; der Gesamtstatus ist dann `teilweise`.
- Phase B beginnt nur bei Status `vollständig`. Einzelne freigegebene IDs werden nicht vorgezogen, weil der Regel-Commit die vollständige Ausnahmeliste braucht.
- Offene Punkte werden in derselben Sitzung nachgefragt.

**Wiedereinstieg nach Sitzungsende:** Der Orchestrator liest bei jedem Lifecycle-Aufruf und jeder Fortsetzung zuerst den Kopf von `approval.md`, noch vor der Arbeit am ermittelten Einstiegspunkt. `todo.md` ist dafür keine Quelle, weil der Lifecycle die Datei bei jedem Aufruf neu schreibt. Auf `approval.md` weist der Abschnitt „Wiedereinstieg“ am Anfang dieses Plans hin; den Plan öffnet der Lifecycle beim Ermitteln des Einstiegspunkts. Startet der Orchestrator für die Fortsetzung einen Unteragenten, gibt er ihm denselben Hinweis mit.

| Zustand | Nächster Schritt |
|---|---|
| `approval.md` fehlt | Vorschlag vollständig neu vorlegen |
| `approval.md` hat nicht committete Änderungen | Zuerst mit dem Wortlaut der letzten Antwort abgleichen und committen; ist der Wortlaut nicht belegt, nachfragen |
| Status `teilweise` | Nur die offenen Punkte vorlegen; getroffene Entscheidungen bleiben gültig |
| Status `vollständig` | Mit dem ersten nicht erledigten Schritt der Phase B fortfahren. Ist die Umsetzung fertig, F3 ausführen und vor dem Löschen F4 |
| Feature-Verzeichnis ist gelöscht, Aufgabenliste vorhanden | Abschnitt „Abschlussprüfung“ der Aufgabenliste lesen, F5 ausführen und den Pull Request abschließen |

**Dauerhafter Verbleib:** Der Lifecycle löscht das Feature-Verzeichnis am Ende. Deshalb wird die Freigabe an drei Stellen gesichert:

1. In den Commits von `approval.md`: Der volle Wortlaut bleibt in der Git-Historie.
2. Im Abschnitt „Freigabe“ der Aufgabenliste `Docs/features/<branch>-tasks.md`. Er enthält die Entscheidung je ID selbst und hängt damit nicht von der Art des Merges ab. Die Aufgabenliste bleibt nach dem Aufräumen erhalten; sie wird nicht mitgelöscht, wie es bei Issue #287 geschah.
3. In der Beschreibung des Pull Requests als dieselbe Entscheidungstabelle.

**Prüfpunkte:** `/review-plan` schreibt die Aufgabenliste nach der Umsetzung vollständig neu, und zwar nach Schritt 20. Eine einzelne Prüfung in Schritt 20 genügt deshalb nicht. Geschützt sind immer **beide** Abschnitte: „Freigabe“ und „Abschlussprüfung durch den Orchestrator“. Der zweite ist nach dem Löschen des Feature-Verzeichnisses die einzige Erinnerung an F5 und an die Tabelle im Pull Request. Vergleichsstand ist jeweils die Aufgabenliste im letzten Commit nach Punkt 2.

| # | Zeitpunkt | Prüfung | Bei Fehler |
|---|---|---|---|
| F1 | Unmittelbar vor Schritt 5 | Letzter Stand ist committet | Schritt 5 beginnt nicht |
| F2 | Schritt 20 | Letzter Stand ist committet, auch nach Nachträgen aus Phase B | Nachholen, danach Schritt 20 fortsetzen |
| F3 | Nach **jedem** Lauf von `/review-plan` | Die Abschnitte „Freigabe“ und „Abschlussprüfung“ stehen beide wortgleich zum Vergleichsstand in der Aufgabenliste | Fehlenden oder geänderten Abschnitt aus dem Vergleichsstand wiederherstellen und committen |
| F4 | Unmittelbar vor dem Löschen des Feature-Verzeichnisses | Letzter Stand ist committet; die Abschnitte „Freigabe“ und „Abschlussprüfung“ sind beide wortgleich zum Vergleichsstand vorhanden und committet | Nicht löschen, zuerst wie bei F3 wiederherstellen |
| F5 | Nach dem Löschen und nach dem Abschluss-Commit | Aufgabenliste steht mit den Abschnitten „Freigabe“ und „Abschlussprüfung“ in `HEAD`; `git show <ID>:<Pfad zu approval.md>` liefert den Wortlaut | Aufgabenliste wiederherstellen und committen, bevor der Pull Request erstellt oder aktualisiert wird |

F3 bis F5 und die Beschreibung des Pull Requests sind Aufgaben des Orchestrators nach der Umsetzung. Sie sind **keine Planelemente für `/review-plan`**; sonst bliebe dessen Status immer offen. An F3 und F4 erinnert das dritte Statusfeld im Kopf von `approval.md`, an F5 und den Pull Request der Abschnitt „Abschlussprüfung“ der Aufgabenliste. Eine Zeile in `todo.md` ist nicht vorgesehen. Das Statusfeld ist eine Anweisung, keine technische Sperre. Würde F4 dennoch übergangen, ginge keine Freigabe verloren: Jeder Stand ist committet, die Aufgabenliste liegt außerhalb des gelöschten Verzeichnisses, und F5 stellt sie bei Bedarf wieder her. Dem Auftrag an `/review-plan` gibt er außerdem mit, dass der Abschnitt „Freigabe“ und der Abschnitt „Abschlussprüfung“ unverändert zu übernehmen sind.

### Phase B: Umsetzung nach Freigabe

1. Regel-Commit: `AGENTS.md`, Aufhebung der Ignorierung, Verweise.
2. Je freigegebener Konsolidierung ein eigener Commit mit Build und Tests davor.
3. Strukturdokumente mit dem erreichten Stand abgleichen (eigener Commit).
4. Gesamtprüfung einschließlich Regelabgleich.

Verschiebt eine Konsolidierung eine Datei, die auch in der Ausnahmetabelle steht (K10: A3; K11: A2 und A3), wird der Pfad dort im selben Commit angepasst.

### Fehlgeschlagene Konsolidierung

1. Die Änderung wird zurückgenommen; der Stand davor bleibt gültig.
2. Der Orchestrator legt Ursache und Vorschlag dem Repository-Inhaber in der Sitzung vor. Eine Ausnahme wird nicht eigenmächtig erklärt.
3. Seine Entscheidung wird als neuer Stand nach „Freigabenachweis“ committet. Entscheidet er auf Ausnahme, kommt die Zeile danach in einem eigenen Commit (`docs:`) in „Dokumentierte Ausnahmen“.
4. Bis zur Entscheidung bleibt der Abschluss gesperrt; unabhängige IDs können weiterlaufen.

## Neue Klassen

Keine. Neue Dateien: `AGENTS.md` sowie die Arbeitsartefakte `approval.md` und `structure-check.md`.

## Änderungen an bestehenden Klassen

Eigenschaften, Methoden und Events ändern sich nicht. Alle Einträge gelten nur bei Freigabe der jeweiligen ID.

| ID | Verschobene / geänderte Typen | Anzupassende Verwender |
|---|---|---|
| K1 | `RegisterRequest`, `LoginRequest`, `AuthResponse`, `UserProfileDto`, `UpdateProfileRequest`, `ChangePasswordRequest`, `UserStatsDto`, `CalendarEventDto` | `AuthController`, `UsersController`, `UserStatsController`, `UserService`, `UserProfileViewModel`, `UsageStats.razor`, `Calendar.razor`, `RecipePage.razor`, `CalendarEventDialog.razor` (zwei vollqualifizierte Verweise), `CalendarEventDialogTests` |
| K2 | `ScheduledRecipeDto`, `LoginRequest` entfallen | `ScheduledRecipes.razor` |
| K3 | `DemoRecipe`, `DemoCookbook`, `DemoDataSource`, `DemoDataSeeder`, `IDemoDataSeeder`; Tests `DemoDataSeederTests_Errors`, `DemoDataSeederTests_Sequence` | `ServiceCollectionExtensions`, `DemoDataSeedingJobHandler`, `DemoDataSeedingJobHandlerTests`, `DemoDataSeederMocks` |
| K4 | `IRecipeService` | Keine, Namespace unverändert |
| K5 | `FixedTimeProvider`, `SqliteFileWebApplicationFactory`, `PathBaseSqliteFileWebApplicationFactory` | 19 Testdateien mit `using Rezepte.Tests.TestSupport` |
| K6 | `LoginPage`, `RegisterPage`, `RegisterTests` | Nur `RegisterTests`: `using Rezepte.Tests.Browser.Auth` entfernen; `Rezepte.Tests.Browser.Infrastructure` ist dort bereits eingebunden |
| K8 | `UserStatsController` | Keine |
| K9 | `ISecurityTxtRenderer`, `SecurityTxtRenderer`, `ISecurityTxtSettingsService`, `SecurityTxtSettingsService`; Test `SecurityTxtRendererTests` | `SecurityTxtController`, `ServiceCollectionExtensions`, `SettingsService`, `SecurityTxtControllerTests`, `AiUsageServiceTests`, `RecipeShareServiceTests`, `SettingsServiceTests` |
| K10 | `IUpdateBackupService`, `UpdateBackupResult`, `UpdateBackupService`; Test `UpdateBackupServiceTests` | `ServiceCollectionExtensions`, `ApplicationUpdatePreInstallHandler`, `ApplicationUpdatePreInstallHandlerTests` |
| K11 | `IExportService`, `IPdfGenerator`, `ExportService`, `Export*Dto`, `IExportCleanupService`, `ExportCleanupService`, `ExportCleanupSettings`, `ExportCleanupResult`, `ExportCleanupHostedService`, `PdfGenerator`, `ExportJobFileStore`; Tests `ExportServiceExportTests`, `ExportServiceRestoreTests`, `ExportServiceSystemBackupTests`, `ExportCleanupServiceTests`, `ExportCleanupHostedServiceTests`, `PdfGeneratorTests` | `AdminExportCleanupController`, `AdminExportsController`, `JobsController`, `UserExportFilesController`, `ServiceCollectionExtensions`, `ExportAllJobHandler`, `ExportUserJobHandler`, `UpdateBackupService`, `AdminExportCleanupControllerTests`, `AdminExportsControllerTests`, `UpdateBackupServiceTests`, `ExportJobPayloadTests` |
| K12 | Komponente `ScheduledRecipes` (`ILogger`-Typ in der Datei mitändern) | `ScheduledRecipesDateTimeTests`, `CalendarOccurrenceLocalTimeGuardTests` (Pfad als Text). `Home.razor` bindet `Components.Shared` bereits ein |
| K13 | `ApplicationUpdatePreInstallHandlerTests`, `ApplicationUpdateSettingsServiceTests`, `DemoDataSeedingJobHandlerTests` | Keine |
| K14 | `ApiClientTestFactory`, `StubWorkspaceProvider`, `ThrowingWorkspaceProvider`, `DemoDataSeederMocks` | 6 Testdateien in `Components/`, 2 in `ViewModels/`, 4 in `Services/Import/`, 2 `DemoDataSeederTests_*` |
| K15 | `IBackgroundJobHandler` | `BackgroundJobHostedService`. Die drei Handler liegen schon im Zielnamespace, `ServiceCollectionExtensions` bindet ihn bereits ein |
| K16 | `LoadingBarWiringTests` | Keine |

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine.

## Konfigurationsänderungen

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `.gitignore`: `/AGENTS.md` entfernen (vom Repository-Inhaber am 2026-12-28 bestätigt) | Git | – | Voraussetzung, damit die Konvention versioniert wird; `/.agents/*` bleibt |
| `.gitignore`: `/Rezepte.Web/exports/` und `/Rezepte.Web/update-backups/` ergänzen (nur bei Freigabe K7) | Git | – | Export- und Sicherungsdaten nicht einchecken |

Anwendungskonfiguration: keine Änderung.

## Seiteneffekte und Risiken

- **Namenskollision bei DTOs:** `Rezepte.Web.Dtos.SecurityTxtSettings` und die Razor-Komponente `SecurityTxtSettings` heißen gleich. `Rezepte.Web.Dtos` darf deshalb nicht in `_Imports.razor` aufgenommen werden; `@using` nur in den betroffenen Komponenten setzen.
- **Import-Plugins:** Die KI-Plugins verweisen auf `Rezepte.Web.dll` und nutzen `Configuration`, `Entities`, `Services` und `Services.Import`. K3, K9, K10 und K11 entfernen Typen aus `Rezepte.Web.Services`, K11 und K15 je einen aus `Rezepte.Web.Services.BackgroundJobs`; die Plugins dieses Repositorys verwenden keinen davon. Das Backup-Plugin hat eigene, private `Export*Dto`. K4 behält Typname und Namespace.
- **Vergessene Namespace-Anpassung:** Ein alter Namespace fällt im Build nicht auf, wenn die Verwender unverändert bleiben. Deshalb nach jeder Verschiebung die Namespace-Zeile jeder verschobenen Datei mit dem Zielpfad vergleichen; bei K1, K5 und K6 zusätzlich nach den entfallenen Namespaces suchen.
- **Pfad als Text:** `CalendarOccurrenceLocalTimeGuardTests` liest `Components/Pages/ScheduledRecipes.razor` über den Pfad. Der Build meldet das nicht; der Test schlägt fehl, wenn K12 den Pfad nicht mitändert. Andere fest eingetragene Pfade zu verschobenen Dateien wurden nicht gefunden.
- **Flüchtige Vorlage:** Vorlage und Antwort in der Sitzung sind außerhalb nicht nachlesbar. `approval.md` deshalb unmittelbar nach jeder Entscheidung fortschreiben und committen.
- **Überschriebene Aufgabenliste:** `/review-plan` schreibt sie nach der Umsetzung neu. Die Prüfpunkte F3 bis F5 sichern die Abschnitte „Freigabe“ und „Abschlussprüfung“.
- **Überschriebene `todo.md`:** Der Lifecycle schreibt sie bei jedem Aufruf neu. Der Hinweis auf F3 und F4 steht deshalb im Kopf von `approval.md`, nicht in `todo.md`.
- **Demo-Daten-Job:** Der Job-Typname steckt in `DemoDataSeedPayload`, das nicht verschoben wird. Bereits eingereihte Jobs sind nicht betroffen.
- **Dateigeschichte:** Verschiebungen mit `git mv`, damit Umbenennungen erkennbar bleiben.
- **Pre-Commit-Hooks:** Prüfen XML-Dokumentation, Formatierung und Kodierung auch für verschobene Dateien. Meldungen zu Altmängeln werden in den betroffenen Dateien behoben, Hooks nicht umgangen.
- **Groß-/Kleinschreibung:** Windows unterscheidet `docs` und `Docs` nicht, Linux-CI schon. Neue Pfade immer als `Docs/` hinzufügen und mit `git ls-files` prüfen, auch wenn der Lifecycle beim Stagen oder Löschen `docs/` schreibt.
- **Nicht zugehörige Dateien:** `.claude/` ist unversioniert, aber nicht ignoriert. Dateien nur einzeln stagen.
- **Lizenzen:** Keine neuen oder geänderten Pakete.
- **Nebenbefund außerhalb des Scopes:** `.githooks/razor-l10n-check.py` übersieht die meisten fest eingetragenen Texte (siehe „kaputt“). Nur melden; gehört zum Folge-Issue aus A17.
- **Nebenbefund außerhalb des Scopes:** `Docs/help/import-plugins.md:212` nennt `scripts/Update-ContractExport.ps1`; diese Datei gibt es nicht. Nur melden.

### Stabilitätsbilanz

| Berührte bestehende Funktion | Regressionsweg | Fortbestandsnachweis | Restlücke |
|---|---|---|---|
| Registrierung, Anmeldung und Kalender (K1, K2) | Fehlender Typverweis, geänderte Serialisierung | Build, blockierende Testreihe, `RegisterTests`, `BlazorCleanupSmokeTests`, `CalendarEventDialogTests` | Keine bekannt |
| Profil und Passwortänderung (K1) | Geänderte Serialisierung von `UserProfileDto`, `UpdateProfileRequest`, `ChangePasswordRequest` | `UserProfileViewModelTests` (gegen eine Test-Factory), `CookieApiCsrfProtectionTests` (nur CSRF-Schutz von `/api/users/me`), **manueller Aufruf** | `UsersController` hat keinen eigenen Unit- oder Browser-Test; die manuelle Prüfung ist einmalig |
| Nutzungsstatistik (K1, K8) | Controller wird nicht gefunden, geänderte Serialisierung von `UserStatsDto` | Build, **manueller Aufruf** | Weder Unit- noch Browser-Test für `UserStatsController` und `UsageStats.razor`; die manuelle Prüfung ist einmalig |
| Demo-Daten bei Registrierung (K3) | DI-Registrierung oder Pfad zum Bilder-ZIP | `DemoDataSeederTests_*`, `DemoDataSeedingJobHandlerTests`, `RegisterTests` | Keine bekannt |
| Rezeptverwaltung und KI-Plugins über `IRecipeService` (K4) | Interface fehlt oder ist doppelt deklariert | Build der gesamten Solution einschließlich Plugins, `RecipeServiceTests`, `AIImportHandlerActivationTests` | Bereits gebaute externe Plugins nicht geprüft; Typname, Namespace und Assembly bleiben gleich |
| Testinfrastruktur (K5, K6, K13, K14, K16) | Tests werden nicht mehr gefunden | Testanzahl gegen Ausgangszustand | Zwei Unix-Tests laufen nur in der Linux-CI |
| Versionierung und laufende Exporte (K7) | Bereits getrackte Datei wird verdeckt, falscher Ordner ignoriert | Vorher `git ls-files` für beide Ordner (heute leer), danach `git check-ignore` für beide Pfade und `git status` ohne neue Auffälligkeit | Keine; die Anwendung liest `.gitignore` nicht |
| security.txt: Anzeige und Einstellungen (K9) | DI-Registrierung | `SecurityTxtRendererTests`, `SecurityTxtControllerTests*`, `SettingsServiceTests`, `SecurityTxtBrowserTests` | Keine bekannt |
| Sicherung vor dem Update (K10) | DI-Registrierung | `UpdateBackupServiceTests`, `ApplicationUpdatePreInstallHandlerTests`, App-Start in den Browser-Tests | Kein echter Update-Lauf; DI-Auflösung im Update-Ablauf nur durch Build und App-Start gestützt |
| Export, Exportliste, Download, Wiederherstellung, PDF, automatische Bereinigung (K11) | DI-Registrierung, Start des `HostedService`, falscher Ordner für Exportdateien | 6 Export-Testklassen, `ExportJobPayloadTests`, Controller-Tests, App-Start in den Browser-Tests, **manueller Aufruf** | Kein Browser-Test für Export und Wiederherstellung; `JobsController` und `UserExportFilesController` ohne fachliche Tests; die manuelle Prüfung ist einmalig |
| Ausführung der Hintergrundjobs (K15) | Handler werden nicht gefunden | Build, `DemoDataSeedingJobHandlerTests`, `RegisterTests` (Demo-Daten-Job in der laufenden Anwendung), bei K11 oder K15 **manueller Aufruf** des Exports | Der Export aller Daten durch einen Administrator wird nicht manuell geprüft |
| Startseite mit geplanten Rezepten (K12) | Komponente oder Scoped CSS wird nicht geladen | `ScheduledRecipesDateTimeTests`, `CalendarOccurrenceLocalTimeGuardTests`, Browser-Testreihe, **manueller Aufruf** der Startseite | Aussehen nur einmalig von Hand geprüft |

**Manueller Aufruf (Pflicht, wenn K1, K8, K11, K12 oder K15 freigegeben ist):** Anwendung mit leerer lokaler Datenbank starten, Benutzer mit Demo-Daten registrieren. Dann Profil laden und speichern, Passwort ändern, Nutzungsstatistik öffnen, einen Termin für heute anlegen und die geplanten Rezepte auf der Startseite ansehen. Zuletzt die eigenen Daten exportieren, die Datei in der Exportliste sehen, herunterladen und löschen. Erwartet: Werte erscheinen, das heruntergeladene ZIP enthält die Rezepte, keine Fehlermeldung, Layout wie vorher. Das Ergebnis steht in `test-results.md`.

**Interferenz:** Builds, Testläufe und manuelle Prüfung nacheinander ausführen, Browser-Tests nie parallel zu anderen UI-Läufen (laut Umgebungsbeschreibung der Entwicklungsmaschine, Revision r2 (2026-12-27)).

### Querschnittsliste

Nicht anwendbar: `inventory/querschnitt.md` existiert nicht. Die Befunde P1–P18 der Bestandsaufnahme sind so entschieden:

| Befund | Entscheidung |
|---|---|
| P1, P15 | K1, K2; `ViewModels/` nach R6 richtig |
| P2 | K3 |
| P3 | Keine Abweichung |
| P4 | A4 |
| P5 | K4 |
| P6 | Keine Abweichung (R28) |
| P7 | A12 |
| P8 | K5, K6, K14 |
| P9 | Keine Abweichung (R17, R25) |
| P10, P11 | Keine Abweichung (R23, R26, R27) |
| P12, P16 | Schritt 19 |
| P13 | A9, A10, K16 |
| P14 | Keine Abweichung (R8, R12, R13) |
| P17 | K7; übrige Ordner sind ignoriert, `.claude/` ist kein Projektartefakt |
| P18 | Keine Abweichung (R23, R25, R26) |

## Umsetzungsreihenfolge

### Phase A – vor der Freigabe

1. **Regelabgleich wiederholen und Analysebericht vorlegen**
   - Voraussetzungen: Bestandsaufnahme (vorhanden), geprüfter Plan
   - Beschreibung: Abgleich R1–R29 auf dem aktuellen Stand nach „Regelabgleich des Bestands“ (Verfahren Punkt 1 bis 6), neue Treffer in Teil 2 ergänzen. `structure-check.md` und den ergänzten `plan.md` committen (`docs:`), auch wenn der Planungscommit schon besteht. Danach gibt der Orchestrator den Bericht nach Ablauf „Phase A“ als Text in der Sitzung aus.
2. **Vorschlag in der Sitzung vorlegen**
   - Voraussetzungen: Schritt 1
   - Beschreibung: Der Orchestrator gibt Teil 1 und Teil 2 vollständig in der Sitzung aus und bittet um die Entscheidung zum Regeltext und zu jeder ID.

### ⛔ GATE – Freigabe durch den Repository-Inhaber

3. **Freigabe einholen und festhalten**
   - Voraussetzungen: Schritt 2
   - Beschreibung: Anhalten, direkte Antwort in der Sitzung abwarten, Änderungswünsche einarbeiten und erneut vorlegen. `approval.md` nach „Freigabenachweis“ anlegen bzw. fortschreiben und jeden Stand sofort committen, bis der Status `vollständig` ist. Solange gewartet wird und unmittelbar vor Schritt 5 die Sperre nach „Nachweis der Sperre“ prüfen. Das Repository ist öffentlich: keine lokalen Pfade, Rechnernamen oder persönlichen Angaben aufnehmen. **Ohne Status `vollständig` beginnt keiner der folgenden Schritte.**

### Phase B – nach der Freigabe

4. **Freigabe abschließen**
   - Voraussetzungen: Schritt 3 mit Status `vollständig`
   - Beschreibung: Prüfen, dass der letzte Stand von `approval.md` und der Abschnitt „Freigabe“ mit dessen Commit-ID committet sind (Prüfpunkt F1); fehlt einer der beiden Commits, jetzt nachholen. Dabei prüfen, dass der Kopf von `approval.md` alle drei Statusfelder enthält und die committete Aufgabenliste auch den Abschnitt „Abschlussprüfung“. Keine anderen Änderungen.
5. **Regel-Commit** (`docs: add binding project structure conventions`)
   - Voraussetzungen: Schritt 4
   - Beschreibung: `/AGENTS.md` aus `.gitignore` entfernen; `AGENTS.md` mit freigegebenem Regeltext und allen nicht konsolidierten Abweichungen als Ausnahmen anlegen; `@AGENTS.md` in `CLAUDE.md`, Links in `README.md` und `Docs/index.md`. Keine Konsolidierung in diesem Commit.
6. **K7** `.gitignore` für Laufzeitordner (`chore:`)
   - Voraussetzungen: Schritt 5, Freigabe K7
7. **K4** `IRecipeService` (`refactor:`), danach **K15** `IBackgroundJobHandler` (`refactor:`), zwei getrennte Commits
   - Voraussetzungen: Schritt 5, Freigabe K4 bzw. K15
8. **K1** DTO-Ordner zusammenführen (`refactor:`)
   - Voraussetzungen: Schritt 5, Freigabe K1
9. **K8** Namespace für `UserStatsController` (`refactor:`)
   - Voraussetzungen: Schritt 5, Schritt 8 (falls K1 freigegeben; beide ändern die Datei), Freigabe K8
10. **K2** Unreferenzierte DTOs entfernen (`refactor:`)
    - Voraussetzungen: Schritt 5, Schritt 8 (falls K1 freigegeben), Freigabe K2; Suche nach Verwendern unmittelbar vorher wiederholen
11. **K12** `ScheduledRecipes` nach `Components/Shared/` (`refactor:`)
    - Voraussetzungen: Schritt 5, Schritt 10 (falls K2 freigegeben; beide ändern die Komponente), Freigabe K12
12. **K5** Ordner für Test-Hilfsklassen zusammenführen (`test:`)
    - Voraussetzungen: Schritt 5, Freigabe K5
13. **K14** Verstreute Test-Hilfsklassen verschieben (`test:`)
    - Voraussetzungen: Schritt 5, Schritt 12 (falls K5 freigegeben; gemeinsame Verwender), Freigabe K14
14. **K3** Demo-Daten-Logik (`refactor:`)
    - Voraussetzungen: Schritt 5, Schritte 12 und 13 (soweit freigegeben; gemeinsame Testdateien), Freigabe K3
15. **K13** Testdateien in Spiegelordner (`test:`)
    - Voraussetzungen: Schritt 5, Schritt 14 (falls K3 freigegeben; beide ändern `DemoDataSeedingJobHandlerTests`), Freigabe K13
16. **K10** `UpdateBackupService` (`refactor:`)
    - Voraussetzungen: Schritt 5, Schritt 15 (falls K13 freigegeben; beide ändern `ApplicationUpdatePreInstallHandlerTests`), Freigabe K10
17. **K9** SecurityTxt-Services (`refactor:`), danach **K11** Export-Services (`refactor:`), zwei getrennte Commits
    - Voraussetzungen: Schritt 5, Schritt 16 (falls K10 freigegeben; K11 ändert `UpdateBackupService`), Freigabe K9 bzw. K11
18. **K6** Browser-Page-Objects (`test:`), danach **K16** `LoadingBarWiringTests` (`test:`), zwei getrennte Commits
    - Voraussetzungen: Schritt 5, Freigabe K6 bzw. K16
19. **Strukturdokumente synchronisieren** (`docs:`)
    - Voraussetzungen: Schritte 6–18, soweit freigegeben
    - Beschreibung:
      - `Docs/project-structure.md`: alle 11 Projekte und die Root-Ordner knapp beschreiben, `Docs/` richtig schreiben, Ordner von `Rezepte.Web` vervollständigen, oben auf `AGENTS.md` als verbindliche Quelle verweisen. Keine eigenen Ablageregeln.
      - `.github/copilot-instructions.md`, Abschnitte 4.1 und 4.2: Ordnerlisten durch Verweis auf `AGENTS.md` ersetzen.
      - `.github/copilot-instructions.md`, Abschnitt 4.3 (.NET MAUI): Ordnerzeile (`/Views`, `/ViewModels`, `/Services`, `/Data`, `/Resources`) entfernen. Es gibt kein MAUI-Projekt; ein künftiges Projekt folgt R1. Die übrigen MAUI-Richtlinien bleiben.
      - `.github/copilot-instructions.md`, Abschnitt 7: Ressourcenpfad an R16 angleichen. Übrige Richtlinien unverändert.
      - `changes.log`: deutscher Eintrag oben.
20. **Gesamtprüfung**
    - Voraussetzungen: Schritt 19
    - Beschreibung:
      - Release-Build der Solution, alle drei Testreihen, Formatprüfung, manueller Aufruf nach der Stabilitätsbilanz.
      - Regelabgleich R1–R29 über den gesamten Bestand nach Verfahren und Bestehensregel, einschließlich Probe mit den bekannten Fällen und Gegenprobe, dass jeder Pfad der Ausnahmetabelle existiert. `structure-check.md` fortschreiben und committen.
      - Suche nach entfallenen Namespaces (ganze Wörter) und alten Pfaden.
      - Abgleich von `AGENTS.md`, Commits und Diff mit `approval.md`.
      - Prüfpunkt F2: Der letzte Stand von `approval.md` ist committet, der Abschnitt „Freigabe“ nennt dessen Commit-ID. Die Prüfpunkte F3 bis F5 folgen nach der Umsetzung durch den Orchestrator.
      - Der Commit oder Pull Request, der das Issue abschließt, enthält `Closes #288`; Ziel ist `staging`. Die Pull-Request-Beschreibung enthält die Entscheidungstabelle.

Für die Schritte 6–18 gilt jeweils: ein Commit pro ID, vorher Build und blockierende Testreihe; bei K1, K2, K3, K6, K8, K9, K10, K11, K12 und K15 zusätzlich die Browser-Tests. Jeder Verschiebungs-Commit enthält auch die Namespace-Anpassung nach der Tabelle „Namespace-Vorgabe“; vor dem Commit wird sie geprüft.

## Tests

### Neue Tests

Keine. Es entsteht kein neues Verhalten, und eine automatische Prüfung der Konvention ist ausgeschlossen (Scope-Ausschluss 2). Die Vollständigkeit der Ausnahmeliste weist der Regelabgleich von Hand nach. Für den Code gilt der unveränderte Testbestand:

| Testreihe | Ausgangszustand (Commit `890af6b`) | Erwartung nach Umsetzung |
|---|---|---|
| Blockierend (`Category!=OsInterface`) | 1173 erfolgreich, 0 fehlgeschlagen, 2 übersprungen | identisch |
| `Category=OsInterface` | 25 erfolgreich, 0 fehlgeschlagen | identisch |
| `Rezepte.Tests.Browser` | 60 erfolgreich, 0 fehlgeschlagen | identisch |

Eine geringere Testanzahl gilt als Fehler, auch wenn kein Test fehlschlägt.

### Nachweis der Sperre

Während des Wartens und unmittelbar vor Schritt 5 müssen alle Punkte zutreffen. `git diff` allein genügt nicht: Er zeigt keine unversionierten Dateien, und eine verfrüht angelegte `AGENTS.md` wäre durch `.gitignore:415` auch in `git status` verborgen.

1. Direkte Prüfung im Dateisystem: `AGENTS.md` existiert nicht im Repository-Root.
2. `git status --short --ignored` zeigt kein `AGENTS.md` und außerhalb von Feature-Verzeichnis und Aufgabenliste keine neuen oder geänderten Dateien. Bekannte ignorierte Einträge sind `bin/`, `obj/`, `Rezepte.Web/plugins/`, `browser-app-logs/`, `playwright-traces/`, `issue.md` und `*.log`, dazu `inventory/test-results/` im Feature-Verzeichnis. Bekannter **unversionierter** Eintrag ist `.claude/` (Arbeitsordner des Agenten, zeitweise vorhanden). Er ist nicht ignoriert, gilt nicht als Verstoß und wird nicht gestaged.
3. `git diff --name-status 890af6b` nennt nur Feature-Verzeichnis und Aufgabenliste. Das erfasst auch bereits committete Änderungen.
4. Direkte Prüfung im Dateisystem: Keiner der Zielordner existiert. In `Rezepte.Web/` sind das `Services/DemoData/`, `Services/SecurityTxt/` und `Services/Export/`, in `Rezepte.Tests/` dieselben drei sowie `Services/Updates/`, `Services/BackgroundJobs/Handlers/` und `Components/Layout/`.
5. Für Verschiebungen in schon vorhandene Ordner (K1, K5, K6, K10, K12, K14, K15) gelten die Punkte 2 und 3.

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `CalendarEventDialogTests` | Namespace von `CalendarEventDto` (K1), `ApiClientTestFactory` (K14) |
| `DemoDataSeederTests_Errors`, `DemoDataSeederTests_Sequence` | Verschiebung und Namespace (K3), `DemoDataSeederMocks` (K14) |
| `DemoDataSeedingJobHandlerTests` | Namespace von `IDemoDataSeeder` (K3), Verschiebung (K13) |
| 19 Testdateien mit `using Rezepte.Tests.TestSupport` | Neuer Namespace `Rezepte.Tests.TestHelpers` (K5) |
| `SecurityTxtRendererTests`, `SecurityTxtControllerTests`, `AiUsageServiceTests`, `RecipeShareServiceTests`, `SettingsServiceTests` | Namespace der SecurityTxt-Services (K9), erste Datei auch verschoben |
| `UpdateBackupServiceTests`, `ApplicationUpdatePreInstallHandlerTests`, `ApplicationUpdateSettingsServiceTests` | Verschiebung und Namespace (K10, K13), Namespace des Exports (K11) |
| 6 Export-Testklassen, `AdminExportCleanupControllerTests`, `AdminExportsControllerTests`, `ExportJobPayloadTests` | Verschiebung bzw. Namespace (K11) |
| `ScheduledRecipesDateTimeTests`, `CalendarOccurrenceLocalTimeGuardTests` | Namespace bzw. Dateipfad von `ScheduledRecipes` (K12) |
| 14 Verwender der vier Hilfsklassen | Neuer Namespace (K14) |
| `LoadingBarWiringTests` | Verschiebung und Namespace (K16) |

Prüfaussagen (Assertions) werden nicht geändert.

### E2E-Tests (primärer Funktionsnachweis)

Neue E2E-Tests sind nicht erforderlich: Kein Benutzerfluss wird neu eingeführt oder geändert, Seiten, Routen und API-Formate bleiben gleich. Die vorhandenen Browser-Tests dienen als Regressionsnachweis. Profil, Nutzungsstatistik und Export haben keinen Browser-Test; dort gilt der einmalige manuelle Aufruf aus der Stabilitätsbilanz.

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht (bestehend) | Registrierung mit und ohne Demo-Daten | `RegisterTests` | Konsolidierungen umgesetzt (K1, K3, K6, K15) | Prüft DI, Hintergrundjob und Bilder-ZIP im echten Ablauf |
| Pflicht (bestehend) | security.txt einrichten und abrufen | `SecurityTxtBrowserTests` | Konsolidierungen umgesetzt (K9) | Prüft DI und Einstellungsseite zusammen |
| Pflicht (bestehend) | Gesamte Browser-Testreihe | `Rezepte.Tests.Browser` | Konsolidierungen umgesetzt | Fehler in Razor-Verweisen und Veröffentlichung zeigen sich erst in der laufenden Anwendung |

Betroffene bestehende E2E-Tests:

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `RegisterTests`, `LoginPage`, `RegisterPage` | Verschiebung und Namespace (K6) |

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Vollständiger Ablauf mit Freigabe | Bearbeitung von #288 | `AGENTS.md` fehlt und ist ignoriert, `approval.md` fehlt | Regelabgleich → Bericht und Vorschlag in der Sitzung vorlegen → Inhaber gibt in der Sitzung frei → `approval.md` und Abschnitt „Freigabe“ committet → Regel-Commit → Konsolidierungen → Dokumente → Gesamtprüfung | `AGENTS.md` ist versioniert und enthält den freigegebenen Text; freigegebene IDs umgesetzt | `approval.md`, `git ls-files AGENTS.md`, Commit-Liste, Testläufe |
| 2 | Freigabe steht aus | Vorschlag in der Sitzung vorgelegt | Keine Antwort des Inhabers, `approval.md` fehlt | Ablauf hält am Gate an; nach einem Sitzungsende wird beim nächsten Lifecycle-Aufruf erneut vorgelegt | Sitzung zeigt Vorschlag und offene Entscheidung; keine Änderung außerhalb des Feature-Verzeichnisses und der Aufgabenliste | Alle Punkte aus „Nachweis der Sperre“ |
| 3 | Einzelne ID abgelehnt | Inhaber lehnt z. B. K3 ab | Übrige IDs entschieden | K3 entfällt und kommt in die Ausnahmetabelle; R9 wird nur nach Vorgabe des Inhabers geändert | Kein Commit zu K3; Dateien und Namespaces unverändert; Ausnahme mit Pfaden und Begründung in `AGENTS.md` | Abgleich `approval.md` mit `AGENTS.md` und Commits |
| 4 | Änderungswunsch am Regeltext | Antwort des Inhabers in der Sitzung | Vorschlag in der Sitzung vorgelegt | Text anpassen, neuen Stand committen, in der Sitzung erneut vorlegen, erneut anhalten | Neue Fassung in der Sitzung | `approval.md` enthält den geänderten Text und die Freigabe dazu; der letzte Stand ist nach den drei Punkten aus „Freigabenachweis“ committet |
| 5 | Neue Datei nach Einführung | Lifecycle legt z. B. einen Typ an, den Service und Controller nutzen | `AGENTS.md` vorhanden | R5 und R11 nachschlagen: Wird der Typ als HTTP-Körper übertragen? | Ablageort eindeutig: ja → `Rezepte.Web/Dtos/`, nein → Ordner des Service | Stichprobe: je Artefaktart aus der Anforderung (Komponente, Service, DTO, Entity, Test, Konfiguration, Skript) genau eine Regel; dazu die strittigen Fälle `SharedRecipeView`, `UserRow`, `ExportJobPayload`, `ExportJobFileStore`, `TokenService`, `CircuitAuthHandler`, `TelemetryExtensions`, `QuestPdfConfiguration`, `PluginPackageInstallOptions`, `RestoreValidationOptions`, `RemoteUrlGuard`, `TelemetryTests`, `LoadingBar.razor.css` und `BaseAIImportHandler` sowie ein neues Dokument für Entwickler |
| 6 | Strukturdokumente widerspruchsfrei | Schritt 19 abgeschlossen | Dokumente bisher veraltet | Jede Ordnerangabe in `Docs/project-structure.md` und in den Abschnitten 4.1, 4.2, 4.3 und 7 von `.github/copilot-instructions.md` gegen das Repository prüfen | Beide Dokumente nennen als Ablageort nur vorhandene Ordner und verweisen auf `AGENTS.md` | Inhaltlicher Abgleich mit `git ls-files`; Suche nach `/Views`, `/Mappings`, `/Infrastructure`, `/Pages` und `/Shared` in `.github/copilot-instructions.md` ohne Treffer als Ordnerangabe |
| 7 | Verschiebung mit passendem Namespace | Freigabe einer verschiebenden ID | Dateien liegen im alten Ordner mit altem Namespace | Datei verschieben, Namespace und Verwender im selben Commit anpassen | Namespace jeder verschobenen Datei entspricht ihrem Ordnerpfad; entfallene Namespaces (K1, K5, K6) kommen in keiner Quelldatei mehr vor | Abgleich mit der Tabelle „Namespace-Vorgabe“, Suche nach entfallenen Namespaces, Build, Testläufe |
| 8 | Teilentscheidung und Sitzungsende | Inhaber entscheidet nur einen Teil der IDs | `approval.md` mit Status `teilweise` | Umsetzung bleibt gesperrt; beim nächsten Aufruf werden nur die offenen Punkte vorgelegt | Offene IDs stehen als `offen – gesperrt`; kein Commit der Phase B | `approval.md`, „Nachweis der Sperre“ |
| 9 | Unbekannte Abweichung in der Gesamtprüfung | Regelabgleich in Schritt 20 | Alle freigegebenen IDs umgesetzt | Treffer ohne Zuordnung dem Inhaber vorlegen, Entscheidung nach „Fehlgeschlagene Konsolidierung“, Punkt 3, als neuen Stand committen | Kein Abschluss mit undokumentierter Abweichung | `structure-check.md` mit Zuordnung je Treffer, Prüfpunkt F2 |
| 10 | Freigabe nach dem Aufräumen nachlesen | Lifecycle hat das Feature-Verzeichnis gelöscht | `approval.md` nicht mehr im Arbeitsstand | Abschnitt „Freigabe“ der Aufgabenliste öffnen, dort genannten Commit aufrufen | Entscheidung je ID und voller Wortlaut sind auffindbar | Prüfpunkt F5: Aufgabenliste in `HEAD` und `git show` auf den genannten Commit |
| 11 | `/review-plan` entfernt den Abschnitt „Freigabe“ oder „Abschlussprüfung“ | Lauf von `/review-plan` nach der Umsetzung | Beide Abschnitte waren committet | Prüfpunkt F3 vergleicht beide mit dem Vergleichsstand und stellt fehlende wieder her | Aufgabenliste enthält Status der Aufgaben, Freigabe und Abschlussprüfung | Vergleich mit dem Commit, danach F4 und F5 |
| 12 | Neuer Lifecycle-Aufruf nach der Umsetzung | Sitzungsende oder Fortsetzung über `continue.md` | `todo.md` wurde neu geschrieben und enthält keinen Hinweis auf F3 und F4; `approval.md` hat Status `vollständig` | Orchestrator liest zuerst den Kopf von `approval.md`, setzt am ermittelten Schritt fort und führt F3 und vor dem Löschen F4 aus | Das Feature-Verzeichnis wird erst nach bestandenem F4 gelöscht | Statusfeld in `approval.md`, Ergebnis von F4 und F5 |

## Offene Punkte

Keine.

Die Entscheidungen zu den 30 IDs sind keine offenen Planungspunkte. Sie fallen am Gate.
