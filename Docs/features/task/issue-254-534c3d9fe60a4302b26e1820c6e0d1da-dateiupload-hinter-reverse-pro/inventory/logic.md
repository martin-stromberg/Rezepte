# Logik: Bestandsaufnahme

## `Program` / Middleware-Pipeline

Datei: `Rezepte.Web/Program.cs`

| Methode/Bereich | Sichtbarkeit | Kurzbeschreibung |
|-----------------|-------------|------------------|
| Top-level startup | intern | Konfiguriert Serilog, lokale/externe Dienste, Datenbankmigration und Middleware. |
| `UsePathBase` | Pipeline | Zeilen 84-94: liest optional `PathBase` aus der Konfiguration und registriert `app.UsePathBase(pathBase)` als erste Middleware vor Forwarded Headers, Fehlerbehandlung, Request-Logging, statischen Dateien, Auth, RateLimiting, Antiforgery und Endpunkt-Mapping. Dadurch sieht Routing bereits den um das Präfix verkürzten Pfad. |
| `UseForwardedHeaders` | Pipeline | Zeilen 96-107: wertet nur `XForwardedProto` und `XForwardedFor` aus; `KnownProxies` sind IPv4- und IPv6-Loopback. `XForwardedHost` wird nicht konfiguriert. |
| `UseRequestLogging` | Pipeline | Zeile 121: registriert Request-Logging vor Static Files/Auth/Endpoints. |
| API-Antiforgery-Ausnahme | Pipeline | Zeilen 133-137: `UseAntiforgery` läuft nur, wenn `Request.Path` nicht mit `/api` beginnt. Da `UsePathBase` vorher läuft, ist diese Prüfung bereits präfixfrei. |
| Endpoint-Mapping | Pipeline | Zeilen 140-150: statische Assets, Razor Components mit interactive Server rendering, API-Controller; danach `UseRedirectToRegisterWhenNoUsers`. |

Abonnierte Events: keine. Publizierte Events: keine.

## `ServiceCollectionExtensions`

Datei: `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `AddRezepteServices(IServiceCollection, IConfiguration, IHostEnvironment)` | `public static` | Zentrale DI-Registrierung. Zeilen 60-64 registrieren Controller und global `IgnoreAntiforgeryTokenAttribute` für APIs. Zeilen 93-143 konfigurieren Cookie- und JWT-Auth. Zeilen 156-176 bauen den serverseitigen API-Client. |
| `AddRezepteServices` / Cookie-Events | `public static` | Zeilen 106-128: für `/api` werden Redirects zu Login/AccessDenied durch Status 401/403 ersetzt; für Nicht-API bleibt Redirect-Verhalten. |
| `AddRezepteServices` / named client | `public static` | Zeilen 159-161: `AddHttpClient("ApiClient")` bildet die gepoolte Basispipeline mit `AntiForgeryHandler`. |
| `AddRezepteServices` / scoped `ApiClient` | `public static` | Zeilen 163-176: erzeugt pro Scope/Circuit einen `HttpClient` aus `CircuitAuthHandler` + Factory-Handler; `BaseAddress = new Uri(nav.BaseUri)`. Relative API-Pfade laufen daher über die öffentliche Blazor-Basis-URI inklusive eines eventuellen Pfadpräfixes. Es gibt keine Umschreibung auf Loopback oder interne Kestrel-Adresse: Beim dokumentierten Caddy-Betrieb ist das Ziel des Self-Calls damit grundsätzlich wieder der öffentliche Hostname/Proxy, nicht zwangsläufig `127.0.0.1:5000`. |
| `AddRezepteServices` / Timeout | `public static` | Weder der named client noch der scoped `ApiClient`/`HttpClient` setzen in diesen Zeilen eine `Timeout`; es gilt daher der Framework-Standard des `HttpClient` (100 Sekunden). Der lokale `MemoryStream`-Kopiervorgang vor `PostAsync` läuft außerhalb dieses HTTP-Timeouts, die eigentliche Übertragung des Self-Calls dagegen innerhalb. |
| `AddRezepteServices` / default `HttpClient` | `public static` | Zeilen 178-188: zusätzlicher scoped `HttpClient` mit eigenem Cookie-Container und ebenfalls `nav.BaseUri`. |
| `AddRezepteServices` / Import | `public static` | Zeilen 210-239 registrieren u. a. `IImportedRecipePersister`, `IPluginManager` und `ImportOrchestrator` als Singleton. |

Abonnierte Events: keine. Publizierte Events: keine.

## `ApiClient`

Datei: `Rezepte.Web/Services/ApiClient.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ApiClient(HttpClient, NavigationManager)` | `public` | Speichert den übergebenen `HttpClient`; falls keine `BaseAddress` gesetzt ist, verwendet er `nav.BaseUri` (Zeilen 24-31). In der produktiven DI ist die BaseAddress bereits gesetzt. |
| `GetAsync(string, CancellationToken)` | `public` | Delegiert an `Http.GetAsync`. |
| `GetAsync<T>(string, CancellationToken)` | `public` | Führt GET aus, erzwingt Erfolgsstatus und deserialisiert JSON; wirft bei `null`. |
| `PostAsJsonAsync<T>(string, T, CancellationToken)` | `public` | Delegiert an `Http.PostAsJsonAsync`. |
| `PutAsJsonAsync<T>(string, T, CancellationToken)` | `public` | Delegiert an `Http.PutAsJsonAsync`. |
| `Dispose()` | `public` | Disposed den gekapselten `HttpClient` einmalig. |

Abonnierte Events: keine. Publizierte Events: keine.

## `AntiForgeryHandler`

Datei: `Rezepte.Web/Services/AntiForgeryHandler.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SendAsync(HttpRequestMessage, CancellationToken)` | `protected override` | Kopiert bei nicht-GET/HEAD ein Antiforgery-Cookie (`RequestVerificationToken` oder Legacy `.AspNetCore.Antiforgery.*`) aus dem aktuellen HttpContext in den gleichnamigen Request-Header und ruft dann den nächsten Handler. API-Controller selbst sind antiforgery-befreit; der Handler ist dennoch Bestandteil der Self-Call-Pipeline. |

Abonnierte Events: keine. Publizierte Events: keine.

## `CircuitAuthHandler`

Datei: `Rezepte.Web/Services/CircuitAuthHandler.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SendAsync(HttpRequestMessage, CancellationToken)` | `protected override` | Ermittelt den Benutzer aus `HttpContext` oder als Circuit-Fallback aus `AuthenticationStateProvider`; erzeugt/verwendet ein zwischengespeichertes JWT über `ITokenService` und setzt `Authorization: Bearer`. Danach wird der innere Handler aufgerufen. |

Abonnierte Events: keine. Publizierte Events: keine.

## `ApiAuthHandler`

Datei: `Rezepte.Web/Services/ApiAuthHandler.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SendAsync(HttpRequestMessage, CancellationToken)` | `protected override` | Ältere/alternative Bearer-Token-Übertragung aus `HttpContext.User` und `ITokenService`; in `ServiceCollectionExtensions` wird für den produktiven scoped `ApiClient` stattdessen `CircuitAuthHandler` verdrahtet. |

Abonnierte Events: keine. Publizierte Events: keine.

## `CreateRecipeDialog`

Datei: `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Show(string? cookbookId = null)` | `public` | Öffnet den Dialog, speichert optionalen Kochbuchkontext und lädt asynchron Test-URL-Flag/Kochbuchliste. |
| `Hide()` | `public` | Schließt die Anzeige ohne Ergebnislogik. |
| `OnFileChange(InputFileChangeEventArgs)` | `private` | Zentrale Upload-Strecke: liest die Browser-Datei mit Limit 500 MiB vollständig in einen `MemoryStream` (Zeilen 289-293), baut `MultipartFormDataContent` mit Feldname `"file"` (Zeilen 295-298), wählt `api/cookbooks/import-session/start-file` oder `api/cookbooks/{cookbookId}/import-session/start-file` als relative URL (Zeilen 303-305) und sendet per `Api.Http.PostAsync` (Zeile 307). In Blazor Server ist das Lesen des `IBrowserFile` zunächst eine Übertragung der Dateidaten über die bestehende interaktive Circuit-/JS-Interop-Verbindung in den Serverprozess; erst der anschließende `PostAsync` erzeugt einen Multipart-HTTP-Request an den API-Endpunkt. |
| `OnFileChange` / Multipart-Framing | `private` | Da der kopierte `MemoryStream` seekbar ist, kann `StreamContent`/`MultipartFormDataContent` eine Gesamt-`Content-Length` inklusive Boundary- und Header-Overhead berechnen; der Self-Call ist daher kein Multipart-Upload mit unbekannter Länge. Der Code setzt weder `Expect: 100-continue` noch einen expliziten `Content-Length`-/Streaming-Schalter. |
| `OnFileChange` / Fehlerbehandlung | `private` | Bei HTTP-Fehlerstatus liest Zeilen 308-313 den Antwortbody und zeigen Statuscode + Body. Transportnahe Exceptions landen dagegen im allgemeinen `catch` Zeilen 384-388 als `Import fehlgeschlagen: <ex.Message>`; dort ist kein HTTP-Antwortbody mehr verfügbar. |
| `OnFileChange` / Cancellation | `private` | Der `PostAsync`-Aufruf und die Statusabrufe übergeben kein `CancellationToken`. Die Upload-HTTP-Anfrage wird daher nicht bereits beim Schließen des Dialogs oder Verlieren der Circuit-Verbindung abgebrochen; die Poll-Schleife prüft erst nach abgeschlossenen HTTP-Aufrufen `isOpen`. |
| `OnFileChange` / Poll-Schleife | `private` | Nach erfolgreichem Start wird alle 800 ms `status` abgefragt; bei `waitingForConfirmation` wird `confirm` aufgerufen; ein Terminal-`result` schließt den Dialog oder zeigt den Importfehler. Endpunkte sind relativ (`api/cookbooks/...`). |
| `ImportFromUrlAsync()` | `private` | URL-Import-Gegenstück; nutzt `api/cookbooks/import-session/start` bzw. Kochbuchvariante und anschließend dieselbe Poll-/Confirm-Logik. |
| `LoadTestUrlsFlagAsync`, `RunTestlaufAsync`, `SubmitCollectionSelectionAsync` u. a. | `private` | Weitere Dialoglogik für Testläufe und Sammlungsauswahl; sämtliche API-Endpunkte sind relativ. |

Abonnierte Events: keine direkten C#-Events; nutzt Blazor-`EventCallback` und UI-Events. Publizierte Events: `OnClosed` als `EventCallback<DialogResult>`.

## `CookbooksController`

Datei: `Rezepte.Web/Controllers/CookbooksController.cs`

Klassenmerkmale: `[ApiController]`, Route `api/[controller]`, `[Authorize]` mit Bearer- und Cookie-Schema (Zeilen 20-24).

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ImportFromFile(IFormFile, ImportOrchestrator, CancellationToken)` | `public` | Nicht-sessionbasierter Direktimport `POST api/cookbooks/import`; 500-MB-`RequestSizeLimit`/`RequestFormLimits`, bei fehlender/leerer Datei HTTP 400 `{ message = "No file uploaded." }`, liest Datei vollständig in MemoryStream und wartet synchron auf `ImportAndWaitAsync` (Zeilen 227-255). Nicht der gemeldete Endpunkt, aber nahe verwandt. |
| `StartImportSessionFromFile(string, IFormFile?, ImportOrchestrator, CancellationToken)` | `public` | Betroffener Endpunkt `POST api/cookbooks/{cookbookId}/import-session/start-file` (Zeilen 509-536). `[FromForm(Name = "file")]`, 500-MB-Limits, 400 bei `file == null` oder `Length == 0`, Kochbuchbesitzprüfung, Datei komplett in MemoryStream, dann `StartImportSessionFromStreamAsync`. |
| `StartImportSessionFromFileNoCookbook(IFormFile?, ImportOrchestrator, CancellationToken)` | `public` | Betroffener Endpunkt `POST api/cookbooks/import-session/start-file` ohne Kochbuch (Zeilen 549-572); gleiche Formbindung, Limits und 400-Logik, aber keine Kochbuchprüfung. |
| Action-Ausführungsgrenze der 400-Antworten | Pipeline | Das explizite `BadRequest(new { message = "No file uploaded." })` entsteht nur, wenn Routing, Form-/Model-Binding und Request-Form-/Size-Prüfungen die Action erreichen. Ablehnungen, die vorher in der ASP.NET-Pipeline oder im Reverse Proxy entstehen, haben nicht dieses Body-Format und werden im Controller nicht protokolliert. |
| Formbindung im Detail | Model Binding | Die Parameter sind nullable (`IFormFile?`) und tragen neben `[FromForm(Name = "file")]` weder `[Required]` noch ein `[Consumes("multipart/form-data")]` an der Action. Ein fehlendes Feld oder ein nicht-multipart Content-Type ist daher nicht bereits durch eine deklarierte Consumes-/Required-Regel ausgeschlossen, sondern kann bis zur Action gelangen und dort als `file == null` in der eigenen 400-Antwort enden. Es gibt keine projektspezifische `InvalidModelStateResponseFactory`. |
| Größenlimits im Detail | Pipeline | `[RequestFormLimits(MultipartBodyLengthLimit = 524288000)]` begrenzt nach ASP.NET-Core-Semantik die Länge des jeweiligen Multipart-Sektionsbodys, während `[RequestSizeLimit(524288000)]` die Gesamt-Request-Body-Größe inklusive Multipart-Framing betrifft. Browserdialog und Endpoint verwenden denselben numerischen Wert für die Datei selbst; eine exakt maximal große Datei erzeugt daher zwangsläufig einen etwas größeren Gesamt-Request. Es gibt keine separate projektweite Kestrel-/FormOptions-Konfiguration. |
| `StartImportSessionFromStreamAsync(...)` | `private` | Gemeinsame Startlogik: setzt seekbaren Stream auf Anfang, ruft `ImportOrchestrator.StartImportAsync` und liefert `Ok(new { sessionId })`; Exceptions werden als 500-`Problem` gemappt, Cancellation als Status 499 (Zeilen 619-641). |
| `GetImportSessionStatus(...)` | `public` | Liefert Sessionstatus nach Benutzerprüfung über `GetSessionForUser`; keine Pfad- oder Uploadlogik. |
| `ConfirmImportSession(...)` | `public` | Bestätigt eine interaktive Session über `orchestrator.Confirm`. |
| `SubmitImportSessionSelection(...)` / NoCookbook-Varianten | `public` | Reicht Sammlungsauswahl an den Orchestrator weiter; validiert Zielkochbücher. |
| `ImportFromUrl`/`StartImportSession` und Helper | `public`/`private` | URL-basierte Importe validieren Remote-URL, laden Inhalt serverseitig und nutzen dieselbe Stream-Startlogik. |

Abonnierte Events: keine. Publizierte Events: keine.

## `ImportOrchestrator`

Datei: `Rezepte.Web/Services/Import/ImportOrchestrator.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ImportOrchestrator(IServiceScopeFactory, IPluginManager, ILogger<ImportOrchestrator>)` | `public` | Singleton mit in-memory `ConcurrentDictionary<string, ImportSession>`. |
| `GetSessionForUser(string, string)` | `public` | Gibt eine Session nur zurück, wenn die initiierende Benutzer-ID übereinstimmt. |
| `StartImportAsync(Stream, string, string?, string?, string, CancellationToken)` | `public` | Kopiert den Eingabestream zunächst vollständig in einen privaten `MemoryStream` (Zeilen 119-135), erzeugt eine Session und startet die Pluginverarbeitung fire-and-forget in `Task.Run`; gibt sofort die `sessionId` zurück (Zeilen 136-293). |
| `ImportAndWaitAsync(...)` | `public` | Startet eine Session und wartet synchron bis Ergebnis oder Interaktionsbedarf; interaktive Sessions werden für den nichtinteraktiven Direktimport abgebrochen (Zeilen 308-327). |
| `Confirm(string, string, bool)` | `public` | Setzt das Confirmation-`TaskCompletionSource` einer wartenden Session. |
| `SubmitSelection(string, string, ImportCollectionSelection)` | `public` | Validiert Auswahlzustand, Zielkochbuchfelder, Vorschau-IDs/URLs und übernimmt genau eine Auswahl. |
| `CancelSelection(string, string)` | `public` | Bricht eine wartende Sammlungsauswahl ab und markiert die Session als fehlgeschlagen. |
| `TryGetSessionForUser(...)` | `private` | Zentrale benutzerbezogene Zugriffsprüfung auf das in-memory Sessionverzeichnis. |
| `HandleCollectionImportAsync(...)` | `private` | Erzeugt Sammlungsvorschau, wartet auf Auswahl und importiert ausgewählte Elemente einzeln mit Persistenz. |
| `SessionInteraction.ReportStatusAsync` / `AskForConfirmationAsync` | `private` bzw. Interface-Implementierung | Koppelt Plugin-Interaktion an Sessionstatus und Confirmation-TCS. |

Abonnierte Events: keine klassischen .NET-Events; asynchrone Koordination über `TaskCompletionSource`. Publizierte Events: keine.

## `FormFileExtensions`

Datei: `Rezepte.Web/Extensions/FormFileExtensions.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ReadToMemoryStreamAsync(this IFormFile, CancellationToken)` | `public static` | Kopiert ein `IFormFile` vollständig in einen neuen `MemoryStream`, setzt die Position auf 0 und disposed den Stream bei Fehlern. Wird vom Controller vor dem eigentlichen Import verwendet. |

Abonnierte Events: keine. Publizierte Events: keine.

## `LoggingExtensions`

Datei: `Rezepte.Web/Extensions/LoggingExtensions.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ConfigureSerilog(WebApplicationBuilder)` | `public static` | Zeilen 22-49 konfigurieren das Minimum `Information`, aber die Console sinkt auf `Error` eingeschränkt; `Information`-Request-Logs erscheinen daher nicht in `journalctl`/systemd-Console, sondern nur in der täglich rotierenden Datei `logs/app-.log` unterhalb von `AppContext.BaseDirectory` mit 7-tägiger Retention. `Microsoft*` ist auf Warning begrenzt. |

Abonnierte Events: keine. Publizierte Events: keine.

## `RequestLoggingMiddleware`

Datei: `Rezepte.Web/Middleware/RequestLoggingMiddleware.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `InvokeAsync(HttpContext)` | `public` | Loggt beim Start Methode, `Request.Path` und Query sowie im `finally` Statuscode und Dauer. Da die Middleware hinter `UsePathBase` registriert ist, ist `Request.Path` bereits präfixfrei; das Protokoll enthält weder `PathBase` noch Host/Schema, Content-Type, Content-Length, Model-State oder Antwortbody. |
| `UseRequestLogging(IApplicationBuilder)` | `public static` | Registriert die Middleware. |
| Reihenfolge zu `UseExceptionHandler` | Pipeline-Wechselwirkung | `UseExceptionHandler` ist in `Program.cs` außerhalb/vor `UseRequestLogging` registriert. Bei einer unbehandelten nachgelagerten Exception läuft der `finally`-Log bereits, während die Exception noch zum outer Error-Handler weitergereicht wird; der geloggte Status kann daher den vom Error-Handler nachträglich gesetzten Endstatus nicht zuverlässig abbilden. |

Abonnierte Events: keine. Publizierte Events: keine.

## Verwandte, nicht zum fachlichen Scope gehörende Upload-/Self-Call-Logik

### `AdminExportsController`

Datei: `Rezepte.Web/Controllers/AdminExportsController.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `Restore(IFormFile?, CancellationToken)` | `public` | `POST api/admin/exports/restore`, Admin-Bearer-Auth, 1,5-GB-Limits, `[FromForm(Name = "file")]`; fehlende Datei ergibt 400-`ProblemDetails` mit explizitem Detailtext. Die Datei wird in eine temporäre ZIP-Datei kopiert und danach wiederhergestellt (Zeilen 89-141). |

### `BackupRestore`

Datei: `Rezepte.Web/Components/Settings/BackupRestore.razor`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `RestoreAsync()` | `private` | Zweiter serverseitiger Multipart-Self-Call: baut `MultipartFormDataContent` aus einem `InputFile`-Stream und postet relativ an `api/admin/exports/restore` (Zeilen 319-323). Fehlerstatus wird mit Body angezeigt, Exceptions nur mit `ex.Message`. |

### `RecipesController.UploadImage`

Datei: `Rezepte.Web/Controllers/RecipesController.cs`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `UploadImage(string, IFormFile, CancellationToken)` | `public` | Ausdrücklich out-of-scope für Issue #254: `POST api/recipes/{id}/image`, Bearer-only auf Klassenebene, kein `[FromForm(Name = "file")]`, keine endpoint-spezifischen 500-MB-Limits; validiert Bildgröße/-ContentType aus `Images` options (Zeilen 307-343). |

### `ImageCropper` und `imageCropper.js`

Dateien: `Rezepte.Web/Components/Shared/ImageCropper.razor`, `Rezepte.Web/wwwroot/js/imageCropper.js`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `SaveAsync()` | `private` | Erzeugt/verwendet ein JWT und ruft browserseitig `imageCropper.uploadCroppedBlob` mit `UploadUrl` auf (Razor Zeilen 97-177). |
| `uploadCroppedBlob` | JS | Führt den eigentlichen Multipart-Upload im Browser per `fetch(uploadUrl)` aus (JS Zeilen 151-164). Dadurch handelt es sich nicht um einen Blazor-Server-Self-Call. `RecipePage.razor:222` übergibt die relative URL `api/recipes/{Id}/image`; die Browser-URL-Auflösung erfolgt über das Dokument/`<base href>`. |

## Architektur-Präzedenzfall ohne HTTP-Self-Call

### `RecipeSearch`

Datei: `Rezepte.Web/Components/Pages/RecipeSearch.razor`

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `RunSearchAsync()` | `private` | Ruft `IRecipeService.SearchAsync` direkt im Prozess auf statt einen HTTP-Self-Call zu verwenden. Der Kommentar Zeilen 177-180 begründet dies damit, dass ein Request an die öffentliche Basis-URI über Router/Port-Forwarding zurück in die Anwendung gehen und auf leistungsschwachen Hosts stallen kann. |

Diese Feststellung ist eine bestehende Architektur-Tatsache, noch keine Entscheidung für den Import-Upload.
