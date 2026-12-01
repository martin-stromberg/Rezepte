# Logik — Plugin-Lade-, Installations- und Verwaltungspfad

Logikklassen des Import-Plugin-Frameworks unter `Rezepte.Web/Services/Import/Plugins/`. Im gesamten Lade-, Validierungs- und Installationspfad existiert keine Signatur-, Hash- oder Integritätsprüfung (verifiziert durch Lektüre aller unten aufgeführten Dateien; `SHA256`/`digest` kommen in `Rezepte.Web` nur in `PasswordHasher`, `TokenService`, `JwtSigningKeyProvider` und `ControllerBaseExtensions` vor — nicht im Plugin-Bereich).

## `PluginManager`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginManager.cs`

Singleton (`AddSingleton<IPluginManager, PluginManager>` in `ServiceCollectionExtensions.cs` Z. 210). Abhängigkeiten: `IServiceScopeFactory`, `IHostEnvironment`, `IPluginDirectoryRegistry`, `ILogger<PluginManager>`.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `InitializeAsync(CancellationToken)` | public | Delegiert an `ReloadAsync` |
| `ReloadAsync(CancellationToken)` | public | Leert `_loadedPlugins` unter `_lifecycleLock`, ruft `InitializeCoreAsync` |
| `CoordinateReloadAsync(Func<CancellationToken, Task>, CancellationToken)` | public | Führt `replacePlugins`-Callback und Neuinitialisierung unter demselben `_lifecycleLock` aus; wird von `PluginPackageInstaller` genutzt |
| `GetActiveHandlersAsync(IServiceProvider, CancellationToken)` | public | Gibt Handlerliste über `AcquireActiveHandlersAsync` zurück |
| `AcquireActiveHandlersAsync(IServiceProvider, CancellationToken)` | public | Hält `_lifecycleLock` für die Dauer der `PluginHandlerLease` |
| `GetPluginsUsabilityAsync(IServiceProvider, CancellationToken)` | public | Ruft `IImportPlugin.CheckUsabilityAsync` je geladenem Plugin auf |
| `DiscoverFromDirectory(string, bool)` | public | Discovery eines beliebigen Roots; wird von `PluginPackageValidator` mit `unloadAfterDiscovery: true` genutzt |
| `InitializeCoreAsync(CancellationToken)` | private | `DiscoverPlugins` → `_loadedPlugins` (nur `Loaded` + `HandlerType`) → `SynchronizeSettingsAsync` → `CleanupPendingDirectories` |
| `DiscoverPlugins()` | private | `BuiltInImportPluginCatalog.GetPlugins()` + `DiscoverExternalPlugins(GetPluginRoots(), useCollectibleLoadContext: false)` |
| `DiscoverExternalPlugins(IEnumerable<string>, bool)` | private | Enumeriert `*.dll` flach im Root plus Kandidaten aus Unterverzeichnissen, je DLL `DiscoverFromAssembly` — **keine Integritätsprüfung** (Z. 260–274) |
| `GetPluginDirectories(string)` | private | Filtert im verwalteten Root ausgeschlossene Verzeichnisse via `_directoryRegistry.GetExcludedDirectoryNames` |
| `GetPluginRoots()` | private | `{ContentRootPath}/plugins` und `{BaseDirectory}/plugins` (Z. 289–301) |
| `GetPluginAssemblyCandidates(string)` | private static | `<Verzeichnisname>.dll` falls vorhanden, sonst alle `*.dll` des Verzeichnisses (Z. 303–312) |
| `DiscoverFromAssembly(string, bool)` | private | Lädt die Assembly über `PluginLoadContext.LoadFromAssemblyPath` und instanziiert `IImportPlugin`-Typen — **Lade-Punkt ohne Integritäts-Hook** (Z. 314–397) |
| `FailedDescriptor(string, string, string)` | private static | Erzeugt Fehlerdeskriptor mit ID `<status>:<dateiname>` (Z. 399–414) |
| `IsKnownDependencyAssembly(string)` | private static | Filtert `Rezepte.Import.Abstractions.dll` aus Fehlerstatus heraus |
| `SynchronizeSettingsAsync(RezepteDbContext, IReadOnlyList<ImportPluginDescriptor>, CancellationToken)` | private static | Upsert der `PluginSettings`; nicht mehr gefundene Plugins → `Missing` (Z. 422–476) |
| `SelectPreferredDescriptor(IEnumerable<ImportPluginDescriptor>)` | private static | Bevorzugt `Rezepte.Import.Plugins.*`-Assemblies ohne Platzhalter-Version, dann `Rezepte.Web` |
| `MarkRuntimeFailureAsync(IServiceProvider, string, string, CancellationToken)` | private static | Setzt `RuntimeFailed` bei Handler-Erzeugungsfehlern |
| `CleanupPendingDirectories()` | private | `CleanupMarkedDirectories` best-effort nach Initialisierung |
| `PluginLoadContext` (geschachtelte Klasse) | private | `AssemblyLoadContext` mit `AssemblyDependencyResolver`; lädt Dependency-Assemblies **aus dem Plugin-Verzeichnis** via `LoadFromAssemblyPath` (Z. 505–524) — der Resolver-Pfad ist integritätsrelevant (TOCTOU/Manifest-Umfang) |

Events: keine (synchroner Lifecycle; `SemaphoreSlim _lifecycleLock`, `object _syncRoot`).

## `PluginDirectoryRegistry`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginDirectoryRegistry.cs`

Singleton (`ServiceCollectionExtensions.cs` Z. 211). Verwaltet `.install-state.json` unter `{ContentRootPath}/plugins` sowie Löschmarkierungen und wirksame Versionsverzeichnisse.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `IsManagedRoot(string)` | public | `true` für den ContentRoot-Plugin-Root |
| `LoadState()` | public | Liest `.install-state.json`; fehlend/korrupt → leerer Zustand (fail-open) |
| `SaveState(PluginInstallState)` | public | Atomares Schreiben (Temp-Datei + Move) |
| `CreateVersionedDirectoryName(string, string)` | public | `<base>@<sanitizedTag>`; ungültige Zeichen/`@` → `-` |
| `TryParseVersionedDirectoryName(string, out string, out string)` | public | Split am ersten `@` |
| `GetExcludedDirectoryNames(string, PluginInstallState)` | public | PendingDeletes + unwirksame `name@tag`- + überschattete flache Verzeichnisse |
| `SelectEffectiveDirectory(string, IReadOnlyList<string>, PluginInstallState)` | public | Registrierter Install gewinnt, sonst höchste Version |
| `MarkPendingDeletion(PluginInstallState, string)` | public | Fügt Löschmarkierung hinzu (dedupliziert) |
| `CleanupMarkedDirectories(PluginInstallState)` | public | Löscht markierte Direktkinder des Roots best-effort, persistiert Rest |
| `TryGetPendingDeletionPath`, `SanitizeDirectoryNamePart`, `VersionedDirectoryNameComparer` | private | Pfadschutz bzw. Namenssanierung/-vergleich |

## `PluginPackageValidator`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginPackageValidator.cs`

Scoped (`ServiceCollectionExtensions.cs` Z. 223). Abhängigkeiten: `IPluginManager`, `IPluginWorkspaceProvider`, `ILogger<PluginPackageValidator>`.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `ValidateAsync(string, CancellationToken)` | public | Extrahiert das ZIP in ein Arbeitsverzeichnis mit Path-Traversal-Schutz und Top-Level-Whitelist (`README.md`, `LICENSE`, `LICENSE.txt`, `CHANGELOG.md`), findet Plugin-Verzeichnisse mit `*.dll`, führt `pluginManager.DiscoverFromDirectory(extractRoot, unloadAfterDiscovery: true)` aus und verlangt `Loaded`-Status aller Deskriptoren — **keine Hash-/Manifest- oder Signaturprüfung** |
| `TryDeleteDirectory(string)` | private | Best-effort-Aufräumen bei propagierten Exceptions |

## `PluginPackageInstaller`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginPackageInstaller.cs`

Scoped (`ServiceCollectionExtensions.cs` Z. 224). Abhängigkeiten: `IHostEnvironment`, `IPluginManager`, `IPluginDirectoryRegistry`, `IPluginWorkspaceProvider`, `ILogger<PluginPackageInstaller>`.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `InstallAsync(IReadOnlyList<string>, PluginPackageInstallOptions, CancellationToken)` | public | Delegiert an `InstallWithReloadTrackingAsync` ohne Reload-Callback |
| `InstallWithReloadTrackingAsync(IReadOnlyList<string>, PluginPackageInstallOptions, Func<CancellationToken, Task>?, CancellationToken)` | public | Serialisiert über statisches `InstallLock`; kopiert Quellverzeichnisse innerhalb von `CoordinateReloadAsync` nach `plugins/<Base>@<ReleaseTag>/`, aktualisiert `.install-state.json`, rollback-fähig — **kopiert Dateien ohne Integritätsnachweis und erzeugt kein Manifest** |
| `ReplaceDirectories(InstallOperation, CancellationToken)` | private | Vorversionen/Backups + `CopyDirectory` ins Ziel |
| `UpdateInstallState(InstallOperation, PluginPackageInstallOptions)` | private | Pflegt `PluginInstallEntry`-Liste, markiert Altversionen |
| `MarkDroppedSourceEntries(InstallOperation, PluginPackageInstallOptions)` | private | Markiert aus dem Quellrelease weggefallene Plugins |
| `RollBackAsync(PluginInstallState?, string, InstallOperation?)` | private | Stellt Snapshot/Backups unter `CoordinateReloadAsync` wieder her |
| `BackupDirectory`, `RestoreBackup`, `CopyDirectory`, `TryDeleteDirectory` | private | Dateioperationen inkl. Arbeitsverzeichnis-Backups |
| `PendingInstall`, `InstallBackup`, `InstallOperation` | private (geschachtelt) | Operationszustand der Installation |

## `PluginUpdateService`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginUpdateService.cs`

Scoped (`ServiceCollectionExtensions.cs` Z. 225). Abhängigkeiten: `RezepteDbContext`, `IGitHubReleaseClient`, `ISystemSecretStore`, `IPluginPackageValidator`, `IPluginPackageInstaller`, `IPluginWorkspaceProvider`, `ILogger<PluginUpdateService>`.

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `CheckForUpdatesAsync(CancellationToken)` | public | Prüft alle Quellen mit `Enabled && TrustConfirmed` unter statischem `CheckGate` |
| `CheckSourceForUpdatesAsync(string, CancellationToken)` | public | Einzelprüfung mit Validierung von Existenz/Aktivierung/Trust |
| `ProcessSourceAsync(PluginSource, CancellationToken)` | private | Release abrufen, ZIP-Asset wählen, `PluginSourceRelease` upserten, `DownloadValidateInstallAsync` |
| `DownloadValidateInstallAsync(PluginSource, PluginSourceRelease, GitHubReleaseAsset, string?, CancellationToken)` | private | Download → `packageValidator.ValidateAsync` → `packageInstaller.InstallWithReloadTrackingAsync` mit Reload-Status-Tracking — **kein Digest-Vergleich zwischen Asset-Digest und Download** |
| `UpsertReleaseFailureAsync(...)` | private | Persistiert Fehlerzustände ohne Download |
| `MarkSourceFailureAsync(PluginSource, string, CancellationToken)` | private | `LastError`/`LastErrorAt` der Quelle |
| `TryDeleteDirectory(string)` | private | Best-effort-Aufräumen der Arbeitsverzeichnisse |

## `GitHubReleaseClient`
Datei: `Rezepte.Web/Services/Import/Plugins/GitHubReleaseClient.cs`

Typed `HttpClient` (`ServiceCollectionExtensions.cs` Z. 217–221, Timeout aus `PluginUpdateOptions`).

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `GetLatestReleaseAsync(GitHubRepository, string?, CancellationToken)` | public | `GET /repos/{o}/{r}/releases/latest`; parst `id`, `tag_name`, `assets[].id/name/url` — das Asset-Feld `digest` wird **nicht** gelesen (Z. 42–54) |
| `DownloadAssetAsync(GitHubReleaseAsset, string, string?, CancellationToken)` | public | Lädt das Asset als Octet-Stream in eine Datei — ohne Hash-Verifikation |
| `BuildApiUri`, `ApplyHeaders`, `SendWithRetryAsync`, `CloneRequestAsync`, `EnsureSuccessAsync`, `IsRateLimited` | private | HTTP-Hilfen inkl. Rate-Limit-Retry (max. 5 s `Retry-After`, danach `GitHubRateLimitException`) |

## `PluginWorkspaceProvider`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginWorkspaceProvider.cs`

Singleton (`ServiceCollectionExtensions.cs` Z. 212). `CreateWorkDirectory(purpose)` wählt den ersten beschreibbaren Basiskandidaten: `PluginUpdates:WorkDirectory` → System-Temp → `{ContentRootPath}/plugins/.work`; räumt nachweislich verwaiste Arbeitsverzeichnisse (älter als 1 Tag) unter `.work` best-effort auf. Wirft `PluginWorkspaceException`, wenn kein Kandidat beschreibbar ist.

## `PluginStartupService` / `PluginUpdateHostedService`
Dateien: `PluginStartupService.cs`, `PluginUpdateHostedService.cs`

- `PluginStartupService`: `IHostedService`, ruft `pluginManager.InitializeAsync` beim Start (`AddHostedService` Z. 213).
- `PluginUpdateHostedService`: `IHostedService`, ruft einmalig `IPluginUpdateService.CheckForUpdatesAsync` in einem Scope beim Start; Fehler werden geloggt, nicht geworfen (`AddHostedService` Z. 214).

## `PluginSettingsService`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginSettingsService.cs`

Scoped (`ServiceCollectionExtensions.cs` Z. 226). Liefert `PluginSettingsItem`-Liste an die Admin-UI (inkl. Usability aus `pluginManager.GetPluginsUsabilityAsync`), verwaltet Quellen (`SaveSourceAsync` mit Admin-/Trust-Prüfung, PAT über `ISystemSecretStore`), `CheckSourceForUpdatesAsync`, `SetEnabledAsync`, `MoveAsync`, `RemovePluginAsync` (nur Status `Missing`).

## `BuiltInImportPluginCatalog`
Datei: `Rezepte.Web/Services/Import/Plugins/BuiltInImportPluginCatalog.cs`

`GetPlugins() => []` — liefert aktuell eine leere Deskriptorliste; der produktive Pluginbestand kommt vollständig über die externe Datei-Discovery.

## Weitere, inhaltlich kleine Einheiten

- `PluginWorkspaceException` — Signalfehler des Workspace-Providers.
- `PluginPackageInstallException` — trägt den `PluginSourceReleaseStatus`-Wert des Installationsfehlers.
- `GitHubRateLimitException` — dedizierter Rate-Limit-Fehler.
- `GitHubRepository` — siehe [models.md](models.md).
- `ISystemSecretStore`/`DataProtectionSystemSecretStore` — PAT-Speicher für private Quellen (nur Quellen-Trust-Kontext, keine Artefakt-Integrität).
- `PluginSourceSettingsItem`, `PluginSourceSaveRequest`, `PluginUpdateCheckErrors` — Anzeige-/Fehlermodelle der Quellenverwaltung.

## DI-Registrierung (Kontext)
Datei: `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` Z. 210–226

`IPluginManager`, `IPluginDirectoryRegistry`, `IPluginWorkspaceProvider` als Singleton; `PluginStartupService`, `PluginUpdateHostedService` als Hosted Services; `IGitHubReleaseClient` als Typed HttpClient; `ISystemSecretStore`, `IPluginPackageValidator`, `IPluginPackageInstaller`, `IPluginUpdateService`, `IPluginSettingsService` scoped. Eine neue Integritätskomponente müsste hier ergänzt werden.
