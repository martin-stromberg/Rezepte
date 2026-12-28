# Verifikation der Vorab-Analyse (issue.md)

Stand: 2026-12-28. Jede Behauptung wurde gegen Dateisystem (`ls`, `find`, `ls -d`) und `git ls-files` geprüft.

## 1. Vier parallele DTO-Ordner in `Rezepte.Web`: **bestätigt**

| Ordner | Erwartet | Gefunden (Platte = git) |
|---|---|---|
| `Contracts/` | `AuthDtos`, `UserDtos` | `AuthDtos.cs` (1289 B), `UserDtos.cs` (1125 B) |
| `Dto/` | `UserStatsDto` | `UserStatsDto.cs` (680 B) |
| `Dtos/` | `ScheduledRecipeDto`, `SecurityTxtSettings` | `ScheduledRecipeDto.cs` (520 B), `SecurityTxtSettings.cs` (942 B) |
| `Models/` | `CalendarEventDto` | `CalendarEventDto.cs` (1279 B) |

Befund-Ergänzung: Die Behauptung „je 1–2 Dateien“ stimmt. Ergänzend existiert `Rezepte.Web/Contracts`/`Dtos` mit unterschiedlichen Namespaces. Der Ordner `Dtos/ScheduledRecipeDto.cs` wird nirgends referenziert (siehe [parallelstrukturen.md](parallelstrukturen.md) P1). Zusätzlich gibt es die DTO-ähnlichen Verträge im Projekt `Rezepte.Import.Abstractions/` (14 Dateien), die in der Vorab-Analyse nicht erwähnt sind.

## 2. Demo-Daten-Logik in `Services/`, `DemoData/` nur ZIP: **bestätigt**

- `Rezepte.Web/Services/DemoRecipe.cs` (589 B), `DemoCookbook.cs` (400 B), `DemoDataSeeder.cs` (13124 B), `DemoDataSource.cs` (34475 B) — alle vorhanden, alle getrackt.
- `Rezepte.Web/DemoData/` enthält ausschließlich `demo-images.zip` (4062889 B). Verwendet in `Services/DemoDataSeeder.cs:32` und in `Rezepte.Web.csproj:42`.
- Ergänzung: `Services/IDemoDataSeeder.cs` (634 B) liegt ebenfalls in `Services/`; die Vorab-Analyse nennt es als möglichen Verschiebekandidaten (Issue-Text).

## 3. `Services/Plugins/` und `Services/Settings/` existieren nicht; Plugin-Infrastruktur unter `Services/Import/Plugins/`: **bestätigt**

- `ls -d Rezepte.Web/Services/Plugins Rezepte.Web/Services/Settings` → „No such file or directory“ (Platte).
- `git ls-files Rezepte.Web/Services/Plugins Rezepte.Web/Services/Settings` → keine Ausgabe (git).
- `git ls-files Rezepte.Web/Services/Import/Plugins` → 49 Dateien (u. a. `PluginManager.cs`, `PluginPackageInstaller.cs`, `PluginIntegrityVerifier.cs`, `PluginSettingsService.cs`, `PluginUpdateService.cs`).
- Es gibt zusätzlich `Rezepte.Web/Services/Import/` mit eigenen Dateien (19 direkt).
- Die Behauptung in `issue.md` („fälschlich als leere Ordner gemeldet“) ist konsistent mit diesem Befund.

Ergebnis: Alle drei Punkte der Vorab-Analyse stimmen mit dem aktuellen Repository-Stand überein.
