# Interfaces — Plugin-Bereich

Contracts unter `Rezepte.Web/Services/Import/Plugins/` sowie der eingefrorene Plugin-Vertrag in `Rezepte.Import.Abstractions` (Scope-Ausschluss: keine Änderung am Vertrag).

## `IPluginManager`
Datei: `Rezepte.Web/Services/Import/Plugins/IPluginManager.cs`

Implementiert von `PluginManager` (Singleton). Enthält Default-Implementierungen; `ReloadAsync` delegiert standardmäßig an `InitializeAsync`, `CoordinateReloadAsync` an Callback + `ReloadAsync`.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `InitializeAsync` | `CancellationToken` | `Task` | Initiale Plugin-Erkennung |
| `DiscoverFromDirectory` | `string pluginRoot`, `bool unloadAfterDiscovery = false` | `IReadOnlyList<ImportPluginDescriptor>` | Discovery in einem beliebigen Verzeichnis (Default: `[]`); vom `PluginPackageValidator` genutzt |
| `GetActiveHandlersAsync` | `IServiceProvider`, `CancellationToken` | `Task<IReadOnlyList<PluginImportHandler>>` | Aktive Handler der aktivierten `Loaded`-Plugins |
| `AcquireActiveHandlersAsync` | `IServiceProvider`, `CancellationToken` | `Task<PluginHandlerLease>` | Wie oben, mit gehaltenem Lifecycle-Lock (Default-Implementierung) |
| `ReloadAsync` | `CancellationToken` | `Task` | Neuinitialisierung (Default: `InitializeAsync`) |
| `CoordinateReloadAsync` | `Func<CancellationToken, Task> replacePlugins`, `CancellationToken` | `Task` | Koordinierter Dateiaustausch + Reload (Default-Implementierung) |
| `GetPluginsUsabilityAsync` | `IServiceProvider`, `CancellationToken` | `Task<IReadOnlyDictionary<string, PluginUsabilityResult>>` | Usability-Ergebnisse je Plugin (Default: leer) |

## `IPluginDirectoryRegistry`
Datei: `Rezepte.Web/Services/Import/Plugins/IPluginDirectoryRegistry.cs`

Implementiert von `PluginDirectoryRegistry` (Singleton). Verwaltet `plugins/.install-state.json`.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `IsManagedRoot` | `string pluginRoot` | `bool` | Erkennung des verwalteten Roots |
| `LoadState` | — | `PluginInstallState` | Zustand laden (fail-open bei fehlender/korrupter Datei) |
| `SaveState` | `PluginInstallState` | `void` | Atomares Persistieren |
| `CreateVersionedDirectoryName` | `string baseName`, `string releaseTag` | `string` | `<base>@<tag>`-Namensbildung |
| `TryParseVersionedDirectoryName` | `string directoryName`, `out string baseName`, `out string releaseTag` | `bool` | Namensparsing |
| `GetExcludedDirectoryNames` | `string pluginRoot`, `PluginInstallState` | `IReadOnlySet<string>` | Von der Discovery auszuschließende Verzeichnisse |
| `SelectEffectiveDirectory` | `string baseName`, `IReadOnlyList<string> directoryNames`, `PluginInstallState` | `string?` | Wirksames Versionsverzeichnis |
| `MarkPendingDeletion` | `PluginInstallState`, `string directoryName` | `void` | Löschmarkierung setzen |
| `CleanupMarkedDirectories` | `PluginInstallState` | `void` | Markierte Verzeichnisse best-effort löschen |

## `IPluginPackageValidator`
Datei: `Rezepte.Web/Services/Import/Plugins/IPluginPackageValidator.cs`

Implementiert von `PluginPackageValidator` (scoped).

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `ValidateAsync` | `string zipPath`, `CancellationToken` | `Task<PluginPackageValidationResult>` | ZIP-Paketstruktur und Ladbarkeit prüfen (kein Integritätsabgleich) |

## `IPluginPackageInstaller`
Datei: `Rezepte.Web/Services/Import/Plugins/IPluginPackageInstaller.cs`

Implementiert von `PluginPackageInstaller` (scoped). `InstallWithReloadTrackingAsync` hat eine Default-Implementierung.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `InstallAsync` | `IReadOnlyList<string> pluginDirectories`, `PluginPackageInstallOptions`, `CancellationToken` | `Task` | Paketverzeichnisse versioniert installieren |
| `InstallWithReloadTrackingAsync` | wie oben + `Func<CancellationToken, Task> beforeReload` | `Task` | Installation mit Reload-Callback (Default-Implementierung) |

## `IPluginUpdateService`
Datei: `Rezepte.Web/Services/Import/Plugins/IPluginUpdateService.cs`

Implementiert von `PluginUpdateService` (scoped).

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CheckForUpdatesAsync` | `CancellationToken` | `Task` | Alle vertrauenswürdigen Quellen prüfen |
| `CheckSourceForUpdatesAsync` | `string sourceId`, `CancellationToken` | `Task<PluginUpdateCheckResult>` | Einzelquelle prüfen/installieren |

## `IGitHubReleaseClient`
Datei: `Rezepte.Web/Services/Import/Plugins/IGitHubReleaseClient.cs`

Implementiert von `GitHubReleaseClient` (Typed HttpClient).

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetLatestReleaseAsync` | `GitHubRepository`, `string? personalAccessToken`, `CancellationToken` | `Task<GitHubReleaseInfo?>` | Neustes Release abrufen |
| `DownloadAssetAsync` | `GitHubReleaseAsset`, `string targetPath`, `string? personalAccessToken`, `CancellationToken` | `Task` | Asset herunterladen |

## `IPluginWorkspaceProvider`
Datei: `Rezepte.Web/Services/Import/Plugins/IPluginWorkspaceProvider.cs`

Implementiert von `PluginWorkspaceProvider` (Singleton); Test-Doubles: `StubWorkspaceProvider`, `ThrowingWorkspaceProvider`.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CreateWorkDirectory` | `string purpose` | `string` | Temporäres Arbeitsverzeichnis bereitstellen |

## `IPluginSettingsService`
Datei: `Rezepte.Web/Services/Import/Plugins/IPluginSettingsService.cs`

Implementiert von `PluginSettingsService` (scoped) für die Admin-UI.

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `GetPluginsAsync` | `CancellationToken` | `Task<IReadOnlyList<PluginSettingsItem>>` | Pluginliste inkl. Status für die Verwaltung |
| `GetSourcesAsync` | `CancellationToken` | `Task<IReadOnlyList<PluginSourceSettingsItem>>` | Quellenliste |
| `SaveSourceAsync` | `PluginSourceSaveRequest`, `CancellationToken` | `Task` | Quelle anlegen/ändern |
| `SetSourceEnabledAsync` | `string sourceId`, `bool enabled`, `CancellationToken` | `Task` | Quelle (de)aktivieren |
| `DeleteSourceAsync` | `string sourceId`, `CancellationToken` | `Task` | Quelle löschen |
| `CheckSourceForUpdatesAsync` | `string sourceId`, `CancellationToken` | `Task<PluginUpdateCheckResult>` | Manuelle Update-Prüfung |
| `SetEnabledAsync` | `string pluginId`, `bool enabled`, `CancellationToken` | `Task` | Plugin (de)aktivieren |
| `MoveAsync` | `string pluginId`, `int direction`, `CancellationToken` | `Task` | Reihenfolge ändern |
| `RemovePluginAsync` | `string pluginId`, `CancellationToken` | `Task` | `Missing`-Eintrag aus der Verwaltung entfernen |

## `ISystemSecretStore`
Datei: `Rezepte.Web/Services/Import/Plugins/ISystemSecretStore.cs`

Implementiert von `DataProtectionSystemSecretStore` (scoped). Speichert/liest PATs für private Pluginquellen (`StoreAsync`, `GetAsync`, `DeleteAsync`); kein Bezug zur Artefakt-Integrität.

## `IImportPlugin` (eingefrorener Vertrag)
Datei: `Rezepte.Import.Abstractions/IImportPlugin.cs`

Siehe [models.md](models.md). Die Discovery instanziiert diesen Typ; `IImportHandler` derselben Assembly ist der Ausführungsvertrag. Laut Scope-Ausschluss bleibt der Vertrag unverändert — Integritätsinformationen müssten hostseitig (Deskriptor/Settings/State) transportiert werden.
