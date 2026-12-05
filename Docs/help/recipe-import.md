# Rezeptimport — Dateibasierter Import und Import-Sessions

Der dateibasierte Rezeptimport legt aus einer hochgeladenen Datei (z. B. einem Foto eines Rezepts) ein neues Rezept an. Der Upload-Start läuft seit Issue #254 bewusst **in-process** über den Import-Session-Service und nicht über einen HTTP-Selbstaufruf durch die öffentliche Basisadresse — dadurch funktioniert der Import auch hinter einem pfadbasierten Reverse-Proxy (z. B. mit `PathBase = /rezepte`) genauso wie an der Domain-Wurzel.

## Anwendersicht

Im Dialog „Neues Rezept anlegen" wählt der Anwender eine Datei aus. Die Datei wird vollständig zum Server übertragen (bis 500 MiB) und der Import startet unmittelbar; der Fortschritt wird wie bisher im Dialog angezeigt, interaktive Rückfragen des Imports werden weiterhin im Dialog bestätigt. Für den Anwender ändert sich gegenüber früher nichts am Bedienablauf — außer dass der Import hinter einem Reverse-Proxy mit Pfad-Präfix jetzt zuverlässig funktioniert.

Fehler werden als verständliche Meldung im Dialog angezeigt:

- keine oder leere Datei übergeben,
- Ziel-Kochbuch nicht vorhanden oder nicht im Besitz des Benutzers,
- keine stabile Benutzeranmeldung vorhanden (Import startet nicht),
- sonstiger technischer Fehler beim Importstart.

## Technischer Ablauf (Upload-Start)

1. Der `CreateRecipeDialog` ermittelt die Benutzer-ID über den `AuthenticationStateProvider` (Claim `ClaimTypes.NameIdentifier`). Fehlt sie, wird der Import gar nicht erst gestartet und der Benutzer erhält eine entsprechende Meldung.
2. Der interne Helfer `FileImportSessionStart.StartAsync` öffnet den Browser-Upload-Stream erst **nach** dieser Vorprüfung (Limit 500 MiB) und ruft `IImportSessionService.StartFromStreamAsync(stream, fileName, cookbookId?, userId, ct)` direkt im Prozess auf — kein `MultipartFormDataContent`, kein `Api.Http.PostAsync` für den Upload-Start.
3. `ImportSessionService` (scoped, registriert in `ServiceCollectionExtensions`) prüft den Stream (leer → `ImportSessionStartError.NoFile`), bei Kochbuch-Kontext Existenz und Besitz über `ICookbookService` (→ `CookbookNotFound`) und delegiert an `ImportOrchestrator.StartImportAsync`. Das Ergebnis ist ein `ImportSessionStartResult` (Record mit `Success`, `SessionId`, `Error` vom Typ `ImportSessionStartError` — `NoFile`, `CookbookNotFound`, `UserMissing`, `Failure` — sowie `ErrorMessage`; Factory-Methoden `Ok`, `NoFile`, `UserMissing`, `CookbookNotFound`, `Failed`).
4. Status-Polling und interaktive Bestätigungen laufen anschließend unverändert über die kleinen JSON-Selbstaufrufe (`status`, `confirm`) — nur der große Multipart-Upload-Start ist in-process.

### Hintergrund der Entscheidung (Issue #254)

Beim Betrieb hinter einem pfadbasierten Reverse-Proxy schlug der Upload-Start transportseitig fehl: Der serverseitige `HttpClient` sendete den Multipart-Body über die öffentliche URL (inkl. Proxy-Rückweg) an die eigene API und erhielt eine frühe HTTP-`400`-/Verbindungsabbruch-Antwort, während der Body noch geschrieben wurde (`HttpRequestException: Error while copying content to a stream` / `Connection reset by peer`). Da die Anwendung ohnehin im selben Prozess läuft, beseitigt der In-Process-Start die gesamte Fehlerklasse unabhängig vom konkreten Transportverhalten des Proxys — ohne Regression für den Betrieb ohne `PathBase`.

## API-Endpunkte (unverändert)

Die öffentlichen Endpunkte bleiben im Vertrag unverändert bestehen und werden weiterhin für externe API-Nutzer unterstützt:

| Endpunkt | Beschreibung |
|----------|--------------|
| `POST api/cookbooks/import-session/start-file` | Dateibasierter Import-Start ohne Kochbuch-Kontext (Multipart-Feld `file`) |
| `POST api/cookbooks/{cookbookId}/import-session/start-file` | Dasselbe mit Ziel-Kochbuch |

Beide Actions (`CookbooksController.StartImportSessionFromFile` / `StartImportSessionFromFileNoCookbook`, gemeinsamer Kern `StartImportSessionFromFileCore`) prüfen weiterhin selbst `file == null || file.Length == 0` und antworten dann mit `400 { message = "No file uploaded." }`. Sie kopieren die Datei nicht mehr selbst in einen `MemoryStream`, sondern übergeben `file.OpenReadStream()` direkt an denselben `IImportSessionService` wie der Dialog. Status-Mapping unverändert: Erfolg → `200 { sessionId }`, `NoFile` → `400`, `CookbookNotFound` → `404`, Abbruch → `499`, sonstige Fehler → `500`. Die endpoint-lokalen `[RequestSizeLimit]`-/`[RequestFormLimits]`-Attribute gelten unverändert weiter.

## Diagnose-Logging

Zur Eingrenzung von Upload-Problemen (insbesondere hinter Proxys) wurden die Logs erweitert:

- `RequestLoggingMiddleware` protokolliert je Request zusätzlich Host, Scheme, `PathBase`, Content-Type und deklarierte Content-Length beim Start sowie den Response-Content-Type beim Abschluss.
- Die `InvalidModelStateResponseFactory` (in `ServiceCollectionExtensions.AddControllers`) warnt bei automatischen `400`-Antworten des Model Bindings mit Pfad, allen Model-State-Schlüsseln und Fehlermeldungen — die Standardantwort bleibt unverändert.
- `CookbooksController` loggt beim Eintritt in die `start-file`-Actions Dateiname, deklarierte Länge und Content-Type sowie eine Warnung beim expliziten No-file-`400`.

Damit ist in den Server-Logs erkennbar, ob eine Ablehnung vom Model Binding, vom Controller oder von der Pipeline stammt, statt nur die transportnahe Client-Exception zu sehen.

## Verifikation

Automatisierte Tests decken beide Betriebsarten ab (mit und ohne `PathBase`). Die manuelle Verifikation des Foto-Imports hinter einem echten Reverse-Proxy ist als Checkliste in `Docs/install.md` Abschnitt **B.8** beschrieben (nichtproduktive Verifikationsinstallation mit Test-only-Plugin `Rezepte.Tests.PhotoImportPlugin` und `PluginIntegrity__Mode=Disabled`).

## Einschränkungen

- Maximale Upload-Größe im Dialog: 500 MiB.
- Der In-Process-Start gilt nur für den dateibasierten Import-Start; der URL-Import und die Status-/Bestätigungs-Endpunkte bleiben unverändert HTTP-basiert.
- Der normale Rezeptbild-Upload (`api/recipes/{id}/image`) ist nicht Teil dieser Änderung.
