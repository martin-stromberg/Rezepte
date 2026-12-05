# Enums: Bestandsaufnahme

## `ImportCollectionItemState`

Datei: `Rezepte.Import.Abstractions/ImportCollectionModels.cs`

| Wert | Bedeutung |
|------|-----------|
| `Pending` | Das Sammlungselement wartet auf den Import. |
| `Importing` | Das Sammlungselement wird aktuell importiert. |
| `Succeeded` | Das Sammlungselement wurde erfolgreich importiert. |
| `Failed` | Der Import des Sammlungselements ist fehlgeschlagen. |

## `CreateRecipeDialog.ActionKind`

Datei: `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor`

Privater UI-interner Enum (Zeile 188), kein öffentlicher Vertrag.

| Wert | Bedeutung |
|------|-----------|
| `None` | Keine Aktion aktiv. |
| `CreateEmpty` | Leeres Rezept anlegen. |
| `ImportFile` | Datei-Import aktiv. |
| `ImportUrl` | URL-Import aktiv. |
| `TestRun` | Testlauf aktiv. |
