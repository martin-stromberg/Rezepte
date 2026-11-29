# Umsetzungsplan: Blazor-Analyseregeln BL0010/BL0012/BL0013/BL0016 — NoWarn entfernen und Altbestand bereinigen

## Übersicht

Die projektweite `<NoWarn>`-Zeile (`BL0010;BL0012;BL0013;BL0016` in `Rezepte.Web/Rezepte.Web.csproj`, Zeilen 9–13) wird entfernt und der verifizierte Bestand von 43 Warnungen in 15 Dateien regelweise bereinigt: typisierte Rückgabe für `imageCropper.uploadCroppedBlob` (BL0010), Entfernen gemeldeter `StateHasChanged()`-Aufrufe (BL0012), Umstellung auf `[CascadingParameter] Task<AuthenticationState>` in Komponenten bzw. begründete punktuelle Unterdrückung in den zwei Nicht-Komponenten (BL0013) und lokale `try`/`catch`-Absicherung von JS-Interop-Aufrufen (BL0016). Ergebnis ist ein warnungsfreier Build bei unverändertem Laufzeitverhalten; ein Gesamt-PR gegen `staging` mit getrennten Commits pro Regel.

## Scope-Klärung

Verbindliche fachliche Abgrenzung — übernommen aus `requirement.md` → `Fachlicher Scope` und den auf dem Issue kommentierten Maintainer-Entscheidungen:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Eine einzelne Analyzer-Fundstelle (BL0010/BL0012/BL0013/BL0016 in `Rezepte.Web`) — ein konkreter Aufruf bzw. Codeabschnitt in einer Razor-Komponente oder C#-Klasse. Scope sind genau die gemeldeten Stellen (43 Warnungen; bei BL0013 zusätzlich die physische zweite Aufrufstelle `RecipeEdit.razor:462`, die der Analyzer nicht separat meldet, aber denselben Befund trägt). |
| Auslösende Ereignisse | `dotnet build` von `Rezepte.Web` bzw. `Rezepte.sln` mit .NET SDK 11.0.x — lokal und in der CI (`static-checks` mit `TreatWarningsAsErrors=true`). Kein Laufzeitereignis. |
| Erwartete Wirkung | Build ohne BL0010/BL0012/BL0013/BL0016-Warnungen; `NoWarn`-Zeile samt Hinweiskommentar entfernt; nur punktuell begründete Unterdrückungen an zwei Fundstellen; keine sichtbare Verhaltensänderung (Import-Fortschritt, ImageCropper-Upload, Auth-Abfragen). |
| Umgang mit fehlenden Objekten | `ImageCropperUploadResult`-DTO: **erzeugen** (neue interne Klasse). Cascading Authentication State: **wiederverwenden** (`<CascadingAuthenticationState>` existiert bereits in `App.razor:34–36`, kein zusätzlicher Setup-Schritt nötig). Punktuelle `#pragma`-Unterdrückungen: **erzeugen** an `CircuitAuthHandler.cs` und `SettingsViewModel.cs`. `ILogger`-Injection in `BackupRestore.razor`: **erzeugen** (für das BL0016-Fehlverhalten). Zentraler Interop-Wrapper: **verwerfen** (Entscheidung: lokale `try`/`catch` nach Bestandsmuster). JS-Vertrag `uploadCroppedBlob`: **wiederverwenden** (liefert bereits `{ ok, status }`, keine JS-Änderung). |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine fachlichen Verhaltensänderungen an den betroffenen Features | Code-Quality-Aufgabe, Bereinigung verhaltensneutral (Akzeptanzkriterium 3) | bestätigt (requirement.md) |
| 2 | Keine Bereinigung anderer Analyzer-/Compiler-Warnungen | Scope ausschließlich die vier benannten Regeln | bestätigt (requirement.md) |
| 3 | Kein generelles Entfernen aller `StateHasChanged()`-Aufrufe | Nur gemeldete Stellen; `[JSInvokable]`-/Timer-Callback-Aufrufe ohne Auto-Render bleiben bestehen | bestätigt (requirement.md) |
| 4 | Kein Redesign des Authentifizierungskonzepts (`CircuitAuthHandler`/`SettingsViewModel` bleiben mit punktueller Unterdrückung) | Maintainer-Entscheid auf Issue #234: begründete Unterdrückung statt Redesign | bestätigt (Issue-Kommentar) |
| 5 | Keine leeren `catch`-Blöcke bei BL0016 | Jedes Fangen definiert Fehlverhalten: `ILogger.LogWarning` + Fallback-Return-Wert | bestätigt (requirement.md) |
| 6 | Keine Änderung an Projekten außerhalb `Rezepte.Web` (ausgenommen neue E2E-Smoke-Tests in `Rezepte.Tests.Browser`) | Requirement Scope-Ausschluss 6; neue Tests sind die verlangte Regressionssicherung | bestätigt (requirement.md) |
| 7 | Kein zentraler JS-Interop-Helper | Maintainer-Entscheid: lokale `try`/`catch`-Blöcke je Fundstelle nach etabliertem Muster | bestätigt (Issue-Kommentar) |
| 8 | Keine Änderung am JS-Vertrag `uploadCroppedBlob` (Signatur/Rückgabestruktur) | Typisierung ist auf C#-Seite ohne JS-Änderung abbildbar (`{ ok, status }` → DTO) | bestätigt (requirement.md, Nicht-Ziele) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| BL0010-Rückgabetyp (`ImageCropper.SaveAsync`) | Kleines internes DTO `ImageCropperUploadResult` (`Ok`, `Status`) statt `JsonElement` oder `InvokeVoidAsync` | `InvokeVoidAsync` ist fachlich falsch (Rückgabewert wird ausgewertet). DTO ist selbstdokumentierend, deserialisiert direkt per `InvokeAsync<ImageCropperUploadResult>` (Web-Defaults mappen `ok`/`status` case-insensitiv) und ersetzt den bisherigen `JsonSerializer.Serialize` + `JsonDocument.Parse`-Umweg (Zeilen 154–166). |
| BL0016-Fehlerbehandlung | Lokale `try`/`catch`-Blöcke je Fundstelle (`catch (JSDisconnectedException)` + `catch (JSException)`/`catch (Exception ex)` → `Logger.LogWarning` + definierter Fallback-Rückgabewert) | Maintainer-Entscheid; entspricht dem im Bestand etablierten Muster (`ImageCropper:78–89`, `LatestRecipes:151–159`). Kein Neubau eines zentralen Wrappers. |
| BL0013 in 9 Komponenten | `[CascadingParameter] private Task<AuthenticationState>? AuthStateTask { get; set; }` + `await` an den bisherigen `GetAuthenticationStateAsync()`-Stellen; `@inject AuthenticationStateProvider` entfernen, wo ungenutzt. `<AuthorizeView>` nur, wo `isAdmin` ausschließlich Markup-Gating steuert und die Umstellung trivial verhaltensneutral ist (Kandidaten: `AiSettings`, `ExportData`); sonst einheitlich CascadingParameter. | Maintainer-Entscheid; idiomatisches Blazor-Muster, Infrastruktur vorhanden (`App.razor:34–36`), bUnit-kompatibel (`AddAuthorization` stellt Cascading-Wert bereit). |
| BL0013 in `CircuitAuthHandler`/`SettingsViewModel` | `#pragma warning disable BL0013` / `#pragma warning restore BL0013` eng um die Aufrufstelle mit Begründungskommentar (Verweis auf Issue #234: `DelegatingHandler`/`ViewModel` haben keinen Cascading-Zugriff; der Provider-Aufruf ist hier der fachlich korrekte Fallback/Init-Pfad) | Maintainer-Entscheid: begründete punktuelle Unterdrückung statt Redesign. `#pragma` statt `[SuppressMessage]`, weil im App-Code noch keinerlei Unterdrückungsmechanismus existiert und `#pragma` an der exakten Zeile greift — engste mögliche Eingrenzung. |
| PR-/Commit-Struktur | Ein Gesamt-PR gegen `staging`, getrennte Commits pro Regel (Reihenfolge: BL0010 → BL0012 → BL0016 → BL0013 → NoWarn-Entfernung). Der PR-Body und die Commit-Message des finalen Commits enthalten das Closing-Keyword `Closes #234` | Maintainer-Entscheid; kleine getrennt reviewbare Einheiten, aber nur ein CI-Lauf und kein Zwischenstand „NoWarn raus, Warnungen offen" (CI-Gate `TreatWarningsAsErrors` würde sonst blockieren). `Closes #234` sorgt dafür, dass GitHub das Issue beim Erreichen von `main` automatisch schließt (Staging-Workflow: Schließung erst bei der Promotion staging→main). |
| Regressionssicherung | Bestehende Suites grün halten + neue Playwright-Smoke-Tests `BlazorCleanupSmokeTests` (OsInterface-Lane, `Rezepte.Tests.Browser`) mit Screenshots und geometrischen Assertions für alle geöffneten Dialoge + manuelle Smoke-Checkliste für nicht automatisierbare Flows | Akzeptanzkriterium 3 verlangt reale E2E-/Smoke-Abnahme aller betroffenen Oberflächen; die betroffenen Dialoge haben keine vorhandene E2E-Abdeckung (Testlücke in `inventory/tests.md`). Geometrische Assertions (BoundingBox: Inhalt vollständig innerhalb der Dialoggrenzen) sind für Dialoge/Overlays projektregel-pflichtig — Referenzmuster `PostingRulesOverlay_OpensAndCloses_ViaRibbon` (FinanceManager `0a94bb74`). |

## Programmabläufe

### ImageCropper-Upload mit typisierter Rückgabe (BL0010 + BL0016)

1. `SaveAsync` setzt `isUploading = true` und löst Token-Beschaffung wie bisher aus (Auth-State jetzt via `AuthStateTask`-CascadingParameter, siehe BL0013-Ablauf; Fallback Client-Storage unverändert).
2. Der bisherige Aufruf `JS.InvokeAsync<object>("imageCropper.uploadCroppedBlob", …)` wird zu `JS.InvokeAsync<ImageCropperUploadResult>("imageCropper.uploadCroppedBlob", …)`; die JS-Seite liefert unverändert `{ ok, status }`.
3. Der Interop-Aufruf liegt in einem `try`-Block; `catch (JSDisconnectedException)` und `catch (JSException)`/`catch (Exception ex)` loggen per `Logger.LogWarning` und setzen das Ergebnis auf `Ok = false` — Verhalten wie bisheriger Fehlerpfad (`OnUploaded.InvokeAsync(false)`).
4. Die Auswertung `ok = result?.Ok == true` ersetzt den bisherigen Serialize/Parse-Block.
5. `isUploading = false`, `OnUploaded.InvokeAsync(ok)` unverändert.

Beteiligte Klassen/Komponenten: `ImageCropper` (Component), `ImageCropperUploadResult` (neu), `IJSRuntime`, `ITokenService`, `ILogger<ImageCropper>`.

### Auth-State-Konsum in Komponenten (BL0013)

1. Betroffene Komponente deklariert `[CascadingParameter] private Task<AuthenticationState>? AuthStateTask { get; set; }`.
2. An jeder bisherigen `await AuthStateProvider.GetAuthenticationStateAsync()`-Stelle wird `var authState = AuthStateTask is null ? null : await AuthStateTask;` verwendet; bei `null` wird wie beim bisherigen „nicht authentifiziert"-Pfad verfahren (früher Return bzw. `isAdmin = false`), damit das Verhalten identisch bleibt.
3. `@inject AuthenticationStateProvider AuthStateProvider` wird entfernt, sofern keine weitere Verwendung bleibt.
4. `RecipeEdit.razor` erfasst **beide** Aufrufstellen (`SearchSideDishesAsync`:440 und `LoadRecipeSearchResultByIdAsync`:462), obwohl der Analyzer nur eine meldet.
5. Optional: `AiSettings`/`ExportData` — falls `isAdmin` nur Admin-Markup steuert, `<AuthorizeView Roles="Admin">` bzw. bestehendes AuthorizeView-Muster aus `MainLayout`/`Settings` wiederverwenden; andernfalls CascadingParameter wie oben.

Beteiligte Klassen/Komponenten: `RecipeEdit`, `RecipePage`, `RecipeSearch`, `ShoppingList`, `AiSettings`, `ExportData`, `AddRecipeToShoppingListDialog`, `CalendarEventDialog`, `ImageCropper`.

### Punktuelle Unterdrückung in Nicht-Komponenten (BL0013)

1. `CircuitAuthHandler.SendAsync` (`CircuitAuthHandler.cs:41`): `#pragma warning disable BL0013` direkt vor der Zeile, `#pragma warning restore BL0013` danach, Kommentar mit Begründung (DelegatingHandler außerhalb der Komponentenhierarchie; `GetAuthenticationStateAsync` ist der gewollte Circuit-Fallback, wenn `HttpContext.User` nicht authentifiziert ist; Verweis Issue #234).
2. `SettingsViewModel.InitializeAsync` (`SettingsViewModel.cs:74`): analog; Begründung: ViewModel ist keine Komponente und kann keinen CascadingParameter empfangen; einmalige Initialisierung beim Seitenaufruf.

Beteiligte Klassen: `CircuitAuthHandler`, `SettingsViewModel`.

### Entfernung gemeldeter `StateHasChanged()` (BL0012)

1. Pro gemeldeter Stelle (23 Fundstellen, Tabelle in `inventory/warnungen.md`) wird `StateHasChanged()` entfernt.
2. Vor jedem Entfernen kurze Prüfung des Aufrufkontexts: nur Blazor-Event-Handler (`@onclick`, `InputFile.OnChange`, `EventCallback`), Lifecycle oder synchroner UI-Kontext → entfernen. Nicht gemeldete Aufrufe in `[JSInvokable]`-Callbacks (`Cookbooks.OnJsDrop:247`), `InvokeAsync`-Lambdas und `Task.Run`-Debounce (`CalendarEventDialog:505`) bleiben unangetastet.
3. Besonderheit `CreateRecipeDialog.ImportFromUrlAsync`: die gemeldeten Stellen 427 (vor erstem `await` — Auto-Render beim ersten Yield), 516/525 (unmittelbar vor `return`) und 532 (`finally` — End-of-Handler-Render) sind entfernbar; der **nicht** gemeldete Aufruf Zeile 480 in der Pollschleife (Zwischen-Fortschritt alle 800 ms) bleibt zwingend bestehen.

Beteiligte Komponenten: `Cookbooks`, `CookbookPage`, `RecipeEdit`, `RecipePage`, `BackupRestore`, `CalendarEventDialog`, `CreateRecipeDialog`.

### JS-Interop-Absicherung (BL0016, verbleibende 7 Stellen)

1. Pro Fundstelle: `try`/`catch` um den Aufruf nach dem Bestandsmuster (`catch (JSDisconnectedException)` → Hinweis „Circuit weg, nichts zu tun"; `catch (JSException)`/`catch (Exception ex)` → `Logger.LogWarning`, definierter Fallback: `confirm`/`InvokeAsync<bool>` → `false`, `InvokeVoidAsync` → Methodenabbruch/Fortsetzung wie bisheriger Fehlerpfad).
2. `BackupRestore.razor` erhält `@inject ILogger<BackupRestore> Logger` (hat derzeit keine Logger-Injection; die anderen BL0016-Dateien haben bereits eine).
3. Die `ImageCropper`-Fundstelle entfällt — sie ist identisch mit der BL0010-Stelle und wird dort mit abgesichert.

Beteiligte Komponenten: `CookbookPage` (2), `RecipeEdit` (1), `RecipePage` (3), `BackupRestore` (1), `ImageCropper` (mit BL0010 zusammen).

### NoWarn-Entfernung und Verifikation

1. `Rezepte.Web.csproj` Zeilen 9–13 (Kommentar + `<NoWarn>`) entfernen.
2. `dotnet build Rezepte.Web` und `dotnet build Rezepte.sln -c Release -p:TreatWarningsAsErrors=true` lokal ohne BL-Warnungen.
3. `dotnet format Rezepte.sln --verify-no-changes --severity error` ohne Befund.

Beteiligte Dateien: `Rezepte.Web/Rezepte.Web.csproj`.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `ImageCropperUploadResult` | interne DTO-Klasse (`Rezepte.Web/Components/Shared/ImageCropperUploadResult.cs`) | Typisierte Rückgabe von `imageCropper.uploadCroppedBlob` (`Ok`, `Status`); ersetzt `InvokeAsync<object>` + Serialize/Parse-Auswertung. |

## Änderungen an bestehenden Klassen

### `Rezepte.Web.csproj` (Projektdatei)

- **Entfernt:** `<NoWarn>`-Eintrag (Zeile 13) samt Hinweiskommentar (Zeilen 9–12) — erst nach vollständiger Bereinigung aller vier Regeln.

### `ImageCropper` (Razor-Komponente)

- **Geänderte Methoden:** `SaveAsync` — `InvokeAsync<object>` → `InvokeAsync<ImageCropperUploadResult>` mit `try`/`catch` (deckt BL0010 + BL0016 an Zeile 152 ab); Serialize/Parse-Auswertung durch `result?.Ok == true` ersetzt; `GetAuthenticationStateAsync()` → `await AuthStateTask` (BL0013).
- **Neue Eigenschaften:** `AuthStateTask` (`Task<AuthenticationState>?`, `[CascadingParameter]`).
- **Entfernt:** `@inject AuthenticationStateProvider`, sofern danach ungenutzt.

### `RecipeEdit` (Razor-Komponente)

- **Geänderte Methoden:** `SearchSideDishesAsync` (Zeile 440) und `LoadRecipeSearchResultByIdAsync` (Zeile 462) — Auth-State via `AuthStateTask`; `DeleteAsync` — `confirm`-Interop mit `try`/`catch` (Fallback `false` = kein Löschen); `ShowImagesOverlay` — gemeldetes `StateHasChanged()` (Zeile 406) entfernen.
- **Neue Eigenschaften:** `AuthStateTask` (`[CascadingParameter]`).

### `RecipePage` (Razor-Komponente)

- **Geänderte Methoden:** `OnInitializedAsync` — Auth-State via `AuthStateTask` (BL0013); `OpenScheduleDialog` (BL0012:285 + BL0016:272 `console.log`), `OnCalendarSaved` (300), `OnImageSelected` (327/339), `ShowAllImages` (379/381), `OnCookbookAssignmentsSaved` (470) — gemeldete `StateHasChanged()` entfernen; `OnCroppedUploaded` (BL0016:364 `alert`), `OnShoppingListAdded` (BL0016:453 `console.log`) — `try`/`catch`.
- **Neue Eigenschaften:** `AuthStateTask` (`[CascadingParameter]`).

### `RecipeSearch` (Razor-Komponente)

- **Geänderte Methoden:** `RunSearchAsync` (Zeile 166) — Auth-State via `AuthStateTask`.
- **Neue Eigenschaften:** `AuthStateTask` (`[CascadingParameter]`).

### `ShoppingList` (Razor-Komponente)

- **Geänderte Methoden:** `OnInitializedAsync` (Zeile 174) — Auth-State via `AuthStateTask`.
- **Neue Eigenschaften:** `AuthStateTask` (`[CascadingParameter]`).

### `AiSettings` (Razor-Komponente)

- **Geänderte Methoden:** Lademethode (Zeile 294) — `isAdmin` via `AuthStateTask` oder `<AuthorizeView Roles="Admin">`, falls das Markup-Gating trivial abbildbar ist.
- **Neue Eigenschaften:** `AuthStateTask` (`[CascadingParameter]`), falls CascadingParameter-Route gewählt.

### `ExportData` (Razor-Komponente)

- **Geänderte Methoden:** `OnInitializedAsync` (Zeile 52) — `isAdmin` via `AuthStateTask` (`.ConfigureAwait(false)` entfällt) oder `<AuthorizeView>`-Gating wie bei `AiSettings`.

### `AddRecipeToShoppingListDialog` (Razor-Komponente)

- **Geänderte Methoden:** `LoadAsync` (Zeile 122) — Auth-State via `AuthStateTask`.
- **Neue Eigenschaften:** `AuthStateTask` (`[CascadingParameter]`).

### `CalendarEventDialog` (Razor-Komponente)

- **Geänderte Methoden:** `TriggerRecipeSearchAsync` (Zeile 508) — Auth-State via `AuthStateTask` (läuft aus Debounce-Pfad; `await` auf CascadingParameter bleibt gültig); `ShowRecipePickerAsync` — gemeldetes `StateHasChanged()` (Zeile 442) entfernen. Debounce-`StateHasChanged()` (Zeile 505, nicht gemeldet) bleibt.
- **Neue Eigenschaften:** `AuthStateTask` (`[CascadingParameter]`).

### `Cookbooks` (Razor-Komponente)

- **Geänderte Methoden:** `CreateAsync` (Zeilen 162, 185) und `OnDragEnd` (Zeile 219) — gemeldete `StateHasChanged()` entfernen; `OnJsDrop` (Zeile 247, `[JSInvokable]`-Kontext, nicht gemeldet) bleibt.

### `CookbookPage` (Razor-Komponente)

- **Geänderte Methoden:** `OpenMultiAssign` — gemeldetes `StateHasChanged()` (Zeile 374) entfernen; `TriggerImportFile` (`eval`-Klick, Zeile 271) und `OnImportInputFile` (`alert`, Zeile 294) — `try`/`catch` mit `Logger.LogWarning`.

### `BackupRestore` (Razor-Komponente)

- **Geänderte Methoden:** `OnFileSelected` — gemeldetes `StateHasChanged()` (Zeile 288) entfernen; `RestoreAsync` — `confirm`-Interop (Zeile 300) mit `try`/`catch` (Fallback `false`).
- **Neue Injection:** `@inject ILogger<BackupRestore> Logger`.

### `CreateRecipeDialog` (Razor-Komponente)

- **Geänderte Methoden:** `OnFileChange` (287, 394), `ImportFromUrlAsync` (427, 516, 525, 532), `SubmitCollectionSelectionAsync` (748, 755), `RunTestlaufAsync` (774) — gemeldete `StateHasChanged()` entfernen. Alle nicht gemeldeten Aufrufe (u. a. Pollschleifen-Zwischenstand Zeile 480, `ShowUserConfirmationAsync`-Lambda Zeile 549) bleiben.

### `CircuitAuthHandler` (Service-Klasse)

- **Geänderte Methoden:** `SendAsync` — `#pragma warning disable/restore BL0013` eng um Zeile 41 mit Begründungskommentar; Logik unverändert.

### `SettingsViewModel` (ViewModel-Klasse)

- **Geänderte Methoden:** `InitializeAsync` — `#pragma warning disable/restore BL0013` eng um Zeile 74 mit Begründungskommentar; Logik unverändert.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine — keine neuen oder geänderten Eingaben. Das DTO bildet ausschließlich den bestehenden JS-Vertrag ab (`ok`, `status`); bei fehlendem/fehlerhaftem Ergebnis gilt `Ok = false` wie im bisherigen Fehlerpfad.

## Konfigurationsänderungen

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `<NoWarn>` in `Rezepte.Web.csproj` | MSBuild-Property | entfällt | Entfernung nach Bereinigung (Akzeptanzkriterium 1) |

Keine Laufzeit-/`appsettings`-Änderungen.

## Seiteneffekte und Risiken

- **`CreateRecipeDialog`-Importfortschritt:** Das Entfernen der gemeldeten `StateHasChanged()`-Aufrufe in `ImportFromUrlAsync` ist nur sicher, solange der Pollschleifen-Zwischenstand (nicht gemeldete Zeile 480) bestehen bleibt. Risiko: Sollte der Smoke-Test zeigen, dass der Fortschritt nicht mehr aktualisiert, wäre das eine Verhaltensregression — dann ist die betroffene Einzelstelle mit Begründung zurückzunehmen (Akzeptanzkriterium 3 hat Vorrang vor der Warnungsentfernung; notfalls punktuelle `#pragma`-Unterdrückung).
- **CI-Gate `static-checks`:** Release-Build mit `TreatWarningsAsErrors=true` macht jeden Zwischenstand mit offenen BL-Warnungen zu einem Build-Fehler — die Bereinigung aller vier Regeln und die NoWarn-Entfernung müssen im selben PR vollständig sein.
- **CascadingParameter während Prerender:** `<CascadingAuthenticationState>` beliefert `Task<AuthenticationState>` auch im Prerender-Pfad (vorhandene `AuthorizeRouteView`-/`AuthorizeView`-Nutzung belegt das); `null`-Defensivcheck an jeder Umstellungsstelle verhindert `NullReferenceException` in Sonderpfaden.
- **`ExportData.ConfigureAwait(false)`:** Beim Umstellen auf `await AuthStateTask` entfällt `.ConfigureAwait(false)` auf diesem Await — im UI-Kontext verhaltensneutral bis wünschenswert (SynchronizationContext bleibt erhalten).
- **bUnit-Tests:** Komponenten ohne `@inject AuthenticationStateProvider` bleiben über `AddAuthorization()`/`SetAuthorized` testbar — `RecipeSearchComponentTests` muss grün bleiben; kein Bruch erwartet.
- **`ImageCropper`-Rückgabeauswertung:** DTO-Deserialisierung ist strenger als `JsonDocument` — schlägt die Deserialisierung fehl, greift der neue `catch`-Block (bisher: `ok=false` über Parse-Fehler). Verhalten bleibt gleich.

## Umsetzungsreihenfolge

1. **Inventar-Re-Verifikation per Probe-Build**
   - Voraussetzungen: Keine (SDK 11.0.100 vorhanden, `dotnet restore Rezepte.sln` bereits gelaufen).
   - Beschreibung: `dotnet build Rezepte.Web/Rezepte.Web.csproj -p:NoWarn= --no-incremental`; Erwartung exakt 43 Warnungen in 15 Dateien gemäß `inventory/warnungen.md`. Abweichungen (verschobene Zeilen, neue Stellen) werden vor Schritt 2 in den Plan eingearbeitet.

2. **Commit 1 — BL0010: typisierte Upload-Rückgabe im `ImageCropper`** (inkl. BL0016 an derselben Stelle)
   - Voraussetzungen: Keine.
   - Beschreibung: `ImageCropperUploadResult` anlegen (`Components/Shared/`); `SaveAsync` auf `InvokeAsync<ImageCropperUploadResult>` umstellen, Serialize/Parse-Auswertung entfernen, `try`/`catch` (`JSDisconnectedException`, `JSException`, `Exception` → `Logger.LogWarning`, Fallback `Ok=false`) ergänzen. Die BL0016-Fundstelle an dieser Zeile ist damit mit abgedeckt und fällt in Schritt 4 nicht erneut an.

3. **Commit 2 — BL0012: 23 gemeldete `StateHasChanged()` entfernen**
   - Voraussetzungen: Keine.
   - Beschreibung: Je Fundstelle Aufrufkontext prüfen (nur gemeldete Stellen; Event-/Lifecycle-Kontext) und entfernen — `Cookbooks` (3), `CookbookPage` (1), `RecipeEdit` (1), `RecipePage` (7), `BackupRestore` (1), `CalendarEventDialog` (1), `CreateRecipeDialog` (9). Nicht gemeldete Aufrufe bleiben.

4. **Commit 3 — BL0016: verbleibende 7 JS-Interop-Aufrufe absichern**
   - Voraussetzungen: Schritt 2 (ImageCropper-Stelle bereits abgedeckt).
   - Beschreibung: `try`/`catch` nach Bestandsmuster an `CookbookPage` (2), `RecipeEdit.DeleteAsync` (1), `RecipePage` (3), `BackupRestore.RestoreAsync` (1); `@inject ILogger<BackupRestore> Logger` ergänzen. Fallbacks: `confirm` → `false`; `eval`/`alert`/`console.log` → LogWarning und Weiterlauf.

5. **Commit 4 — BL0013: Komponenten auf Cascading Authentication State umstellen**
   - Voraussetzungen: `<CascadingAuthenticationState>` in `App.razor:34–36` vorhanden (verifiziert).
   - Beschreibung: 9 Komponenten (`RecipeEdit` inkl. beider Aufrufstellen, `RecipePage`, `RecipeSearch`, `ShoppingList`, `AiSettings`, `ExportData`, `AddRecipeToShoppingListDialog`, `CalendarEventDialog`, `ImageCropper`): `AuthStateTask`-CascadingParameter, `await AuthStateTask` mit `null`-Defensivpfad, `@inject AuthenticationStateProvider` entfernen wo ungenutzt; `<AuthorizeView>` nur wo `isAdmin` reines Markup-Gating ist.

6. **Commit 5 — BL0013: punktuelle Unterdrückung in Nicht-Komponenten**
   - Voraussetzungen: Keine.
   - Beschreibung: `#pragma warning disable/restore BL0013` mit Begründungskommentar (Verweis Issue #234) um `CircuitAuthHandler.cs:41` und `SettingsViewModel.cs:74`; keine Logikänderung.

7. **Commit 6 — NoWarn und Hinweiskommentar aus `Rezepte.Web.csproj` entfernen**
   - Voraussetzungen: Schritte 2–6 abgeschlossen, lokaler Build ohne BL-Warnungen.
   - Beschreibung: Zeilen 9–13 entfernen; `dotnet build Rezepte.Web` (Debug) und `dotnet build Rezepte.sln -c Release -p:TreatWarningsAsErrors=true` verifizieren; `dotnet format Rezepte.sln --verify-no-changes --severity error` ohne Befund.

8. **Bestehende Suites ausführen**
   - Voraussetzungen: Schritte 2–7.
   - Beschreibung: `dotnet test Rezepte.Tests --filter "Category!=OsInterface"` (779 erwartet), `--filter "Category=OsInterface"` (15 erwartet), `dotnet test Rezepte.Tests.Browser` (37 + neue Smoke-Tests erwartet).

9. **Neue Playwright-Smoke-Tests mit Screenshots und geometrischen Assertions**
   - Voraussetzungen: Schritte 2–7 (geänderte App), `RezepteAppFixture`-/`PlaywrightBrowserFixture`-/`RecipeSeedHelper`-Infrastruktur (vorhanden), Playwright-Browser installiert (verifiziert). **Voraussetzung mit Restunsicherheit:** der `browsertest`-Seed-User muss Admin-Rechte haben — im Code verifiziert (`AuthController.Register` → `UserService.RegisterAsync` setzt `IsAdmin = isFirst`, `UserService.cs:143–148`; die Fixture registriert den User als ersten User auf einer frischen Temp-DB und ohne Demo-Daten, `RezepteAppFixture.RegisterTestUserAsync`); der `SettingsPages_Render_WithAuthDependentContent`-Test bestätigt das Laufzeitverhalten (Admin-abhängige Bereiche sichtbar). Falls die Rolle wider Erwarten fehlt, schlägt dieser Test fehl und die Admin-Voraussetzung ist direkt in der Fixture bzw. im Test-Setup abzusichern — nicht stillschweigend umschiffen.
   - Beschreibung: Neue Testklasse `BlazorCleanupSmokeTests` in `Rezepte.Tests.Browser` (Category `OsInterface`); Szenarien siehe Abschnitt Tests (inkl. der vier neuen Flächen `ShoppingList`, `Cookbooks`, `RecipeEdit`-Render, `AddRecipeToShoppingListDialog`); Screenshot-Artefakte pro Szenario (Muster: `PlaywrightTraces`/Screenshot-Ablage der Suite); geometrische Assertions per BoundingBox-Vergleich für alle geöffneten Dialoge/Overlays.

10. **Manueller Smoke-Test der restlichen Flächen (vollständige Checkliste) + PR**
    - Voraussetzungen: Schritte 2–9.
    - Beschreibung: Manuell gestartete App (analog `RezepteAppFixture`-Mechanik). Die Checkliste deckt alle Restflächen der Smoke-Abdeckungs-Matrix (Abschnitt Tests) ab, konkret: URL-Import-Fortschritt und KI-Foto-Import im `CreateRecipeDialog` (Pollschleife, Zeile 480), `RecipeEdit`-Lösch-`confirm` (`DeleteAsync`), `BackupRestore`-`confirm` (`RestoreAsync`), `Cookbooks`-Drag-End (`OnDragEnd`, Zeile 219) und der `CookbookPage`-`alert`-Fehlerpfad (`OnImportInputFile`, Zeile 294) — Screenshots als Nachweis im PR. Anschließend PR gegen `staging` mit PR-Body `Closes #234` (Issue schließt bei Promotion nach `main`); PR-Checks per `gh pr checks --watch --fail-fast` beobachten.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `RecipePage_ImageUpload_ViaImageCropper_ShowsImage` | `Rezepte.Tests.Browser/BlazorCleanupSmokeTests.cs` | Seeded Rezept öffnen → Bild auswählen → ImageCropper-Dialog → Crop/Save → Bild sichtbar; Screenshot + geometrische Assertion (Inhalt innerhalb der ImageCropper-Overlay-Grenzen). Deckt BL0010-DTO-Pfad, BL0016 `try`/`catch`, BL0013 in `RecipePage`+`ImageCropper`, BL0012 in `OnImageSelected`/`OnCroppedUploaded`. |
| `RecipePage_ScheduleDialog_Opens_AndRenders` | `BlazorCleanupSmokeTests` | `OpenScheduleDialog` (enthält BL0016-`console.log`) öffnet `CalendarEventDialog` sichtbar; Screenshot + geometrische Assertion; Deckt BL0013 `CalendarEventDialog`, BL0012 `RecipePage:285`. |
| `CookbookPage_ImportButton_TriggersFilePicker` | `BlazorCleanupSmokeTests` | Cookbook-Seite → Import-Button (BL0016 `eval`-Klick) → FileChooser-Event; Screenshot. Deckt `CookbookPage:271` und den `OpenMultiAssign`-Renderpfad (BL0012:374) indirekt über den Seitenrender. |
| `SettingsPages_Render_WithAuthDependentContent` | `BlazorCleanupSmokeTests` | `AiSettings`, `ExportData`, `BackupRestore` (und damit indirekt `Settings.razor` → `SettingsViewModel.InitializeAsync`) rendern mit Seed-User; Admin-abhängige Bereiche sichtbar — **Voraussetzung: `browsertest`-Seed-User ist Admin** (code-verifiziert via `IsAdmin = isFirst`, `UserService.cs:143–148`; Laufzeit-Verifikation durch diesen Test); Screenshots. Deckt BL0013 `AiSettings`/`ExportData`, BL0016 `BackupRestore:300` indirekt. |
| `CreateRecipeDialog_Opens_AndPhotoInputWorks` | `BlazorCleanupSmokeTests` | Dialog öffnen, Foto-`InputFile` (`OnFileChange`, BL0012:287/394) setzen → UI-Reaktion sichtbar; Screenshot + geometrische Assertion. Deckt BL0012-Entfernungen im Dialog-Öffnungspfad. |
| `ShoppingListPage_Renders_ForSeedUser` | `BlazorCleanupSmokeTests` | `/shopping-list` aufrufen → Seite rendert mit Gruppen-/Empty-State; Screenshot. Deckt BL0013 `ShoppingList` (`userId`/`isEditMode` via `SettingsService` aus CascadingParameter) — „Auth-Abfragen"-Nachweispflicht. |
| `CookbooksPage_Renders_AndCreateAddsCookbook` | `BlazorCleanupSmokeTests` | `/cookbooks` aufrufen → Liste rendert; neues Kochbuch über die UI anlegen → Eintrag erscheint; Screenshot. Deckt BL0012 `Cookbooks.CreateAsync` (162/185) im realen Event-Pfad; `OnDragEnd` (219) bleibt manueller Smoke (Drag-End-Event in Playwright nicht zuverlässig auslösbar). |
| `RecipeEditPage_Renders_ForSeededRecipe` | `BlazorCleanupSmokeTests` | Seeded Rezept → `/recipes/{Id}/edit` aufrufen → Edit-Form rendert; Screenshot. Deckt den `RecipeEdit`-Renderpfad (BL0012 `ShowImagesOverlay`-Kontext indirekt, BL0013 in `SearchSideDishesAsync`/`LoadRecipeSearchResultByIdAsync` beim Laden); Beilagen-Suche optional antriggern, falls das Feld ohne weiteren Seed-Umfang erreichbar ist; Lösch-`confirm` bleibt manueller Smoke. |
| `RecipePage_AddToShoppingListDialog_Opens_AndRenders` | `BlazorCleanupSmokeTests` | Seeded Rezept → `RecipePage` → Button „AddIngredientsToShoppingList" → `AddRecipeToShoppingListDialog` rendert sichtbar (LoadAsync → BL0013 `userId` → `GetRecipeIngredientGroupsAsync`); Screenshot + geometrische Assertion. Falls das Seed-Rezept Zutatengruppen liefert: Auswahl + Hinzufügen abschließen → deckt zusätzlich `RecipePage.OnShoppingListAdded` (BL0016 `console.log` in `try`/`catch`); sonst Empty-State als Nachweis. |
| Hilfsmethode `SaveScreenshotAsync(name)` | `BlazorCleanupSmokeTests` (oder Wiederverwendung `PlaywrightTraces`) | Einheitliche Screenshot-Ablage pro Szenario als Abnahme-Nachweis. |
| Hilfsmethode `AssertContentWithinDialogBoundsAsync(dialogLocator, contentLocator)` | `BlazorCleanupSmokeTests` | Geometrische Assertion per BoundingBox-Vergleich: Dialog-Inhalt liegt vollständig innerhalb der Dialog-/Container-Grenzen (kein Layout-Überlauf). Wird in allen Dialog-Tests aufgerufen (ImageCropper-Overlay, `CalendarEventDialog`, `CreateRecipeDialog`, `AddRecipeToShoppingListDialog`) — Referenzmuster `PostingRulesOverlay_OpensAndCloses_ViaRibbon` (FinanceManager `0a94bb74`). |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `Rezepte.Tests/Components/RecipeSearchComponentTests.cs` | Keine Anpassung erwartet — `AddAuthorization()`/`SetAuthorized` stellt Cascading-Wert weiterhin bereit; **verifizieren**, dass die Suite grün bleibt. |
| `Rezepte.Tests/Services/CircuitAuthHandlerTests.cs` | Keine Anpassung — `#pragma` ändert kein Verhalten; Fallback-Pfad-Test deckt die unterdrückte Zeile weiter ab. |
| `Rezepte.Tests/Components/Shared/CollectionImportSelectionStateTests.cs` | Keine Anpassung — reine Zustandslogik, kein Render-/Auth-Bezug. |

### E2E-Tests (primärer Funktionsnachweis)

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Bild-Upload über `ImageCropper` auf `RecipePage` (inkl. geometrischer Assertion) | `BlazorCleanupSmokeTests.RecipePage_ImageUpload_ViaImageCropper_ShowsImage` | AK 3: Upload-Auswertung `ImageCropper` unverändert | Einziger realer Durchlauf des geänderten JS-Interop-Vertrags (DTO-Deserialisierung, `try`/`catch`, CascadingParameter-Auth) — Unit-Tests können den Interop-Roundtrip nicht abbilden. |
| Pflicht | Kalender-Dialog von `RecipePage` öffnen (inkl. geometrischer Assertion) | `RecipePage_ScheduleDialog_Opens_AndRenders` | AK 3: betroffene Seiten/Dialoge ohne Regression | Deckt gleichzeitig BL0016 (`console.log` in `try`/`catch`) und BL0013 (`CalendarEventDialog`) im realen Render-Pfad ab. |
| Pflicht | Cookbook-Import-Button löst Dateiauswahl aus | `CookbookPage_ImportButton_TriggersFilePicker` | AK 3: `eval`-Interop funktioniert nach `try`/`catch`-Umbau | Verifiziert, dass der `eval`-Aufruf trotz neuem Exception-Handling den Klick real auslöst. |
| Pflicht | Settings-Seiten mit Auth-abhängigem Inhalt | `SettingsPages_Render_WithAuthDependentContent` | AK 3: Auth-Abfragen (`isAdmin`) unverändert | CascadingParameter-Umstellung ändert die Bezugsquelle des Auth-State — nur E2E zeigt, dass Prerender + interaktiver Circuit denselben `isAdmin`-Wert liefern. Voraussetzung: Seed-User ist Admin (siehe Abschnitt „Neue Tests"). |
| Pflicht | `CreateRecipeDialog` öffnen + Foto-Dateiauswahl (inkl. geometrischer Assertion) | `CreateRecipeDialog_Opens_AndPhotoInputWorks` | AK 3: `OnFileChange`-Pfad nach BL0012-Entfernung | Prüft, dass der Datei-Upload-Handler nach Entfernen der `StateHasChanged()`-Aufrufe weiterhin UI-Updates auslöst. |
| Pflicht | `ShoppingList`-Seite rendert für Seed-User | `ShoppingListPage_Renders_ForSeedUser` | AK 3: Auth-Abfragen (`userId`/`isEditMode`) unverändert — explizite Nachweispflicht „Auth-Abfragen" | `ShoppingList` ist eine der BL0013-Umstellungsflächen; nur der reale Seitenaufruf belegt, dass `AuthStateTask` auch hier beliefert wird. |
| Pflicht | `Cookbooks`-Seite rendert + Kochbuch anlegen | `CookbooksPage_Renders_AndCreateAddsCookbook` | AK 3: betroffene Seiten ohne Regression | `CreateAsync` enthält zwei der BL0012-Entfernungen — nur der echte `@onclick`-Pfad zeigt, dass UI-Updates (Liste, Busy-State) weiterhin rendern. |
| Pflicht | `RecipeEdit`-Seite rendert für Seed-Rezept | `RecipeEditPage_Renders_ForSeededRecipe` | AK 3: betroffene Seiten ohne Regression | `RecipeEdit` trägt BL0012-, BL0013- (zwei physische Aufrufe) und BL0016-Änderungen — der Seitenrender prüft den zusammengesetzten Umbau. |
| Pflicht | `AddRecipeToShoppingListDialog` von `RecipePage` öffnen (inkl. geometrischer Assertion) | `RecipePage_AddToShoppingListDialog_Opens_AndRenders` | AK 3: betroffene Seiten/Dialoge ohne Regression | `LoadAsync` ist eine BL0013-Auth-Stelle (`userId` → `GetRecipeIngredientGroupsAsync`); der Dialog hat keine Bestands-E2E-Abdeckung. |
| Pflicht (manuell) | URL-Import-Fortschritt + KI-Foto-Import im `CreateRecipeDialog`; `RecipeEdit`-Lösch-`confirm`; `BackupRestore`-`confirm`; `Cookbooks`-`OnDragEnd`; `CookbookPage`-`alert`-Fehlerpfad | Manueller Smoke mit Screenshots (App-Start analog `RezepteAppFixture`) | AK 3: Fortschritts-/Statusanzeigen unverändert | Import-Sessions benötigen laufende Plugin-/Backend-Flows mit echten externen Aufrufen; Browser-`confirm`/`alert` ist im Playwright-Kontext nur eingeschränkt sinnvoll automatisierbar; `ondragend` ist in Playwright nicht zuverlässig feuerbar. Nachweis per Screenshots im PR. |

Welche bestehenden E2E-Tests müssen angepasst werden? Keine — die 37 bestehenden Browser-Tests berühren die geänderten Stellen nur indirekt und müssen grün bleiben (Regression).

### Vollständige Smoke-Abdeckungs-Matrix (AK 3: „Smoke-Test der betroffenen Seiten/Dialoge")

Zuordnung aller 15 betroffenen Dateien zu ihrem Nachweisweg — automatisiert (E2E/Bestandstests) oder manuell:

| Betroffene Datei | Regeln | Nachweisweg |
|------------------|--------|-------------|
| `Components/Shared/ImageCropper.razor` | BL0010, BL0013, BL0016 | E2E `RecipePage_ImageUpload_ViaImageCropper_ShowsImage` |
| `Components/Pages/RecipePage.razor` | BL0012 ×7, BL0013, BL0016 ×3 | E2E `RecipePage_ImageUpload_ViaImageCropper_ShowsImage` + `RecipePage_ScheduleDialog_Opens_AndRenders` + `RecipePage_AddToShoppingListDialog_Opens_AndRenders` (letzterer deckt `OnShoppingListAdded`-`console.log`, sofern Zutatengruppen vorhanden) |
| `Components/Shared/CalendarEventDialog.razor` | BL0012, BL0013 | E2E `RecipePage_ScheduleDialog_Opens_AndRenders` |
| `Components/Shared/AddRecipeToShoppingListDialog.razor` | BL0013 | E2E `RecipePage_AddToShoppingListDialog_Opens_AndRenders` |
| `Components/Pages/ShoppingList.razor` | BL0013 | E2E `ShoppingListPage_Renders_ForSeedUser` |
| `Components/Pages/Cookbooks.razor` | BL0012 ×3 | E2E `CookbooksPage_Renders_AndCreateAddsCookbook` (CreateAsync 162/185); `OnDragEnd` (219) manuell |
| `Components/Pages/CookbookPage.razor` | BL0012, BL0016 ×2 | E2E `CookbookPage_ImportButton_TriggersFilePicker` (Seitenrender + `eval` 271); `alert`-Fehlerpfad (294) manuell |
| `Components/Pages/RecipeEdit.razor` | BL0012, BL0013 ×2, BL0016 | E2E `RecipeEditPage_Renders_ForSeededRecipe`; Lösch-`confirm` (380) manuell |
| `Components/Settings/BackupRestore.razor` | BL0012, BL0016 | E2E `SettingsPages_Render_WithAuthDependentContent` (Render); `confirm` (300) manuell |
| `Components/Settings/ExportData.razor` | BL0013 | E2E `SettingsPages_Render_WithAuthDependentContent` |
| `Components/Settings/AiSettings.razor` | BL0013 | E2E `SettingsPages_Render_WithAuthDependentContent` |
| `ViewModels/SettingsViewModel.cs` | BL0013 (pragma) | Indirekt: `Settings.razor` → `InitializeAsync` im E2E `SettingsPages_Render_WithAuthDependentContent` (Settings-Render) |
| `Components/Shared/CreateRecipeDialog.razor` | BL0012 ×9 | E2E `CreateRecipeDialog_Opens_AndPhotoInputWorks` (OnFileChange-Pfad); URL-/KI-Import-Fortschritt (`ImportFromUrlAsync`, `RunTestlaufAsync`, `SubmitCollectionSelectionAsync`) manuell |
| `Components/Pages/RecipeSearch.razor` | BL0013 | Bestandstests: `RecipeSearchBrowserTests` (7 E2E) + `RecipeSearchComponentTests` (bUnit) — bleiben als Regression grün, kein neuer Test nötig |
| `Services/CircuitAuthHandler.cs` | BL0013 (pragma) | Bestandstests: `CircuitAuthHandlerTests` (4 Facts, inkl. Fallback-Pfad) — `#pragma` ändert kein Verhalten |

Damit ist jede der 15 betroffenen Dateien entweder automatisiert oder in der manuellen Checkliste (Umsetzungsschritt 10) begründet zugeordnet — keine unabgedeckte Fläche.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: warnungsfreier Build | `dotnet build Rezepte.sln -c Release -p:TreatWarningsAsErrors=true` | Branch nach allen Commits; `NoWarn` entfernt | Build ausführen | 0 BL0010/BL0012/BL0013/BL0016-Warnungen, Build erfolgreich | CI-Job `static-checks` grün + lokales Build-Log |
| 2 | Bild-Upload (Happy Path, Nutzerfluss) | Nutzer wählt Bild auf `RecipePage` und bestätigt Crop | Rezept existiert (Seed), Nutzer eingeloggt; `AuthStateTask` wird durch `CascadingAuthenticationState` beliefert | Bild wählen → `ImageCropper` öffnet → Save → `uploadCroppedBlob` liefert `{ ok:true }` → `OnUploaded(true)` | Bild erscheint am Rezept; keine Fehlermeldung | `BlazorCleanupSmokeTests.RecipePage_ImageUpload_ViaImageCropper_ShowsImage` + Screenshot |
| 3 | Importfortschritt (Wartesituation) | Nutzer startet URL-Import im `CreateRecipeDialog` | Import-Plugins gebaut; Session wird serverseitig gestartet | `ImportFromUrlAsync` startet → Pollschleife alle 800 ms → Statusanzeige aktualisiert sich sichtbar | Fortschritts-/Fehlertexte werden fortlaufend gerendert (Pollschleifen-`StateHasChanged` Zeile 480 unangetastet) | Manueller Smoke mit Screenshots (AK 3); bei Nicht-Rendern = Regression → Einzelstelle begründet zurücknehmen |
| 4 | Auth-Abfrage (Rolle) | Nutzer öffnet Settings-Seiten, `/shopping-list` und den `AddRecipeToShoppingListDialog` auf einer `RecipePage` | Eingeloggt (Seed-User, Admin — siehe Voraussetzung im Testabschnitt); `AuthStateTask` liefert `AuthenticationState` | Seiten/Dialog laden; `isAdmin`/`userId`/`isEditMode` werden aus CascadingParameter gelesen | Admin-abhängige Bereiche und User-Daten erscheinen wie zuvor; Dialog-Inhalt liegt vollständig innerhalb der Dialoggrenzen | `SettingsPages_Render_WithAuthDependentContent`, `ShoppingListPage_Renders_ForSeedUser`, `RecipePage_AddToShoppingListDialog_Opens_AndRenders` + Screenshots |
| 5 | JS-Interop-Fehlerfall (Circuit weg) | JS-Interop-Aufruf während Circuit-Verlust | Circuit getrennt (Simulierbarkeit begrenzt — Code-Review-Nachweis) | `JSDisconnectedException`/`JSException` wird gefangen | `Logger.LogWarning`-Eintrag, definiertes Fallback-Verhalten (`confirm`→`false`, kein unbehandelter Fehler) | Code-Review + Logzeile; kein leerer `catch` |

## Offene Punkte

Keine. — Alle vier offenen Fragen aus `requirement.md` wurden auf Issue #234 entschieden (PR-Aufteilung: ein Gesamt-PR mit Commits pro Regel; BL0013-Nicht-Komponenten: punktuelle `#pragma`-Unterdrückung; BL0016: lokale `try`/`catch`-Blöcke; Cascading-Verfügbarkeit: in der Bestandsaufnahme verifiziert, `App.razor:34–36`).

Festgehaltene Voraussetzung mit Restunsicherheit (kein offener Punkt, da code-verifiziert, aber explizit markiert): Die Admin-Rolle des `browsertest`-Seed-Users ist Voraussetzung für `SettingsPages_Render_WithAuthDependentContent`. Im Code verifiziert: `RezepteAppFixture.RegisterTestUserAsync` → `POST api/auth/register` → `AuthController.Register` → `UserService.RegisterAsync` setzt `IsAdmin = isFirst` (`UserService.cs:143–148`); die Temp-DB ist frisch und `createDemoData` bleibt `false`, der Seed-User ist also der erste User. Die Restunsicherheit (z. B. falls die Fixture künftig weitere User vor dem Seed-User anlegt) wird durch den Test selbst sichtbar: Admin-abhängige Bereiche müssen rendern; bei Fehlschlag ist die Admin-Voraussetzung im Test-Setup abzusichern statt den Check zu umschiffen (siehe Umsetzungsschritt 9).
