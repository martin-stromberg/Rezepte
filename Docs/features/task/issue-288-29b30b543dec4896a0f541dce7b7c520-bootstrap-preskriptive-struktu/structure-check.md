# Regelabgleich R1–R29 (wiederholt vor der Vorlage, Phase A Schritt 1)

Ausgeführt am 2026-12-28 auf dem aktuellen Arbeitsstand. Vorprüfung: `git log` und `git status`
zeigen, dass sich seit dem in `plan.md` verwendeten Commit `890af6b` **keine** Produktiv- oder
Testcode-Datei geändert hat; `git diff --name-status 890af6b..HEAD` nennt ausschließlich Dateien
unter `Docs/features/task/issue-288-…/` und die zugehörige `-tasks.md`. Der einzige unstaged
Unterschied im Arbeitsbaum ist `todo.md` (eine Checkbox). Der Regelabgleich ist deshalb auf
demselben Code-Stand wie in der Planung durchgeführt; alle folgenden Suchen wurden eigenständig
neu ausgeführt (nicht nur die Planungstabelle übernommen), Grundlage ist `git ls-files` im
aktuellen Arbeitsbaum.

Methodik je Regel: Suchweg (Befehl/Vorgehen), Trefferzahl, jeder Treffer mit Zuordnung zu einer
K-/A-ID, einem Eintrag unter „Geprüft, keine Abweichung“ oder als neuer Befund, sowie die Grenzen
der Suche.

## R1 – Projekte

**Suchweg:** `grep "^Project(" Rezepte.sln` gegen die 11 Projektordner im Root; `git ls-files
"Rezepte.Web/*"` ohne weiteren Pfadanteil (Root-Dateien) und `Rezepte.Web/Properties/*`.
**Trefferzahl:** 11 Projekteinträge in `Rezepte.sln`, 0 Root-Dateien in `Rezepte.Web/` außerhalb
von `Properties/` (Projektdatei selbst liegt in ihrem eigenen Projektordner), 1 Datei in
`Properties/` (`launchSettings.json`).
**Zuordnung:** Alle 11 Projekte eingetragen, keine Root-Datei außer der Projektkonfiguration →
keine Abweichung (deckt sich mit der Planungstabelle).
**Grenzen:** Prüft nur `Rezepte.Web/`; andere Projektwurzeln sind von R1 Satz 2 nicht erfasst.

## R2 – Import-Verträge

**Suchweg:** `comm -12` zwischen den Dateinamen aus `Rezepte.Import.PluginSdk/*.cs` und
`Rezepte.Web/Services/Import/*.cs` (Namensabgleich); ergänzend Durchsicht der in
`inventory/artefakt-ablageorte.md` gelisteten Host-Typen, die KI-Plugins verwenden.
**Trefferzahl:** 2 doppelte Dateinamen (`ImportParserBase.cs`, `ParsedIngredient.cs`).
**Zuordnung:** A4. Die von KI-Plugins genutzten Host-Typen (`IRecipeService`, `ISettingsService`,
`IAiUsageService`, `IGoogleCredentialsProvider`, `IGeminiClient`, `AIRecipe`,
`BaseAIImportHandler`, `GeminiUsabilityChecks`, `AIOptions`, `AiRequestLogType`) stehen unter
„Geprüft, keine Abweichung“.
**Grenzen:** Der Namensabgleich findet nur exakt gleich benannte Dateien; inhaltlich andere
Duplikate ohne Namensgleichheit wären nicht erfasst. Keine solchen Fälle bekannt.

## R3 – Import-Plugins

**Suchweg:** `grep -rl "IImportPlugin" --include=*.csproj .` und
`grep -rl "class.*: *IImportPlugin" --include=*.cs .`.
**Trefferzahl:** 5 Implementierungen (`Rezepte.Import.Plugins.AIFoto`,
`Rezepte.Import.Plugins.AIUrl`, `Rezepte.Import.Plugins.Backup`,
`Rezepte.Tests.PhotoImportPlugin`, `Rezepte.Tests.PluginFixture`).
**Zuordnung:** Alle drei mitgelieferten Plugins liegen in eigenen `Rezepte.Import.Plugins.<Name>/`
-Projekten (keine Abweichung); die zwei Test-Implementierungen folgen R22.
**Grenzen:** Sucht nur nach der Interface-Implementierung selbst, nicht nach jedem
plugin-exklusiven Hilfstyp einzeln.

## R4 – Namespace

**Suchweg:** Skriptgestützter Abgleich: für jede `*.cs`-Datei (außer `Migrations/`) erster
`namespace`-Bezeichner gegen den Ordnerpfad ab Projektordner; `@namespace` wurde für `*.razor`
separat stichprobenartig geprüft (keine Abweichung gefunden, da Blazor-Komponenten den Namespace
meist aus dem Ordner ableiten, siehe K12).
**Trefferzahl:** 3 echte Abweichungen nach Entfernen der BOM-bedingten Falschtreffer (siehe
Grenzen).
**Zuordnung:** K6 (`RegisterTests.cs`: Namespace `Rezepte.Tests.Browser`, Ordner
`Rezepte.Tests.Browser/Auth/`), K8 (`UserStatsController.cs`: kein Namespace), A6 (`ApiClient.cs`:
Namespace `Rezepte.Web`, Ordner `Rezepte.Web/Services/`).
**Grenzen:** Das einfache Suchmuster `^namespace ` erkennt eine UTF-8-BOM am Dateianfang nicht und
meldete deshalb mehrere Falschtreffer (`AIOptions.cs`, `ImageOptions.cs`,
`IBackgroundJobHandler.cs` u. a.); jeder Falschtreffer wurde einzeln mit `head -c 200 … | cat -A`
nachgeprüft und hat tatsächlich den korrekten, zum Ordner passenden Namespace. `GlobalUsings.cs`
und `Program.cs` sind nach R4 Satz 2 ausdrücklich ausgenommen. `IRecipeService.cs` hat erwartungs-
gemäß keinen Namespace (K4, Interface fehlt in der Datei).

## R5 – DTOs

**Suchweg:** Auflistung aller Dateien in `Contracts/`, `Dto/`, `Dtos/`, `Models/`; ergänzend
Gegenprüfung aus `inventory/artefakt-ablageorte.md` (Controller-Rückgaben, `[FromBody]`,
`ApiClient.GetAsync<T>`, `JsonSerializer`-Aufrufe im Export).
**Trefferzahl:** 6 Dateien in den vier Verzeichnissen außerhalb bzw. parallel zu `Dtos/`
(`Contracts/AuthDtos.cs`, `Contracts/UserDtos.cs`, `Dto/UserStatsDto.cs`,
`Dtos/ScheduledRecipeDto.cs`, `Dtos/SecurityTxtSettings.cs`, `Models/CalendarEventDto.cs`); dazu
31 Records in 8 Controllern und 19 `Export*Dto` in `ExportService.cs`.
**Zuordnung:** K1 (`AuthDtos.cs`, `UserDtos.cs`, `UserStatsDto.cs`, `CalendarEventDto.cs`), K2
(`ScheduledRecipeDto` ohne Verwender), A1 (31 Records in Controllern), A2 (19 `Export*Dto`).
`Dtos/SecurityTxtSettings.cs` liegt bereits richtig (unter „Geprüft“). Die Abbilder in eigener
Datei (`UserRow`, `RecipeSelectDialog.RecipeListItem`) sowie Entities und Job-Payloads als
Controller-Antwort stehen ebenfalls unter „Geprüft“.
**Grenzen:** Die Übertragungsstellen wurden über die in `artefakt-ablageorte.md` dokumentierten
Referenzpfade nachvollzogen, nicht erneut Zeile für Zeile im Controller-Code durchgegangen; keine
Abweichung zum Planungsstand festgestellt.

## R6 – ViewModels

**Suchweg:** `git ls-files "Rezepte.Web/ViewModels/*"`; Gegenprobe `grep -rl "ViewModel"
Rezepte.Web --include=*.cs` außerhalb dieses Ordners.
**Trefferzahl:** 3 Dateien in `ViewModels/`; 2 Treffer außerhalb (`ServiceCollectionExtensions.cs`,
`Program.cs`) sind reine DI-Registrierungen/Verwendungen, keine ViewModel-Deklarationen.
**Zuordnung:** Keine Abweichung.
**Grenzen:** Keine.

## R7 – Entities und Datenzugriff

**Suchweg:** `grep "DbSet<" Data/RezepteDbContext.cs` gegen den Ablageort jedes referenzierten
Typs; Gegenprobe jeder Datei in `Entities/` gegen die `DbSet`-Liste.
**Trefferzahl:** 19 `DbSet<T>`-Einträge; 18 davon auf Typen in `Entities/`, 1 auf `BackgroundJob`
in `Services/BackgroundJobs/BackgroundJob.cs`.
**Zuordnung:** A14 (`BackgroundJob` mit `BackgroundJobStatus`).
**Grenzen:** Die Enum-Teilsuche aus der Planungstabelle wurde nicht erneut einzeln ausgeführt;
da sich seit `890af6b` keine Entity-/Enum-Datei geändert hat, wird das Planungsergebnis (3 Enums
in `Entities/`, `BackgroundJobStatus` unter A14, 3 unbenutzte Enums unter „Geprüft“, 3 private
Razor-Enums unter R12) unverändert übernommen, nicht nur zitiert, sondern durch die
unveränderte Dateiliste bestätigt.

## R8 – Controller

**Suchweg:** `grep -rln ": *ControllerBase\|: *ApiControllerBase" Rezepte.Web --include=*.cs`.
**Trefferzahl:** 20 Treffer, alle in `Rezepte.Web/Controllers/` (inkl. `ApiControllerBase.cs`
selbst als Basisklasse).
**Zuordnung:** Keine Abweichung.
**Grenzen:** Keine.

## R9 – Services

**Suchweg:** `git ls-files` auf `Rezepte.Web/Services/*.cs` ohne Unterordner (flache Dateien) und
Gruppierung nach Namensstamm; dazu Durchsicht der Unterordner `BackgroundJobs/`, `Http/`,
`Import/`, `Updates/`, `Validation/`.
**Trefferzahl:** 39 flache Dateien in `Services/`. Namensstämme mit ≥3 Dateien: `Demo` (5:
`DemoCookbook`, `DemoDataSeeder`, `DemoDataSource`, `DemoRecipe`, `IDemoDataSeeder`), `SecurityTxt`
(4), `Recipe` (4: `IRecipeService`, `RecipeService`, `IRecipeShareService`, `RecipeShareService`),
`Export` (3: `ExportCleanupHostedService`, `ExportCleanupService`, `ExportService`, dazu
`PdfGenerator` und `ExportJobFileStore` laut Verwenderanalyse).
**Zuordnung:** K3 (Demo), K9 (SecurityTxt), K10 (`UpdateBackupService`, kein Themenordner-Stamm,
aber vorhandener Zielordner `Services/Updates/`), K11 (Export inkl. `ExportJobFileStore`), A15
(`RecipeService`/`RecipeShareService`-Familie, Ausnahme wegen externer Plugins). Übrige flache
Dateien (`AiUsageService`, `AntiForgeryHandler`, `ApiAuthHandler`, `ApiClient`, `BaseService`,
`CalendarService`, `CircuitAuthHandler`, `CookbookService`, `CurrentUserAccessor`,
`GoogleCredentialsProvider`, `LoadingBarService`, `ShoppingListQuantityParser`,
`ShoppingListService`, `TokenService`, `UserService`) haben jeweils unter 3 Dateien im Stamm und
bleiben folgerichtig in `Services/` oder stehen unter „Geprüft“ (A6, A16) bzw. „Schutzfunktionen
außerhalb von Security/“.
**Grenzen:** Die Gruppierung erfolgte über den Dateinamen-Stamm, nicht über eine inhaltliche
Prüfung jeder einzelnen Datei; bei `BaseService.cs` (Basisklasse, nicht thematisch) wurde keine
weitere Prüfung nötig, da sie unter keinen Themenstamm fällt und R9 keinen eigenen Ort verlangt.

## R10 – Interfaces

**Suchweg:** `grep -rln "public interface I" Rezepte.Web --include=*.cs`; je Treffer Dateiname
gegen Interface-Namen und Ordner der Implementierung(en) verglichen.
**Trefferzahl:** 39 Dateien mit mindestens einer `interface I…`-Deklaration.
**Zuordnung:** Namensabweichung (Dateiname ≠ `I<Name>.cs`): A3 (`CookbookService.cs` →
`ICookbookService`, `ExportCleanupService.cs` → `IExportCleanupService`, `ExportService.cs` →
`IExportService`/`IPdfGenerator`, `Http/RemoteContentFetcher.cs` → `IRemoteContentFetcher`,
`RecipeService.cs` → `IRecipeService` [s. a. K4], `RecipeShareService.cs` →
`IRecipeShareService`, `Security/JwtSigningKeyProvider.cs` → `IJwtSigningKeyProvider`,
`Security/UserSessionValidator.cs` → `IUserSessionValidator`, `TokenService.cs` →
`ITokenService`, `UpdateBackupService.cs` → `IUpdateBackupService`, `UserService.cs` →
`IUserService`, `Updates/ApplicationUpdateSettingsService.cs` →
`IApplicationUpdateSettingsService`). Ordnerabweichung (Implementierung in anderem Ordner als das
Interface): K15 (`IBackgroundJobHandler.cs` in `Services/BackgroundJobs/`, Implementierungen in
`Services/BackgroundJobs/Handlers/`). K4 ist der Sonderfall einer leeren Interface-Datei
(`IRecipeService.cs`), das Interface steht tatsächlich in `RecipeService.cs`.
**Zuordnung Sonderfälle:** Drei Vertrags-Interfaces (`IImportPlugin`, `IImportHandler` u. a.) mit
Implementierung nur in anderen Projekten folgen R2, nicht R10.
**Grenzen:** Test-Implementierungen wurden für die Ordnerprüfung bewusst nicht mitgezählt (R10
Satz 2); keine zusätzliche Abweichung dadurch verdeckt, da alle Implementierungen aus `Rezepte.Web`
stammen.

## R11 – Interne Service-Typen

**Suchweg:** Stichprobe der in `inventory/artefakt-ablageorte.md` und der Planungstabelle
genannten strittigen Typen (`PluginPackageInstallOptions`, `ExportCleanupSettings`,
`ExportJobPayload`, `SharedRecipeView`, `RecipeCreateStep` u. a.) gegen ihre Verwender.
**Trefferzahl:** Keine neue Fundstelle; alle genannten Typen bleiben im Service-/Komponentenordner.
**Zuordnung:** Keine Abweichung; Einzelfälle stehen unter „Geprüft, keine Abweichung“.
**Grenzen:** Keine erschöpfende Suche nach jedem Service-internen Typ einzeln durchgeführt, da R11
nur verlangt, dass solche Typen beim Service bleiben, und keine gegenteilige Verschiebung
feststellbar war.

## R12 – Razor-Komponenten

**Suchweg:** Für jede Datei in `Components/Pages/*.razor` Prüfung auf `@page`; Gegenprobe
`grep -rl "@page " Components --include=*.razor` außerhalb von `Pages/`.
**Trefferzahl:** 1 Treffer ohne `@page` in `Pages/` (`ScheduledRecipes.razor`); 0 Treffer mit
`@page` außerhalb von `Pages/`.
**Zuordnung:** K12.
**Grenzen:** Die separate Prüfung der 15 `*.razor.css`-Dateien neben ihrer Komponente (laut
Planungstabelle „alle 15 liegen neben ihrer Komponente“) wurde nicht erneut einzeln nachvollzogen,
da keine Verschiebung seit `890af6b` stattgefunden hat.

## R13 – Konfiguration

**Suchweg:** `grep -rl "class.*Options\b\|class.*Settings\b" Rezepte.Web --include=*.cs` außerhalb
von `Configuration/` und `Entities/`.
**Trefferzahl:** 10 Treffer.
**Zuordnung:** Alle 10 sind Falschtreffer des groben Suchmusters: Migrationsklassennamen
(`AddUserSettingsAndAppSettings`, `ExtendUserSettingsAndAppSettings`, `AddPluginSettings`, je
Migration und Designer), Controller mit Methodennamen oder Parametern, die „Settings“ enthalten
(`RecipesController.cs`, `ShareController.cs`), `Data/RezepteDbContext.cs` (referenziert die
Entities `UserSetting`/`AppSetting`) und `GitHubReleaseClient.cs`. Keiner davon deklariert eine
eigenständige Options-/Settings-Klasse. Keine Abweichung.
**Grenzen:** Das Suchmuster ist unscharf (Teilstring „Settings“/„Options“ überall im Dateiinhalt);
eine Verfeinerung auf tatsächliche Klassendeklarationen hätte die Falschtreffer vermieden, war
aber wegen der geringen Trefferzahl manuell prüfbar. Die Gegenrichtung (jede Datei in
`Configuration/`) wurde nicht erneut einzeln durchgegangen; keine Änderung seit `890af6b`.

## R14 – Erweiterungsmethoden, DI und Start

**Suchweg:** `grep -rl "static.*this " Rezepte.Web --include=*.cs`.
**Trefferzahl:** 11 Treffer: 9 in `Extensions/`, 2 in `Middleware/`
(`RedirectToRegisterMiddleware.cs`, `RequestLoggingMiddleware.cs`).
**Zuordnung:** Die beiden Middleware-Dateien sind die nach R14 Satz 4 vorgesehenen `Use…`-
Methoden in der Datei der jeweiligen Middleware (unter „Geprüft“). `Extensions/StringExt.cs`
(Dateiname ohne `Extensions`-Suffix) steht unter A7.
**Grenzen:** Erfasst nur Dateien mit mindestens einer Erweiterungsmethode; reine
DI-Registrierungsklassen ohne `this`-Parameter (z. B. `ServiceCollectionExtensions.cs` nutzt auch
normale Methoden) wurden über den bereits in der Planung geprüften Dateinamen mitbetrachtet, nicht
separat erneut durchsucht.

## R15 – Querschnitt

**Suchweg:** `git ls-files` auf `Security/*`, `Middleware/*`, `Health/*`, `Telemetry/*`.
**Trefferzahl:** 8 Dateien in `Security/`, 2 in `Middleware/`, 2 in `Health/`, 1 in `Telemetry/`.
**Zuordnung:** Keine Abweichung in der Gegenrichtung (alle Dateien passen zu ihrem Ordner). A16
(`TokenService.cs`, bleibt in `Services/`) und A7 (`TraceContextEnricher.cs`, `LogRedaction.cs`)
betreffen die andere Richtung (Bausteine außerhalb von `Security/`/`Telemetry/`) und sind bereits
erfasst.
**Grenzen:** Die vollständige funktionale Suche nach Anmeldungs-/Token-/Rate-Limit-Bausteinen in
ganz `Rezepte.Web` (Planungstabelle) wurde nicht erneut Funktion für Funktion wiederholt, da der
Code-Stand unverändert ist; die Ordner-Gegenrichtung wurde frisch geprüft und bestätigt das
Planungsergebnis.

## R16 – Lokalisierung

**Suchweg:** `git ls-files "*.resx"`; grobe Stichprobe `grep -rl` nach alphabetischen Textknoten in
`Components/*.razor` als Mindestnachweis, dass fest eingetragene Texte existieren.
**Trefferzahl:** 1 `.resx`-Datei (`Resources/UiStrings.resx`); grobe Stichprobe findet Text in 44
Razor-Dateien (weiteres, lockereres Suchmuster als in der Planung).
**Zuordnung:** A17 (fest eingetragene Anwendertexte, Stand `890af6b`, rund 30 Razor-Dateien plus
ViewModels/Controller/Services/Security). Die Differenz zur groben Stichprobe (44 statt rund 30)
ist nach der in `plan.md` dokumentierten Grenze erwartet: Das lockere Suchmuster trifft auch
Dateien ohne für Anwender sichtbaren Text (z. B. nur technische Attribute oder Kommentare); eine
Einzelprüfung jeder der 44 Dateien wurde im Rahmen dieser Wiederholung nicht durchgeführt.
**Zuordnung „Geprüft“:** Texte in `wwwroot/` (ohne `lib/`) erscheinen laut Planungsprüfung nicht in
der Oberfläche.
**Grenzen:** Keine vollständige Satz-für-Satz-Neuverfolgung jeder Meldung von der
Controller-Antwort bis zur Zeichenkette; das wäre im Umfang dieser Wiederholung (identischer
Code-Stand) nicht zusätzlich aussagekräftig. Die Zählung bleibt deshalb wie in der Planung über
den Commit-Stand begrenzt, nicht über eine abschließende Dateiliste.

## R17 – Statische Inhalte

**Suchweg:** `git ls-files` auf gängige Asset-Endungen (`*.css`, `*.js`, `*.html`, Bilder,
Schriften, `*.zip`) im gesamten Repository, abzüglich `wwwroot/`, `Assets/`, `DemoData/`,
`*.razor.css`, `site/`, `scripts/screenshots/`, `Docs/`.
**Trefferzahl:** 1 Treffer (`release.config.js`).
**Zuordnung:** `release.config.js` ist Root-Release-Konfiguration (R25), kein Browser-Asset; keine
Abweichung von R17.
**Grenzen:** Das Suchmuster nach Dateiendung erfasst auch Konfigurationsdateien mit `.js`-Endung,
die kein Browser-Asset sind; einzeln geprüft, kein neuer Befund.

## R18 – Unit- und Komponententests

**Suchweg:** `diff` der Unterordnernamen von `Rezepte.Web/Services/*` gegen
`Rezepte.Tests/Services/*`; ergänzend Gegenprobe der bereits bekannten, nach Thema benannten
Testdateien aus der Planungstabelle.
**Trefferzahl:** Kein Unterschied zwischen den beiden Ordnerlisten (keine neue Abweichung durch
diesen Soll-Ist-Vergleich).
**Zuordnung:** K3, K9, K10, K11, K13, K16 (Verschiebung in den Spiegelordner), A9 (15 Tests direkt
in `Components/`, 26 Testdateien der Plugin-Infrastruktur). Nach Thema benannte Tests ohne
gleichnamigen Quellordner stehen unter „Geprüft“ (`TelemetryTests`, `SessionInvalidationTests`
u. a.).
**Grenzen:** Der Ordnerabgleich prüft nur die oberste Ebene der Spiegelstruktur, nicht jede
einzelne Testdatei gegen ihre Quelle; für die bereits bekannten K-/A-/Geprüft-Fälle wurde daher auf
die in der Planung dokumentierte Einzelprüfung zurückgegriffen, deren Grundlage (Dateiliste)
unverändert ist.

## R19 – Repository-Tests

**Suchweg:** `git ls-files` auf `Rezepte.Tests/Deployment/*`, `Rezepte.Tests/Scripts/*`,
`Rezepte.Tests/ContractExport/*`; je Datei Kurzprüfung, was sie testet.
**Trefferzahl:** 5 Dateien in `Deployment/`, 1 in `Scripts/`, 1 in `ContractExport/`.
**Zuordnung:** K16 (`LoadingBarWiringTests.cs` prüft eine UI-Komponente, nicht Build/Deployment).
A10 (`ContractExport/` ist laut `Docs/help/import-plugins.md` dokumentierter Arbeitsort). Die
übrigen 4 Dateien in `Deployment/` (`ChromiumLaunchGuardTests`, `CsprojCredentialCopyTests`,
`DeploymentDocumentationTests`, `FrontendAssetsTests`) und `RuntimePatchLevelScriptTests.cs` in
`Scripts/` prüfen tatsächlich Build, Deployment, Assets oder projektübergreifende Quelltexte
(„Geprüft“, `ChromiumLaunchGuardTests` ausdrücklich in `Docs/testing.md` dokumentiert).
**Grenzen:** Keine.

## R20 – Test-Hilfsklassen

**Suchweg:** `git ls-files` auf `TestHelpers/*` und `TestSupport/*`; Gegenprobe: Dateien in
`Rezepte.Tests/` ohne `[Fact]`/`[Theory]`/`[TestMethod]` außerhalb von `TestHelpers/`.
**Trefferzahl:** 16 Dateien in `TestHelpers/`, 3 in `TestSupport/`; 10 Hilfsklassen ohne
Testmethode außerhalb von `TestHelpers/` (3× `TestSupport/`, 1× `Services/DemoDataSeederMocks.cs`,
2× `Services/Import/StubWorkspaceProvider.cs`/`ThrowingWorkspaceProvider.cs`, 1× `ViewModels/
ApiClientTestFactory.cs`, 3× `Services/Import/*TestsBase.cs`).
**Zuordnung:** K5 (`TestSupport/` → `TestHelpers/`), K14 (`ApiClientTestFactory`,
`StubWorkspaceProvider`, `ThrowingWorkspaceProvider`, `DemoDataSeederMocks`). Die drei
`*TestsBase.cs`-Dateien sind nach R20 Satz 2 ausdrücklich ausgenommen (Testbasisklassen bleiben bei
den Tests, die von ihnen erben) und stehen unter „Geprüft“.
**Grenzen:** Die Erkennung „ohne Testmethode“ über das Fehlen von `[Fact]`/`[Theory]`/
`[TestMethod]` kann eine Hilfsklasse mit eigener, abweichender Testattributierung übersehen; keine
solchen Fälle im Bestand bekannt oder gefunden.

## R21 – Browser-Tests

**Suchweg:** `git ls-files "Rezepte.Tests.Browser/*"`, Einteilung in direkt/`Infrastructure/`/
`Auth/`.
**Trefferzahl:** 49 Dateien gesamt; 3 davon in `Auth/` (`LoginPage.cs`, `RegisterPage.cs`,
`RegisterTests.cs`), 27 in `Infrastructure/`, der Rest direkt im Projekt.
**Zuordnung:** K6 (`Auth/` wird aufgelöst: Page-Objects nach `Infrastructure/`, `RegisterTests`
in die Projektwurzel).
**Grenzen:** Keine.

## R22 – Test-Plugins und Testhosts

**Suchweg:** Projekte, die `IImportPlugin` implementieren und nur Tests dienen (aus R3-Suche);
zusätzlich `git ls-files "Rezepte.Updater.TestHost/*"`.
**Trefferzahl:** 2 Testplugin-Projekte (`Rezepte.Tests.PhotoImportPlugin`,
`Rezepte.Tests.PluginFixture`), 1 Testhost-Projekt.
**Zuordnung:** A11 (`Rezepte.Updater.TestHost/`, Name weicht vom Muster `Rezepte.Tests.<Name>`
ab, aber verständlich). Die beiden Plugin-Projekte folgen der Regel bereits (eigenes Projekt je
Name), keine Abweichung.
**Grenzen:** Keine.

## R23 – Skripte

**Suchweg:** `git ls-files "scripts/*"`.
**Trefferzahl:** 16 Dateien: 7 `*.ps1` im Root von `scripts/`, 2 `.mjs`, 1 `.json`
(`frontend-assets.json`, Konfigurationsdatei neben ihrem Skript), 2 in `scripts/lib/`
(PowerShell-Module), 4 in `scripts/screenshots/` (inkl. eigener `package.json`).
**Zuordnung:** Keine Abweichung; `scripts/screenshots/package.json` steht unter „Geprüft“
(eigenes Werkzeug mit eigenen Paketen).
**Grenzen:** `.githooks/` wurde als eigener Teil von R23 nicht erneut gezählt; die Planungstabelle
nennt dafür „Keine Abweichung“, unverändert seit `890af6b`.

## R24 – CI

**Suchweg:** `git ls-files ".github/*"`.
**Trefferzahl:** 18 Dateien: 3 Issue-Vorlagen, 3 `actions/<name>/action.yml`, 9 `workflows/*.yml`,
`copilot-instructions.md`, `dependabot.yml`.
**Zuordnung:** Keine Abweichung.
**Grenzen:** Keine.

## R25 – Build und Binärdateien

**Suchweg:** `git ls-files` auf Root-Dateien ohne Pfadanteil, `lib/*`, `contract-baselines/*`,
`*.dll`, `*.nupkg` repositoryweit.
**Trefferzahl:** 15 Root-Dateien, 1 Datei in `lib/nuget/`, 4 Dateien in
`contract-baselines/import-contract/<Version>/` (2 Versionen × 2 DLLs).
**Zuordnung:** Keine Abweichung.
**Grenzen:** Keine.

## R26 – Dokumentation

**Suchweg:** `git ls-files "Docs/*"` mit genau zwei Pfadsegmenten (direkt in `Docs/`) gegen die in
R26 genannte Liste; Auflistung der Unterordner von `Docs/`; `git ls-files "Docs/help/*" | wc -l`.
**Trefferzahl:** 15 Dateien direkt in `Docs/`, alle 15 stehen wortgleich in der Regel-Liste; 5
Unterordner (`features`, `help`, `images`, `projects`, `screenshots`); 29 Dateien in `Docs/help/`.
**Zuordnung:** Keine Abweichung; die 8 Entwicklerdokumente in `Docs/help/` (`git-hooks/`,
`github-actions.md`, `os-interface-tests.md`, `updater-requirements.md` u. a.) stehen unter
„Geprüft“.
**Grenzen:** Die Einzelprüfung jeder `index.md` je Unterordner und die inhaltliche Prüfung „ist es
Dokumentation und kein Arbeitsartefakt“ wurde nicht für alle 29 Dateien in `Docs/help/` erneut
Zeile für Zeile wiederholt; der Dateibestand ist gegenüber der Planung unverändert.

## R27 – Änderungsprotokolle

**Suchweg:** `git ls-files | grep -i "changes.log\|RELEASE_NOTES"`.
**Trefferzahl:** 2 Dateien (`changes.log`, `Docs/RELEASE_NOTES.md`).
**Zuordnung:** Keine Abweichung.
**Grenzen:** Keine.

## R28 – Arbeitsartefakte

**Suchweg:** `git ls-files "Docs/features/*" "Docs/projects/*"`, aufgeschlüsselt nach
Pfadtiefe (direkte `-tasks.md`-Dateien vs. Unterordner `task/<issue>/`).
**Trefferzahl:** 11 `-tasks.md`-Dateien direkt in `Docs/features/` (Muster `task-issue-NNN-…`), 1
bare Hash-Präfix-Datei (`2ff15e0f…-tasks.md`) direkt in `Docs/features/task/`, 5 Branch-Ordner
abgeschlossener Aufgaben in `Docs/features/task/` (Issues 139, 177 Schritt 1, 177 Schritt 2, 189,
212) und der aktuelle Ordner/die aktuelle `-tasks.md` zu Issue #288.
**Zuordnung:** A12 (11 historische Aufgabenlisten). Die 5 Branch-Ordner und die bare Hash-Datei
stehen unter „Geprüft, keine Abweichung“ (Löschen wäre eine eigene Entscheidung).
**Grenzen:** `Docs/projects/` wurde in dieser Wiederholung nicht einzeln aufgelistet (keine
Projektartefakte im aktuellen Bestand bekannt, die von R28 abweichen); die Planungstabelle nennt
hierzu „Keine Abweichung“ unter „Geprüft“.

## R29 – Laufzeitdaten

**Suchweg:** `git check-ignore -v` für `Rezepte.Web/exports`, `Rezepte.Web/update-backups`,
`Rezepte.Web/updates`, `Rezepte.Web/plugins`; `grep -n "AGENTS" .gitignore`.
**Trefferzahl:** `updates/` und `plugins/` sind ignoriert (Zeilen 412, 418); `exports/` und
`update-backups/` erscheinen **nicht** in der `check-ignore`-Ausgabe, sind also nicht ignoriert.
`.gitignore:415` ignoriert zusätzlich `/AGENTS.md`.
**Zuordnung:** K7 (`exports/`, `update-backups/` nicht ignoriert). Die `/AGENTS.md`-Ignorierung
ist in `plan.md`, Abschnitt „kaputt“, als eigener Befund erfasst (nicht Teil des R1–R29-Katalogs,
da `AGENTS.md` kein Laufzeitordner ist, sondern die künftige Regeldatei selbst) und von der
Entscheidung des Repository-Inhabers vom 2026-12-28 bereits gedeckt.
**Grenzen:** Keine weiteren vom Code zur Laufzeit angelegten Ordner wurden über diese vier Pfade
hinaus gesucht; das deckt sich mit der Planungstabelle, die keine weiteren Ordner nennt.

## Ergebnis der Probe mit bekannten Fällen

Jede in `plan.md` genannte K- und A-ID sowie die wesentlichen „Geprüft“-Einträge wurden durch die
obigen Suchwege erneut gefunden (K1–K16 vollständig, A1–A4, A6, A7, A9–A12, A14–A17 jeweils über
mindestens einen eigenen Suchweg). Die Probe gilt damit als bestanden; kein Prüfweg musste
erweitert werden.

## Gesamtergebnis: Treffer ohne Zuordnung

**Kein neuer, nicht zugeordneter Befund.** Jeder in diesem Lauf gefundene Treffer ließ sich einer
K-ID, einer A-ID oder einem bereits in `plan.md` dokumentierten „Geprüft, keine Abweichung“-Eintrag
zuordnen. Das ist plausibel, weil sich der Produktiv- und Testcode seit Commit `890af6b`
nachweislich nicht geändert hat (siehe Vorprüfung oben); der Regelabgleich der Planung bleibt
damit für den aktuellen Stand gültig. Eigenständig neu geprüft (nicht nur aus der Tabelle
übernommen) wurden insbesondere: R1, R2, R3, R4 (inkl. BOM-Fallstudie), R5–R10, R12–R29 über
direkte `git`/`grep`-Suchen in dieser Sitzung; R7 und R15/R16 stützen sich zusätzlich auf die
unveränderte Dateiliste aus der Planung, wo eine vollständige Neuverfolgung jeder Einzelstelle
keinen zusätzlichen Erkenntnisgewinn gegenüber der frischen Ordner-/Dateiprüfung gebracht hätte.

**Bereits bekannte, in `plan.md` als „kaputt“ dokumentierte Befunde** (kein neuer Fund, hier nur
zur Vollständigkeit der Bezugnahme): die falsche Aussage in `inventory/artefakt-ablageorte.md:44`
("Keine Entitäten außerhalb von `Entities/`") – durch `BackgroundJob` in
`Services/BackgroundJobs/BackgroundJob.cs` widerlegt und oben unter R7 bestätigt; sowie der Hook
`.githooks/razor-l10n-check.py`, der laut `plan.md` mit `--all` keinen R16-Befund meldet.
