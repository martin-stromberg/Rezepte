# Bestandsaufnahme: Dateiupload hinter Reverse-Proxy mit Unterordnern (Issue #254)

Analysiert wurde der bestehende Upload-/Import-Pfad von `CreateRecipeDialog.razor` über den serverseitigen Blazor-`ApiClient` zu `POST api/cookbooks/import-session/start-file` und die projektweite `PathBase`-/Reverse-Proxy-Konvention. Die Analyse ist rein beschreibend; Produktivcode, Tests und Testkonfiguration wurden nicht verändert.

## Zusammenfassung

- Beide betroffenen Endpunkte existieren bereits: `POST api/cookbooks/import-session/start-file` (`CookbooksController.cs:549-572`) und `POST api/cookbooks/{cookbookId}/import-session/start-file` (`CookbooksController.cs:509-536`). Beide binden `[FromForm(Name = "file")] IFormFile? file`, setzen endpoint-lokal 500-MB-`RequestSizeLimit`/`RequestFormLimits` und liefern bei fehlender oder leerer Datei selbst HTTP 400 mit serialisiertem anonymem JSON-Body `{ message = "No file uploaded." }`.
- Der Upload verlässt den Blazor-Server-Prozess als echter HTTP-Self-Call: `CreateRecipeDialog.razor:289-307` liest die Browserdatei zunächst über die bestehende Blazor-Server-Circuit-/JS-Interop-Verbindung vollständig in einen `MemoryStream`, erzeugt `MultipartFormDataContent` und postet relativ an `api/cookbooks/...`; der scoped `ApiClient` besitzt `BaseAddress = new Uri(nav.BaseUri)` (`ServiceCollectionExtensions.cs:163-176`). Es gibt damit drei explizite Kopien vor der eigentlichen Pluginverarbeitung: UI-`MemoryStream`, Controller-`MemoryStream` aus dem bereits geparsten `IFormFile` und Orchestrator-Arbeitskopie. Zusätzlich puffert ASP.NET-Core-Multipart-Form-Parsing `IFormFile`-Inhalte zunächst intern (bei größeren Dateien typischerweise in einer temporären Datei statt vollständig im Arbeitsspeicher). Weil der UI-Stream seekbar ist, ist die Multipart-`Content-Length` des Self-Calls grundsätzlich berechenbar; der Upload ist kein Chunked-Upload unbekannter Länge.
- Die HTTP-Pipeline des Self-Calls besteht aus `CircuitAuthHandler` (Bearer-JWT aus Circuit/HttpContext) und der gepoolten Factory-Pipeline mit `AntiForgeryHandler`. API-Controller sind serverseitig global antiforgery-befreit (`ServiceCollectionExtensions.cs:60-64`); `UseAntiforgery` gilt ohnehin nur für nicht-`/api`-Pfade (`Program.cs:133-137`).
- `PathBase` ist bereits produktiv vorgesehen: `Program.cs:84-94` registriert `UsePathBase` als erste Middleware. Die Installationsdoku beschreibt Caddy ohne Stripping und mit `PathBase=/rezepte`. Als Produktivumgebung ist im Issue Caddy `v2.11.9` mit `handle /rezepte* { reverse_proxy localhost:5004 }`, ohne proxy-seitiges Stripping und ohne eigene Größen-/Timeout-Directives gemeldet; diese Infrastruktur ist nicht im Repository verifizierbar. `X-Forwarded-Host` wird nicht ausgewertet; nur Proto/For von Loopback-Proxys werden akzeptiert.
- Das UI erfasst den Antwortbody, wenn tatsächlich eine HTTP-Antwort empfangen wird (`CreateRecipeDialog.razor:308-313`). Wird die Verbindung dagegen während des Sendens transportnah abgebrochen oder läuft der nicht explizit konfigurierte `HttpClient`-Timeout ab, landet nur die Exception im Catch-all (`CreateRecipeDialog.razor:384-388`); ein eventuell vorhandener 400-Body ist dort nicht mehr verfügbar.
- Die explizite 400-Antwort `{ message = "No file uploaded." }` entsteht nur innerhalb der Controller-Action. Ablehnungen durch Reverse Proxy, Request-Größen-/Formprüfungen oder Model-Binding vor Erreichen der Action haben nicht dieses Body-Format und werden im Controller nicht protokolliert.
- `RequestLoggingMiddleware` protokolliert aktuell nur Methode, `Request.Path`, Query, Statuscode und Dauer (`RequestLoggingMiddleware.cs:30-55`). Weil sie hinter `UsePathBase` läuft, ist selbst der protokollierte Pfad bereits präfixfrei; Host, Schema, `PathBase`, Content-Type, Content-Length, Model-State und Ablehnungsdetails fehlen. Zusätzlich schreibt die Serilog-Konfiguration `Information`-Logs nur in `logs/app-.log`; die systemd-/Console-Ausgabe ist auf `Error` begrenzt (`LoggingExtensions.cs:31-46`). Bei unbehandelten Exceptions kann der im `finally` geloggte Status außerdem vor dem äußeren `UseExceptionHandler` entstehen.
- Es gibt eine zweite, ähnliche serverseitige Multipart-Self-Call-Strecke für Restore (`BackupRestore.razor:319-323` → `AdminExportsController.cs:89-141`). Der normale Rezeptbild-Upload ist dagegen browserseitig per JS-fetch und ausdrücklich nicht Teil dieser Anforderung.
- Es existiert ein Architektur-Präzedenzfall ohne Self-Call: `RecipeSearch.razor:177-180` ruft `IRecipeService` direkt im Prozess auf, weil HTTP-Self-Calls über die öffentliche Basis-URI auf leistungsschwachen Hosts stallen können. Für den Import existiert eine solche Direktaufrufstrecke nicht.
- Offensichtliche Testlücke: Kein automatisierter Test ruft die betroffenen `start-file`-Endpunkte mit Multipart-Body auf; kein Integrationstest oder Browser-Test setzt `PathBase`; kein Test bildet einen echten Reverse-Proxy-Rückruf ab. `ImportOrchestrator` ist dagegen mit vielen direkten Service-Tests abgedeckt.
- Bei der Querschnittssuche wurden zwei geladene, aber offenbar statisch ungenutzte JS-Hilfsskripte mit root-absoluten API-Pfaden gefunden (`auth.js`, `backupRestore.js`). Details stehen im Querschnitt; sie sind kein Befund für den aktiven Import-Upload-Pfad.

Test-Ausgangszustand: Alle drei dokumentierten Baseline-Läufe waren erfolgreich — 850/850 ausgeführte deterministische Tests bestanden plus 2 plattformbedingt nicht ausgeführte Unix-Modus-Tests, 51/51 Browser-Tests bestanden, 15/15 `OsInterface`-Tests bestanden. Es gibt keine nachgewiesenen bestehenden Testfehler. Nachweis: [Tests](inventory/tests.md).

## Ablauf im Ist-Zustand

1. Die Dateiauswahl läuft im Browser über `InputFile`; `CreateRecipeDialog.razor:289-293` liest den `IBrowserFile`-Stream in der Blazor-Server-Circuit-Verbindung vollständig in einen serverseitigen `MemoryStream`.
2. `CreateRecipeDialog.razor:295-307` erzeugt daraus `MultipartFormDataContent` mit Feldname `file` und sendet einen relativen API-Pfad über `Api.Http.PostAsync`.
3. `ServiceCollectionExtensions.cs:163-176` löst den relativen Pfad gegen `NavigationManager.BaseUri` auf. Beim PathBase-Betrieb ist das die öffentliche URI inklusive Präfix; der Aufruf ist damit ein Netzwerk-Self-Call über den öffentlichen Reverse-Proxy statt eines in-process-Aufrufs.
4. Im gemeldeten Produktivsetup reicht der Reverse-Proxy den vollen Pfad unverändert an Kestrel weiter. `Program.cs:84-94` entfernt das Präfix mit `UsePathBase`; erst danach laufen Forwarded Headers, Logging, Auth, Antiforgery-Verzweigung und Controller-Routing.
5. `CircuitAuthHandler` setzt serverseitig einen Bearer-Token; `AntiForgeryHandler` ist zwar in der Pipeline, API-Controller sind aber antiforgery-befreit.
6. ASP.NET form-parst den Multipart-Request und puffert den `IFormFile`-Inhalt intern. Erst wenn Pipeline und Form-/Model-Binding die Action erreichen, prüft `CookbooksController.cs:516` bzw. `:556` auf fehlende/leere Datei und kann das dokumentierte `{ message = "No file uploaded." }` erzeugen.
7. Der Controller kopiert die Datei erneut in einen `MemoryStream`; `ImportOrchestrator.StartImportAsync` kopiert sie ein drittes Mal in eine private Arbeitskopie und startet die Pluginverarbeitung asynchron. Die Session liegt in-memory im Singleton.

## Details

- [Datenmodell](inventory/models.md) — Importresultate, Sammlungsmodelle, Sessionzustand und relevante DTOs.
- [Logik](inventory/logic.md) — Middleware, Self-Call-Client, Handler, CreateRecipeDialog, CookbooksController, ImportOrchestrator und verwandte Uploadstrecken.
- [Enums](inventory/enums.md) — Importzustände und dialoginterne Aktionsarten.
- [Interfaces](inventory/interfaces.md) — Import-Handler, Interaktion, Persistenz, Plugin- und Tokenverträge.
- [Querschnitt](inventory/querschnitt.md) — vollständige projektweite Übersicht zu `PathBase`, `NavigationManager.BaseUri`, root-absoluten Pfaden, Browser-fetch, Navigation und serverseitigen API-Self-Calls.
- [Tests](inventory/tests.md) — vorhandene Tests, Testinfrastruktur und nachgewiesener projektweiter Test-Ausgangszustand mit Logs/TRX-Dateien.

## Festgehaltener Ausgangszustand

- Branch: `task/issue-254-534c3d9fe60a4302b26e1820c6e0d1da-dateiupload-hinter-reverse-pro`
- Commit: `f188c578b5662c6fd5aa944af5e9fcd7b8208e2b`
- Getesteter Stand: unveränderte Produktiv-/Testquellen; untracked war nur der Lifecycle-Dokumentationsordner dieses Issues.
- Keine Codeänderungen im Rahmen dieser Bestandsaufnahme.

## Aktualisierung nach Fast-forward auf origin/staging

- Die aktualisierte Bestandsaufnahme basiert auf Commit `5ef2712` (`Jwt:LifetimeMinutes verdrahten — konfigurierbare API-Token-Lebensdauer (#253)`), auf den der Branch per Fast-forward von `f188c57` aktualisiert wurde. Der Test-Ausgangszustand in [Tests](inventory/tests.md) und die Nachweisdateien unter `inventory/test-results/` beziehen sich weiterhin auf den Baseline-Stand `f188c57` und wurden nicht erneut erzeugt.
- Delta-Bewertung `f188c57..5ef2712` im Kontext dieser Bestandsaufnahme:
  - Die JWT-Lebensdauer für API-Tokens ist jetzt tatsächlich über `Jwt:LifetimeMinutes` konfigurierbar: `IJwtSigningKeyProvider` wurde um `TokenLifetime` erweitert, `TokenService.CreateToken` verwendet diese Spanne sowohl für den `exp`-Claim als auch für die MemoryCache-TTL (zuvor hartkodiert 8 Stunden). Der Default ist 480 Minuten (8 Stunden), sodass sich das Verhalten des serverseitigen Self-Calls (`CircuitAuthHandler`) gegenüber dem Ausgangszustand standardmäßig nicht ändert. Der zuvor in `appsettings.json` stehende, unverdrahtete Wert `43200` wurde auf `480` korrigiert. Ungültige (nicht positive, nicht ganzzahlige) Werte führen bereits beim Start zu einer `InvalidOperationException`.
  - Fachlich relevant für Issue #254 nur marginal: Die Bearer-Authentifizierung des Upload-Self-Calls erfolgt zu Beginn des Requests; die Token-Lebensdauer beeinflusst nicht die Upload-Dauer, wohl aber die maximale Wiederverwendungsdauer des gecachten Circuit-Tokens. Betreiber können sie jetzt konfigurieren.
  - `SessionTokenController` erhielt nur eine Kommentar-Umstellung (Deutsch → Englisch), keine Verhaltensänderung.
  - Upload-/Import-Verhalten, `PathBase`-Verarbeitung, Antiforgery-Konfiguration, `ApiClient`-Aufbau und Middleware-Pipeline sind im Delta unverändert; alle diesbezüglichen Aussagen dieser Bestandsaufnahme gelten weiterhin.
  - Testinfrastruktur: `TokenServiceTests` und `JwtSigningKeyProviderTests` wurden um neue Fälle zur Lifetime-Verdrahtung erweitert; die dokumentierten Baseline-Zahlen (850/51/15) sind daher auf `5ef2712` nicht mehr exakt reproduzierbar, ohne dass ein Rückschluss auf neue Fehler besteht.
