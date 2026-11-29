# Anforderungsübersetzung

## Metadaten

- Aufgaben-ID: `de723ad0-fb53-448f-9ded-ae563be86c41`
- Branch: `task/issue-234-de723ad0fb53448f9dedae563be86c41-blazor-analyseregeln-bl0010bl0`
- Verknüpftes Issue: `martin-stromberg/Rezepte` #234 — „Blazor-Analyseregeln (BL0010/BL0012/BL0013/BL0016): NoWarn-Unterdrückung eingrenzen oder Altbestand bereinigen" (Vorlauf: .NET-11-Migration #233, Umsetzungs-PR #235 → `staging`)
- Kundenanforderung: Die mit der .NET-11-Migration projektweit via `<NoWarn>` unterdrückten Blazor-Analyseregeln `BL0010`, `BL0012`, `BL0013` und `BL0016` in `Rezepte.Web` bereinigen oder die Unterdrückung auf die Altbestand-Fundstellen eingrenzen; Ziel ist ein Build ohne diese Warnungen bzw. ausschließlich punktuell begründete Unterdrückungen ohne Verhaltensregression.

## Fachliche Zusammenfassung

Die im Zuge der .NET-11-Migration eingeführte projektweite `<NoWarn>`-Zeile (`BL0010;BL0012;BL0013;BL0016` in `Rezepte.Web/Rezepte.Web.csproj`, Zeilen 9–13, verifiziert auf diesem Branch) wird entfernt und der verifizierte Altbestand von 43 Warnungen in 15 Dateien regelweise bereinigt: typisierte Rückgabe für den Bild-Upload per JS-Interop (`BL0010`), Entfernen überflüssiger `StateHasChanged()`-Aufrufe (`BL0012`), Umstellung auf Cascading Authentication State in Komponenten (`BL0013`) und gezielte `try`/`catch`-Absicherung von JS-Interop-Aufrufen (`BL0016`). Bewusst verbleibende Ausnahmen — insbesondere die beiden `BL0013`-Fundstellen in Nicht-Komponenten — werden ausschließlich an der Fundstelle per `#pragma warning disable`/`[SuppressMessage]` mit Begründung eingegrenzt. Es handelt sich um eine Code-Quality-/Wartungsaufgabe ohne neue Fachfunktion; die sichtbare Wirkung ist ein warnungsfreier Build und ein unverändertes Laufzeitverhalten der betroffenen Seiten und Dialoge.

## Fachlicher Scope

- **Verarbeitungseinheit:** Eine einzelne Analyzer-Fundstelle (diagnostizierte `BL0010`-/`BL0012`-/`BL0013`-/`BL0016`-Warnung in `Rezepte.Web`), jeweils ein konkreter Aufruf bzw. Codeabschnitt in einer Razor-Komponente oder C#-Klasse. Zum Scope gehört jede vom Analyzer gemeldete Stelle; nicht zum Scope gehören Warnungen anderer Regeln sowie nicht gemeldete ähnliche Codemuster.
- **Auslösende Ereignisse:** Build von `Rezepte.Web` mit .NET SDK 11.0.x (`dotnet build`) — lokal und in der CI. Es gibt kein Laufzeit- oder Nutzerereignis; die Aufgabe ist reine Bestandspflege. Sequenzierung ist auf diesem Branch bereits verifiziert: `TargetFramework` ist `net11.0` und der `NoWarn`-Eintrag mit Hinweiskommentar auf Issue #234 ist vorhanden (`Rezepte.Web.csproj`, Zeilen 4, 9–13) — der Task-Branch steht also auf dem Stand nach PR #235.
- **Erwartete Wirkung:**
  - `dotnet build Rezepte.Web` (SDK 11.0.x) meldet keine `BL0010`-/`BL0012`-/`BL0013`-/`BL0016`-Warnungen mehr; die projektweite `NoWarn`-Zeile samt Hinweiskommentar ist entfernt.
  - Verbleibende Unterdrückungen liegen nur punktuell und begründet an der jeweiligen Fundstelle vor.
  - Kein für Nutzer oder nachgelagerte Systeme sichtbarer Verhaltensunterschied: Fortschritts-/Statusanzeigen (u. a. URL-/KI-Foto-Import im `CreateRecipeDialog`), die Upload-Auswertung im `ImageCropper` und die Auth-Abfragen funktionieren unverändert.
- **Umgang mit fehlenden Objekten:**
  - Typisierte Rückgabe für `imageCropper.uploadCroppedBlob`: erzeugen — die JS-Funktion liefert bereits ein Objekt `{ ok, status }` (`wwwroot/js/imageCropper.js`, verifiziert); auf C#-Seite wird ein Ergebnis-DTO bzw. `JsonElement`/`bool` benötigt, um `InvokeAsync<object>` zu ersetzen.
  - Gemeinsamer JS-Interop-Fehlerbehandlungs-Helper (Option für `BL0016`): erzeugen, falls statt 8 lokaler `try`/`catch`-Blöcke ein zentraler Wrapper gewählt wird — Entscheidung offen.
  - Cascading Authentication State in Komponenten: wiederverwenden — `[CascadingParameter] Task<AuthenticationState>` bzw. `<AuthorizeView>` sind die idiomatischen Mechanismen; ob ein `<CascadingAuthenticationState>`-Wrapper in der Komponentenhierarchie bereits existiert, ist vor Umsetzung zu verifizieren.
  - `BL0013`-Umgang in `Services/CircuitAuthHandler.cs` (Zeile 41, `DelegatingHandler`) und `ViewModels/SettingsViewModel.cs` (Zeile 74): Redesign (Abo/Caching) oder begründete punktuelle Unterdrückung — Maintainer-Entscheid, siehe Offene Fragen.
- **Scope-Ausschlüsse:**
  1. Keine fachlichen Verhaltensänderungen an den betroffenen Features — die Bereinigung ist verhaltensneutral durchzuführen.
  2. Keine Bereinigung sonstiger Analyzer- oder Compiler-Warnungen — Scope ist ausschließlich `BL0010`/`BL0012`/`BL0013`/`BL0016`.
  3. Kein generelles Entfernen aller `StateHasChanged()`-Aufrufe — nur die vom Analyzer als überflüssig gemeldeten Stellen; Aufrufe aus `[JSInvokable]`-/Timer-Callbacks ohne Auto-Render bleiben bestehen.
  4. Kein Redesign des Authentifizierungskonzepts insgesamt — nur die `BL0013`-Fundstellen; für Nicht-Komponenten ist punktuelle Unterdrückung eine zulässige Lösung.
  5. Keine leeren `catch`-Blöcke bei `BL0016` — jedes Fangen definiert Fehlverhalten (loggen, Fehlerzustand setzen).
  6. Keine Änderung an Projekten außerhalb von `Rezepte.Web` (Tests nur ergänzend zur Regressionssicherung).

## Betroffene Klassen und Komponenten

### Projektkonfiguration

- `Rezepte.Web/Rezepte.Web.csproj` — `<NoWarn>`-Eintrag (Zeile 13) samt Hinweiskommentar (Zeilen 9–12) entfernen, sobald die zugehörigen Regeln bereinigt sind.

### `BL0010` — 1 Fundstelle

- `Rezepte.Web/Components/Shared/ImageCropper.razor` (Zeile 152): `JS.InvokeAsync<object>("imageCropper.uploadCroppedBlob", …)`; der Rückgabewert wird ausgewertet (`ok`-Flag, Zeilen 154–166). Korrekte Bereinigung: typisierte Rückgabe (DTO/`JsonElement`/`bool`), nicht `InvokeVoidAsync`.
- `Rezepte.Web/wwwroot/js/imageCropper.js`: `uploadCroppedBlob` (Zeile 118 ff.) — liefert bereits `{ ok, status }`; JS-Seite ggf. nur anpassen, falls die Rückgabestruktur für die Typisierung geändert wird.
- Ggf. neu: Ergebnis-DTO (z. B. im Umfeld von `ImageCropper` oder `Services/`).

### `BL0012` — 23 Fundstellen (überflüssige `StateHasChanged()`)

- `Components/.../Cookbooks.razor` (3), `CookbookPage.razor` (1), `RecipeEdit.razor` (1), `RecipePage.razor` (7), `BackupRestore.razor` (1), `CalendarEventDialog.razor` (1), `CreateRecipeDialog.razor` (9). Je Stelle prüfen, dass der Aufruf ausschließlich aus Blazor-Event- oder Lifecycle-Kontext erfolgt.

### `BL0013` — 11 Fundstellen (`GetAuthenticationStateAsync()` ohne Abo)

- 9 Razor-Komponenten: `RecipeEdit`, `RecipePage`, `RecipeSearch`, `ShoppingList`, `AiSettings`, `ExportData`, `AddRecipeToShoppingListDialog`, `CalendarEventDialog`, `ImageCropper` — Umstellung auf `[CascadingParameter] Task<AuthenticationState>` bzw. `<AuthorizeView>`.
- 2 Nicht-Komponenten: `Rezepte.Web/Services/CircuitAuthHandler.cs` (Zeile 41, verifiziert: Fallback auf `GetAuthenticationStateAsync()` wenn `HttpContext.User` nicht authentifiziert) und `Rezepte.Web/ViewModels/SettingsViewModel.cs` (Zeile 74, verifiziert: `InitializeAsync` setzt `IsAdmin`).

### `BL0016` — 8 Fundstellen (JS-Interop ohne `try`/`catch`)

- `CookbookPage.razor` (2), `RecipeEdit.razor` (1), `RecipePage.razor` (3), `BackupRestore.razor` (1), `ImageCropper.razor` (1 — derselbe Aufruf wie `BL0010`, Zeile 152). Gezieltes `try`/`catch` für `JSDisconnectedException`/`JSException` oder gemeinsamer Helper.

### Tests

- Bestehende Testprojekte `Rezepte.Tests` und `Rezepte.Tests.Browser` zur Regressionssicherung nutzen; Smoke-Test der betroffenen Seiten/Dialoge (u. a. `CreateRecipeDialog`-Import, `ImageCropper`-Upload, Auth-abhängige Anzeigen). Soweit vorhanden, bestehende bUnit-/Komponententests der betroffenen Komponenten anpassen.

## Implementierungsansatz

- **Inventar-Re-Verifikation zuerst:** Probe-Build von `Rezepte.Web` ohne die `NoWarn`-Zeile (SDK 11.0.x); das Issue-Inventar (43 Warnungen, 15 Dateien, Stand `b7f6834`) kann sich verschoben haben und ist vor Umsetzung kurz neu zu verifizieren.
- **Pro Regel vorgehen** (kleine, getrennt reviewbare Einheiten; Aufteilung auf PR-Ebene ist offen, siehe Offene Fragen):
  1. `BL0010`: `ImageCropper`-Upload auf typisierte Rückgabe umstellen; JS-Seite nur bei Bedarf anpassen.
  2. `BL0012`: gemeldete `StateHasChanged()`-Aufrufe entfernen; je Stelle Aufrufkontext prüfen (Blazor-Event/Lifecycle vs. `[JSInvokable]`-/Timer-Callback).
  3. `BL0016`: betroffene JS-Interop-Aufrufe mit gezieltem `try`/`catch` versehen (`JSDisconnectedException`/`JSException` fangen, loggen, definiertes Fehlverhalten); optional ein gemeinsamer Interop-Helper statt lokaler Blöcke.
  4. `BL0013`: Komponenten-Fundstellen auf Cascading Authentication State umstellen; für `CircuitAuthHandler` und `SettingsViewModel` Redesign oder begründete punktuelle Unterdrückung entscheiden.
  5. Abschließend `NoWarn`-Einträge für bereinigte Regeln aus `Rezepte.Web.csproj` entfernen; verbleibende Reststellen einzeln per `#pragma warning disable`/`[SuppressMessage]` mit Begründung an der Fundstelle eingrenzen.
- **Abhängigkeiten:** `IJSRuntime`/`IJSInProcessRuntime`-Aufrufe in den Komponenten, `AuthenticationStateProvider`-Infrastruktur (Cookie-Auth + JWT für API), `ILogger`-Injection für die Fehlerbehandlung; bestehendes `<AuthorizeView>`-/Cascading-Pattern der App als Vorlage wiederverwenden.
- Es sind keine neuen Events oder Interfaces erforderlich; Änderungen sind Erweiterungen/Bereinigungen bestehender Komponenten und Services.

## Konfiguration

Keine Laufzeit-Konfiguration erforderlich. Steuerung ausschließlich über Compiler-Ebene: Entfernen des `<NoWarn>`-Eintrags in `Rezepte.Web.csproj` sowie punktuelle `#pragma warning disable`/`[SuppressMessage]`-Unterdrückungen an begründeten Reststellen.

## Akzeptanzkriterien

1. `dotnet build Rezepte.Web` (SDK 11.0.x) meldet keine `BL0010`/`BL0012`/`BL0013`/`BL0016`-Warnungen; die projektweite `NoWarn`-Zeile samt Kommentar ist entfernt.
2. Verbleibende Unterdrückungen liegen ausschließlich punktuell und begründet an den Fundstellen (kein projektweiter `NoWarn`).
3. Keine Verhaltensregression: Fortschritts-/Statusanzeigen (u. a. URL-/KI-Foto-Import im `CreateRecipeDialog`), die Upload-Auswertung im `ImageCropper` und die Auth-Abfragen funktionieren unverändert; Smoke-Test der betroffenen Seiten/Dialoge ist durchgeführt.

## Explizite Nicht-Ziele

- Kein Umbau oder Redesign von Features — alle Änderungen bleiben verhaltensneutral.
- Keine Behandlung anderer Warnungen oder Analyzer-Regeln außerhalb der vier benannten Regeln.
- Kein generelles Redesign des `AuthenticationStateProvider`-/`CircuitAuthHandler`-Konzepts; für Nicht-Komponenten ist punktuelle Unterdrückung eine zulässige Entscheidungsoption.
- Keine Änderung des JS-Interop-Vertrags (`uploadCroppedBlob`-Signatur/-Rückgabestruktur), sofern die Typisierung auf C#-Seite ohne JS-Änderung abbildbar ist.
- Keine projektweite Suppression anderer Regeln und kein Ausweiten des `NoWarn`-Mechanismus.

## Offene Fragen

1. **PR-Aufteilung:** Ein Gesamt-PR oder pro Regel ein PR gegen `staging` (43 Fundstellen sind reviewintensiv; das Issue empfiehlt pro-Regel-PRs) — Entscheidung vor Umsetzung treffen.
2. **`BL0013` in Nicht-Komponenten:** Für `CircuitAuthHandler` und `SettingsViewModel` Redesign (Abo/Caching) oder begründete `#pragma`-Unterdrückung — Maintainer-Entscheid nötig.
3. **`BL0016`-Fehlerbehandlung:** Zentraler JS-Interop-Wrapper vs. lokale `try`/`catch`-Blöcke — einheitliche Strategie vor Umsetzung festlegen.
4. **Cascading Authentication State-Verfügbarkeit:** Zu verifizieren, ob in der Komponentenhierarchie bereits `<CascadingAuthenticationState>`/`AuthorizeRouteView` eingerichtet ist, damit `[CascadingParameter] Task<AuthenticationState>` in den 9 Komponenten tatsächlich beliefert wird (Annahme: vorhanden, zu prüfen).
