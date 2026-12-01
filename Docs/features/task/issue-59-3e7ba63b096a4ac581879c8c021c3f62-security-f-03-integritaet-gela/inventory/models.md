# Datenmodell — Plugin-Integrität

Datenklassen im Bereich des Import-Plugin-Frameworks, die für die Integritätsanforderung relevant sind (Lade-, Installations- und Verwaltungspfad). Keine der bestehenden Klassen enthält Integritäts-, Hash- oder Provenance-Felder.

## `ImportPluginDescriptor`
Datei: `Rezepte.Web/Services/Import/Plugins/ImportPluginDescriptor.cs`

Record mit Position-Parametern; wird von `PluginManager.DiscoverFromAssembly` erzeugt und von `SynchronizeSettingsAsync` in `PluginSetting`-Entities überführt.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `string` | Plugin-ID aus `IImportPlugin.Id`; bei Fehldeskriptoren `<status>:<dateiname>` (siehe `PluginManager.FailedDescriptor`, `PluginManager.cs` Z. 399–414) |
| `DisplayName` | `string` | Anzeigename |
| `Description` | `string?` | Beschreibung |
| `Version` | `string` | Plugin-Version; `"unknown"` bei Fehldeskriptoren |
| `AssemblyName` | `string` | Name der geladenen Assembly bzw. Dateiname |
| `TypeName` | `string` | FullName des Handler-Typs |
| `HandlerType` | `Type?` | Handler-Typ; `null` bei collectible Discovery und Fehlern |
| `DefaultPriority` | `int` | Standardpriorität für die Startreihenfolge |
| `Status` | `string` | Wert aus `PluginStatus`-Konstanten |
| `Error` | `string?` | Fehlertext bei Fehlerstatus |
| `PluginType` | `Type?` | Implementierender `IImportPlugin`-Typ |

## `PluginSetting` (Entity)
Datei: `Rezepte.Web/Entities/PluginSetting.cs`

Persistenter Verwaltungseintrag pro Plugin; `DbSet<PluginSetting> PluginSettings` in `Rezepte.Web/Data/RezepteDbContext.cs` Z. 74.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `PluginId` | `string` | Primärschlüssel (entspricht `ImportPluginDescriptor.Id`) |
| `DisplayName` | `string` | Anzeigename |
| `Description` | `string?` | Beschreibung |
| `AssemblyName` | `string` | Assemblyname |
| `TypeName` | `string` | Handler-Typname |
| `Enabled` | `bool` | Admin-Schalter; Default `true`; wird bei Neuanlage auf `plugin.Status == PluginStatus.Loaded` gesetzt |
| `OrderIndex` | `int` | Reihenfolge in der Pluginverwaltung |
| `Status` | `string` | Letzter Discovery-Status (`PluginStatus`-Werte), Default `"Loaded"` |
| `Error` | `string?` | Fehlertext |
| `DiscoveredAt` | `DateTime` | Zeitpunkt der ersten Erkennung |
| `LastSeenAt` | `DateTime` | Zeitpunkt der letzten Erkennung |

## `PluginSourceRelease` (Entity)
Datei: `Rezepte.Web/Entities/PluginSourceRelease.cs`

Releasehistorie je Pluginquelle; `DbSet<PluginSourceRelease> PluginSourceReleases` in `RezepteDbContext.cs` Z. 84. Enthält keine Hash-/Digest-Felder.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `string` | GUID (`Guid.NewGuid().ToString("N")`) |
| `PluginSourceId` | `string` | Fremdschlüssel auf `PluginSource` |
| `PluginSource` | `PluginSource?` | Navigation |
| `ReleaseTag` | `string` | GitHub-Release-Tag |
| `GitHubReleaseId` | `long` | GitHub-Release-ID |
| `AssetId` | `long` | GitHub-Asset-ID |
| `AssetName` | `string` | Asset-Dateiname |
| `Status` | `string` | `PluginSourceReleaseStatus`-Wert, Default `"Pending"` |
| `Error` | `string?` | Fehlertext |
| `CreatedAt` | `DateTime` | Anlagezeitpunkt |
| `DownloadedAt` | `DateTime?` | Download-Zeitpunkt |
| `ValidatedAt` | `DateTime?` | Zeitpunkt erfolgreicher Paketprüfung |
| `InstalledAt` | `DateTime?` | Installationszeitpunkt |
| `ReloadStatus` | `string?` | Reload-Ergebnis |
| `ReloadedAt` | `DateTime?` | Reload-Zeitpunkt |
| `ReloadError` | `string?` | Reload-Fehlertext |

## `PluginSource` (Entity)
Datei: `Rezepte.Web/Entities/PluginSource.cs`

GitHub-Pluginquelle; `DbSet<PluginSource> PluginSources` in `RezepteDbContext.cs` Z. 79. `Enabled` + `TrustConfirmed` bilden das bestehende Quellen-Trust-Gate (Scope-Ausschluss der Anforderung).

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `string` | GUID |
| `RepositoryUrl` | `string` | Repository-URL |
| `Owner` | `string` | GitHub-Owner |
| `Repository` | `string` | Repository-Name |
| `IsPrivate` | `bool` | Privates Repository (PAT nötig) |
| `Enabled` | `bool` | Quelle aktiviert, Default `true` |
| `TrustConfirmed` | `bool` | Admin-Vertrauensbestätigung |
| `SecretName` | `string?` | Name des PAT-Eintrags im `ISystemSecretStore` |
| `LastSuccessfulReleaseTag` | `string?` | Letztes erfolgreich installiertes Release |
| `LastError` | `string?` | Letzter Fehlertext |
| `LastErrorAt` | `DateTime?` | Zeitpunkt des letzten Fehlers |
| `LastCheckedAt` | `DateTime?` | Zeitpunkt der letzten Prüfung |

## `PluginInstallState` / `PluginInstallEntry`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginInstallState.cs`

Persistenter Installationszustand in `plugins/.install-state.json` im verwalteten Root (`{ContentRootPath}/plugins`); wird von `PluginDirectoryRegistry.LoadState`/`SaveState` gelesen/geschrieben. Keine Integritätsfelder.

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `PluginInstallState.Version` | `int` | Schemaversion, Default `1` |
| `PluginInstallState.Installs` | `List<PluginInstallEntry>` | Verwaltete Installationen, ein Eintrag je Plugin-Basisname |
| `PluginInstallState.PendingDeletes` | `List<string>` | Zum Löschen markierte Verzeichnisnamen |
| `PluginInstallEntry.BaseName` | `string` | Plugin-Basisname (Verzeichnisname ohne Versionssuffix) |
| `PluginInstallEntry.DirectoryName` | `string` | Wirksames versioniertes Verzeichnis `<BaseName>@<ReleaseTag>` |
| `PluginInstallEntry.ReleaseTag` | `string` | Release-Tag der installierten Version |
| `PluginInstallEntry.SourceKey` | `string?` | `PluginSource.Id` der Installation oder `null` |

## `GitHubReleaseAsset` / `GitHubReleaseInfo`
Datei: `Rezepte.Web/Services/Import/Plugins/GitHubReleaseModels.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `GitHubReleaseAsset.Id` | `long` | GitHub-Asset-ID |
| `GitHubReleaseAsset.Name` | `string` | Asset-Dateiname |
| `GitHubReleaseAsset.DownloadUrl` | `string` | API-Download-URL (`url`-Feld des Assets) |
| `GitHubReleaseInfo.Id` | `long` | GitHub-Release-ID |
| `GitHubReleaseInfo.TagName` | `string` | Release-Tag |
| `GitHubReleaseInfo.Assets` | `IReadOnlyList<GitHubReleaseAsset>` | Assetliste |

`GitHubReleaseInfo.FindZipAsset()` wählt das ZIP-Asset aus (bevorzugt `release.zip`). Hinweis: Das von der GitHub-API gelieferte `digest`-Feld (SHA-256) wird in `GitHubReleaseClient.GetLatestReleaseAsync` (`GitHubReleaseClient.cs` Z. 42–54) nicht ausgewertet — das Modell hat kein entsprechendes Feld.

## `PluginPackageValidationResult`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginPackageValidationResult.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Success` | `bool` | Prüfergebnis |
| `Error` | `string?` | Fehlertext |
| `ExtractedRoot` | `string` | Extraktionsarbeitsverzeichnis |
| `PluginDirectories` | `IReadOnlyList<string>` | Erkannte Plugin-Verzeichnisse im Paket |
| `DiscoveredPlugins` | `IReadOnlyList<ImportPluginDescriptor>` | Deskriptoren der Paketinhalte |

Statische Fabrik `Failed(string error, string extractedRoot)` für Fehlerergebnisse.

## `PluginPackageInstallOptions`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginPackageInstallOptions.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `ReleaseTag` | `string` | Release-Tag für versionierte Zielverzeichnisnamen |
| `SourceKey` | `string?` | `PluginSource.Id` der Installation oder `null` |

## `PluginSettingsItem`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginSettingsItem.cs`

Anzeigemodell der Pluginverwaltung (Admin-UI); Felder `PluginId`, `DisplayName`, `Description`, `AssemblyName`, `TypeName`, `Enabled`, `OrderIndex`, `Status`, `Error`, `DiscoveredAt`, `LastSeenAt`, `Usability` (`PluginUsabilityResult?`).

## `PluginUpdateCheckResult` / `PluginUpdateCheckOutcome`
Dateien: `Rezepte.Web/Services/Import/Plugins/PluginUpdateCheckResult.cs`, `PluginUpdateCheckOutcome.cs`

Ergebnis eines Update-Prüflaufs: `Outcome` (`PluginUpdateCheckOutcome.NoUpdate`/`Installed`/`Failed`), `ReleaseTag`, `Error`, `AlreadyInstalled`, abgeleitete Eigenschaft `IsSuccess`. Fabrikmethoden `NoUpdate`, `Installed`, `Failed`.

## `GitHubRepository`
Datei: `Rezepte.Web/Services/Import/Plugins/GitHubRepository.cs`

Record `(Owner, Repository, CanonicalUrl)` mit `Parse`/`TryParse` für `https://github.com/<owner>/<repo>`-URLs.

## `PluginHandlerLease` / `PluginImportHandler`
Dateien: `PluginHandlerLease.cs`, `PluginImportHandler.cs`

`PluginHandlerLease(IReadOnlyList<PluginImportHandler>, IAsyncDisposable?)` hält den Lifecycle-Lock für aktive Handler. `PluginImportHandler(ImportPluginDescriptor Plugin, IImportHandler Handler)` koppelt Deskriptor und Handlerinstanz.

## `PluginUpdateOptions`
Datei: `Rezepte.Web/Configuration/PluginUpdateOptions.cs`

Options-Klasse der Konfigurationssektion `PluginUpdates` (`appsettings.json` Z. 20–24; Bindung in `ServiceCollectionExtensions.cs` Z. 44).

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `GitHubApiBaseUrl` | `string` | GitHub-API-Basis-URL |
| `TimeoutSeconds` | `int` | HTTP-Timeout für den Release-Client |
| `UserAgent` | `string` | User-Agent der GitHub-Requests |
| `WorkDirectory` | `string?` | Optionaler Basisordner für Update-Arbeitsverzeichnisse |

## `IImportPlugin` (Vertragsdatenmodell)
Datei: `Rezepte.Import.Abstractions/IImportPlugin.cs`

Eingefrorener Plugin-Vertrag (Scope-Ausschluss: keine Änderung). Properties: `Id`, `DisplayName`, `Description`, `Version`, `HandlerType`, `DefaultPriority` (Default-Interface-Member, `=> 0`); Methoden: `CheckUsabilityAsync` (Default-Implementierung).
