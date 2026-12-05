# Interfaces: Bestandsaufnahme

## `IImportPlugin`

Datei: `Rezepte.Import.Abstractions/IImportPlugin.cs`

| Mitglied | Typ/Rückgabewert | Zweck |
|----------|------------------|-------|
| `Id` | `string` | Eindeutige Plugin-ID. |
| `DisplayName` | `string` | Anzeigename. |
| `Description` | `string?` | Optionale Beschreibung. |
| `Version` | `string` | Pluginversion. |
| `HandlerType` | `Type` | Typ des zugehörigen Import-Handlers. |
| `DefaultPriority` | `int` | Standardpriorität bei mehreren passenden Plugins; höhere Werte werden zuerst ausgewertet. Default-Implementierung: `0`. |
| `CheckUsabilityAsync(IServiceProvider, CancellationToken)` | `Task<PluginUsabilityResult>` | Prüft Nutzbarkeit im aktuellen Environment; Default liefert `PluginUsabilityResult.Usable`. |

## `IImportHandler`

Datei: `Rezepte.Import.Abstractions/IImportHandler.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `UserId` (Setter-Eigenschaft) | `string` | — | Setzt die besitzende Benutzer-ID des Imports. |
| `CanHandleAsync` | `Stream stream`, `string fileName`, `CancellationToken ct = default` | `Task<bool>` | Prüft, ob der Handler den übergebenen Stream verarbeiten kann. Der Aufrufer muss den Stream danach zurücksetzen. |
| `HandleAsync` | `Stream stream`, `string fileName`, `string? uri`, `string targetCookbookId`, `string userId`, `CancellationToken ct = default` | `Task<ImportResult>` | Verarbeitet den Stream und liefert das Importergebnis. |

## `IInteractiveImportHandler`

Datei: `Rezepte.Import.Abstractions/IInteractiveImportHandler.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `HandleInteractiveAsync` | `Stream stream`, `string fileName`, `string? uri`, `string targetCookbookId`, `string userId`, `IImportInteraction interaction`, `CancellationToken ct = default` | `Task<ImportResult>` | Verarbeitet einen Import mit Benutzerinteraktion über die übergebene Interaction-Schnittstelle. Erbt zusätzlich `IImportHandler`. |

## `ICollectionImportHandler`

Datei: `Rezepte.Import.Abstractions/ICollectionImportHandler.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `TryReadCollectionPreviewAsync` | `Stream stream`, `string fileName`, `string? uri`, `CancellationToken ct = default` | `Task<ImportCollectionPreview?>` | Liest eine Sammlungsvorschau ohne Import; `null` bedeutet keine erkennbare Sammlung. Erbt zusätzlich `IImportHandler`. |
| `ImportCollectionItemAsync` | `ImportCollectionItem item`, `string userId`, `CancellationToken ct = default` | `Task<ImportResult>` | Importiert ein einzelnes Element einer zuvor gelesenen Sammlung. |

## `IImportInteraction`

Datei: `Rezepte.Import.Abstractions/IImportInteraction.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `AskForConfirmationAsync` | `string prompt`, `CancellationToken ct = default` | `Task<bool>` | Fragt eine Benutzerbestätigung ab. |
| `ReportStatusAsync` | `string status`, `CancellationToken ct = default` | `Task` | Meldet einen Status an die UI/Session. |

## `IImportedRecipePersister`

Datei: `Rezepte.Web/Services/Import/IImportedRecipePersister.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `PersistAsync` | `ImportResult result`, `string? targetCookbookId`, `string userId`, `CancellationToken ct = default` | `Task<ImportResult>` | Persistiert ein von einem Handler geliefertes Gesamtergebnis. |
| `PersistRecipeAsync` | `ImportedRecipe imported`, `string? targetCookbookId`, `string userId`, `CancellationToken ct = default` | `Task<(bool Success, string? Error, string? RecipeId)>` | Persistiert ein einzelnes importiertes Rezept, insbesondere bei Sammlungsimporten. |

## `IPluginManager`

Datei: `Rezepte.Web/Services/Import/Plugins/IPluginManager.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `InitializeAsync` | `CancellationToken ct = default` | `Task` | Initialisiert/entdeckt Plugins. |
| `DiscoverFromDirectory` | `string pluginRoot`, `bool unloadAfterDiscovery = false` | `IReadOnlyList<ImportPluginDescriptor>` | Entdeckt Plugins in einem Verzeichnis; Default-Implementierung liefert leer. |
| `GetActiveHandlersAsync` | `IServiceProvider serviceProvider`, `CancellationToken ct = default` | `Task<IReadOnlyList<PluginImportHandler>>` | Liefert aktive Import-Handler. |
| `AcquireActiveHandlersAsync` | `IServiceProvider serviceProvider`, `CancellationToken ct = default` | `Task<PluginHandlerLease>` | Liefert eine leasing-fähige Handlerliste; Default erzeugt Lease ohne externe Ressource. |
| `ReloadAsync` | `CancellationToken ct = default` | `Task` | Lädt Plugins neu; Default delegiert an `InitializeAsync`. |
| `CoordinateReloadAsync` | `Func<CancellationToken, Task> replacePlugins`, `CancellationToken ct = default` | `Task` | Führt Austausch und anschließendes Reload koordiniert aus. |
| `GetPluginsUsabilityAsync` | `IServiceProvider serviceProvider`, `CancellationToken ct = default` | `Task<IReadOnlyDictionary<string, PluginUsabilityResult>>` | Ermittelt Nutzbarkeitsinformationen; Default liefert leeres Dictionary. |

## `ITokenService`

Datei: `Rezepte.Web/Services/TokenService.cs`

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `CreateToken` | `string userId`, `string username`, `bool isAdmin = false` | `string` | Erstellt ein JWT, speichert es im MemoryCache und liefert es zurück. Wird vom `CircuitAuthHandler` für Self-Calls und von browserseitigen Upload-Hilfen verwendet. Seit Commit `5ef2712` steuert `IJwtSigningKeyProvider.TokenLifetime` (Konfiguration `Jwt:LifetimeMinutes`, Default 480 Minuten) sowohl den `exp`-Claim als auch die Cache-TTL; zuvor waren beide hartkodiert auf 8 Stunden, was dem Default entspricht. |
| `GetToken` | `string userId` | `string?` | Liest ein zwischengespeichertes JWT. |

## Interface-/Implementierungsquerverweise

- `ImportOrchestrator` verwendet `IPluginManager.AcquireActiveHandlersAsync`, `IImportHandler`, `IInteractiveImportHandler`, `ICollectionImportHandler`, `IImportInteraction` und `IImportedRecipePersister`.
- `CookbooksController` implementiert kein eigenes Interface; die API wird direkt über Attribute exponiert.
- `CircuitAuthHandler` verwendet `ITokenService`; `SessionTokenController` verwendet denselben Vertrag für browserseitige Uploads.
- `CreateRecipeDialog` hängt nicht von diesen Import-Interfaces ab, sondern nur vom HTTP-Endpunkt des Controllers.
