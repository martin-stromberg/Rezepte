# Tasks: Dateiupload hinter Reverse-Proxy mit Unterordnern (Issue #254)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Diagnose | `RequestLoggingMiddleware.InvokeAsync` um Host, Scheme, `PathBase`, ContentType, ContentLength und Response-ContentType erweitern | Offen | — |
| 2 | Diagnose | `InvalidModelStateResponseFactory` mit Model-State-Warn-Logging in `ServiceCollectionExtensions.AddControllers` registrieren | Offen | — |
| 3 | Diagnose | Einstiegs-Logging (Dateiname, Länge, Content-Type) und No-file-Warn-Logging in beiden `start-file`-Actions des `CookbooksController` ergänzen | Offen | — |
| 4 | Diagnose | `CreateRecipeDialog.OnFileChange`-Catch um `HttpRequestException.StatusCode` und Inner-Exception-Kette erweitern | Offen | — |
| 5 | Testinfrastruktur | `PathBaseSqliteFileWebApplicationFactory` mit `UseSetting("PathBase", "/rezepte")` in `Rezepte.Tests/TestSupport/` anlegen | Offen | — |
| 6 | Testinfrastruktur | Test-only Projekt `Rezepte.Tests.PhotoImportPlugin` anlegen und in `Rezepte.sln` aufnehmen | Offen | — |
| 7 | Testinfrastruktur | `PhotoImportTestPlugin` als `IImportPlugin` mit stabiler ID `e2e-photo-import` anlegen | Offen | — |
| 8 | Testinfrastruktur | `PhotoImportTestHandler` implementieren: PNG-Signatur erkennen, Stream vollständig lesen, deterministisches `ImportedRecipe` mit `ImportedImage` liefern | Offen | — |
| 9 | Testinfrastruktur | `Rezepte.Tests.Browser.csproj` um eine `ProjectReference` auf `Rezepte.Tests.PhotoImportPlugin` ergänzen | Offen | — |
| 10 | Testinfrastruktur | Hilfsklasse `ImportPhotoTestFiles` mit `CreatePhotoPng` (1280×960, ca. 3–4 MiB) und `CreateSmallPhotoPng` anlegen | Offen | — |
| 11 | Testinfrastruktur | `ImportPhotoAppFixture` ohne `PathBase` anlegen: `PluginIntegrity__Mode=Disabled`, Photo-Plugin vor App-Start ins Publish-`plugins/`-Verzeichnis kopieren und beim Dispose aufräumen | Offen | — |
| 12 | Testinfrastruktur | `PathBaseImportAppFixture` mit `PathBase=/rezepte` und `PublicBaseAddress` (`<BaseAddress>/rezepte`) anlegen | Offen | — |
| 13 | Testinfrastruktur | `ImportFileUploadTestCollection` für `PlaywrightBrowserFixture`, `ImportPhotoAppFixture` und `PathBaseImportAppFixture` anlegen | Offen | — |
| 14 | Testinfrastruktur | `LoadingBarBrowserSession.StartLoggedInSessionAsync` um optionalen Parameter für die effektive öffentliche Basisadresse erweitern | Offen | — |
| 15 | Testinfrastruktur | `CookbookSeedHelper` zum Anlegen eines eigenen Kochbuchs über `POST api/cookbooks` anlegen | Offen | — |
| 16 | Tests | Integrationstestklasse `CookbooksImportSessionFileTests` anlegen: Erfolg (mit/ohne Kochbuch), fehlende Datei, leere Datei, fremdes Kochbuch, malformierter Multipart-Body | Offen | — |
| 17 | Tests | Integrationstestklasse `CookbooksImportSessionFilePathBaseTests` mit denselben Fällen unter `/rezepte`-Präfix anlegen | Offen | — |
| 18 | Diagnose | Reproduktionstests (Schritte 16–17) gegen unveränderten Produktivcode ausführen und Ergebnis dokumentieren | Offen | — |
| 19 | Diagnose | Manuelle `curl`-Reproduktion (kleine PNG und mehrere MB große `photo-import-test.png`; direkt gegen Kestrel mit `PathBase`; hinter lokalem Caddy mit produktiver `handle`-Konfiguration) durchführen, `400`-Antwortbody/Erfolgsverhalten protokollieren | Offen | — |
| 20 | Diagnose | Track-Entscheidung (primär in-process vs. in-pipeline-Fix) im Issue #254 und in `plan.md` dokumentieren | Offen | — |
| 21 | Logik | Enum `ImportSessionStartError` in `Rezepte.Web/Services/Import/` anlegen (nur primärer Track) | Offen | — |
| 22 | Logik | Record `ImportSessionStartResult` mit Factory-Methoden `Ok`/`NoFile`/`CookbookNotFound`/`Failed` anlegen (nur primärer Track) | Offen | — |
| 23 | Logik | Interface `IImportSessionService` mit `StartFromStreamAsync` anlegen (nur primärer Track) | Offen | — |
| 24 | Logik | `ImportSessionService` implementieren: Stream-Prüfung, Kochbuchbesitz über `ICookbookService`, Delegation an `ImportOrchestrator.StartImportAsync`, Exception-Mapping (nur primärer Track) | Offen | — |
| 25 | Konfiguration/DI | `IImportSessionService` als scoped in `ServiceCollectionExtensions` registrieren (nur primärer Track) | Offen | — |
| 26 | Logik | `CookbooksController.StartImportSessionFromFileNoCookbook` auf Service-Delegation umstellen inkl. Status-Mapping (nur primärer Track) | Offen | — |
| 27 | Logik | `CookbooksController.StartImportSessionFromFile` (Kochbuch-Variante) auf Service-Delegation umstellen (nur primärer Track) | Offen | — |
| 28 | UI | `CreateRecipeDialog.OnFileChange`: Multipart-POST durch In-Process-Service-Aufruf ersetzen; Benutzer-ID aus `AuthenticationStateProvider`; Fehlermeldungen für `NoFile`/`CookbookNotFound`/`Failure`/fehlende Anmeldung (nur primärer Track) | Offen | — |
| 29 | Logik | Fallback nur bei widerlegender Diagnose: gezielten in-pipeline-Fix nach Befund umsetzen und Plan aktualisieren (alternativ zu Schritten 21–28) | Offen | — |
| 30 | Tests | Unit-Testklasse `ImportSessionServiceTests` anlegen (leerer Stream, fremdes Kochbuch, Happy-Path-Delegation) (nur primärer Track) | Offen | — |
| 31 | Tests | bUnit-Testklasse `CreateRecipeDialogTests` mit `OnFileChange_ShouldShowLoginError_WhenUserIdMissing` anlegen: authentifizierter Benutzer ohne `NameIdentifier`, sichtbare Anmelde-/Session-Meldung, kein Service-Aufruf | Offen | — |
| 32 | E2E-Tests | `ImportFileUploadPathBaseTests.FileUploadImport_WithPathBase_CreatesRecipeFromPhoto`: Login über `/rezepte`, Dialog öffnen, `photo-import-test.png` wählen, Import abschließen, `E2E photo import recipe` sichtbar | Offen | — |
| 33 | E2E-Tests | `ImportFileUploadTests.FileUploadImport_WithoutPathBase_CreatesRecipeFromPhoto`: denselben Foto-Happy-Path ohne `PathBase` an der Domain-Wurzel nachweisen | Offen | — |
| 34 | E2E-Tests | `ImportFileUploadPathBaseTests.FileUploadImport_InCookbookContext_ShowsRecipeInTargetCookbook`: eigenes Kochbuch seeden, Dialog aus `/cookbooks/{id}` öffnen, Foto importieren, Rezept in `.recipe-grid` des Zielkochbuchs nachweisen | Offen | — |
| 35 | E2E-Tests | Fehlerfall-E2E: nicht verarbeitbare Datei zeigt verständliche Meldung statt Transport-Exception | Offen | — |
| 36 | E2E-Tests | Edge-Case-E2E: sehr kleine gültige PNG-Datei aus `CreateSmallPhotoPng` unter `PathBase` importieren und Testrezept sichtbar machen | Offen | — |
| 37 | Tests | Bestehenden Smoke-Test `CreateRecipeDialog_Opens_AndPhotoInputWorks` nach Dialog-Umstellung verifizieren bzw. anpassen | Offen | — |
| 38 | Dokumentation | Manuelle Verifikations-Checkliste für Reverse-Proxy-Betrieb in `Docs/install.md` ergänzen, inklusive credential-freier Foto-/Plugin-Prüfkette in einer nichtproduktiven Verifikationsinstallation | Offen | — |
| 39 | Dokumentation | Manuelle Verifikation hinter echtem Caddy für beide Betriebsarten mit `photo-import-test.png` oder realer PNG/JPEG-Fotodatei durchführen und mit Dateiname/Dateigröße/Setup/Commit/Log-Ausschnitt im Issue dokumentieren; Ursachendokumentation abschließen | Offen | — |
| 40 | Tests | Vollständige Testsuiten laufen lassen (deterministische Lane, Browser-Lane, `OsInterface`) und Ergebnis dokumentieren | Offen | — |
