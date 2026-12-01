# Statuskonstanten — Plugin-Bereich

Es gibt keine echten `enum`-Typen im Plugin-Bereich; Status werden als `string`-Konstanten in statischen Klassen geführt und so auch in der Datenbank persistiert. Ein eigener Status für Integritätsablehnung existiert nicht.

## `PluginStatus`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginStatus.cs`

Wird in `ImportPluginDescriptor.Status`, `PluginSetting.Status` und der Admin-UI (`PluginSettings.razor`, `StatusClass` Z. 573–580) verwendet. `CreateActiveHandlersAsync` instanziiert nur Handler für `Loaded`-Plugins (`PluginManager.cs` Z. 169).

| Wert | Bedeutung |
|------|-----------|
| `Loaded` | Plugin erfolgreich entdeckt und ladbar |
| `Missing` | Bekanntes Plugin bei der Erkennung nicht mehr gefunden |
| `Incompatible` | Assembly ohne `IImportPlugin` bzw. ungültiger Handler-Typ |
| `LoadFailed` | Assembly lud nicht (z. B. keine managed Assembly, Lade-Exception) |
| `RuntimeFailed` | Fehler bei der Handler-Instanziierung zur Laufzeit |

## `PluginSourceReleaseStatus`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginSourceReleaseStatus.cs`

Status der Releasehistorie (`PluginSourceRelease.Status`, `ReloadStatus`); zugleich Übergabeformat in `PluginPackageInstallException.Status`.

| Wert | Bedeutung |
|------|-----------|
| `Pending` | Release erkannt, Verarbeitung steht aus |
| `Downloading` | Asset-Download läuft |
| `DownloadFailed` | Download fehlgeschlagen |
| `RateLimited` | GitHub-Rate-Limit erreicht |
| `Validating` | Paketprüfung läuft |
| `ValidationFailed` | Paketprüfung fehlgeschlagen |
| `Installing` | Installation läuft |
| `InstallFailed` | Installation fehlgeschlagen |
| `Reloading` | Plugin-Reload läuft |
| `ReloadFailed` | Reload nach Austausch fehlgeschlagen |
| `Installed` | Release installiert und geladen |
| `Skipped` | Übersprungen |

## `PluginUpdateCheckOutcome`
Datei: `Rezepte.Web/Services/Import/Plugins/PluginUpdateCheckOutcome.cs`

Outcome-Werte von `PluginUpdateCheckResult` (UI-Feedback der manuellen Update-Prüfung).

| Wert | Bedeutung |
|------|-----------|
| `NoUpdate` | Kein Update gefunden bzw. bereits installiert |
| `Installed` | Update wurde installiert |
| `Failed` | Prüfung/Installation fehlgeschlagen |
