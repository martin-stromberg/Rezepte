# Tasks: Bootstrap – Preskriptive Strukturkonvention erstellen und Bestand konsolidieren (Issue #288)

Aufgaben ab Nr. 11 sind gesperrt, bis der Repository-Inhaber über Regeltext und alle IDs entschieden hat und der Nachweis committet ist (Nr. 5 bis 10). Aufgaben mit einer ID (K1–K16) entfallen, wenn die ID nicht freigegeben wird; die Abweichung wird dann als Ausnahme in `AGENTS.md` aufgenommen.

Stand nach der Abschlussprüfung (2026-12-28): Alle 68 Aufgaben umgesetzt. Die Spalte „Testnachweis“ nennt den Test, der die Aufgabe absichert.

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Vorschlag (Phase A) | Regelabgleich R1–R29 nach dem Verfahren im Plan (ganzer Regeltext, nicht nur die Tabelle) über den gesamten Bestand wiederholen und neue Treffer in Teil 2 des Plans ergänzen | Erledigt | `structure-check.md`, Commit `27ad3d8` |
| 2 | Vorschlag (Phase A) | Ergebnis des Regelabgleichs in `structure-check.md` festhalten und mit dem ergänzten `plan.md` committen | Erledigt | Commit `27ad3d8` |
| 3 | Vorschlag (Phase A) | Analysebericht in der Sitzung als Text vorlegen | Erledigt | Vorgelegt in der Sitzung am 2026-12-28 |
| 4 | Vorschlag (Phase A) | Regelabschnitt und Abweichungsliste vollständig in der Sitzung vorlegen | Erledigt | Vorgelegt in der Sitzung am 2026-12-28 |
| 5 | Freigabe (Gate) | Ausdrückliche Entscheidung des Repository-Inhabers zu Regeltext und allen 30 IDs (K1–K16, A1–A4, A6, A7, A9–A12, A14–A17) in der Sitzung einholen | Erledigt | „alles wie vorgeschlagen“, 2026-12-28 |
| 6 | Freigabe (Gate) | `approval.md` mit den drei Statusfeldern im Kopf (Gesamtstatus, Stand, „F3 und F4 ausführen – offen bis zum Löschen“), Datum, Quelle (Sitzung), Wortlaut, genauem Regeltext und Entscheidung je ID anlegen; offene IDs als gesperrt führen | Erledigt | `approval.md`, Commit `43a05f0` |
| 7 | Freigabe (Gate) | Sperre nach den fünf Punkten aus „Nachweis der Sperre“ im Plan prüfen (`.claude/` ist ein bekannter Eintrag) | Erledigt | Alle fünf Punkte geprüft 2026-12-28; keine Abweichung |
| 8 | Freigabe (Nachweis) | Abschnitt „Freigabe“ mit Entscheidung je ID, Nummer des Stands und Commit-ID in dieser Aufgabenliste ergänzen und nach jedem neuen Stand committen | Erledigt | Siehe Abschnitt „Freigabe“ unten |
| 9 | Freigabe (Nachweis) | Jeden Stand von `approval.md` sofort in eigenem Commit sichern | Erledigt | Commit `43a05f0` |
| 10 | Freigabe (Nachweis) | Prüfpunkt F1 vor dem Regel-Commit ausführen und prüfen, dass `approval.md` alle drei Statusfelder und die committete Aufgabenliste den Abschnitt „Abschlussprüfung“ enthält | Erledigt | F1 bestanden: letzter Stand (1) committet in `43a05f0`; drei Statusfelder vorhanden; Abschnitt „Abschlussprüfung“ unten vorhanden |
| 11 | Konvention | Eintrag `/AGENTS.md` aus `.gitignore` entfernen | Erledigt | Kein direkter Test; `git ls-files AGENTS.md` nennt die Datei, `git check-ignore` trifft nicht (Commit `a9b625c`) |
| 12 | Konvention | `AGENTS.md` mit freigegebenem Regelabschnitt anlegen | Erledigt | Kein direkter Test; R1–R29 wortgleich mit `plan.md` und `approval.md` (Commit `a9b625c`) |
| 13 | Konvention | Tabelle „Dokumentierte Ausnahmen“ in `AGENTS.md` mit allen nicht konsolidierten Abweichungen befüllen | Erledigt | Kein direkter Test; alle 14 Ausnahmen vorhanden, alle genannten Pfade existieren (Commits `a9b625c`, `47ad6ac`, `2127876`) |
| 14 | Konvention | `@AGENTS.md` in `CLAUDE.md` einbinden | Erledigt | Kein direkter Test; Commit `a9b625c` |
| 15 | Konvention | Link auf `AGENTS.md` in `README.md` ergänzen | Erledigt | Kein direkter Test; Commit `a9b625c` |
| 16 | Konvention | Link auf `AGENTS.md` in `Docs/index.md` ergänzen | Erledigt | Kein direkter Test; Commit `a9b625c` |
| 17 | DTOs | K1: `AuthDtos.cs` nach `Rezepte.Web/Dtos/` verschieben, Namespace auf `Rezepte.Web.Dtos` ändern und Verwender anpassen | Erledigt | `SecurityTxtBrowserTests.RegularUser_DoesNotSeeSecurityTxtMenuItemInSettings` (Registrierung über JSON) |
| 18 | DTOs | K1: `UserDtos.cs` nach `Rezepte.Web/Dtos/` verschieben, Namespace auf `Rezepte.Web.Dtos` ändern und Verwender anpassen | Erledigt | `UserProfileViewModelTests.LoadAsync_ShouldPopulateProfile` |
| 19 | DTOs | K1: `UserStatsDto.cs` nach `Rezepte.Web/Dtos/` verschieben, Namespace auf `Rezepte.Web.Dtos` ändern und Verwender anpassen | Erledigt | Kein direkter Test; Commit `e7e21c3` |
| 20 | DTOs | K1: `CalendarEventDto.cs` nach `Rezepte.Web/Dtos/` verschieben, Namespace auf `Rezepte.Web.Dtos` ändern und Verwender anpassen | Erledigt | `CalendarEventDialogTests.SubmitForm_InEditMode_ShouldSendTheChangedRecipeId` |
| 21 | DTOs | K2: `ScheduledRecipeDto.cs` löschen und `@using` in `ScheduledRecipes.razor` entfernen | Erledigt | Kein direkter Test; keine Fundstelle mehr im Quellcode (Commit `df03158`) |
| 22 | DTOs | K2: Record `LoginRequest` aus `AuthDtos.cs` entfernen | Erledigt | Kein direkter Test; keine Fundstelle mehr im Quellcode (Commit `df03158`) |
| 23 | Controller | K8: Namespace `Rezepte.Web.Controllers` in `UserStatsController.cs` ergänzen und überflüssiges `using` entfernen | Erledigt | Kein direkter Test; Commit `b17efa5` |
| 24 | Services | K3: `DemoRecipe.cs`, `DemoCookbook.cs` und `DemoDataSource.cs` nach `Services/DemoData/` verschieben und Namespace auf `Rezepte.Web.Services.DemoData` ändern | Erledigt | `DemoDataSeederTests_Sequence.SeedForUserAsync_WithDemoDataSource_CreatesFortyThreeRecipes` |
| 25 | Services | K3: `DemoDataSeeder.cs` und `IDemoDataSeeder.cs` nach `Services/DemoData/` verschieben und Namespace auf `Rezepte.Web.Services.DemoData` ändern | Erledigt | `DemoDataSeederTests_Sequence.SeedForUserAsync_WithDemoDataSource_CreatesFiveCookbooks` |
| 26 | Services | K3: `ServiceCollectionExtensions` und `DemoDataSeedingJobHandler` an den neuen Namespace anpassen | Erledigt | `RegisterTests.Register_WithDemoData_CreatesDemoData` |
| 27 | Services | K4: `IRecipeService` aus `RecipeService.cs` nach `IRecipeService.cs` verschieben | Erledigt | `RecipeServiceTests.CreateAsync_ShouldCreate_WithStepsAndIngredients` |
| 28 | Services | K15: `IBackgroundJobHandler.cs` nach `Services/BackgroundJobs/Handlers/` verschieben, Namespace auf `Rezepte.Web.Services.BackgroundJobs.Handlers` ändern und `BackgroundJobHostedService` anpassen | Erledigt | `DemoDataSeedingJobHandlerTests.HandleAsync_WithValidJob_CallsSeedForUserAsync`, `RegisterTests.Register_WithDemoData_CreatesDemoData` |
| 29 | Services | K9: `ISecurityTxtRenderer.cs` und `SecurityTxtRenderer.cs` nach `Services/SecurityTxt/` verschieben, Namespace und Verwender anpassen | Erledigt | `SecurityTxtRendererTests.RenderPlainText_ShouldReturnRfc9116Format_WhenAllFieldsSet` |
| 30 | Services | K9: `ISecurityTxtSettingsService.cs` und `SecurityTxtSettingsService.cs` nach `Services/SecurityTxt/` verschieben, Namespace und Verwender anpassen | Erledigt | `SecurityTxtBrowserTests.Admin_CanConfigureSecurityTxtViaUi_AndContentAppearsInPublicEndpoint` |
| 31 | Services | K10: `UpdateBackupService.cs` nach `Services/Updates/` verschieben, Namespace und Verwender anpassen, Pfad in der Ausnahmetabelle nachführen | Erledigt | `UpdateBackupServiceTests.CreateBackupAsync_ShouldWriteFinalZipAndUseConfiguredExportOptions` |
| 32 | Services | K11: `ExportService.cs` und `PdfGenerator.cs` nach `Services/Export/` verschieben, Namespace und Verwender anpassen, Pfade in der Ausnahmetabelle nachführen | Erledigt | `ExportServiceExportTests.ExportUserAsync_ShouldReturnValidZipWithImage`, `PdfGeneratorTests.GenerateRecipePdf_WithEmojiTitle_ReturnsNonEmptyPdf` |
| 33 | Services | K11: `ExportCleanupService.cs` und `ExportCleanupHostedService.cs` nach `Services/Export/` verschieben, Namespace und Verwender anpassen | Erledigt | `ExportCleanupServiceTests.SetCleanupTimeAsync_ShouldPersistTime`, `ExportCleanupHostedServiceTests.RunIfDueAsync_ShouldRunCleanup_WhenDue` |
| 34 | Services | K11: `ExportJobFileStore.cs` aus `Services/BackgroundJobs/` nach `Services/Export/` verschieben, Namespace ändern, `JobsController` und `UserExportFilesController` anpassen | Erledigt | `ExportJobPayloadTests.FileStore_ShouldRejectPathTraversalFileName` |
| 35 | UI | K12: `ScheduledRecipes.razor` und `ScheduledRecipes.razor.css` nach `Components/Shared/` verschieben und `ILogger`-Typ anpassen | Erledigt | `ScheduledRecipesDateTimeTests.ScheduledRecipes_ShouldLabelLateNightEvent_AsToday` |
| 36 | Tests | K3: `DemoDataSeederTests_Errors` und `DemoDataSeederTests_Sequence` nach `Rezepte.Tests/Services/DemoData/` verschieben und Namespace auf `Rezepte.Tests.Services.DemoData` ändern | Erledigt | `DemoDataSeederTests_Errors.SeedForUserAsync_WhenCookbookCreationFails_ThrowsInvalidOperationException`, `DemoDataSeederTests_Sequence.SeedForUserAsync_WithDemoDataSource_CreatesFiveCookbooks` |
| 37 | Tests | K3: `DemoDataSeedingJobHandlerTests` und `DemoDataSeederMocks` an den neuen Namespace anpassen | Erledigt | `DemoDataSeedingJobHandlerTests.HandleAsync_WithValidJob_CallsSeedForUserAsync` |
| 38 | Tests | K5: `FixedTimeProvider.cs` nach `Rezepte.Tests/TestHelpers/` verschieben und Namespace auf `Rezepte.Tests.TestHelpers` ändern | Erledigt | `ExportCleanupHostedServiceTests.RunIfDueAsync_ShouldRunCleanup_WhenDue` |
| 39 | Tests | K5: `SqliteFileWebApplicationFactory.cs` nach `Rezepte.Tests/TestHelpers/` verschieben und Namespace auf `Rezepte.Tests.TestHelpers` ändern | Erledigt | `SessionInvalidationTests.RoleRemoval_ShouldRejectExistingCookieSession` |
| 40 | Tests | K5: `PathBaseSqliteFileWebApplicationFactory.cs` nach `Rezepte.Tests/TestHelpers/` verschieben und Namespace auf `Rezepte.Tests.TestHelpers` ändern | Erledigt | `HealthEndpointTests.Endpoint_ShouldAnswerHealthyAnonymouslyWithoutUsers` |
| 41 | Tests | K5: `using Rezepte.Tests.TestSupport` in 19 Testdateien ersetzen | Erledigt | Kein direkter Test; 19 Dateien in Commit `ae6891e`, kein `Rezepte.Tests.TestSupport` mehr |
| 42 | Tests | K9: `SecurityTxtRendererTests` nach `Rezepte.Tests/Services/SecurityTxt/` verschieben und vier weitere Testdateien an den neuen Namespace anpassen | Erledigt | `SecurityTxtRendererTests.RenderPlainText_ShouldReturnRfc9116Format_WhenAllFieldsSet`, `SecurityTxtControllerTests.GetSecurityTxt_ReturnsOk_WhenEnabled` |
| 43 | Tests | K10: `UpdateBackupServiceTests` nach `Rezepte.Tests/Services/Updates/` verschieben und `ApplicationUpdatePreInstallHandlerTests` anpassen | Erledigt | `UpdateBackupServiceTests.CreateBackupAsync_ShouldWriteFinalZipAndUseConfiguredExportOptions`, `ApplicationUpdatePreInstallHandlerTests.RunPreInstallBackupAsync_ShouldAwaitScopedBackupService` |
| 44 | Tests | K11: sechs Export-Testklassen nach `Rezepte.Tests/Services/Export/` verschieben und vier weitere Testdateien (auch `ExportJobPayloadTests`) anpassen | Erledigt | `ExportServiceRestoreTests.RestoreFromZipAsync_ShouldThrow_WhenRecipesJsonMissing`, `ExportServiceSystemBackupTests.RestoreFromZipAsync_ShouldRoundtripSystemBackupDataAndCompleteRecipeFields`, `AdminExportsControllerTests.ExportAll_ShouldReturnGenericServerErrorAndLogDetails_WhenQueueFails` |
| 45 | Tests | K12: `ScheduledRecipesDateTimeTests` (Namespace) und `CalendarOccurrenceLocalTimeGuardTests` (Dateipfad) anpassen | Erledigt | `CalendarOccurrenceLocalTimeGuardTests.GuardedFile_ShouldNotConvertTheAlreadyLocalOccurrenceValue`, `ScheduledRecipesDateTimeTests.LoadAsync_ShouldSendFromAndToWithoutAnyTimeZoneMarker` |
| 46 | Tests | K13: `ApplicationUpdatePreInstallHandlerTests` und `ApplicationUpdateSettingsServiceTests` nach `Rezepte.Tests/Services/Updates/` verschieben und Namespace anpassen | Erledigt | `ApplicationUpdatePreInstallHandlerTests.RunPreInstallBackupAsync_ShouldPropagateBackupFailure`, `ApplicationUpdateSettingsServiceTests.GetStatus_ShouldMapUpdaterSnapshot` |
| 47 | Tests | K13: `DemoDataSeedingJobHandlerTests` nach `Rezepte.Tests/Services/BackgroundJobs/Handlers/` verschieben und Namespace anpassen | Erledigt | `DemoDataSeedingJobHandlerTests.HandleAsync_WhenUserDoesNotExist_ThrowsInvalidOperationException` |
| 48 | Tests | K14: `ApiClientTestFactory.cs` nach `Rezepte.Tests/TestHelpers/` verschieben, Namespace und 8 Verwender anpassen | Erledigt | `UserProfileViewModelTests.LoadAsync_ShouldPopulateProfile`, `CreateRecipeDialogTests.OnFileChange_ShouldShowLoginError_WhenUserIdMissing` |
| 49 | Tests | K14: `StubWorkspaceProvider.cs` und `ThrowingWorkspaceProvider.cs` nach `Rezepte.Tests/TestHelpers/` verschieben, Namespace und 4 Verwender anpassen | Erledigt | `PluginPackageValidatorTests.ValidateAsync_ShouldPropagateWorkspaceException_WhenWorkDirectoryUnavailable`, `PluginPackageInstallerTests.InstallAsync_ShouldInstallIntoVersionedDirectory` |
| 50 | Tests | K14: `DemoDataSeederMocks.cs` nach `Rezepte.Tests/TestHelpers/` verschieben, Namespace und 2 Verwender anpassen | Erledigt | `DemoDataSeederTests_Errors.SeedForUserAsync_WhenRecipeCreationFails_ThrowsInvalidOperationException` |
| 51 | Tests | K16: `LoadingBarWiringTests.cs` nach `Rezepte.Tests/Components/Layout/` verschieben und Namespace auf `Rezepte.Tests.Components.Layout` ändern | Erledigt | `LoadingBarWiringTests.App_ShouldLoadLoadingBarScriptAfterBlazorScript` |
| 52 | E2E-Tests | K6: `LoginPage.cs` nach `Rezepte.Tests.Browser/Infrastructure/` verschieben und Namespace auf `Rezepte.Tests.Browser.Infrastructure` ändern | Erledigt | `RegisterTests.Register_WithDemoData_CreatesDemoData` |
| 53 | E2E-Tests | K6: `RegisterPage.cs` nach `Rezepte.Tests.Browser/Infrastructure/` verschieben und Namespace auf `Rezepte.Tests.Browser.Infrastructure` ändern | Erledigt | `RegisterTests.Register_WithoutDemoData_LeavesListsEmpty` |
| 54 | E2E-Tests | K6: `RegisterTests.cs` in die Wurzel von `Rezepte.Tests.Browser/` verschieben (Namespace `Rezepte.Tests.Browser` bleibt) und `using Rezepte.Tests.Browser.Auth` entfernen | Erledigt | `RegisterTests.Register_WithoutDemoData_LeavesListsEmpty` |
| 55 | Konfiguration | K7: `/Rezepte.Web/exports/` in `.gitignore` ergänzen | Erledigt | Kein direkter Test; `git check-ignore` trifft `.gitignore:429` (Commit `331f9ea`) |
| 56 | Konfiguration | K7: `/Rezepte.Web/update-backups/` in `.gitignore` ergänzen | Erledigt | Kein direkter Test; `git check-ignore` trifft `.gitignore:432` (Commit `331f9ea`) |
| 57 | Dokumentation | `Docs/project-structure.md` mit dem Bestand synchronisieren und auf `AGENTS.md` verweisen | Erledigt | Kein direkter Test; alle genannten Projekte und Ordner existieren (Commit `735c8a5`) |
| 58 | Dokumentation | Ordnerlisten in `.github/copilot-instructions.md` (4.1, 4.2) durch Verweis auf `AGENTS.md` ersetzen | Erledigt | Kein direkter Test; Commit `735c8a5` |
| 59 | Dokumentation | Ordnerzeile in `.github/copilot-instructions.md` (4.3, .NET MAUI) entfernen | Erledigt | Kein direkter Test; Commit `735c8a5` |
| 60 | Dokumentation | Ressourcenpfad in `.github/copilot-instructions.md` (Abschnitt 7) an die Konvention angleichen | Erledigt | Kein direkter Test; Commit `735c8a5` |
| 61 | Dokumentation | Eintrag in `changes.log` ergänzen | Erledigt | Kein direkter Test; Commit `735c8a5` |
| 62 | Prüfung | Release-Build der Solution und Formatprüfung ausführen | Erledigt | Release-Build 0 Warnungen/0 Fehler, Formatprüfung ohne Beanstandung (Abschlussprüfung `review-code.md`, Stand `9d180d8`) |
| 63 | Prüfung | Alle drei Testreihen ausführen und Testanzahl mit dem Ausgangszustand vergleichen | Erledigt | `Category!=OsInterface` 1173/0/2 (1175 gesamt), `Category=OsInterface` 25/0, `Rezepte.Tests.Browser` 60/0 — identisch zum Ausgangszustand `890af6b` (`review-code.md`) |
| 64 | Prüfung | Profil, Passwortänderung, Nutzungsstatistik, geplante Rezepte auf der Startseite sowie Export, Exportliste und Download einmal manuell aufrufen (K1, K8, K11, K12, K15) | Erledigt | Alle fünf Szenarien bestanden (manuell, 2026-12-28), siehe `test-results.1.md` |
| 65 | Prüfung | Regelabgleich R1–R29 mit den bekannten Fällen als Probe gegen den freigegebenen Regeltext ausführen, jeden Treffer zuordnen und `structure-check.md` committen | Erledigt | `structure-check.md` fortgeschrieben (alle 869 Dateien zugeordnet, Probe mit bekannten Fällen bestanden), Commit `siehe Freigabe-Abschnitt unten` |
| 66 | Prüfung | Namespace jeder verschobenen Datei gegen ihren Ordnerpfad prüfen und nach entfallenen Namespaces (K1, K5, K6) als ganze Wörter suchen | Erledigt | Kein Treffer für entfallene Namespaces außerhalb von Arbeitsartefakten früherer Aufgaben (`review-code.md`) |
| 67 | Prüfung | `AGENTS.md`, Commits und Strukturdokumente gegen `approval.md` und Repository-Bestand abgleichen | Erledigt | R1–R29 zeichengleich, alle 30 IDs stimmen überein, zu jeder K-ID genau ein Commit (`review-code.md`) |
| 68 | Prüfung | Prüfpunkt F2: Der letzte Stand von `approval.md` ist committet und im Abschnitt „Freigabe“ mit Commit-ID genannt | Erledigt | F2 bestanden: `approval.md` Stand 1 committet (`43a05f0`, Korrektur `c890472`), im Abschnitt „Freigabe“ genannt |

## Freigabe

Diese Tabelle wird bei jedem neuen Stand von `approval.md` ergänzt (nicht überschrieben) und sofort danach committet. Dieser Abschnitt und der folgende Abschnitt „Abschlussprüfung“ sind bei jedem Neuschreiben dieser Datei unverändert zu übernehmen.

- **Stand 1** (2026-12-28, Quelle: Arbeitssitzung, Wortlaut „alles wie vorgeschlagen“): Gesamtstatus `vollständig`. Regeltext (R1–R29) freigegeben. Entscheidung je ID:

| ID | Entscheidung | ID | Entscheidung |
|---|---|---|---|
| K1 | freigegeben | A1 | freigegeben (Ausnahme) |
| K2 | freigegeben | A2 | freigegeben (Ausnahme) |
| K3 | freigegeben | A3 | freigegeben (Ausnahme) |
| K4 | freigegeben | A4 | freigegeben (Ausnahme) |
| K5 | freigegeben | A6 | freigegeben (Ausnahme) |
| K6 | freigegeben | A7 | freigegeben (Ausnahme) |
| K7 | freigegeben | A9 | freigegeben (Ausnahme) |
| K8 | freigegeben | A10 | freigegeben (Ausnahme) |
| K9 | freigegeben | A11 | freigegeben (Ausnahme) |
| K10 | freigegeben | A12 | freigegeben (Ausnahme) |
| K11 | freigegeben | A14 | freigegeben (Ausnahme) |
| K12 | freigegeben | A15 | freigegeben (Ausnahme) |
| K13 | freigegeben | A16 | freigegeben (Ausnahme) |
| K14 | freigegeben | A17 | freigegeben (Ausnahme) |
| K15 | freigegeben | | |
| K16 | freigegeben | | |

  - **Commit von `approval.md` (Stand 1):** `43a05f0`; Korrektur eines Abschreibfehlers bei R18 (keine neue Entscheidung) in `c890472`

## Abschlussprüfung durch den Orchestrator

Diese Punkte folgen nach der Umsetzung und nach `/review-plan`. Sie sind keine Umsetzungsaufgaben und gehören nicht in die Tabelle oben. Dieser Abschnitt und der spätere Abschnitt „Freigabe“ sind bei jedem Neuschreiben der Datei unverändert zu übernehmen. Bei jedem Lifecycle-Aufruf zuerst den Kopf von `approval.md` lesen, nicht `todo.md`; ist das Feature-Verzeichnis schon gelöscht, mit F5 fortfahren.

- **F3**, nach jedem Lauf von `/review-plan`: Abschnitte „Freigabe“ und „Abschlussprüfung“ mit dem letzten Commit `docs: reference approval state <n>` vergleichen, bei Abweichung wiederherstellen und committen.
- **F4**, unmittelbar vor dem Löschen des Feature-Verzeichnisses: Der letzte Stand von `approval.md` ist committet; die Abschnitte „Freigabe“ und „Abschlussprüfung“ sind beide unverändert vorhanden und committet. Sonst nicht löschen.
- **F5**, nach dem Löschen und nach dem Abschluss-Commit: Diese Datei steht mit beiden Abschnitten in `HEAD`, und `git show` liefert `approval.md` zur genannten Commit-ID. Diese Datei wird nicht mitgelöscht.
- **Pull Request:** Beschreibung enthält die Entscheidungstabelle, Ziel ist `staging`, `Closes #288` ist gesetzt.
