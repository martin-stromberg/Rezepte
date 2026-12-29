# Tasks: E-Mail-Adresse vollständig entfernen, fehlende Übersetzungen beheben und per Git-Hook absichern (Issue #295)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Datenmodell | `Email` aus der Entity `User` entfernen | Erledigt | `LegacyEmailFieldApiTests.UpdateMe_ShouldIgnoreEmail_WhenProvided` |
| 2 | Datenmodell | Längenbegrenzung und Index für `Email` aus `RezepteDbContext` entfernen | Erledigt | Kein direkter Test |
| 3 | Datenmodell | Migration `RemoveUserEmail` per `dotnet ef` erzeugen und SQL sichten | Erledigt | `RemoveUserEmailMigrationTests.Migration_ShouldRemoveEmailAndKeepUserData` |
| 4 | Datenmodell | `Email` aus dem Record `User` in `UserService.cs` entfernen | Erledigt | `AuthControllerTests.Register_ShouldIgnoreEmail_WhenProvided` |
| 5 | Datenmodell | `Email` aus `RegisterRequest` und `AuthResponse` entfernen | Erledigt | Kein direkter Test |
| 6 | Datenmodell | `Email` aus `UserProfileDto` und `UpdateProfileRequest` entfernen | Erledigt | `LegacyEmailFieldApiTests.UpdateMe_ShouldIgnoreEmail_WhenProvided` |
| 7 | Datenmodell | `Email` aus `RegisterRequestForm` entfernen | Erledigt | Kein direkter Test |
| 8 | Datenmodell | `Email` aus `CreateUserRequest` und `UpdateUserRequest` entfernen | Erledigt | `LegacyEmailFieldApiTests.AdminCreateAndUpdate_ShouldIgnoreEmail_WhenProvided` |
| 9 | Datenmodell | `Email` aus `ExportUserDto` entfernen | Erledigt | `ExportServiceExportTests.ExportAllAsync_ShouldNotContainEmail` |
| 10 | Logik | Parameter und Prüfung `email` aus `UpdateProfileAsync` entfernen | Erledigt | `UserServiceTests.UpdateProfileAsync_ShouldUpdateUsername_WhenValid` |
| 11 | Logik | Parameter und Prüfung `email` aus `UpdateUserAsync` entfernen | Erledigt | `UserServiceTests.UpdateUserAsync_ShouldSetAdminFlag` |
| 12 | Logik | Meldung zum vergebenen Benutzernamen in `UserService` als öffentliche Konstante anlegen | Erledigt | `AuthControllerTests.Register_ShouldRedirectWithLocalizedError_ForKnownAndUnknownServiceMessages` |
| 13 | Logik | `BaseService.MatchUser` anpassen | Erledigt | `UserServiceTests.UpdateProfileAsync_ShouldUpdateUsername_WhenValid` |
| 14 | Logik | E-Mail aus Export und Wiederherstellung in `ExportService` entfernen | Erledigt | `ExportServiceExportTests.ExportAllAsync_ShouldNotContainEmail` |
| 15 | Logik | `UsersController` anpassen | Erledigt | `LegacyEmailFieldApiTests.UpdateMe_ShouldIgnoreEmail_WhenProvided` |
| 16 | Logik | `AdminUsersController` anpassen | Erledigt | `LegacyEmailFieldApiTests.AdminCreateAndUpdate_ShouldIgnoreEmail_WhenProvided` |
| 17 | Logik | E-Mail aus `AuthController.Register` entfernen | Erledigt | `AuthControllerTests.Register_ShouldIgnoreEmail_WhenProvided` |
| 18 | UI | E-Mail-Feld aus `Register.razor` entfernen | Erledigt | `RegisterTests.Register_WithoutDemoData_LeavesListsEmpty` |
| 19 | UI | E-Mail-Feld aus `UserProfile.razor` und `UserProfileViewModel` entfernen | Erledigt | `UserProfileTests.Render_ShouldNotContainEmailField` |
| 20 | UI | E-Mail-Feld, -Spalte und -Suche aus `UserAdmin.razor` und `UserAdminViewModel` entfernen | Erledigt | `UserAdminTests.Render_ShouldNotContainEmailField`, `UserAdminViewModelTests.Filtered_ShouldMatchUsernameCaseInsensitively` |
| 21 | Lokalisierung | Neue Schlüssel für Profil und Validierung in `UiStrings.resx` anlegen | Erledigt | `UserProfileTests.Submit_ShouldShowLocalizedValidationMessages` |
| 22 | Lokalisierung | Neue Schlüssel für die Admin-Verwaltung in `UiStrings.resx` anlegen | Erledigt | `UserAdminViewModelTests.CreateAsync_ShouldRequireUsernameAndPassword` |
| 23 | Lokalisierung | Neue Schlüssel für die Registrierung in `UiStrings.resx` anlegen | Erledigt | `AuthControllerTests.Register_ShouldRedirectWithLocalizedError_ForKnownAndUnknownServiceMessages` |
| 24 | Lokalisierung | Neue Schlüssel für die Fehleranzeige in `UiStrings.resx` anlegen | Erledigt | `ErrorPageTests.ErrorPage_ShouldRenderGermanTexts`, `MainLayoutErrorBarTests.ErrorBar_ShouldRenderGermanTexts` |
| 25 | Lokalisierung | Schlüssel `EmailOptional` entfernen | Erledigt | Kein direkter Test |
| 26 | Lokalisierung | Statische Eigenschaften für die Validierungsschlüssel in `UiStrings` anlegen | Erledigt | `UiStringsTests.ValidationTexts_ShouldComeFromResource` |
| 27 | Lokalisierung | Meldungen in `UserProfileViewModel` lokalisieren | Erledigt | `UserProfileViewModelTests.SaveProfileAsync_ShouldTrimInputAndApplyServerResponse` |
| 28 | Lokalisierung | Meldungen in `UserAdminViewModel` lokalisieren | Erledigt | `UserAdminViewModelTests.CreateAsync_ShouldAddCreatedUserSortedAndResetForm` |
| 29 | Lokalisierung | Feste Texte in `UserProfile.razor` ersetzen | Erledigt | Kein direkter Test |
| 30 | Lokalisierung | Feste Texte in `UserAdmin.razor` ersetzen | Erledigt | Kein direkter Test |
| 31 | Lokalisierung | Feste Texte in `Register.razor` ersetzen | Erledigt | Kein direkter Test |
| 32 | Lokalisierung | Fehlermeldungen im Formularpfad von `AuthController.Register` übersetzen | Erledigt | `AuthControllerTests.Register_ShouldRedirectWithLocalizedError_ForKnownAndUnknownServiceMessages` |
| 33 | Lokalisierung | Fehlerleiste in `MainLayout.razor` lokalisieren | Erledigt | `MainLayoutErrorBarTests.ErrorBar_ShouldRenderGermanTexts` |
| 34 | Lokalisierung | Texte in `Error.razor` lokalisieren | Erledigt | `ErrorPageTests.ErrorPage_ShouldRenderGermanTexts` |
| 35 | Validierung | Attribute in `ProfileModel` und `PasswordModel` auf Ressourcen umstellen | Erledigt | `UserProfileTests.Submit_ShouldShowLocalizedValidationMessages` |
| 36 | Git-Hook | `razor-l10n-check.py`: neue Regel für Text in Markup | Offen | — |
| 37 | Git-Hook | `razor-l10n-check.py`: neue Regel für Anzeigetexte in `@code` und ViewModels | Offen | — |
| 38 | Git-Hook | `razor-l10n-check.py`: neue Regel für Validierungsattribute ohne Ressourcenverweis | Erledigt | `LocalizationHookScriptTests.RazorHook_ShouldReportNewValidationAttributeWithoutResource`, `LocalizationHookScriptTests.RazorHook_ShouldReportNewValidationAttributeWithoutResource_InRazorCodeBlock` |
| 39 | Git-Hook | `razor-l10n-check.py`: Vergleich der gestagten Fassung mit `HEAD` einschließlich Umbenennungen | Erledigt | `LocalizationHookScriptTests.RazorHook_ShouldReportOnlyNewText_WhenFileRenamedAndTextAdded` |
| 40 | Git-Hook | `razor-l10n-check.py`: Ausweg `l10n-ignore: <Grund>` | Erledigt | `LocalizationHookScriptTests.RazorHook_ShouldStillReport_WhenL10nIgnoreHasNoReason` |
| 41 | Git-Hook | `razor-l10n-check.py`: Altbestandsbericht mit `--all` | Erledigt | `LocalizationHookScriptTests.RazorHook_All_ShouldReportBacklogButExcludeReasonedL10nIgnore` |
| 42 | Git-Hook | `translation-check.py`: `nameof(UiStrings.<Schlüssel>)` erkennen | Erledigt | `LocalizationHookScriptTests.TranslationHook_ShouldReportMissingNameofKey` |
| 43 | Git-Hook | `translation-check.py`: bei gestagter `.resx` alle Quelldateien prüfen | Erledigt | `LocalizationHookScriptTests.TranslationHook_ShouldReportDeletedButStillUsedKey` |
| 44 | Tests | Regressionstest `Submit_ShouldSaveProfile_WhenAccountHasNoEmail` vor dem Fix schreiben und Fehlschlag belegen | Erledigt | `UserProfileTests.Submit_ShouldSaveProfile_WhenAccountHasNoEmail` |
| 45 | Tests | `Submit_ShouldShowLocalizedSuccessMessage` schreiben | Erledigt | `UserProfileTests.Submit_ShouldShowLocalizedSuccessMessage` |
| 46 | Tests | `ChangePassword_ShouldShowLocalizedSuccessMessage` schreiben | Erledigt | `UserProfileTests.ChangePassword_ShouldShowLocalizedSuccessMessage` |
| 47 | Tests | `Submit_ShouldShowLocalizedValidationMessages` schreiben | Erledigt | `UserProfileTests.Submit_ShouldShowLocalizedValidationMessages`, `UserProfileTests.Submit_ShouldShowLocalizedValidationMessage_WhenNewPasswordIsEmpty` |
| 48 | Tests | `Render_ShouldNotContainEmailField` in `UserProfileTests` schreiben | Erledigt | `UserProfileTests.Render_ShouldNotContainEmailField` |
| 49 | Tests | `Render_ShouldNotContainEmailField` in `UserAdminTests` schreiben | Erledigt | `UserAdminTests.Render_ShouldNotContainEmailField` |
| 50 | Tests | `UiStringsTests` schreiben | Erledigt | `UiStringsTests.ValidationTexts_ShouldComeFromResource` |
| 51 | Tests | `Register_ShouldRedirectWithLocalizedError` schreiben | Erledigt | `AuthControllerTests.Register_ShouldRedirectWithLocalizedError_ForKnownAndUnknownServiceMessages` |
| 52 | Tests | `Register_ShouldReturnEnglishError_WhenJson` schreiben | Erledigt | `AuthControllerTests.Register_ShouldReturnEnglishError_WhenJson` |
| 53 | Tests | `Register_ShouldIgnoreEmail_WhenProvided` schreiben | Erledigt | `AuthControllerTests.Register_ShouldIgnoreEmail_WhenProvided` |
| 54 | Tests | `Migration_ShouldRemoveEmailAndKeepUserData` schreiben | Erledigt | `RemoveUserEmailMigrationTests.Migration_ShouldRemoveEmailAndKeepUserData` |
| 55 | Tests | `Migration_Down_ShouldRestoreEmptyColumn` schreiben | Erledigt | `RemoveUserEmailMigrationTests.Migration_Down_ShouldRestoreEmptyColumn` |
| 56 | Tests | `RestoreFromZipAsync_ShouldIgnoreEmail_WhenArchiveIsFromOlderVersion` schreiben | Erledigt | `ExportServiceRestoreTests.RestoreFromZipAsync_ShouldIgnoreEmail_WhenArchiveIsFromOlderVersion` |
| 57 | Tests | `ExportAllAsync_ShouldNotContainEmail` schreiben | Erledigt | `ExportServiceExportTests.ExportAllAsync_ShouldNotContainEmail` |
| 58 | Tests | `LocalizationHookScriptTests`: Fälle mit Meldung schreiben | Offen | — |
| 59 | Tests | `LocalizationHookScriptTests`: Fälle ohne Meldung schreiben | Erledigt | `LocalizationHookScriptTests.RazorHook_ShouldNotReportExistingBacklogText_WhenFileChangedElsewhere` und fünf weitere Fälle |
| 60 | Tests | `LocalizationHookScriptTests`: Fälle für `translation-check.py` schreiben | Erledigt | `LocalizationHookScriptTests.TranslationHook_ShouldReportStillUsedKey_WhenResxDeleted` und drei weitere Fälle |
| 61 | Tests | `UserProfileViewModelTests` anpassen | Erledigt | `UserProfileViewModelTests` |
| 62 | Tests | `UserAdminViewModelTests` anpassen | Erledigt | `UserAdminViewModelTests` |
| 63 | Tests | `UserServiceTests` und `SessionInvalidationTests` anpassen | Erledigt | `UserServiceTests`, `SessionInvalidationTests` |
| 64 | Tests | `AuthControllerTests` und `DemoDataSeedingJobHandlerTests` anpassen | Erledigt | `AuthControllerTests`, `DemoDataSeedingJobHandlerTests` |
| 65 | Tests | `HealthEndpointTests`, `ExportServiceRestoreTests` und `ExportServiceSystemBackupTests` anpassen | Erledigt | `HealthEndpointTests`, `ExportServiceRestoreTests`, `ExportServiceSystemBackupTests` |
| 66 | Tests | `CookieApiCsrfProtectionTests` anpassen | Erledigt | `CookieApiCsrfProtectionTests` |
| 67 | E2E-Tests | E-Mail aus `RegisterPage`, `RegisterTests`, `RezepteAppFixture` und `BrowserPageObjectBase` entfernen | Erledigt | `RegisterTests` |
| 68 | E2E-Tests | `UserAccountPageObject` anlegen | Erledigt | `UserAccountBrowserTests.SaveProfile_ShowsGermanSuccessAndPersists` |
| 69 | E2E-Tests | Fehlendes E-Mail-Feld in `RegisterTests` prüfen | Erledigt | `RegisterTests.Register_WithoutDemoData_LeavesListsEmpty` |
| 70 | E2E-Tests | `Register_WithReservedUsername_ShowsGermanError` schreiben | Erledigt | `RegisterTests.Register_WithReservedUsername_ShowsGermanError` |
| 71 | E2E-Tests | `SaveProfile_ShowsGermanSuccessAndPersists` schreiben | Erledigt | `UserAccountBrowserTests.SaveProfile_ShowsGermanSuccessAndPersists` |
| 72 | E2E-Tests | `ChangePassword_ShowsGermanSuccess` schreiben | Erledigt | `UserAccountBrowserTests.ChangePassword_ShowsGermanSuccess` |
| 73 | E2E-Tests | `ProfileForms_WithInvalidInput_ShowGermanValidation` schreiben (leerer Benutzername, ungültige Passwörter) | Erledigt | `UserAccountBrowserTests.ProfileForms_WithInvalidInput_ShowGermanValidation` |
| 74 | E2E-Tests | `AdminCreatesAndDeletesUser_WithoutEmail` schreiben, beginnend mit Anlageversuchen ohne Benutzername und ohne Passwort | Erledigt | `UserAccountBrowserTests.AdminCreatesAndDeletesUser_WithoutEmail` |
| 75 | Werkzeuge | E-Mail aus `scripts/screenshots/generate-screenshots.js` entfernen | Erledigt | Kein direkter Test |
| 76 | Werkzeuge | `register.png` und `demo.gif` neu erzeugen | Erledigt | Kein direkter Test |
| 77 | Abnahme | Start mit einer Datenbank des Stands `9cc7651` prüfen (Akzeptanzszenario 5) | Erledigt | `RemoveUserEmailMigrationTests.Migration_ShouldRemoveEmailAndKeepUserData`; reale Abnahme mit Alt-Datenbank, siehe `review.md` (S4) |
| 78 | Abnahme | Wiederherstellung eines Exports des Stands `9cc7651` prüfen (Akzeptanzszenario 6) | Erledigt | `LegacyExportRestoreBrowserTests.RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes`; reale Abnahme mit Alt-Export, siehe `review.md` (S4) |
| 79 | Abnahme | Realen Hook-Lauf prüfen (Akzeptanzszenario 7) | Erledigt | `LocalizationHookScriptTests`; reale Commits im Wegwerf-Klon, siehe `review.md` (S2) |
| 80 | Dokumentation | Ausnahme A17 in `AGENTS.md` anpassen | Erledigt | Kein direkter Test |
| 81 | Dokumentation | `changes.log` ergänzen | Erledigt | Kein direkter Test |
| 82 | Dokumentation | `Docs/RELEASE_NOTES.md` (englisch und deutsch) mit Update-Hinweisen ergänzen | Erledigt | Kein direkter Test |
| 83 | Dokumentation | FR-010 in `Docs/Anforderungskatalog.md` anpassen | Erledigt | Kein direkter Test |
| 84 | Dokumentation | `Docs/help/user-accounts.md` anpassen | Erledigt | Kein direkter Test |
| 85 | Dokumentation | `Docs/help/git-hooks/` und `Docs/testing.md` anpassen | Erledigt | Kein direkter Test |
| 86 | Git-Hook | `razor-l10n-check.py`: Dateiauswahl um umbenannte Dateien erweitern (`ACMR`, alter und neuer Pfad) | Erledigt | `LocalizationHookScriptTests.RazorHook_ShouldPass_WhenFileRenamedWithoutContentChange` |
| 87 | Git-Hook | `translation-check.py`: Dateiauswahl um umbenannte Dateien erweitern | Erledigt | `LocalizationHookScriptTests.TranslationHook_ShouldReportMissingKey_WhenFileRenamed` |
| 88 | Git-Hook | `translation-check.py`: Vollprüfung auch bei gelöschter oder umbenannter `.resx` auslösen | Erledigt | `LocalizationHookScriptTests.TranslationHook_ShouldReportStillUsedKey_WhenResxDeleted` |
| 89 | Git-Hook | `translation-check.py`: Suche nach verwendeten Schlüsseln auf `Rezepte.Web/` beschränken | Erledigt | `LocalizationHookScriptTests.TranslationHook_ShouldNotReportMissingKey_InRezepteTestsFile` |
| 90 | Tests | `LocalizationHookScriptTests`: Umbenennung ohne und mit neuem Text schreiben (Test 13) | Erledigt | `LocalizationHookScriptTests.RazorHook_ShouldReportOnlyNewText_WhenFileRenamedAndTextAdded` |
| 91 | Tests | `LocalizationHookScriptTests`: fehlender Schlüssel in Testprojekt blockiert nicht (Test 14a) | Erledigt | `LocalizationHookScriptTests.TranslationHook_ShouldNotReportMissingKey_InRezepteTestsFile` |
| 92 | Tests | `LocalizationHookScriptTests`: `l10n-ignore` ohne Grund blockiert (Test 15) | Offen | — |
| 93 | Tests | `LocalizationHookScriptTests`: `--all` mit Altbestand liefert Exit 0 (Test 16) | Offen | — |
| 94 | Tests | `LocalizationHookScriptTests`: Regressionstests der bisherigen Regeln von `razor-l10n-check.py` (Test 17) | Erledigt | `LocalizationHookScriptTests.RazorHook_Regression_ShouldStillEnforceOriginalRules`, `LocalizationHookScriptTests.RazorHook_Regression_ShouldNotFlagRazorExpressionDirectiveCommentOrCssClassInIsolation` |
| 95 | Tests | `LocalizationHookScriptTests`: Regressionstests der bisherigen Regeln von `translation-check.py` (Test 18) | Erledigt | `LocalizationHookScriptTests.TranslationHook_Regression_ShouldStillEnforceOriginalRules` |
| 96 | Tests | `ErrorPage_ShouldRenderGermanTexts` schreiben | Erledigt | `ErrorPageTests.ErrorPage_ShouldRenderGermanTexts` |
| 97 | Tests | `ErrorBar_ShouldRenderGermanTexts` schreiben | Erledigt | `MainLayoutErrorBarTests.ErrorBar_ShouldRenderGermanTexts` |
| 98 | Tests | `UpdateMe_ShouldIgnoreEmail_WhenProvided` schreiben | Erledigt | `LegacyEmailFieldApiTests.UpdateMe_ShouldIgnoreEmail_WhenProvided` |
| 99 | Tests | `AdminCreateAndUpdate_ShouldIgnoreEmail_WhenProvided` schreiben | Erledigt | `LegacyEmailFieldApiTests.AdminCreateAndUpdate_ShouldIgnoreEmail_WhenProvided` |
| 100 | Tests | Hilfsklasse `LegacyExportArchive` anlegen und in `Rezepte.Tests.Browser` einbinden | Erledigt | `ExportServiceRestoreTests.RestoreFromZipAsync_ShouldIgnoreEmail_WhenArchiveIsFromOlderVersion`, `LegacyExportRestoreBrowserTests.RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes` |
| 101 | E2E-Tests | `AdminChangesUserRole_ShowsGermanSuccessAndPersists` schreiben | Erledigt | `UserAccountBrowserTests.AdminChangesUserRole_ShowsGermanSuccessAndPersists` |
| 102 | E2E-Tests | `RestoreTestsAppFixture` und `RestoreTestCollection` anlegen | Erledigt | `LegacyExportRestoreBrowserTests.RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes` |
| 103 | E2E-Tests | `BackupRestorePageObject` anlegen | Offen | — |
| 104 | E2E-Tests | `RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes` schreiben | Erledigt | `LegacyExportRestoreBrowserTests.RestoreLegacyExport_WithEmail_RestoresUsersAndRecipes` |
| 105 | Dokumentation | Zahl der Migrations-Designer in Ausnahme A14 in `AGENTS.md` prüfen und anpassen | Erledigt | Kein direkter Test |
| 106 | Git-Hook | Drei Attributzeilen in `UserAdminViewModel` mit begründetem `l10n-ignore` kennzeichnen | Erledigt | Kein direkter Test |
| 107 | Git-Hook | Bericht von `razor-l10n-check.py --all` mit der Erwartungstabelle im Plan abgleichen | Erledigt | Kein direkter Test |
| 108 | Tests | `LocalizationHookScriptTests` ohne Python überspringen statt scheitern lassen | Erledigt | Kein direkter Test |
| 109 | Abnahme | Beide Testprojekte vollständig ausführen und PR gegen `staging` erstellen (Umsetzungsschritt 10) | Offen | — |
