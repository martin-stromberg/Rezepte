# Tasks: Security F-03 — Integrität geladener Import-Plugins sicherstellen

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Datenmodell | `PluginStatus.IntegrityFailed`-Konstante hinzufügen | Offen | — |
| 2 | Datenmodell | `PluginIntegrityKind`-Konstanten-Klasse anlegen (`Verified`, `Approved`, `MissingManifest`, `HashMismatch`, `UnexpectedFiles`, `InvalidManifest`) | Offen | — |
| 3 | Datenmodell | `PluginIntegrityMode`-Konstanten-Klasse anlegen (`Enforce`, `Audit`, `Disabled`) | Offen | — |
| 4 | Datenmodell | `PluginManifest`/`PluginManifestFile`-Records anlegen (`formatVersion`, `files[]` mit `path`, `sha256`) | Offen | — |
| 5 | Datenmodell | `PluginIntegrityResult`-Record anlegen (`Kind`, `Error`, `ComputedManifestSha256`, `ArtifactPath`) | Offen | — |
| 6 | Datenmodell | `PluginIntegrityInfo`-Record anlegen (`Failure`, `ArtifactPath`, `ManifestSha256`) | Offen | — |
| 7 | Datenmodell | `PluginIntegrityApprovalEntry`-Datenmodellklasse anlegen (`Root`, `Name`, `ManifestSha256`, `ApprovedAtUtc`, `ApprovedBy`) | Offen | — |
| 8 | Datenmodell | `ImportPluginDescriptor` um `Integrity` (`PluginIntegrityInfo?`) erweitern | Offen | — |
| 9 | Datenmodell | `PluginSetting` um `IntegrityFailure`, `IntegrityArtifactPath`, `IntegrityManifestSha256` (nullable) erweitern | Offen | — |
| 10 | Datenmodell | `PluginInstallState` um `IntegrityApprovals` (`List<PluginIntegrityApprovalEntry>`) und `PluginInstallEntry` um `ManifestSha256` erweitern | Offen | — |
| 11 | Datenmodell | `GitHubReleaseAsset` um `Digest` (`string?`) erweitern | Offen | — |
| 12 | Datenmodell | `PluginSourceRelease` um `AssetSha256`/`ManifestSha256` (nullable) erweitern | Offen | — |
| 13 | Datenmodell | `PluginSettingsItem` um `IntegrityFailure`/`PendingApprovalSha256` erweitern (als optionale Positionsparameter mit `= null`-Default, Muster `Usability` — `PluginSettingsComponentTests` Z. 444–455 bleibt kompilierbar) | Offen | — |
| 14 | Konfiguration | `PluginIntegrityOptions` anlegen (`Mode`, `VerifyPermissionsOnStartup`) | Offen | — |
| 15 | Konfiguration | `appsettings.json`-Sektion `PluginIntegrity` ergänzen (Defaults `Enforce`/`false`) | Offen | — |
| 16 | Konfiguration | DI-Registrierung: `Configure<PluginIntegrityOptions>` + `AddSingleton<IPluginIntegrityVerifier, PluginIntegrityVerifier>` | Offen | — |
| 17 | Datenbank | EF-Migration `AddPluginIntegritySchema` erzeugen (`PluginSourceReleases`: +2 Spalten; `PluginSettings`: +3 Spalten) | Offen | — |
| 18 | Logik | `IPluginIntegrityVerifier`-Interface anlegen (`VerifyDirectory`, `VerifyFile`, `WriteManifest`, `ComputeArtifactManifestHash`, `ApproveArtifact`) | Offen | — |
| 19 | Logik | `PluginIntegrityVerifier` implementieren: SHA-256, kanonische Manifest-Serialisierung, Manifest lesen/schreiben/vergleichen | Offen | — |
| 20 | Logik | `PluginIntegrityVerifier`: Freigabe-Abgleich in `VerifyDirectory`/`VerifyFile` (`IntegrityApprovals` via `IPluginDirectoryRegistry`) | Offen | — |
| 21 | Logik | `PluginIntegrityVerifier`: `ApproveArtifact` (Load → Upsert → Save über `IPluginDirectoryRegistry`) | Offen | — |
| 22 | Logik | `PluginIntegrityVerifier`: optionaler Unix-Modus-Check via `File.GetUnixFileMode` (warnend, `VerifyPermissionsOnStartup`) | Offen | — |
| 23 | Logik | `PluginManager`: `IPluginIntegrityVerifier`-Abhängigkeit aufnehmen | Offen | — |
| 24 | Logik | `PluginManager.DiscoverExternalPlugins`: `enforceIntegrity`-Parameter + Verifikationssubjekt-Auswahl (nur Verzeichnisse mit ≥1 `GetPluginAssemblyCandidates`-Treffer, deren Kandidaten nicht ausschließlich `IsKnownDependencyAssembly`-Assemblies sind; `IsKnownDependencyAssembly`-flache DLLs ausgenommen — Punkt-Verzeichnisse kommen über den `GetExcludedDirectoryNames`-Ausschluss gar nicht erst an) + Verifikation je Subjekt vor `DiscoverFromAssembly` | Offen | — |
| 25 | Logik | `PluginManager.FailedDescriptor`: `PluginIntegrityInfo` am `integrityfailed:`-Deskriptor übergeben; ID für Verzeichnis-Subjekte aus `Path.GetFileName` bilden (nicht `GetFileNameWithoutExtension` — Namen mit Punkt wie `MyPlugin@1.0` dürfen nicht abgeschnitten werden) | Offen | — |
| 26 | Logik | `PluginManager.SynchronizeSettingsAsync`: `PluginSetting`-Integritätsfelder schreiben/auf `null` setzen | Offen | — |
| 27 | Logik | `PluginPackageValidator.ValidateAsync`: vorhandenes Paket-`plugin-manifest.json` gegen Inhalt prüfen **und** punkt-benannte Plugin-Verzeichnisse (Top-Level-Dir mit `*.dll`, Name beginnt mit `.`) als `Failed` ablehnen — beides strikt **vor** `DiscoverFromDirectory` (Paket darf bei Manifest-Widerspruch/unzulässigem Namen nicht in den Prozess geladen werden) | Offen | — |
| 28 | Logik | `PluginPackageInstaller`: `WriteManifest` nach `CopyDirectory` **innerhalb des `CoordinateReloadAsync`-Callbacks** (vor `replacementCompleted = true`, damit Fehler `RollBackAsync` auslösen), bzw. Übernahme geprüfter Paket-Manifeste + `ManifestSha256` am `PluginInstallEntry`; Guard `baseName.StartsWith('.')` analog dem `@`-Check | Offen | — |
| 29 | Logik | `GitHubReleaseClient.GetLatestReleaseAsync`: `assets[].digest` parsen | Offen | — |
| 30 | Logik | `PluginUpdateService.DownloadValidateInstallAsync`: Digest-Vergleich des Downloads + `AssetSha256`/`ManifestSha256` (kombinierter Paket-Manifest-Hash) am `PluginSourceRelease` persistieren | Offen | — |
| 31 | Logik | `IPluginSettingsService`/`PluginSettingsService`: `ApprovePluginIntegrityAsync` (`EnsureAdmin`, Guards, `ApproveArtifact`, `ReloadAsync`) | Offen | — |
| 32 | Logik | `PluginSettingsService.GetPluginsAsync`: `IntegrityFailure`/`PendingApprovalSha256` befüllen | Offen | — |
| 33 | Build | MSBuild-Target `GenerateImportPluginManifests` in `Rezepte.Web.csproj` mit Hooks `AfterTargets="CopyImportPluginsToOutput"` (`$(OutputPath)plugins`) **und** `AfterTargets="CopyImportPluginsToPublish"` (`$(PublishDir)plugins`, verbindlich für Browser-Tests), inkl. `ExternalImportPluginsPath` | Offen | — |
| 34 | UI | `PluginSettings.razor`: `StatusClass`-Mapping für `IntegrityFailed` | Offen | — |
| 35 | UI | `PluginSettings.razor`: Fingerprint-Anzeige + „Freigeben"-Button bei `IntegrityFailed`+`MissingManifest` | Offen | — |
| 36 | UI | `PluginSettings.razor`: Bestätigungs-Overlay (Hash + Warnhinweis + „Endgültig freigeben"/„Abbrechen") nach `AiSettings.razor`-Muster + neue `PluginSettings.razor.css` mit eigenen Klassen (`plugin-approve-backdrop`/`plugin-approve-overlay`) — `ai-info-*`-Styles existieren nur, solange `AiSettings` rendert | Offen | — |
| 37 | UI | `UiStrings`-Lokalisierungsschlüssel für Freigabefluss ergänzen | Offen | — |
| 38 | Dokumentation | `Docs/install.md`: Rechte-Kapitel für `plugins/` (`chown`, `chmod 750`/`640`, Windows-ACL-Empfehlung, `VerifyPermissionsOnStartup`) | Offen | — |
| 39 | Dokumentation | `Docs/security.md`: Integritätsmaßnahmen inkl. Admin-Freigabe + expliziter Hinweis auf `UnexpectedFiles`-Abdeckungsgrenze (nur nicht gelistete `.dll`-Dateien) | Offen | — |
| 40 | Dokumentation | `Docs/help/import-plugins.md`: Lebenszyklus, Manifestformat inkl. `.dll`-Abdeckungsgrenze, Admin-Freigabefluss, Provenance inkl. kombiniertem `PluginSourceRelease.ManifestSha256` | Offen | — |
| 41 | Tests | `PluginIntegrityVerifierTests` neu anlegen (Verify/WriteManifest/Approve-Fälle) | Offen | — |
| 42 | Tests | `PluginManagerTests`: `PluginWorkspace.WriteManifestFor`-Hilfsmethode + neue `IntegrityFailed`/`Approved`/`Audit`-Tests | Offen | — |
| 43 | Tests | `PluginManagerTests`: bestehende Discovery-Tests auf Manifest-Fixture/`Disabled`-Modus umstellen | Offen | — |
| 44 | Tests | `PluginSettingsServiceTests*`: `ApprovePluginIntegrityAsync`- und `PendingApprovalSha256`-Tests | Offen | — |
| 45 | Tests | `PluginPackageValidatorTests`/`PluginPackageInstallerTests`/`PluginUpdateServiceTests*`: neue Abhängigkeiten + Manifest-/Digest-Tests | Offen | — |
| 46 | Tests | `GitHubReleaseClientTests`: `digest`-Parsing-Test | Offen | — |
| 47 | E2E-Tests | `PluginIntegrityBrowserTests` + `PluginIntegrityAppFixture`/`PluginIntegrityTestCollection` anlegen (Muster `PluginWorkspace*`) | Offen | — |
| 48 | E2E-Tests | E2E: `IntegrityFailed`-Badge für manipuliertes Plugin (kein Freigabe-Button bei `HashMismatch`) | Offen | — |
| 49 | E2E-Tests | E2E: Admin-Freigabefluss (Fingerprint → Overlay → Bestätigung → `Loaded`; `integrityfailed:`-Eintrag → `Missing`) inkl. BoundingBox-Assertion des Overlays | Offen | — |
| 50 | E2E-Tests | `PluginSettingsPageObject`: Selektoren für Freigabe-Button/Overlay ergänzen; `PluginSettingsBrowserTests`/`PluginWorkspaceBrowserTests` ggf. anpassen | Offen | — |
| 51 | Logik | `PluginUpdateCheckErrors.DigestMismatch`-Konstante + `MapCheckError`-Case + `UiStrings`-Schlüssel für lokalisierte Digest-Fehlermeldung | Offen | — |
| 52 | Tests | `PluginIntegrityVerifierTests`: Positivpfade flacher DLLs (`VerifyFile_ShouldSucceed_WithValidSidecar`, `..._WhenFlatDllApproved`) | Offen | — |
| 53 | Tests | `PluginIntegrityVerifierTests`: `VerifyPermissionsOnStartup`-Tests (Unix-only via `Assert.SkipUnless(!OperatingSystem.IsWindows(), …)` — etablierte xunit.v3-API, Fallback frühes `return`; Warn-/Nicht-Warn-Pfad + Option-`false`-Pfad) + `RecordingLogger<T>`-Hilfsklasse | Offen | — |
| 54 | Tests | `PluginManagerTests`: Subjekt-Abgrenzung (`InitializeAsync_ShouldIgnoreFlatKnownDependencyAssembly_WhenIntegrityEnforced`, `InitializeAsync_ShouldIgnoreDirectoryContainingOnlyKnownDependencyAssembly_WhenIntegrityEnforced`, `..._ShouldIgnoreWorkDirectory_WhenIntegrityEnforced` — mit **Top-Level-DLL** in `.work` + Nicht-geladen-Assertion, `..._ShouldIgnoreArbitraryDotDirectory_WhenIntegrityEnforced`, `..._ShouldIgnoreCandidatelessDirectory_WhenIntegrityEnforced`) + flache-DLL-Positivpfad (`..._ShouldLoadFlatDll_WithValidSidecar`) | Offen | — |
| 55 | E2E-Tests | `GitHubStubServer`: `RespondWithRelease` um `digest`-Parameter erweitern (`"digest": "sha256:<hex>"` am Asset-JSON) | Offen | — |
| 56 | E2E-Tests | `PluginIntegrityAppFixture`: `CreatePackageZip(...)`-Helfer mit optionalem korrektem/manipuliertem `plugin-manifest.json` | Offen | — |
| 57 | E2E-Tests | `PluginIntegrityBrowserTests`: Digest-Mismatch → `DownloadFailed`/lokalisierte Fehlermeldung sichtbar, nichts installiert (AC2) | Offen | — |
| 58 | E2E-Tests | `PluginIntegrityBrowserTests`: Paket-Manifest-Mismatch → `ValidationFailed` sichtbar, kein Verzeichnis übernommen (AC2) | Offen | — |
| 59 | Tests | `PluginUpdateServiceTests_CheckSource`: `CheckSourceForUpdatesAsync_ShouldPersistAssetAndManifestSha256` — Positivtest mit Mehrfach-Plugin-Paket (echter `PluginPackageInstaller` + `PluginIntegrityVerifier`, Fake-`IPluginManager`): `PluginSourceRelease.AssetSha256` (ZIP-SHA-256 = `asset.Digest`) und `ManifestSha256` (kanonisch kombiniertes Paket-Manifest, Korrelation zu `PluginInstallEntry.ManifestSha256` in `.install-state.json`) | Offen | — |
| 60 | Tests | `PluginIntegrityMigrationTests` anlegen: `Migrations_ShouldAddIntegrityColumnsToPluginSourceReleasesAndPluginSettings` nach `PluginSourceReleaseMigrationTests`-Muster (SQLite-In-Memory, `MigrateAsync` auf Vorgänger-Migration → Spalten fehlen, `MigrateAsync()` auf Head → `PluginSourceReleases` +`AssetSha256`/`ManifestSha256`, `PluginSettings` +`IntegrityFailure`/`IntegrityArtifactPath`/`IntegrityManifestSha256`; Assertion via `PRAGMA table_info`) | Offen | — |
| 61 | Logik | `PluginDirectoryRegistry.GetExcludedDirectoryNames`: Verzeichnisnamen mit führendem Punkt (`.work`, beliebige `.<name>`) ins Ausschluss-Set aufnehmen (`.`-Präfix-Prüfung im bestehenden Enumerationsloop vor der Versioniert/Flach-Einteilung; wirkt nur für verwaltete Roots via `IsManagedRoot`-Guard in `GetPluginDirectories`) — `plugins/.<name>/*.dll` wird nie enumeriert, nie geladen, nie verifiziert | Offen | — |
| 62 | Tests | `PluginPackageValidatorTests`: `ValidateAsync_ShouldRejectDotPrefixedPluginDirectory` (Paket mit `.<name>/`-Plugin-Verzeichnis → `Failed`, Ablehnung vor `DiscoverFromDirectory`) | Offen | — |
| 63 | Tests | `PluginPackageInstallerTests`: `InstallAsync_ShouldRejectDotPrefixedBaseName` (`.<name>`-Quellverzeichnis → `InvalidOperationException`, kein Zielverzeichnis) | Offen | — |
| 64 | Tests | `PluginIntegrityVerifierTests`: Root-Schlüssel-Semantik der Freigabe — `VerifyFile_ShouldSucceed_WhenFlatDllApprovedInBaseDirectoryRoot` (Freigabe für `{BaseDirectory}/plugins`-Artefakt → `Approved`) + `VerifyFile_ShouldFail_WhenApprovalRootDiffers` (gleicher `Name`/Hash, anderer `Root` → `MissingManifest`) | Offen | — |
| 65 | UI | `PluginSettings.razor.css` anlegen: Scoped-CSS-Styles für `plugin-approve-backdrop`/`plugin-approve-overlay` (Repo-Muster `.razor.css` wie `AssignToCookbooksOverlay.razor.css`) | Offen | — |
