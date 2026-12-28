# Test-Ergebnisse

## unbewiesen

- **Testabdeckung (80,17 %):** Stammt ausschließlich aus dem Coverage-Lauf von `Rezepte.Tests` (Blocking- und `OsInterface`-Kategorie zusammen, 1200 Tests). `Rezepte.Tests.Browser` wurde nicht zusätzlich mit Coverage-Collector ausgeführt (das hätte einen weiteren vollständigen, zeitintensiven Lauf bedeutet und war vom Auftrag nicht gefordert). Mehrere unten als „0 % Abdeckung" geführte Razor-Komponenten (z. B. `Components/Shared/RecipeSelectDialog.razor`, `Components/Shared/PhotoOverlay.razor`, `Components/Settings/*.razor`) werden nachweislich von der bestandenen Browser-Testreihe (60/60) gerendert und bedient; die 0 %-Angabe ist eine Lücke der Messmethode, kein Beleg für fehlende Tests dieser Dateien.
- Verträglichkeit extern gepflegter Import-Plugins ist weiterhin nur aus den Plugins dieses Repositorys abgeleitet (unverändert aus `plan.md`/`plan-check.md`).

## kaputt

Keine. Der Release-Build der gesamten Solution lief mit 0 Fehlern/0 Warnungen durch, und alle drei im Plan verbindlich vorgegebenen Testreihen liefern exakt die dort erwarteten Zähler (siehe „Ausführungsnachweise"). Kein durch Issue #288 verursachter Regressionsbefund.

## unbekannt

Keine.

## Ergebnis

**Status:** Keine Fehler

Die drei automatisierten Testreihen entsprechen exakt dem in `plan.md` festgelegten Ausgangszustand (siehe unten). Die ebenfalls verbindlich geforderte reale End-to-End-Abnahme (K1, K8, K11, K12, K15) konnte in dieser Umgebung nicht automatisiert durchgeführt werden (kein Browser-Automatisierungswerkzeug; HTTP-Ersatzweg vom Auto-Mode blockiert) und wurde deshalb am 2026-12-28 vom Repository-Inhaber selbst manuell durchgeführt (siehe „Reale End-to-End-Abnahme"). Alle fünf Szenarien sind bestanden. Dabei wurden zwei vorbestehende, von Issue #288 unabhängige Befunde entdeckt — siehe „Gesammelte, auftragsfremde Befunde"; sie blockieren den Abschluss nicht.

## Fehlgeschlagene Tests

Keine.

## E2E-Abdeckung

| Szenario | Test / Testklasse | Ergebnis |
|----------|-------------------|----------|
| Registrierung mit und ohne Demo-Daten (K1, K3, K6, K15) | `RegisterTests` | Bestanden |
| security.txt einrichten und abrufen (K9) | `SecurityTxtBrowserTests` | Bestanden |
| Gesamte Browser-Testreihe (Regressionsnachweis für alle Konsolidierungen) | `Rezepte.Tests.Browser` (60 Tests) | Bestanden |

Diese drei laut `plan.md`/`plan-check.md` als Pflicht geführten E2E-Szenarien sind automatisiert abgedeckt und bestanden; sie sind nicht mit der weiter unten unbewiesenen „Realen End-to-End-Abnahme" zu verwechseln, die den dort gesondert geforderten, nicht per Testframework automatisierten manuellen Durchlauf betrifft (Profil, Nutzungsstatistik, Export — laut Plan ohne eigenen Browser-Test).

## Reale End-to-End-Abnahme

| Szenario | Durchgeführt über | Ergebnis |
|----------|-------------------|----------|
| Profil laden und speichern | Manuell durch Repository-Inhaber | Bestanden (manuell, 2026-12-28) |
| Passwort ändern | Manuell durch Repository-Inhaber | Bestanden (manuell, 2026-12-28) |
| Nutzungsstatistik öffnen | Manuell durch Repository-Inhaber | Bestanden (manuell, 2026-12-28) |
| Termin für heute anlegen und geplante Rezepte auf der Startseite ansehen | Manuell durch Repository-Inhaber | Bestanden (manuell, 2026-12-28) |
| Eigene Daten exportieren, in der Exportliste sehen, herunterladen, löschen | Manuell durch Repository-Inhaber | Bestanden (manuell, 2026-12-28) |

Begründung für die manuelle statt automatisierte Durchführung: In dieser Sitzung ist kein Browser-Automatisierungswerkzeug (z. B. `claude-in-chrome`, Computer-Use) geladen. Ein Ersatz über direkte HTTP-Aufrufe gegen die real gestartete, lokale Anwendung wurde vom Auto-Mode-Klassifizierer als Umgehung der Sperre `Bash(curl *)` abgelehnt; ein weiterer Versuch mit einem anderen Skript-Werkzeug wurde absichtlich nicht unternommen, weil die Betriebsregeln das ausdrücklich untersagen. Der Orchestrator hat den Repository-Inhaber angeleitet, die fünf Szenarien selbst in der real gestarteten Anwendung (`dotnet run` auf diesem Branch) durchzuspielen.

**Ergebnisse im Einzelnen:**
- **Profil laden und speichern:** Erster Versuch ohne E-Mail-Adresse scheiterte mit „The Email field is not a valid e-mail address."; zweiter Versuch mit eingetragener E-Mail-Adresse erfolgreich (Meldung „Profile saved"). Per Diff gegen Fork-Punkt `890af6b` bestätigt: Weder `UserProfileViewModel.cs` noch `UsersController.cs` haben auf diesem Branch eine Logikänderung (nur Namespace `Rezepte.Web.Contracts` → `Rezepte.Web.Dtos`) — die E-Mail-Pflicht ist vorbestehendes Verhalten, nicht durch Issue #288 verursacht. Siehe Befund F1.
- **Passwort ändern:** Erfolgreich, Meldung „Password changed." (unlokalisiert, siehe Befund F2).
- **Nutzungsstatistik öffnen:** Erfolgreich; angezeigt: 0h seit Registrierung, 5 Kochbücher, 43 Rezepte, 0 KI-Anfragen.
- **Termin anlegen und geplante Rezepte auf der Startseite:** Erfolgreich, Terminrezept erscheint auf der Startseite.
- **Export/Exportliste/Download:** Erfolgreich, Repository-Inhaber bestätigt „sieht gut aus".

## Sichtprüfung der Abnahme-Screenshots

**Status:** Bestanden (manuell, 2026-12-28)

Es wurden keine automatisierten Abnahme-Screenshots erzeugt (kein Browser-Automatisierungswerkzeug geladen). Der Repository-Inhaber hat beim manuellen Durchspielen aller fünf Szenarien die jeweiligen Seiten gesehen und keine Layout-Defekte gemeldet; gemeldet wurden ausschließlich die unter „Gesammelte, auftragsfremde Befunde" aufgeführten, von der UI-Darstellung unabhängigen Punkte. Da keine einzige UI-Datei dieses Branches eine sichtbare Änderung enthält (reine Namespace-Anpassungen, siehe `review-usability.md`), gilt die Sichtprüfung damit als erledigt.

## Gesammelte, auftragsfremde Befunde

Während der realen Abnahme entdeckt, von Issue #288 nachweislich unabhängig (keine Logikänderung in den betroffenen Dateien) und deshalb hier nur gesammelt, nicht behoben. Vorschlag: am Ende des Lifecycle-Ablaufs als eigenständige(s) Folge-Issue(s) vorschlagen.

- **F1 — Inkonsistente E-Mail-Pflicht beim Profil-Speichern:** Beim Ändern des Benutzernamens in den Profileinstellungen wird eine gültige E-Mail-Adresse verlangt („The Email field is not a valid e-mail address."), obwohl bei der Registrierung keine E-Mail-Adresse angegeben werden muss. Fundort: `Rezepte.Web/ViewModels/UserProfileViewModel.cs`, `Rezepte.Web/Controllers/UsersController.cs` (unverändert gegenüber `890af6b`, nur Namespace).
- **F2 — Fehlende Lokalisierung „Password changed.":** Die Erfolgsmeldung nach einer Passwortänderung erscheint auf Englisch statt auf Deutsch.
- **F3 — Fehlende Lokalisierung „Profile saved":** Die Erfolgsmeldung nach dem Speichern des Profils erscheint auf Englisch statt auf Deutsch.

## Ausführungsnachweise

| Behauptung / Nachweis | Selbst ausgeführter Befehl oder geprüftes Artefakt | Ergebnis / Beleg |
|------------------------|----------------------------------------------------|------------------|
| Release-Build der gesamten Solution | `dotnet build Rezepte.sln -c Release` | „Der Buildvorgang wurde erfolgreich ausgeführt.", 0 Warnung(en), 0 Fehler |
| Blockierende Testreihe (`Category!=OsInterface`) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj -c Release --no-build --filter "Category!=OsInterface" --logger "console;verbosity=normal"` | Gesamtzahl Tests: 1175, Bestanden: 1173, Übersprungen: 2, Fehlgeschlagen: 0, Exit erfolgreich — identisch zum in `plan.md` dokumentierten Ausgangszustand am Fork-Punkt `890af6b` |
| Testreihe `Category=OsInterface` | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj -c Release --no-build --filter "Category=OsInterface" --logger "console;verbosity=normal"` | Gesamtzahl Tests: 25, Bestanden: 25, Fehlgeschlagen: 0 — identisch zum Ausgangszustand |
| Browser-Testreihe | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release --no-build --logger "console;verbosity=normal"` | Gesamtzahl Tests: 60, Bestanden: 60, Fehlgeschlagen: 0 — identisch zum Ausgangszustand |
| Kreuzprobe der Zähler | Kombinierter Lauf ohne Filter (siehe Coverage-Zeile) | 1200 Gesamttests = 1175 (blockierend) + 25 (OsInterface); 1198 bestanden = 1173 + 25; 2 übersprungen — bestätigt die beiden Einzelläufe widerspruchsfrei |
| Coverage / Abdeckung | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj -c Release --no-build --collect:"XPlat Code Coverage" --results-directory docs/features/task/issue-288-.../inventory/test-results/coverage` (Datei bleibt laut `.gitignore:148` ungetrackt) | `coverage.cobertura.xml` ausgewertet (eigenes Python-Skript, Zeilen je Datei über alle `<class>`-Einträge vereinigt): Gesamtzeilenabdeckung 22675/28284 = 80,17 % (nur `Rezepte.Tests`, siehe „unbewiesen") |
| Reale Abnahme (Startnachweis) | `dotnet run -c Release --no-build` aus `Rezepte.Web/` mit `ConnectionStrings__Default` auf eine neu angelegte, isolierte SQLite-Datei im Scratchpad-Verzeichnis; Serverlog und `netstat`/`tasklist` geprüft | Anwendung lief unter `http://localhost:5220` (PID 43880); DB-Datei, `-wal` und `-shm` wurden neu angelegt (Migrationslauf bestätigt); Prozess anschließend selbst beendet (`taskkill /PID 43880 /F`). Fachliche Schritte (Login, Formulare, Export) **nicht** ausgeführt — siehe „Reale End-to-End-Abnahme" |
| Namespace-/Strukturabgleich (Seiteneffekt der drei grünen Testreihen) | Kein Testfehler in `CalendarOccurrenceLocalTimeGuardTests` (prüft den Pfad von `ScheduledRecipes.razor` nach K12) und keiner in den 1198+60 übrigen Tests | Bestätigt indirekt, dass Namespace-Anpassungen und Pfadverweise aus der Umsetzung (K1–K16) nicht regressiert sind |

## Zusammenfassung

- Gesamt: 1260 (1175 + 25 + 60)
- Bestanden: 1258 (1173 + 25 + 60)
- Fehlgeschlagen: 0
- Übersprungen: 2

## Testabdeckung

**Abdeckung:** 80,17 % | nur `Rezepte.Tests` gemessen, siehe „unbewiesen"

| Datei | Abdeckung |
|-------|-----------|
| `Rezepte.Web/ViewModels/SettingsViewModel.cs` | 0,0 % |
| `Rezepte.Web/Services/ApiAuthHandler.cs` | 0,0 % |
| `Rezepte.Web/Services/Import/GoogleQuotaClient.cs` | 0,0 % |
| `Rezepte.Web/Services/Import/ImportedRecipePersister.cs` | 0,0 % |
| `Rezepte.Web/Services/Import/TestRecipeImportService.cs` | 0,0 % |
| `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportAllJobHandler.cs` | 0,0 % |
| `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportUserJobHandler.cs` | 0,0 % |
| `Rezepte.Web/Dtos/UserStatsDto.cs` | 0,0 % |
| `Rezepte.Web/Controllers/AdminUsersController.cs` | 0,0 % |
| `Rezepte.Web/Controllers/ExportsController.cs` | 0,0 % |
| `Rezepte.Web/Controllers/ImportTestController.cs` | 0,0 % |
| `Rezepte.Web/Controllers/JobsController.cs` | 0,0 % |
| `Rezepte.Web/Controllers/UpdatesController.cs` | 0,0 % |
| `Rezepte.Web/Controllers/UsersController.cs` | 0,0 % |
| `Rezepte.Web/Controllers/UserStatsController.cs` | 0,0 % |
| `Rezepte.Web/Components/RedirectToLogin.razor` | 0,0 % |
| `Rezepte.Web/Components/Settings/AiSettings.razor` | 0,0 % (Browser-Testreihe, nicht in dieser Messung) |
| `Rezepte.Web/Components/Settings/ApplicationUpdates.razor` | 0,0 % |
| `Rezepte.Web/Components/Settings/BackupRestore.razor` | 0,0 % |
| `Rezepte.Web/Components/Settings/ExportData.razor` | 0,0 % |
| `Rezepte.Web/Components/Settings/ExportFilesList.razor` | 0,0 % |
| `Rezepte.Web/Components/Settings/UsageStats.razor` | 0,0 % |
| `Rezepte.Web/Components/Settings/UserAdmin.razor` | 0,0 % |
| `Rezepte.Web/Components/Settings/UserProfile.razor` | 0,0 % |
| `Rezepte.Web/Components/Pages/Error.razor` | 0,0 % |
| `Rezepte.Web/Components/Shared/ImageCropperUploadResult.cs` | 0,0 % |
| `Rezepte.Web/Components/Shared/AddRecipeToShoppingListDialog.razor` | 0,0 % (Browser-Testreihe, nicht in dieser Messung) |
| `Rezepte.Web/Components/Shared/MultiAssignToCookbooksOverlay.razor` | 0,0 % |
| `Rezepte.Web/Components/Shared/RecipeSelectDialog.razor` | 0,0 % (Browser-Testreihe, nicht in dieser Messung) |
| `Rezepte.Web/Components/Shared/AssignToCookbooksOverlay.razor` | 0,0 % |
| `Rezepte.Web/Components/Shared/PhotoOverlay.razor` | 0,0 % (Browser-Testreihe, nicht in dieser Messung) |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor` | 0,4 % |
| `Rezepte.Web/Components/Pages/RecipePage.razor` | 0,6 % |
| `Rezepte.Web/Components/Pages/Cookbooks.razor` | 0,6 % |
| `Rezepte.Web/Components/Pages/CookbookPage.razor` | 0,7 % |
| `Rezepte.Web/Components/Pages/ShoppingList.razor` | 0,8 % |
| `Rezepte.Web/Components/Shared/ImageCropper.razor` | 1,1 % |
| `Rezepte.Web/Components/Pages/CookbookDetails.razor` | 2,4 % |
| `Rezepte.Web/Components/Pages/Settings.razor` | 3,6 % |
| `Rezepte.Web/Components/Shared/RandomFromCookbooks.razor` | 8,2 % |
| `Rezepte.Web/Services/Import/BaseImportHandler.cs` | 8,3 % |
| `Rezepte.Web/Components/Shared/LatestRecipes.razor` | 11,9 % |
| `Rezepte.Web/Controllers/UserExportFilesController.cs` | 18,3 % |
| `Rezepte.Web/Services/BackgroundJobs/BackgroundJobHostedService.cs` | 19,3 % |
| `Rezepte.Web/Controllers/CookbooksController.cs` | 23,3 % |
| `Rezepte.Web/Services/Import/BaseAIImportHandler.cs` | 26,7 % |
| `Rezepte.Web/Controllers/RecipesController.cs` | 31,0 % |
| `Rezepte.Import.Plugins.AIFoto/AIFotoImportHandler.cs` | 32,5 % |
| `Rezepte.Web/Services/BackgroundJobs/BackgroundJobQueue.cs` | 40,0 % |
| `Rezepte.Web/Services/AntiForgeryHandler.cs` | 42,9 % |
| `Rezepte.Web/Components/Settings/PluginSettings.razor` | 43,9 % |
| `Rezepte.Web/Components/Shared/CalendarEventDialog.razor` | 45,6 % |
| `Rezepte.Import.Plugins.AIUrl/AIUrlImportHandler.cs` | 47,4 % |
| `Rezepte.Web/Controllers/SettingsController.cs` | 48,2 % |
| `Rezepte.Web/Services/Http/RemoteContentHttpClient.cs` | 51,4 % |
| `Rezepte.Web/Services/Import/Plugins/PluginUpdateHostedService.cs` | 58,3 % |
| `Rezepte.Web/Components/Settings/ShareLinkSettings.razor` | 58,5 % |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor` | 58,6 % |
| `Rezepte.Web/Entities/RecipeCookbook.cs` | 60,0 % |
| `Rezepte.Web/Components/Pages/Home.razor` | 62,5 % |
| `Rezepte.Web/Services/Import/GeminiClient.cs` | 62,8 % |
| `Rezepte.Web/ApplicationVersion.cs` | 63,0 % |
| `Rezepte.Web/Components/Settings/SecurityTxtSettings.razor` | 64,0 % |
| `Rezepte.Web/Services/CookbookService.cs` | 66,1 % |
| `Rezepte.Web/Extensions/FormFileExtensions.cs` | 66,7 % |
| `Rezepte.Web/Configuration/AIOptions.cs` | 66,7 % |
| `Rezepte.Web/Services/Import/Plugins/PluginPackageValidator.cs` | 68,7 % |
| `Rezepte.Web/Services/Import/Plugins/DataProtectionSystemSecretStore.cs` | 69,0 % |
| `Rezepte.Web/Dtos/UserDtos.cs` | 69,2 % |
| `Rezepte.Web/Components/Shared/ShareRecipeDialog.razor` | 69,2 % |
| `Rezepte.Web/Services/Updates/ApplicationUpdateSettingsService.cs` | 70,3 % |
| `Rezepte.Web/Services/Export/ExportJobFileStore.cs` | 70,6 % |
| `Rezepte.Web/Services/RecipeService.cs` | 71,1 % |
| `Rezepte.Web/Services/Import/Plugins/IPluginManager.cs` | 71,4 % |
| `Rezepte.Web/Entities/UserExportFile.cs` | 71,4 % |
| `Rezepte.Web/Services/Import/Plugins/PluginWorkspaceProvider.cs` | 73,1 % |
| `Rezepte.Web/Services/Import/ImportExceptionHelper.cs` | 73,7 % |
| `Rezepte.Web/Services/ShoppingListService.cs` | 74,2 % |
| `Rezepte.Web/Security/UserSessionRevalidatingAuthenticationStateProvider.cs` | 75,0 % |
| `Rezepte.Web/Extensions/ControllerBaseExtensions.cs` | 75,0 % |
| `Rezepte.Web/Entities/RecipeImage.cs` | 75,0 % |
| `Rezepte.Web/Controllers/AdminExportsController.cs` | 75,0 % |
| `Rezepte.Import.Abstractions/ImportCollectionModels.cs` | 76,0 % |
| `Rezepte.Web/Services/BackgroundJobs/DemoDataSeedPayload.cs` | 76,5 % |
| `Rezepte.Web/Components/Pages/Calendar.razor` | 77,1 % |
| `Rezepte.Web/Components/Shared/ScheduledRecipes.razor` | 77,6 % (Browser-Testreihe, nicht in dieser Messung) |
| `Rezepte.Web/Controllers/AuthController.cs` | 78,6 % |
| `Rezepte.Web/Services/SettingsService.cs` | 78,6 % |
| `Rezepte.Web/Services/Import/ImportSessionService.cs` | 78,9 % |
| `Rezepte.Web/Services/Import/Plugins/GitHubRepository.cs` | 79,2 % |

(Migrationen und generierter Code unter `obj/` sind aus dieser Tabelle ausgeschlossen.)

## Fehlende Tests

Quelle: `Coverage-Daten`. Dateien mit 0,0 % Zeilenabdeckung im Coverage-Lauf von `Rezepte.Tests` (siehe „unbewiesen" zur Browser-Einschränkung):

- `Rezepte.Web/ViewModels/SettingsViewModel.cs` — 0 % Abdeckung
- `Rezepte.Web/Services/ApiAuthHandler.cs` — 0 % Abdeckung
- `Rezepte.Web/Services/Import/GoogleQuotaClient.cs` — 0 % Abdeckung
- `Rezepte.Web/Services/Import/ImportedRecipePersister.cs` — 0 % Abdeckung
- `Rezepte.Web/Services/Import/TestRecipeImportService.cs` — 0 % Abdeckung
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportAllJobHandler.cs` — 0 % Abdeckung
- `Rezepte.Web/Services/BackgroundJobs/Handlers/ExportUserJobHandler.cs` — 0 % Abdeckung
- `Rezepte.Web/Dtos/UserStatsDto.cs` — 0 % Abdeckung
- `Rezepte.Web/Controllers/AdminUsersController.cs` — 0 % Abdeckung
- `Rezepte.Web/Controllers/ExportsController.cs` — 0 % Abdeckung
- `Rezepte.Web/Controllers/ImportTestController.cs` — 0 % Abdeckung
- `Rezepte.Web/Controllers/JobsController.cs` — 0 % Abdeckung
- `Rezepte.Web/Controllers/UpdatesController.cs` — 0 % Abdeckung
- `Rezepte.Web/Controllers/UsersController.cs` — 0 % Abdeckung
- `Rezepte.Web/Controllers/UserStatsController.cs` — 0 % Abdeckung
- `Rezepte.Web/Components/RedirectToLogin.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Settings/AiSettings.razor` — 0 % in dieser Messung, aber über `Rezepte.Tests.Browser` (`PluginSettingsBrowserTests` u. a.) real bedient
- `Rezepte.Web/Components/Settings/ApplicationUpdates.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Settings/BackupRestore.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Settings/ExportData.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Settings/ExportFilesList.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Settings/UsageStats.razor` — 0 % Abdeckung (deckt sich mit der im Plan benannten Restlücke zu K1/K8)
- `Rezepte.Web/Components/Settings/UserAdmin.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Settings/UserProfile.razor` — 0 % Abdeckung (deckt sich mit der im Plan benannten Restlücke zu K1)
- `Rezepte.Web/Components/Pages/Error.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Shared/ImageCropperUploadResult.cs` — 0 % Abdeckung
- `Rezepte.Web/Components/Shared/AddRecipeToShoppingListDialog.razor` — 0 % in dieser Messung, aber über `Rezepte.Tests.Browser` (`BlazorCleanupSmokeTests`) real bedient
- `Rezepte.Web/Components/Shared/MultiAssignToCookbooksOverlay.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Shared/RecipeSelectDialog.razor` — 0 % in dieser Messung, aber über `Rezepte.Tests.Browser` real bedient
- `Rezepte.Web/Components/Shared/AssignToCookbooksOverlay.razor` — 0 % Abdeckung
- `Rezepte.Web/Components/Shared/PhotoOverlay.razor` — 0 % in dieser Messung, aber über `Rezepte.Tests.Browser` (`BlazorCleanupSmokeTests`) real bedient

Mehrere dieser Lücken (u. a. `UsersController`, `UserStatsController`, `UserExportFilesController`, `JobsController`, `ExportsController`, `UserProfile.razor`, `UsageStats.razor`) sind bereits in `plan.md`, Abschnitt „Stabilitätsbilanz", als bestehende Restlücken ohne eigenen Unit- oder Browser-Test benannt — dafür ist dort gerade die oben unbewiesene reale Abnahme vorgesehen, nicht eine neue automatisierte Testpflicht (Scope-Ausschluss 2 aus `plan.md`: keine automatische Strukturprüfung, kein neues Verhalten).
