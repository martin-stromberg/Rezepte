# Freigabenachweis: Bootstrap – Preskriptive Strukturkonvention (Issue #288)

| Statusfeld im Kopf | Wert |
|---|---|
| Gesamtstatus | `vollständig` |
| Stand | 1 |
| Vor dem Löschen des Feature-Verzeichnisses | `F3 und F4 ausführen – offen bis zum Löschen` |

## Stand 1

- **Datum:** 2026-12-28
- **Quelle:** Arbeitssitzung
- **Wortlaut der Antwort des Repository-Inhabers:** „alles wie vorgeschlagen"
- **Kontext der Vorlage:** Der Orchestrator legte in der Arbeitssitzung vollständig vor: Analysebericht (`analysebericht.md`, Commit `27ad3d8`), Regelabschnitt (Vorschlag Teil 1, R1–R29) und Abweichungsliste (Vorschlag Teil 2, K1–K16, A1–A4, A6, A7, A9–A12, A14–A17 sowie „Geprüft, keine Abweichung") aus `plan.md`.
- **Entscheidung:** Pauschale Zustimmung gilt laut Plan (Abschnitt „GATE: Freigabe durch den Repository-Inhaber") für alle 30 IDs. Keine Änderungswünsche.

## Geltender Regeltext (freigegeben, Stand 1)

> ### Projektstruktur und Ablagekonventionen
>
> Diese Regeln sind verbindlich für jede neue, verschobene oder umbenannte Datei. Maßgeblich ist die Schreibweise der Pfade wie hier angegeben. Passt keine Regel, ist vor dem Anlegen zu klären, wohin die Datei gehört; die Antwort wird hier ergänzt. Bestehende Abweichungen sind nur zulässig, wenn sie unter „Dokumentierte Ausnahmen" stehen. Ausnahmen gelten nicht für neue Dateien.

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

## Entscheidung je ID (Stand 1: alle freigegeben)

### Sofort konsolidieren

| ID | Entscheidung |
|---|---|
| K1 | freigegeben |
| K2 | freigegeben |
| K3 | freigegeben |
| K4 | freigegeben |
| K5 | freigegeben |
| K6 | freigegeben |
| K7 | freigegeben |
| K8 | freigegeben |
| K9 | freigegeben |
| K10 | freigegeben |
| K11 | freigegeben |
| K12 | freigegeben |
| K13 | freigegeben |
| K14 | freigegeben |
| K15 | freigegeben |
| K16 | freigegeben |

### Dokumentierte Ausnahme

| ID | Entscheidung |
|---|---|
| A1 | freigegeben (als Ausnahme) |
| A2 | freigegeben (als Ausnahme) |
| A3 | freigegeben (als Ausnahme) |
| A4 | freigegeben (als Ausnahme) |
| A6 | freigegeben (als Ausnahme) |
| A7 | freigegeben (als Ausnahme) |
| A9 | freigegeben (als Ausnahme) |
| A10 | freigegeben (als Ausnahme) |
| A11 | freigegeben (als Ausnahme) |
| A12 | freigegeben (als Ausnahme) |
| A14 | freigegeben (als Ausnahme) |
| A15 | freigegeben (als Ausnahme) |
| A16 | freigegeben (als Ausnahme) |
| A17 | freigegeben (als Ausnahme) |

Keine offenen IDs. Phase B kann beginnen.

## Korrektur (2026-12-28, Orchestrator, keine neue Entscheidung)

Beim Übertragen von Vorschlag Teil 1 aus `plan.md` in diesen Nachweis war bei R18 der Klammerzusatz „(z. B. `Telemetry/` für Tests zu `TelemetryExtensions`)“ versehentlich ausgefallen (reiner Abschreibfehler des Orchestrators, nicht Gegenstand der Entscheidung des Repository-Inhabers). Er ist oben ergänzt. Der Zusatz ist nur ein Beispiel und ändert die Regel inhaltlich nicht; `AGENTS.md` enthielt den vollständigen Text bereits von Anfang an.
