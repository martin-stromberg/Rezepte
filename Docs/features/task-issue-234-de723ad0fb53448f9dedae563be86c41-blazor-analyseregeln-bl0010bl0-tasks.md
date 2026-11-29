# Tasks: Blazor-Analyseregeln BL0010/BL0012/BL0013/BL0016 — NoWarn entfernen und Altbestand bereinigen

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Verifikation | Probe-Build `dotnet build Rezepte.Web -p:NoWarn= --no-incremental` — Inventar (43 Warnungen, 15 Dateien) re-verifizieren | Offen | — |
| 2 | BL0010 | `ImageCropperUploadResult`-DTO in `Rezepte.Web/Components/Shared/` anlegen (`Ok`, `Status`) | Offen | — |
| 3 | BL0010 | `ImageCropper.SaveAsync`: `InvokeAsync<ImageCropperUploadResult>`, Serialize/Parse-Auswertung durch `result?.Ok == true` ersetzen | Offen | — |
| 4 | BL0010/BL0016 | `ImageCropper.SaveAsync`: `try`/`catch` (`JSDisconnectedException`, `JSException`, `Exception` → `Logger.LogWarning`, Fallback `Ok=false`) um den Interop-Aufruf | Offen | — |
| 5 | BL0012 | `Cookbooks.razor`: 3 gemeldete `StateHasChanged()` entfernen (`CreateAsync` 162/185, `OnDragEnd` 219) | Offen | — |
| 6 | BL0012 | `CookbookPage.razor`: gemeldetes `StateHasChanged()` entfernen (`OpenMultiAssign` 374) | Offen | — |
| 7 | BL0012 | `RecipeEdit.razor`: gemeldetes `StateHasChanged()` entfernen (`ShowImagesOverlay` 406) | Offen | — |
| 8 | BL0012 | `RecipePage.razor`: 7 gemeldete `StateHasChanged()` entfernen (285, 300, 327, 339, 379, 381, 470) | Offen | — |
| 9 | BL0012 | `BackupRestore.razor`: gemeldetes `StateHasChanged()` entfernen (`OnFileSelected` 288) | Offen | — |
| 10 | BL0012 | `CalendarEventDialog.razor`: gemeldetes `StateHasChanged()` entfernen (`ShowRecipePickerAsync` 442); Debounce-Aufruf 505 bleibt | Offen | — |
| 11 | BL0012 | `CreateRecipeDialog.razor`: 9 gemeldete `StateHasChanged()` entfernen (287, 394, 427, 516, 525, 532, 748, 755, 774); Pollschleifen-Aufruf 480 und Lambda-Aufrufe bleiben | Offen | — |
| 12 | BL0016 | `CookbookPage.razor`: `try`/`catch` um `eval`-Klick (271) und `alert` (294) mit `Logger.LogWarning` | Offen | — |
| 13 | BL0016 | `RecipeEdit.DeleteAsync`: `try`/`catch` um `confirm`-Interop (380), Fallback `false` | Offen | — |
| 14 | BL0016 | `RecipePage.razor`: `try`/`catch` um `console.log`/`alert` (272, 364, 453) mit `Logger.LogWarning` | Offen | — |
| 15 | BL0016 | `BackupRestore.razor`: `@inject ILogger<BackupRestore> Logger` ergänzen + `try`/`catch` um `confirm`-Interop (300), Fallback `false` | Offen | — |
| 16 | BL0013 | `RecipeEdit.razor`: `AuthStateTask`-CascadingParameter; beide `GetAuthenticationStateAsync()`-Aufrufe (440, 462) ersetzen; `@inject AuthenticationStateProvider` entfernen wo ungenutzt | Offen | — |
| 17 | BL0013 | `RecipePage.razor`: `AuthStateTask`-CascadingParameter; Aufruf in `OnInitializedAsync` (418) ersetzen | Offen | — |
| 18 | BL0013 | `RecipeSearch.razor`: `AuthStateTask`-CascadingParameter; Aufruf in `RunSearchAsync` (166) ersetzen | Offen | — |
| 19 | BL0013 | `ShoppingList.razor`: `AuthStateTask`-CascadingParameter; Aufruf in `OnInitializedAsync` (174) ersetzen | Offen | — |
| 20 | BL0013 | `AiSettings.razor`: `isAdmin` via `AuthStateTask` oder `<AuthorizeView Roles="Admin">` (294) | Offen | — |
| 21 | BL0013 | `ExportData.razor`: `isAdmin` via `AuthStateTask` (ConfigureAwait entfällt) oder `<AuthorizeView>` (52) | Offen | — |
| 22 | BL0013 | `AddRecipeToShoppingListDialog.razor`: `AuthStateTask`-CascadingParameter; Aufruf in `LoadAsync` (122) ersetzen | Offen | — |
| 23 | BL0013 | `CalendarEventDialog.razor`: `AuthStateTask`-CascadingParameter; Aufruf in `TriggerRecipeSearchAsync` (508) ersetzen | Offen | — |
| 24 | BL0013 | `ImageCropper.razor`: `AuthStateTask`-CascadingParameter; Aufruf in `SaveAsync` (109) ersetzen | Offen | — |
| 25 | BL0013 | `CircuitAuthHandler.cs`: `#pragma warning disable/restore BL0013` mit Begründungskommentar um Zeile 41 | Offen | — |
| 26 | BL0013 | `SettingsViewModel.cs`: `#pragma warning disable/restore BL0013` mit Begründungskommentar um Zeile 74 | Offen | — |
| 27 | Konfiguration | `Rezepte.Web.csproj`: `<NoWarn>`-Zeile 13 + Hinweiskommentar Zeilen 9–12 entfernen | Offen | — |
| 28 | Verifikation | `dotnet build Rezepte.Web` (Debug) ohne BL-Warnungen; `dotnet build Rezepte.sln -c Release -p:TreatWarningsAsErrors=true` ohne Fehler | Offen | — |
| 29 | Verifikation | `dotnet format Rezepte.sln --verify-no-changes --severity error` ohne Befund | Offen | — |
| 30 | Tests | `Rezepte.Tests` `--filter "Category!=OsInterface"` (779) und `--filter "Category=OsInterface"` (15) grün | Offen | — |
| 31 | E2E-Tests | `BlazorCleanupSmokeTests` in `Rezepte.Tests.Browser` anlegen (OsInterface) + Hilfsmethoden `SaveScreenshotAsync` und `AssertContentWithinDialogBoundsAsync` (geometrische Assertion: Inhalt per BoundingBox innerhalb der Dialoggrenzen) | Offen | — |
| 32 | E2E-Tests | `RecipePage_ImageUpload_ViaImageCropper_ShowsImage` (Upload-Roundtrip + Screenshot + geometrische Assertion ImageCropper-Overlay) | Offen | — |
| 33 | E2E-Tests | `RecipePage_ScheduleDialog_Opens_AndRenders` (CalendarEventDialog + Screenshot + geometrische Assertion) | Offen | — |
| 34 | E2E-Tests | `CookbookPage_ImportButton_TriggersFilePicker` (eval-Klick + Screenshot) | Offen | — |
| 35 | E2E-Tests | `SettingsPages_Render_WithAuthDependentContent` (AiSettings/ExportData/BackupRestore + Screenshots; Voraussetzung: `browsertest`-Seed-User ist Admin — code-verifiziert `IsAdmin = isFirst` `UserService.cs:143–148`, Laufzeit-Verifikation durch den Test) | Offen | — |
| 36 | E2E-Tests | `CreateRecipeDialog_Opens_AndPhotoInputWorks` (Dialog + OnFileChange + Screenshot + geometrische Assertion) | Offen | — |
| 37 | E2E-Tests | `ShoppingListPage_Renders_ForSeedUser` (`/shopping-list` rendert mit Auth-State + Screenshot) | Offen | — |
| 38 | E2E-Tests | `CookbooksPage_Renders_AndCreateAddsCookbook` (`/cookbooks` rendert + `CreateAsync`-Pfad + Screenshot) | Offen | — |
| 39 | E2E-Tests | `RecipeEditPage_Renders_ForSeededRecipe` (`/recipes/{Id}/edit` rendert + Screenshot) | Offen | — |
| 40 | E2E-Tests | `RecipePage_AddToShoppingListDialog_Opens_AndRenders` (`AddRecipeToShoppingListDialog` + geometrische Assertion; bei vorhandenen Zutatengruppen Add-Pfad, sonst Empty-State + Screenshot) | Offen | — |
| 41 | Abnahme | Manueller Smoke (vollständige Rest-Checkliste der Smoke-Abdeckungs-Matrix): URL-Import-Fortschritt + KI-Foto-Import `CreateRecipeDialog`, `RecipeEdit`-Lösch-`confirm`, `BackupRestore`-`confirm`, `Cookbooks`-`OnDragEnd`, `CookbookPage`-`alert`-Fehlerpfad — Screenshots als PR-Nachweis | Offen | — |
| 42 | Abnahme | PR gegen `staging` erstellen (Commits pro Regel; PR-Body und finale Commit-Message mit `Closes #234` — Issue schließt bei Promotion nach `main`), `gh pr checks --watch --fail-fast` beobachten | Offen | — |
