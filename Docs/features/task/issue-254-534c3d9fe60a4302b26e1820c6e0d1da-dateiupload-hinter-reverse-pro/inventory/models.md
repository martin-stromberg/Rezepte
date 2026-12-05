# Datenmodelle und DTOs: Bestandsaufnahme

Für Issue #254 sind keine persistenten Datenbankmodelle neu betroffen. Relevant sind die vorhandenen Import-Ergebnis-/Sessionmodelle und kleinen DTOs der Upload-/Dialogstrecke.

## `ImportResult`

Datei: `Rezepte.Import.Abstractions/ImportResult.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Success` | `bool` | Gibt an, ob der Import abgeschlossen erfolgreich war. |
| `Error` | `string?` | Optionale Fehlermeldung bei fehlgeschlagenem oder teilweise fehlerhaftem Import. |
| `CreatedRecipeIds` | `List<string>` | IDs der durch den Import erzeugten Rezepte. |
| `ImportedRecipes` | `IReadOnlyList<ImportedRecipe>?` | Optional unbearbeitete/importierte Rezeptdaten vor Persistenz. |

## `ImportedRecipe`

Datei: `Rezepte.Import.Abstractions/ImportedRecipe.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Title` | `string?` | Importierter Rezepttitel vor Persistenz. |
| `Description` | `string?` | Optionale Rezeptbeschreibung. |
| `SourceUri` | `string?` | Optionale Quell-URI des Imports. |
| `Portions` | `int` | Portionszahl. |
| `WorkTimeMinutes` | `int` | Geschätzte Arbeitszeit in Minuten. |
| `Ingredients` | `IReadOnlyList<ImportedIngredient>` | Importierte Zutaten. |
| `Steps` | `IReadOnlyList<ImportedRecipeStep>` | Importierte Zubereitungsschritte. |
| `Images` | `IReadOnlyList<ImportedImage>` | Importierte Bilddaten. |

## `ImportedIngredient`

Datei: `Rezepte.Import.Abstractions/ImportedIngredient.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Quantity` | `string?` | Mengentext, z. B. `200 g`. |
| `Name` | `string?` | Zutatenname. |

## `ImportedRecipeStep`

Datei: `Rezepte.Import.Abstractions/ImportedRecipeStep.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Text` | `string?` | Text eines Zubereitungsschritts. |

## `ImportedImage`

Datei: `Rezepte.Import.Abstractions/ImportedImage.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Data` | `byte[]` | Rohe Bilddaten. |
| `ContentType` | `string?` | Optionaler MIME-Typ. |
| `FileName` | `string?` | Optionaler ursprünglicher Dateiname. |

## `ImportCollectionPreview`

Datei: `Rezepte.Import.Abstractions/ImportCollectionModels.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `string` | Kennung der Sammlung. |
| `Title` | `string?` | Optionaler Sammlungstitel. |
| `SourceUri` | `string?` | Optionale Quell-URI. |
| `Items` | `IReadOnlyList<ImportCollectionItem>` | In der Vorschau enthaltene Sammlungselemente. |

## `ImportCollectionItem`

Datei: `Rezepte.Import.Abstractions/ImportCollectionModels.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `string` | Kennung eines Sammlungselements. |
| `Title` | `string` | Rezepttitel. |
| `Url` | `string` | Quell-URL des Rezepts. |
| `ThumbnailUrl` | `string?` | Optionale Vorschaubild-URL. |
| `Description` | `string?` | Optionale Beschreibung. |

## `ImportCollectionSelection`

Datei: `Rezepte.Import.Abstractions/ImportCollectionModels.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Items` | `IReadOnlyList<ImportCollectionSelectionItem>` | Ausgewählte Elemente für den tatsächlichen Import. |

## `ImportCollectionSelectionItem`

Datei: `Rezepte.Import.Abstractions/ImportCollectionModels.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `ItemId` | `string` | ID des ausgewählten Elements. |
| `Url` | `string` | URL des ausgewählten Elements; dient der Übereinstimmungsprüfung mit der Vorschau. |
| `TargetCookbookId` | `string` | Zielkochbuch für das ausgewählte Rezept. |

## `ImportCollectionItemStatus`

Datei: `Rezepte.Import.Abstractions/ImportCollectionModels.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `ItemId` | `string` | ID des Sammlungselements. |
| `Title` | `string` | Anzeigetitel. |
| `Url` | `string` | Quell-URL. |
| `TargetCookbookId` | `string` | Gewähltes Zielkochbuch. |
| `State` | `ImportCollectionItemState` | Aktueller Importzustand des Elements. |
| `Error` | `string?` | Optionaler elementbezogener Fehler. |
| `RecipeId` | `string?` | ID des erzeugten Rezepts bei Erfolg. |

## `ImportOrchestrator.ImportSession`

Datei: `Rezepte.Web/Services/Import/ImportOrchestrator.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `string` | Positionsparameter der Record-Klasse; Session-ID. |
| `InitiatorUserId` | `string` | Positionsparameter; Benutzer, der die Session gestartet hat. Grundlage der Zugriffsisolation. |
| `Status` | `string` | Menschenlesbarer Status, initial `"Queued"`. |
| `State` | `string` | Technischer Zustand, initial `"Queued"`; im Verlauf u. a. `"Checking"`, `"Importing"`, `"SelectionRequired"`, `"Completed"`, `"Failed"`. |
| `ReadOnly` | `bool` | Markiert, dass die Sammlungsvorschau nicht mehr verändert werden soll. |
| `WaitingForConfirmation` | `bool` | Zeigt eine ausstehende Benutzerbestätigung an. |
| `ConfirmationPrompt` | `string?` | Text der ausstehenden Bestätigung. |
| `ConfirmationTcs` | `TaskCompletionSource<bool>?` | Interne Koordination der Bestätigung. |
| `SelectionTcs` | `TaskCompletionSource<ImportCollectionSelection>?` | Interne Koordination der Sammlungsauswahl. |
| `CollectionPreview` | `ImportCollectionPreview?` | Vorschau einer erkannten Rezeptsammlung. |
| `CollectionItems` | `List<ImportCollectionItemStatus>` | Elementzustände der Sammlung. |
| `Result` | `ImportResult?` | Terminalergebnis; beim Setzen wird intern `CompletionSource` ausgelöst. |
| `SyncRoot` | `object` (internal) | Sperrobjekt für Auswahl-/Abbruchzustände. |
| `CompletionSource` | `TaskCompletionSource<ImportResult>` (internal) | Interne Signalisierung des Endergebnisses. |
| `InteractionRequiredSource` | `TaskCompletionSource` (internal) | Interne Signalisierung von Interaktionsbedarf. |

## `ImportOrchestrator.SelectionSubmitResult`

Datei: `Rezepte.Web/Services/Import/ImportOrchestrator.cs`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Success` | `bool` | Auswahl wurde fachlich angenommen. |
| `IsNotFound` | `bool` | Session existiert nicht oder gehört nicht dem Benutzer. |
| `Error` | `string?` | Validierungs-/Verarbeitungsfehler. |

Statische Factory-Methoden: `Accepted()`, `Invalid(string)`, `NotFound(string)`.

## `CookbooksController`-Request-DTOs

Datei: `Rezepte.Web/Controllers/CookbooksController.cs`

### `ImportUrlRequest`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Url` | `string` | Remote-Quelle für URL-Importe. |

### `ConfirmRequest`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Accepted` | `bool` | Benutzerentscheidung für eine interaktive Importbestätigung. |

### `ImportCollectionSelectionRequest`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Items` | `List<ImportCollectionSelectionItemRequest>` | Vom Client übermittelte Sammlungsauswahl. |

### `ImportCollectionSelectionItemRequest`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `ItemId` | `string` | Ausgewähltes Sammlungselement. |
| `Url` | `string` | Zugehörige URL. |
| `TargetCookbookId` | `string` | Gewähltes Zielkochbuch. |

## `CreateRecipeDialog.DialogResult`

Datei: `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor`

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Success` | `bool` | Dialog wurde erfolgreich abgeschlossen. |
| `Error` | `string?` | Optionaler Fehler für die aufrufende Komponente. |
| `CreatedIds` | `List<string>?` | Optional erzeugte Rezept-IDs; im Datei-Importpfad aktuell nicht befüllt. |

## Upload-bezogene Nicht-Modelle

- Der Multipart-Upload selbst besitzt kein eigenes Request-DTO. Die Endpunkte binden direkt `[FromForm(Name = "file")] IFormFile? file` (`CookbooksController.cs:512`, `:552`).
- Die erfolgreiche Startantwort ist ein anonymes Objekt `new { sessionId }` (`CookbooksController.cs:631`), kein benanntes DTO.
- Die Fehlerantwort bei fehlender/leerer Datei ist ebenfalls anonym: `new { message = "No file uploaded." }` (`CookbooksController.cs:516`, `:556`).
