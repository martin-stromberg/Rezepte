# JS-Interop-Muster, Logging und Unterdrückungs-Mechanismen

Relevant für BL0010 (typisierte Rückgabe), BL0016 (try/catch-Strategie) und die
punktuellen Unterdrückungen als Fallback.

## JS-Seite `imageCropper.js` (BL0010-Vertrag)

`Rezepte.Web/wwwroot/js/imageCropper.js`:

- `uploadCroppedBlob(imgId, uploadUrl, fileName, token, quality, maxWidth, maxHeight, timeoutMs)`
  Zeilen 118–174: liefert **immer** `{ ok: boolean, status: number }` —
  resolved in jedem Pfad (Timeout `status: 0`, fehlender Cropper, Canvas-/Blob-/
  Fetch-Fehler). Wirft nie; ein `try/catch` um den Interop-Aufruf fängt also nur
  Interop-Ebene-Fehler (`JSDisconnectedException`, `JSException`), keine
  Upload-Fachfehler — die kommen über `ok:false` zurück.
- Weitere Funktionen: `init` (Promise\<boolean\>), `getCroppedDataUrl`
  (Promise\<string|null\>), `destroy` (void).
- C#-Seite `ImageCropper.razor` Zeilen 154–166 wertet aktuell die
  `object`-Rückgabe per `JsonSerializer.Serialize` + `JsonDocument.Parse` auf
  `TryGetProperty("ok")` aus — ein DTO `{ ok, status }` oder `JsonElement` ist
  ohne JS-Änderung abbildbar.

## Vorhandene Fehlerbehandlungs-Muster (Vorlagen für BL0016)

| Datei | Zeilen | Muster |
|-------|--------|--------|
| `Components/Shared/ImageCropper.razor` | 62–72 | `try`/`catch (Exception ex)` → `Logger.LogWarning`, Fallback-State |
| `Components/Shared/ImageCropper.razor` | 78–89 | `catch (JSDisconnectedException)` (Kommentar: Circuit weg, nichts zu tun) + `catch (Exception ex)` → `Logger.LogWarning` |
| `Components/Shared/ImageCropper.razor` | 137–149 | `try`/`catch (Exception ex)` → `Logger.LogWarning`, Token-Fallback `null` |
| `Components/Shared/LatestRecipes.razor` | 75–90 | `catch (JSException)` (Retry nächster Render) + `catch (Exception)` → `Logger.LogWarning` |
| `Components/Shared/LatestRecipes.razor` | 105–110 | `try`/`catch` → `Logger.LogDebug` + Fallback-Wert |
| `Components/Shared/LatestRecipes.razor` | 151–159 | `catch (JSDisconnectedException)` + `catch (Exception)` → `Logger.LogWarning` |
| `Components/Shared/ShareRecipeDialog.razor` | 133–142 | `catch (JSException)` (copied=false) + `catch (Exception)` → `Logger.LogError` |
| `Components/Pages/Cookbooks.razor` | 195–202 | `catch (JSException)` (Script evtl. noch nicht geladen; Retry nächster Render) |
| `Components/Pages/RecipeSearch.razor` | — | `JSException`-Behandlung vorhanden (grep-Treffer) |
| `Components/Shared/RandomFromCookbooks.razor` | — | `JSException`/`JSDisconnectedException`-Behandlung vorhanden (grep-Treffer) |

Es existiert **kein** zentraler JS-Interop-Wrapper/Helper — jedes
`try`/`catch` steht lokal an der Aufrufstelle. Die Offene-Frage-Option
„gemeinsamer Helper" wäre Neubau; das lokale Muster hat klare Vorbilder.

## Logging in Komponenten und Services

- Konvention: `@inject ILogger<Rezepte.Web.Components....Xyz> Logger` direkt in
  der Razor-Datei; Meldungen englisch mit strukturierten Parametern
  (`Logger.LogWarning(ex, "Could not …", arg)`). Serilog als Backend:
  `builder.ConfigureSerilog()` in `Program.cs:18`, Pakete
  `Serilog.AspNetCore`/`Serilog.Sinks.Console`/`Serilog.Sinks.File` im csproj.
- `ILogger` in der DI-Pipeline: keine zentrale Komponenten-Basisklasse;
  Injektion je Komponente.
- **Betroffene Dateien ohne `ILogger`-Injection** (relevant, wenn der
  BL0016-Fix loggen soll): `Components/Pages/ShoppingList.razor`,
  `Components/Settings/BackupRestore.razor`,
  `Components/Settings/ExportData.razor`,
  `Components/Shared/AddRecipeToShoppingListDialog.razor`.
  `BackupRestore.razor` trägt eine BL0016-Stelle (Zeile 300) — Logger-Injection
  müsste ggf. ergänzt werden oder ein anderes definiertes Fehlverhalten
  (z. B. `message`-Feld, das die Komponente bereits nutzt) gewählt werden.
- Services loggen über konstruktor-injiziertes `ILogger<T>`; statisch nur
  `Program.cs` (`Log.Warning/Log.Information`, Serilog-Bootstrap).

## Unterdrückungs-Mechanismen (Bestand)

- `#pragma warning disable` kommt im App-Code **nicht** vor — nur in
  generierten EF-Migrations-Designern (`#pragma warning disable 612, 618`,
  `Rezepte.Web/Migrations/*.Designer.cs`).
- `[SuppressMessage]`-Attribute: keine Treffer in `Rezepte.Web`,
  `Rezepte.Tests`, `Rezepte.Tests.Browser`.
- Projektweite `NoWarn`: nur der zu entfernende Eintrag
  `Rezepte.Web.csproj:13` (mit Hinweiskommentar auf Issue #234, Zeilen 9–12).
  `.editorconfig` enthält eine Regel-spezifische Severity-Anpassung
  (`dotnet_diagnostic.xUnit1051.severity = suggestion`) — als Mechanismus für
  punktuelle Regel-Einstellungen bereits etabliert, deckt aber nicht
  „nur diese Fundstelle" ab.
- `WarningsAsErrors`: `CS1591` in allen csproj-Dateien (XML-Doc-Pflicht für
  öffentliche API); `Directory.Build.props` enthält keine Analyzer-Einstellungen.
