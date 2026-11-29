# Warnungsinventar: BL0010/BL0012/BL0013/BL0016

Probe-Build vom 2026-11-29 (SDK 11.0.100), Befehl:

```
dotnet build Rezepte.Web/Rezepte.Web.csproj -p:NoWarn= --no-incremental
```

Ergebnis: **43 Warnungen, 0 Fehler** (Exit 0). Das `-p:NoWarn=` hebt die projektweite
Unterdrückung (`Rezepte.Web/Rezepte.Web.csproj:13`) auf, ohne die Datei zu ändern.
Vollständiges Build-Log: [test-results/probe-build-nowarn-override.log](test-results/probe-build-nowarn-override.log),
deduplizierter Warnungsauszug: [test-results/bl-warnings-unique.txt](test-results/bl-warnings-unique.txt).

Hinweis: Das Build-Log enthält jede Warnung doppelt (Kompilierungsstream +
Abschlusszusammenfassung); die Tabelle unten ist dedupliziert.

Der erste Probe-Build scheiterte zusätzlich mit `NETSDK1004` (fehlende
`project.assets.json` in den drei Import-Plugin-Projekten, die das Target
`BuildImportPlugins` rekursiv baut) — ein reines Restore-Problem, nach
`dotnet restore Rezepte.sln` nicht reproduzierbar. `Rezepte.Web.dll` wurde auch
beim ersten Lauf bereits erzeugt und alle Warnungen emittiert.

## Übersicht

| Regel | Warnungen | Bedeutung (Analyzer-Meldung) |
|-------|-----------|------------------------------|
| BL0010 | 1 | `InvokeVoidAsync` statt `InvokeAsync<object>` verwenden |
| BL0012 | 23 | `StateHasChanged` ist unnötig und kann entfernt werden |
| BL0013 | 11 | `GetAuthenticationStateAsync` ohne Abo auf `AuthenticationStateChanged` (Stale-State-Risiko) |
| BL0016 | 8 | JS-Interop-Aufruf ohne `try`/`catch` |
| **Summe** | **43** | **15 Dateien** — identisch mit dem Issue-Inventar (Stand `b7f6834`), keine Verschiebung |

## BL0010 — 1 Fundstelle

| Datei:Zeile | Methode | Aufruf | Kontext |
|-------------|---------|--------|---------|
| `Rezepte.Web/Components/Shared/ImageCropper.razor(152,28)` | `SaveAsync` | `JS.InvokeAsync<object>("imageCropper.uploadCroppedBlob", ImgId, UploadUrl, "photo.jpg", token, 0.9, 1600, 1600, 15000)` | Rückgabewert wird in Zeilen 154–166 ausgewertet: per `JsonSerializer.Serialize` + `JsonDocument.Parse` auf das `ok`-Flag geprüft. JS-Seite `wwwroot/js/imageCropper.js:118–174` liefert `{ ok, status }` und resolved in allen Pfaden (nie reject). Derselbe Aufruf trägt zusätzlich BL0016 (s. u.). |

## BL0012 — 23 Fundstellen (überflüssige `StateHasChanged()`)

Alle gemeldeten Stellen liegen in Methoden, die aus Blazor-Event-Handlern
(`@onclick`, `InputFile.OnChange`, `EventCallback`) oder direktem UI-Kontext
aufgerufen werden — das Framework plant den Render bereits. Nicht gemeldete
`StateHasChanged()`-Aufrufe (u. a. in `[JSInvokable]`-Callbacks wie
`Cookbooks.OnJsDrop` Zeile 247, in `InvokeAsync`-Lambdas und
`Task.Run`-Debounce-Pfaden wie `CalendarEventDialog` Zeile 505) bleiben bestehen.

| Datei | Zeile(n) | Methode | Aufrufkontext |
|-------|----------|---------|---------------|
| `Components/Pages/Cookbooks.razor` | 162, 185 | `CreateAsync` | `@onclick`-Handler; 162 `isBusy=true`-Flankierung, 185 `finally` |
| `Components/Pages/Cookbooks.razor` | 219 | `OnDragEnd` | `@ondragend`-Handler (Zeile 52) |
| `Components/Pages/CookbookPage.razor` | 374 | `OpenMultiAssign` | UI-Event (öffnet Multi-Assign-Overlay) |
| `Components/Pages/RecipeEdit.razor` | 406 | `ShowImagesOverlay` | UI-Event (öffnet Bilder-Overlay) |
| `Components/Pages/RecipePage.razor` | 285 | `OpenScheduleDialog` | `@onclick` (öffnet Kalender-Dialog) |
| `Components/Pages/RecipePage.razor` | 300 | `OnCalendarSaved` | Dialog-Callback (`EventCallback`) |
| `Components/Pages/RecipePage.razor` | 327, 339 | `OnImageSelected` | `InputFile.OnChange`-Handler |
| `Components/Pages/RecipePage.razor` | 379, 381 | `ShowAllImages` | UI-Event (Bilder-Übersicht) |
| `Components/Pages/RecipePage.razor` | 470 | `OnCookbookAssignmentsSaved` | Dialog-Callback |
| `Components/Settings/BackupRestore.razor` | 288 | `OnFileSelected` | `InputFile.OnChange`-Handler |
| `Components/Shared/CalendarEventDialog.razor` | 442 | `ShowRecipePickerAsync` | `@onclick` (Zeilen 46, 54) |
| `Components/Shared/CreateRecipeDialog.razor` | 287, 394 | `OnFileChange` | `InputFile.OnChange` (Zeile 56) |
| `Components/Shared/CreateRecipeDialog.razor` | 427, 516, 525, 532 | `ImportFromUrlAsync` | `@onclick`; Fortschritts-/Fehlertexte der URL-Import-Pollschleife |
| `Components/Shared/CreateRecipeDialog.razor` | 748, 755 | `SubmitCollectionSelectionAsync` | `@onclick` (Zeile 157) |
| `Components/Shared/CreateRecipeDialog.razor` | 774 | `RunTestlaufAsync` | `@onclick` (Zeile 41); Testlauf-Statusanzeige |

Auffälligkeit: `CreateRecipeDialog.razor` enthält insgesamt 34
`StateHasChanged()`-Aufrufe, nur 9 sind gemeldet — der Analyzer kennzeichnet
offenbar nur einen Teil der redundanten Aufrufe (u. a. nicht die in verschachtelten
Lambdas/Callback-Pfaden). Analog `Cookbooks.razor` (13 Aufrufe, 3 gemeldet) und
`RecipePage.razor` (8 Aufrufe, 7 gemeldet). Scope ist jeweils nur die gemeldete Stelle.

## BL0013 — 11 Fundstellen (`GetAuthenticationStateAsync()` ohne Abo)

Der Analyzer meldet **einmal pro Klasse** (erste Aufrufstelle). Physisch gibt es
**12 Aufrufe**: `RecipeEdit.razor` enthält einen zweiten Aufruf in
`LoadRecipeSearchResultByIdAsync` (Zeile 462), der nicht separat gewarnt wird —
bei der Bereinigung mit zu erfassen.

| Datei:Zeile | Klasse / Methode | Verwendung des Auth-State |
|-------------|------------------|---------------------------|
| `Components/Pages/RecipeEdit.razor(440,35)` | `SearchSideDishesAsync` (+ zweiter Aufruf Zeile 462 in `LoadRecipeSearchResultByIdAsync`) | `userId` aus `ClaimTypes.NameIdentifier` für `RecipeService.SearchAsync`/`GetByIdAsync` (Beilagen-Suche) |
| `Components/Pages/RecipePage.razor(418,31)` | `OnInitializedAsync` | `currentUserId` aus `sub`/NameIdentifier-Claim |
| `Components/Pages/RecipeSearch.razor(166,35)` | `RunSearchAsync` | `userId` für `RecipeService.SearchAsync` (direkter Service-Aufruf statt HTTP-Self-Call, Kommentar Zeile 175) |
| `Components/Pages/ShoppingList.razor(174,31)` | `OnInitializedAsync` | `userId` + `isEditMode` via `SettingsService` |
| `Components/Settings/AiSettings.razor(294,30)` | Lademethode (try-Block) | `isAdmin` aus `IsInRole("Admin")` |
| `Components/Settings/ExportData.razor(52,26)` | `OnInitializedAsync` | `isAdmin` aus `IsInRole("Admin")`, mit `.ConfigureAwait(false)` |
| `Components/Shared/AddRecipeToShoppingListDialog.razor(122,31)` | `LoadAsync` | `userId` für `ShoppingListService.GetRecipeIngredientGroupsAsync` |
| `Components/Shared/CalendarEventDialog.razor(508,35)` | `TriggerRecipeSearchAsync` | `userId` für `RecipeService.SearchAsync` |
| `Components/Shared/ImageCropper.razor(109,35)` | `SaveAsync` | User-Claims für Upload-Token via `TokenService.GetToken`/`CreateToken` |
| `Services/CircuitAuthHandler.cs(41,35)` | `SendAsync` (`DelegatingHandler`) | **Nicht-Komponente:** Fallback auf den Provider, wenn `HttpContext.User` nicht authentifiziert ist; erzeugt JWT-Bearer für `ApiClient` |
| `ViewModels/SettingsViewModel.cs(74,31)` | `InitializeAsync` | **Nicht-Komponente:** setzt `IsAdmin`; aufgerufen aus `Settings.razor` `OnInitializedAsync` (Zeile 59) |

Alle 9 Komponenten injizieren `AuthenticationStateProvider` per `@inject ... AuthStateProvider`.
Die Bereinigungs-Route laut Requirement: `[CascadingParameter] Task<AuthenticationState>`
oder `<AuthorizeView>` — die Infrastruktur dafür existiert
(siehe [auth-infrastruktur.md](auth-infrastruktur.md)). Für die beiden
Nicht-Komponenten ist punktuelle Unterdrückung eine zulässige Option
(Maintainer-Entscheid, Offene Frage 2 im Requirement).

## BL0016 — 8 Fundstellen (JS-Interop ohne `try`/`catch`)

| Datei:Zeile | Methode | Aufruf | Zweck |
|-------------|---------|--------|-------|
| `Components/Pages/CookbookPage.razor(271,15)` | `TriggerImportFile` | `JS.InvokeVoidAsync("eval", "document.getElementById('cookbookImportFile').click()")` | Klick auf verstecktes `InputFile` |
| `Components/Pages/CookbookPage.razor(294,19)` | `OnImportInputFile` | `JS.InvokeVoidAsync("alert", "Import fehlgeschlagen: …")` | Fehlermeldung im Import-Fehlerpfad |
| `Components/Pages/RecipeEdit.razor(380,24)` | `DeleteAsync` | `JS.InvokeAsync<bool>("confirm", "Soll das Rezept komplett gelöscht werden?…")` | Lösch-Bestätigung |
| `Components/Pages/RecipePage.razor(272,15)` | `OpenScheduleDialog` | `JS.InvokeVoidAsync("console.log", $"OpenScheduleDialog clicked for recipe {Id}")` | Debug-Log |
| `Components/Pages/RecipePage.razor(364,19)` | `OnCroppedUploaded` | `JS.InvokeVoidAsync("alert", "Bild konnte nicht hochgeladen werden. …")` | Fehlermeldung im Upload-Fehlerpfad |
| `Components/Pages/RecipePage.razor(453,15)` | `OnShoppingListAdded` | `JS.InvokeVoidAsync("console.log", $"Recipe {Id} added to shopping list.")` | Debug-Log |
| `Components/Settings/BackupRestore.razor(300,31)` | `RestoreAsync` | `JS.InvokeAsync<bool>("confirm", "Wirklich wiederherstellen? …")` | Restore-Bestätigung |
| `Components/Shared/ImageCropper.razor(152,28)` | `SaveAsync` | `JS.InvokeAsync<object>("imageCropper.uploadCroppedBlob", …)` | identisch mit der BL0010-Stelle |

Bestehende Schutzmuster im selben Codebestand (Vorlage für `try`/`catch`):
`catch (JSDisconnectedException)` + `catch (Exception)` mit
`Logger.LogWarning` in `ImageCropper.razor` Zeilen 78–89 und
`LatestRecipes.razor` Zeilen 151–159; `catch (JSException)` in
`ShareRecipeDialog.razor` Zeile 136 und `Cookbooks.razor` Zeile 199
(siehe [js-interop-und-logging.md](js-interop-und-logging.md)).
