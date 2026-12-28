# Analysebericht: Bootstrap – Preskriptive Strukturkonvention (Issue #288)

Dieser Bericht fasst die Bestandsaufnahme (`inventory.md` und die zugehörigen Dateien unter
`inventory/`) zusammen und ergänzt sie um die in der Planung herausgearbeiteten Befunde. Er ist
der Text, der dem Repository-Inhaber in der Arbeitssitzung vorgelegt wird, bevor über den
Regelabschnitt und die Abweichungsliste entschieden wird.

## Ausgangslage

Das Repository besitzt bisher keine verbindliche, preskriptive Projektstrukturkonvention. Es gibt
elf Projekte in `Rezepte.sln`, alle flach im Repository-Root (kein `src/`- oder `tests/`-Ordner),
mit insgesamt 841 getrackten Dateien zum analysierten Commit-Stand (`890af6b`); `Rezepte.Web` ist
mit 367 Dateien der größte Bereich. Eine beschreibende Strukturdokumentation existiert
(`Docs/project-structure.md`, `.github/copilot-instructions.md`), sie ist aber unvollständig und
teilweise veraltet: `Docs/project-structure.md` nennt nicht alle Projekte und Top-Level-Ordner und
schreibt `docs/` statt `Docs/`; `copilot-instructions.md` nennt Ordner (`Mappings/`,
`Infrastructure/`), die in `Rezepte.Web` nicht existieren. Alle drei Testlanes des Repositorys
laufen zum Ausgangsstand ohne Fehlschlag (1173 + 25 + 60 erfolgreiche Tests, keine Fehlschläge).

Die drei in `issue.md` vorab behaupteten Abweichungen wurden verifiziert und stimmen: Es gibt vier
parallele DTO-Ordner in `Rezepte.Web` (`Contracts/`, `Dto/`, `Dtos/`, `Models/`), die
Demo-Daten-Logik liegt flach in `Services/` statt in einem eigenen Themenordner, und die
vermuteten Ordner `Services/Plugins/` sowie `Services/Settings/` existieren tatsächlich nicht
(die Plugin-Infrastruktur liegt unter `Services/Import/Plugins/`).

## Befunde über die Vorab-Analyse hinaus

Die Bestandsaufnahme fand 18 weitere Parallelstrukturen und Inkonsistenzen (P1–P18), die in die
unten genannten Konsolidierungs- bzw. Ausnahmevorschläge eingeflossen sind. Hervorzuheben sind:

- **DTOs an fünf statt einem Ort:** Zusätzlich zu den vier Ordnern in `Rezepte.Web` liegen
  Import-DTOs im eigenen Vertragsprojekt `Rezepte.Import.Abstractions/`, UI-nahe Abbilder von
  HTTP-Körpern in `ViewModels/`. `Dtos/ScheduledRecipeDto.cs` und `Contracts/AuthDtos.cs` →
  `LoginRequest` werden außerhalb ihrer eigenen Definitionsdatei nirgends referenziert.
- **Doppelte Klassen zwischen Host und SDK:** `Rezepte.Web/Services/Import/ImportParserBase.cs`
  und `ParsedIngredient.cs` sind bis auf den Namespace identisch mit den gleichnamigen Dateien in
  `Rezepte.Import.PluginSdk/`.
- **Leere Interface-Datei:** `Rezepte.Web/Services/IRecipeService.cs` enthält nur eine
  `using`-Zeile; das tatsächliche Interface `IRecipeService` ist in `Services/RecipeService.cs`
  definiert.
- **Zwei Test-Hilfsordner** (`TestHelpers/`, `TestSupport/`) sowie **Page-Objects in zwei
  Unterordnern** des Browser-Testprojekts (`Auth/`, `Infrastructure/`).
- **Drei Namensmuster für Feature-Dateien** unter `Docs/features/` (`task-issue-…`, `issue-…`
  in eigenen Unterordnern, nackte Hash-Präfixe) sowie **zwei parallele Feature-Ablagebäume**
  (`Docs/features/task/…` und `Docs/projects/task/…`, Issue 177 existiert in beiden).
- **Mehrfache Ablage gleichartiger Inhalte:** Screenshots an drei Orten (`Docs/screenshots/`,
  `site/screenshots/`, `scripts/screenshots/`), Änderungsprotokolle an zwei Orten (`changes.log`,
  `Docs/RELEASE_NOTES.md`) – dies sind jedoch unterschiedliche Zwecke am jeweils richtigen Ort,
  keine Abweichung.
- **`AGENTS.md` existiert nicht.** Sie ist zugleich durch `.gitignore:415` (`/AGENTS.md`)
  ignoriert; ohne Entfernen dieses Eintrags käme eine neu angelegte Datei nicht in den Commit. Der
  Repository-Inhaber hat das Entfernen dieses Eintrags am 2026-12-28 bereits bestätigt; die
  Umsetzung erfolgt erst im Regel-Commit der Phase B, nicht vor der Freigabe.
- **Zwei Laufzeitordner unter `Rezepte.Web/` sind nicht ignoriert:** `exports/` und
  `update-backups/`. Export- und Sicherungsdaten könnten dadurch versehentlich eingecheckt werden.

## Richtigstellung einer Falschaussage der Bestandsaufnahme

`inventory/artefakt-ablageorte.md`, Abschnitt „Entities und Datenzugriff“, behauptet: „Keine
Entitäten außerhalb von `Entities/`.“ Das ist **nachweislich falsch**: Die Entity `BackgroundJob`
(mit dem Enum `BackgroundJobStatus`) ist in `RezepteDbContext` als `DbSet<BackgroundJob>`
eingetragen und liegt tatsächlich in `Services/BackgroundJobs/BackgroundJob.cs`, nicht in
`Entities/`. Der vollständige Typname steht außerdem im EF-Modell-Snapshot und in sechs
Migrations-Designer-Dateien, weshalb ein Umzug mehr als eine reine Strukturänderung wäre und als
dokumentierte Ausnahme vorgeschlagen wird, nicht als sofortige Konsolidierung.

## DTOs in Controllern und im ExportService

Über die vier parallelen DTO-Ordner hinaus liegen weitere DTO-artige Typen nicht in einem
DTO-Verzeichnis, sondern verschachtelt in ihren Verwendern: 31 Records, die als HTTP-Körper dienen,
sind direkt in acht Controllern deklariert (`AdminExportCleanupController`, `AdminUsersController`,
`AuthController`, `CalendarController`, `CookbooksController`, `ImportTestController`,
`RecipesController`, `SessionController`), und 19 `Export*Dto`-Typen, die das eigene
Export-/Wiederherstellungsformat abbilden, stehen in `ExportService.cs`. Beide Gruppen werden als
dokumentierte Ausnahme vorgeschlagen: Das Herauslösen würde entweder gleichnamige Typen aus
Komponenten verdrängen (Controller-Fall) oder ein fachlich zusammengehöriges Exportformat
auseinanderreißen (ExportService-Fall); in beiden Fällen wäre ein eigenes Refactoring sinnvoller
als eine reine Strukturverschiebung im Rahmen dieses Issues.

## Interfaces in fremden Dateien

Zwölf Interfaces liegen nicht in einer Datei mit passendem Namen (`I<Name>.cs`), sondern in der
Datei ihrer Implementierung: `ICookbookService`, `IExportService`, `IPdfGenerator`,
`IExportCleanupService`, `IRemoteContentFetcher`, `IShoppingListService`, `ITokenService`,
`IUserService`, `IUpdateBackupService`, `IApplicationUpdateSettingsService`,
`IJwtSigningKeyProvider`, `IUserSessionValidator`. Anders als beim Sonderfall `IRecipeService`
(siehe unten) gibt es hier keine irreführende leere Datei, die zum eigentlichen Interface führt;
der Nutzen einer Trennung wäre deshalb gering, weshalb auch dies als dokumentierte Ausnahme
vorgeschlagen wird. Der verwandte Fall `IRecipeService.cs`: Diese Datei ist bis auf eine einzelne
`using`-Zeile leer und damit irreführend – das Interface steht tatsächlich in
`RecipeService.cs`. Hier wird die sofortige Konsolidierung vorgeschlagen (das Interface in die
vorhandene Datei verschieben, Namespace bleibt unverändert, zwei Zeilen Aufwand).

## Abweichende Namespaces

Drei Quelldateien weichen im Namespace von ihrem Ordnerpfad ab: `Rezepte.Tests.Browser/Auth/
RegisterTests.cs` trägt den Namespace der Projektwurzel statt `…Browser.Auth`; `Rezepte.Web/
Controllers/UserStatsController.cs` hat überhaupt keinen Namespace; `Rezepte.Web/Services/
ApiClient.cs` trägt den globalen Namespace `Rezepte.Web` statt `Rezepte.Web.Services`. Die ersten
beiden werden im Zuge anderer Konsolidierungen (Verschiebung der Page-Objects bzw.
Namespace-Ergänzung) mitbehoben; `ApiClient.cs` bleibt wegen 35 Referenzstellen zunächst als
Ausnahme vorgeschlagen, worüber der Repository-Inhaber am Gate gesondert entscheidet.

## Flache Themen in Services/

Direkt in `Rezepte.Web/Services/` liegen 39 Dateien ohne Unterordner. Davon bilden vier
Namensstämme jeweils mindestens drei zusammengehörige Dateien, ohne dass es für sie schon einen
Themenordner gibt: die Demo-Daten-Logik (5 Dateien), die security.txt-Services (4), die
Export-Services (3, plus `PdfGenerator` und `ExportJobFileStore` nach Verwenderanalyse) und die
Rezeptverwaltung (`IRecipeService`/`RecipeService`/`IRecipeShareService`/`RecipeShareService`, 4
Dateien). Für die ersten drei Gruppen wird die Konsolidierung in neue Themenordner
(`Services/DemoData/`, `Services/SecurityTxt/`, `Services/Export/`) vorgeschlagen; die
Rezeptverwaltung bleibt als Ausnahme, weil `IRecipeService` und `RecipeCreateIngredient` in
Konstruktoren und in der Basisklasse der mitgelieferten KI-Plugins verwendet werden und ein neuer
Namespace bereits gebaute externe Plugins brechen würde.

## IBackgroundJobHandler

Das Interface `IBackgroundJobHandler` liegt in `Services/BackgroundJobs/`, während alle drei
Implementierungen bereits in `Services/BackgroundJobs/Handlers/` liegen. Es handelt sich um den
einzigen Fall dieser Art in `Rezepte.Web` und betrifft nur zwei Dateien (das Interface selbst und
die DI-Registrierung); die sofortige Konsolidierung (Verschieben in den Handler-Ordner) wird
vorgeschlagen.

## ExportJobFileStore

`ExportJobFileStore.cs` liegt aktuell in `Services/BackgroundJobs/`, verwaltet aber Exportdateien
und ist selbst kein Job. Sowohl die Bereinigung als auch die Exportliste und die Job-Endpunkte
nutzen sie ebenso wie die Export-Job-Handler. Sie wird deshalb zusammen mit den übrigen
Export-Services nach `Services/Export/` verschoben; `ExportJobPayload` bleibt dagegen als
Job-Payload in `Services/BackgroundJobs/`, weil sie fachlich zum Job gehört, nicht zur
Dateiverwaltung.

## Fest eingetragene Anwendertexte

Rund 30 Razor-Dateien (zum Beispiel `ApplicationUpdates.razor`, `CalendarEventDialog.razor`,
`RecipeEdit.razor`), die ViewModels `UserAdminViewModel` und `UserProfileViewModel` sowie Meldungen
in einzelnen Controllern, Services und Sicherheitsbausteinen (unter anderem `CookbooksController`,
`ApplicationUpdateText`, `Security/RemoteUrlGuard.cs`) enthalten fest eingetragene, für Anwender
sichtbare Texte, obwohl bereits eine Ressourcendatei (`Resources/UiStrings.resx`) existiert. Eine
nachträgliche Lokalisierung dieses Bestands würde sehr viele Komponenten und Meldungen ändern und
ist selbst keine Strukturänderung; sie wird deshalb als abgeschlossene, auf den Commit-Stand
begrenzte Ausnahme vorgeschlagen, mit der Empfehlung eines eigenen Folge-Issues. Ausdrücklich
**nicht** ausgenommen sind Texte, die nach diesem Commit-Stand neu hinzukommen – für sie gilt die
neue Regel uneingeschränkt.

Ein Nebenbefund außerhalb des eigentlichen Scopes: Der vorhandene Prüf-Hook
`.githooks/razor-l10n-check.py` meldet auch mit der Option `--all` keinen einzigen Treffer, obwohl
die fest eingetragenen Texte nachweislich existieren. Er erkennt Einzelwörter, mehrzeilige Texte
und Zeichenketten in `@code`-Blöcken nicht und taugt deshalb nicht als Nachweis für die neue
Lokalisierungsregel. Der Hook selbst bleibt im Rahmen dieses Issues unverändert; die Korrektur
gehört in das für die Lokalisierung empfohlene Folge-Issue.

## Nicht ignorierter Ordner update-backups/

Der Laufzeitordner `Rezepte.Web/update-backups/` ist – ebenso wie `Rezepte.Web/exports/` – aktuell
nicht in `.gitignore` eingetragen. Beide Ordner enthalten zur Laufzeit erzeugte Daten
(Sicherungen vor einem Anwendungs-Update bzw. Exportdateien von Anwendern) und sollten nach der
neuen Regel für Laufzeitdaten ignoriert werden, um ein versehentliches Einchecken zu verhindern.
Die Anwendung selbst liest `.gitignore` nicht, sodass von der Ergänzung kein Betriebsrisiko
ausgeht.

## Vorgehen und Freigabebedarf

Aus diesen Befunden entsteht ein Regelabschnitt mit 29 Einzelregeln (R1–R29) für jede
Artefaktart des Repositorys sowie eine Abweichungsliste mit 16 sofort vorgeschlagenen
Konsolidierungen (K1–K16) und 13 dokumentierten Ausnahmen (A1–A4, A6, A7, A9–A12, A14–A17; die
früheren Nummern A5, A8 und A13 sind entfallen, weil sich diese drei Fälle bei genauerer Prüfung
als regelkonform herausstellten). Keine dieser Maßnahmen ändert Code-Logik; es werden ausschließlich
Dateien verschoben, Namespaces angepasst und Dokumente ergänzt. Die Umsetzung (Phase B) beginnt
erst nach ausdrücklicher Freigabe des Regeltextes und der Entscheidung zu jeder einzelnen ID durch
den Repository-Inhaber in dieser Sitzung.

## Konsistenzprüfung

Dieser Analysebericht, der Regelabschnitt (`plan.md`, „Vorschlag Teil 1“) und die Abweichungsliste
(`plan.md`, „Vorschlag Teil 2“) wurden gegeneinander geprüft:

- Alle in diesem Bericht angesprochenen Befunde (`.gitignore`-Eintrag für `/AGENTS.md`, DTOs in
  Controllern und `ExportService`, Interfaces in fremden Dateien, abweichende Namespaces, flache
  Themen in `Services/`, Entity `BackgroundJob` samt Richtigstellung der Falschaussage in
  `inventory/artefakt-ablageorte.md`, `IBackgroundJobHandler`, `ExportJobFileStore`, fest
  eingetragene Anwendertexte, nicht ignorierter Ordner `update-backups/`) sind in `plan.md` Teil 1
  oder Teil 2 mit einer konkreten Regel bzw. ID hinterlegt; es gibt keinen Widerspruch zwischen
  diesem Bericht und dem Plan.
- Alle 30 geforderten IDs sind in `plan.md` vollständig und korrekt enthalten: K1, K2, K3, K4, K5,
  K6, K7, K8, K9, K10, K11, K12, K13, K14, K15, K16 (16 Konsolidierungen) sowie A1, A2, A3, A4, A6,
  A7, A9, A10, A11, A12, A14, A15, A16, A17 (14 Ausnahmen) – zusammen 30 IDs, wie in
  „Programmabläufe“, Phase A, Schritt 3 gefordert.
- Die Nummernlücken A5, A8 und A13 sind in `plan.md` ausdrücklich als entfallen begründet (die
  betroffenen Fälle verletzen keine Regel und stehen unter „Geprüft, keine Abweichung“); das ist
  keine fehlende ID, sondern eine dokumentierte Umnummerierung.
- Der in diesem Durchlauf wiederholte Regelabgleich (`structure-check.md`) fand keinen neuen,
  bisher nicht zugeordneten Befund; alle 30 IDs wurden durch die Probe mit bekannten Fällen erneut
  bestätigt. Die drei Dokumente (Analysebericht, Regelabschnitt, Abweichungsliste) sind damit in
  sich konsistent und vollständig.
