# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan lückenhaft

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| AK 1: `dotnet build Rezepte.Web` (SDK 11.0.x) ohne BL0010/BL0012/BL0013/BL0016-Warnungen; NoWarn-Zeile samt Kommentar entfernt | Vollständig: alle 43 verifizierten Fundstellen sind den Regel-Commits zugeordnet (BL0010=1, BL0012=23, BL0013=11 inkl. physischer Zweitstelle `RecipeEdit.razor:462`, BL0016=8 — die `ImageCropper:152`-Stelle doppelt BL0010+BL0016 und explizit nur einmal bereinigt); NoWarn-Entfernung (csproj Zeilen 9–13, verifiziert vorhanden) als letzter Commit 6; Inventar-Re-Verifikation per Probe-Build als Schritt 1 | Akzeptanzszenario 1 (Happy Path): Release-Build mit `TreatWarningsAsErrors=true` + CI-Job `static-checks` grün + lokales Build-Log; Schritt 7 verlangt zusätzlich `dotnet format --verify-no-changes` | Abgedeckt |
| AK 2: verbleibende Unterdrückungen nur punktuell und begründet an den Fundstellen (kein projektweiter NoWarn) | Vollständig: `#pragma warning disable/restore BL0013` eng um `CircuitAuthHandler.cs:41` und `SettingsViewModel.cs:74` mit Begründungskommentar und Issue-#234-Verweis (Maintainer-Entscheid übernommen); korrekt: `#pragma` greift auf Analyzer-Diagnose-IDs und ist die engstmögliche Eingrenzung; alle anderen Stellen werden bereinigt statt unterdrückt | Indirekt über AK-1-Build-Nachweis: nach NoWarn-Entfernung würden unbegründete offene Warnungen den `TreatWarningsAsErrors`-Build brechen; die beiden `#pragma`-Stellen bleiben durch `CircuitAuthHandlerTests` (Fallback-Pfad-Fact) testseitig abgedeckt | Abgedeckt |
| AK 3: keine Verhaltensregression — Import-Fortschritt/Statusanzeigen (`CreateRecipeDialog`), `ImageCropper`-Upload-Auswertung, Auth-Abfragen unverändert; Smoke-Test der betroffenen Seiten/Dialoge durchgeführt | Umsetzung weitgehend: DTO-`Ok`-Auswertung ersetzt Parse-Block verhaltensgleich; BL0012-Entfernung nur an gemeldeten Stellen mit Kontextprüfung und explizitem Behalten des Pollschleifen-`StateHasChanged` (`CreateRecipeDialog:480`); `AuthStateTask` mit `null`-Defensivpfad bildet bisherige „nicht authentifiziert"-Pfade ab; Risikoabschnitt benennt Regression-Fallback (Einzelstelle begründet zurücknehmen) — **aber:** die Smoke-Abdeckung enumeriert nicht alle betroffenen Seiten/Dialoge (s. unten) | E2E: `RecipePage_ImageUpload_ViaImageCropper_ShowsImage`, `RecipePage_ScheduleDialog_Opens_AndRenders`, `CookbookPage_ImportButton_TriggersFilePicker`, `SettingsPages_Render_WithAuthDependentContent`, `CreateRecipeDialog_Opens_AndPhotoInputWorks` (alle mit Screenshots); manuell: URL-/KI-Import-Fortschritt, `RecipeEdit`-/`BackupRestore`-`confirm`. **Lücke:** `ShoppingList`-Seite, `Cookbooks`-Seite (CreateAsync/Drag-End), `RecipeEdit`-Seitenrender (ShowImagesOverlay/Beilagen-Suche) und `AddRecipeToShoppingListDialog` sind weder im E2E- noch im manuellen Smoke-Umfang benannt; geometrische Assertions für die Dialog-Tests fehlen | Lücke |

## Fehlende oder unvollständige Testanforderungen

- [ ] AK 3: Die Smoke-Abdeckung (E2E + manuelle Checkliste) benennt nicht alle betroffenen Seiten/Dialoge. Konkret fehlen: `ShoppingList` (BL0013: `userId`/`isEditMode` via `SettingsService` — gehört zur „Auth-Abfragen"-Nachweispflicht), `Cookbooks`-Seite (BL0012 ×3 inkl. `OnDragEnd`), `RecipeEdit`-Seitenrender jenseits des Lösch-`confirm` (BL0012 `ShowImagesOverlay`, BL0013 `SearchSideDishesAsync`/`LoadRecipeSearchResultByIdAsync`) und `AddRecipeToShoppingListDialog` (BL0013: `userId` für `GetRecipeIngredientGroupsAsync`). Die manuelle Smoke-Checkliste oder die E2E-Suite muss diese Flächen explizit enumerieren.
- [ ] AK 3 / Projektregel Dialog-Tests: Die geplanten Dialog-E2E-Tests (`ImageCropper`-Overlay, `CalendarEventDialog` via ScheduleDialog, `CreateRecipeDialog`) enthalten keine geometrischen Assertions (BoundingBox-Vergleich: Inhalt innerhalb der Dialog-/Container-Grenzen). Laut Projekt-Testregeln sind diese bei Plänen mit Dialogen/Overlays/Panels einzuplanen — mindestens für die drei geöffneten Dialoge ergänzen oder begründet verzichten.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Bild-Upload via `ImageCropper` (BL0010-DTO, BL0016-try/catch, BL0013-Auth, BL0012) | `BlazorCleanupSmokeTests.RecipePage_ImageUpload_ViaImageCropper_ShowsImage` + Screenshot | Abgedeckt |
| Kalender-Dialog öffnen (`RecipePage` BL0012/BL0016, `CalendarEventDialog` BL0013) | `RecipePage_ScheduleDialog_Opens_AndRenders` + Screenshot | Abgedeckt |
| Cookbook-Import-Button (`CookbookPage:271` `eval`-Interop nach try/catch) | `CookbookPage_ImportButton_TriggersFilePicker` + Screenshot | Abgedeckt |
| Auth-abhängige Settings-Inhalte (`AiSettings`, `ExportData`, `BackupRestore` BL0013/BL0016) | `SettingsPages_Render_WithAuthDependentContent` + Screenshots | Abgedeckt |
| `CreateRecipeDialog` öffnen + Foto-InputFile (`OnFileChange`, BL0012) | `CreateRecipeDialog_Opens_AndPhotoInputWorks` + Screenshot | Abgedeckt |
| URL-/KI-Import-Fortschritt im `CreateRecipeDialog` (Wartesituation, Pollschleife) | Manueller Smoke mit Screenshots — Begründung (echte Plugin-/Backend-Sessions nicht automatisierbar) nachvollziehbar; Regression-Rücknahme-Pfad im Risikoabschnitt definiert | Nicht erforderlich mit Begründung |
| Browser-`confirm`-Dialoge (`RecipeEdit.DeleteAsync`, `BackupRestore.RestoreAsync`, BL0016) | Manueller Smoke — Begründung (Playwright-Einschränkung bei nativen Dialogen) nachvollziehbar | Nicht erforderlich mit Begründung |
| `ShoppingList`-Seite (BL0013-Auth-Abfrage) | — nicht geplant | Lücke |
| `Cookbooks`-Seite (BL0012 `CreateAsync`/`OnDragEnd`) | — nicht geplant | Lücke |
| `RecipeEdit`-Seitenrender (BL0012/BL0013; Lösch-`confirm` ist separat manuell geplant) | — nur `confirm` geplant, nicht Seitenrender/Overlay/Beilagen-Suche | Lücke |
| `AddRecipeToShoppingListDialog` (BL0013-Auth-Abfrage; `RecipePage.OnShoppingListAdded` BL0016) | — nicht geplant (indirekt nur über `console.log`-try/catch von `RecipePage`) | Lücke |
| `RecipeSearch` (BL0013 in `RunSearchAsync`) | Kein neuer Test — bestehende `RecipeSearchBrowserTests` (7) + bUnit `RecipeSearchComponentTests` bleiben als Regression grün | Nicht erforderlich mit Begründung |
| Dialog-Geometrie (ImageCropper, CalendarEventDialog, CreateRecipeDialog) | — keine BoundingBox-Assertions geplant | Lücke |

## Fehlende oder unvollständige Planbestandteile

- [ ] Manuelle Smoke-Checkliste (Umsetzungsschritt 10) als vollständige Liste der betroffenen Flächen konkretisieren — aktuell nur Beispiele genannt; für die AK-3-Nachweispflicht („Smoke-Test der betroffenen Seiten/Dialoge") fehlt die Enumerierung aller 15 betroffenen Dateien/Flächen bzw. eine begründete Zuordnung (automatisiert / manuell / durch Bestandstests abgedeckt).

## Hinweise

- **Analyzer-Semantik geprüft und korrekt:** BL0010 wird durch die typisierte `InvokeAsync<ImageCropperUploadResult>`-Rückgabe aufgelöst (der Analyzer beanstandet spezifisch `InvokeAsync<object>`; `InvokeVoidAsync` wäre fachlich falsch, da der Rückgabewert ausgewertet wird). BL0012 darf entfernt werden — der Analyzer meldet nur nachweislich redundante Aufrufe; der Plan prüft dennoch je Stelle den Aufrufkontext und behält den Pollschleifen-Aufruf (`CreateRecipeDialog:480`) — das ist die korrekte Vorgehensweise, da Blazor in async Handlern nur beim ersten Yield und am Handler-Ende auto-rendert, nicht an jedem `await`. BL0013 ist `[CascadingParameter] Task<AuthenticationState>` die richtige Behebung (`<CascadingAuthenticationState>` in `App.razor:33–36` verifiziert vorhanden und beliefert auch den Prerender-Pfad). BL0016 reicht der lokale `try`/`catch`-Umfang (`JSDisconnectedException` + `JSException`/`Exception` → `LogWarning` + definierter Fallback) aus — entspricht dem Bestandsmuster und dem Maintainer-Entscheid; `BackupRestore` fehlende `ILogger`-Injection ist als Plan-Schritt enthalten.
- **Commit-/CI-Strategie korrekt:** ein Gesamt-PR mit Commits pro Regel und NoWarn-Entfernung als letztem Commit vermeidet den nicht mergebaren Zwischenstand („NoWarn raus, Warnungen offen") — das `static-checks`-Gate baut mit `TreatWarningsAsErrors=true`. Zwischencommits bleiben kompilierbar (`#pragma` ist auch bei aktivem NoWarn unschädlich).
- **Vollständigkeit der 43 Fundstellen:** alle 15 Dateien sind den Commit-Schritten und den Abschnitten „Änderungen an bestehenden Klassen" lückenlos zugeordnet (BL0012-Zeilen 23/23, BL0016 7+1 geteilt, BL0013 9+2 plus nicht gemeldete physische Stelle `RecipeEdit:462`).
- **Closing-Keyword:** Der Plan nennt den PR gegen `staging`, aber nicht die Commit-Message-/PR-Body-Konvention. Damit GitHub Issue #234 bei Promotion nach `main` automatisch schließt (Staging-Workflow), sollte die Commit-Message oder der PR-Body ein Closing-Keyword enthalten (`Closes #234` o. ä.) — im Plan ergänzen.
- **Seed-User-Rolle:** `SettingsPages_Render_WithAuthDependentContent` hängt davon ab, ob der `browsertest`-Seed-User Admin-Rechte hat; der Plan verweist zurecht auf Verifikation bei der Implementierung — als Voraussetzung im Testabschnitt festhalten.
- Entscheidung „`<AuthorizeView>` nur wo trivial" bei `AiSettings`/`ExportData` bleibt bewusst implementierungsoffen, hat aber mit CascadingParameter einen definierten Fallback — keine Planlücke.
