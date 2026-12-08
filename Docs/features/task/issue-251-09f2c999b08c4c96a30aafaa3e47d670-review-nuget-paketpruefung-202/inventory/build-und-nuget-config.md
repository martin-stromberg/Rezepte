# Build-, SDK- und NuGet-Konfiguration

Reine Faktenerhebung; keine Bewertung oder Planung.

## .NET SDK und TargetFramework

| Artefakt | Ist-Stand | Quelle |
|----------|-----------|--------|
| SDK-Pinning | `11.0.100` | `global.json:1-6` |
| `rollForward` | `latestFeature` | `global.json:4` |
| `allowPrerelease` | `false` | `global.json:5` |
| Fallback-`TargetFramework` | `net11.0` | `Directory.Build.props:3` |
| `Nullable` | `enable` | `Directory.Build.props:4` |
| `ImplicitUsings` | `enable` | `Directory.Build.props:5` |
| `ImportContractVersion` | `0.3.0` | `Directory.Build.props:6` |

Das installierte und im Inventory-Lauf verwendete SDK war `11.0.100` unter Windows `win-x64`; zusätzlich war SDK `10.0.404` installiert. Nachweis: [environment.txt](test-results/environment.txt).

Projektbezogene TargetFramework-Feststellung:

- `net11.0` ist explizit in `Rezepte.Web` (`Rezepte.Web/Rezepte.Web.csproj:4`), `Rezepte.Tests` (`Rezepte.Tests/Rezepte.Tests.csproj:3`), `Rezepte.Tests.Browser` (`Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:3`), `Rezepte.Import.Abstractions` (`Rezepte.Import.Abstractions/Rezepte.Import.Abstractions.csproj:4`), `Rezepte.Import.Plugins.Backup` (`Rezepte.Import.Plugins.Backup/Rezepte.Import.Plugins.Backup.csproj:3`), `Rezepte.Import.Plugins.AIFoto` (`Rezepte.Import.Plugins.AIFoto/Rezepte.Import.Plugins.AIFoto.csproj:3`), `Rezepte.Import.Plugins.AIUrl` (`Rezepte.Import.Plugins.AIUrl/Rezepte.Import.Plugins.AIUrl.csproj:3`), `Rezepte.Tests.PluginFixture` (`Rezepte.Tests.PluginFixture/Rezepte.Tests.PluginFixture.csproj:4`), `Rezepte.Tests.PhotoImportPlugin` (`Rezepte.Tests.PhotoImportPlugin/Rezepte.Tests.PhotoImportPlugin.csproj:4`) und `Rezepte.Updater.TestHost` (`Rezepte.Updater.TestHost/Rezepte.Updater.TestHost.csproj:5`) eingetragen.
- `Rezepte.Import.PluginSdk` enthält kein eigenes `<TargetFramework>` und erbt damit den Fallback `net11.0` aus `Directory.Build.props` (`Rezepte.Import.PluginSdk/Rezepte.Import.PluginSdk.csproj:1-15`, `Directory.Build.props:3`).

## NuGet-Konfiguration und Feeds

`NuGet.config` definiert zwei Paketquellen (`NuGet.config:1-7`):

| Schlüssel | Wert | Quelle |
|-----------|------|--------|
| `local-repo-packages` | `lib/nuget` | `NuGet.config:4` |
| `nuget.org` | `https://api.nuget.org/v3/index.json` | `NuGet.config:5` |

Beim ausgeführten `dotnet list`-Lauf wurden zusätzlich die maschinenweite Quelle `C:\Program Files (x86)\Microsoft SDKs\NuGetPackages\` sowie die beiden Repository-Quellen als verwendete Quellen ausgegeben. Nachweis: [dotnet-list-package-vulnerable-include-transitive.txt](test-results/dotnet-list-package-vulnerable-include-transitive.txt).

Eine Dateisuche im Repository fand weder `Directory.Packages.props` noch `packages.lock.json`; die Versionen stehen damit direkt in den einzelnen Projektdateien.

## Lokaler Feed `lib/nuget` und `msTools.Updater`

Im lokalen Feed liegt genau eine Paketdatei:

| Datei | Größe | SHA-256 |
|-------|------:|---------|
| `lib/nuget/msTools.Updater.0.10.4.nupkg` | 104178 Bytes | `994774c2200f95e9fc6c4a86e558f50f2a7d3bbed214ffaff00ada10ac150595` |

Aus der Nuspec-/ZIP-Struktur der Datei ermittelte Fakten:

- Paket-ID/Version: `msTools.Updater` `0.10.4`.
- Enthaltene Zielplattform-Assets: nur `lib/net10.0/msTools.Updater.dll` und `lib/net10.0/msTools.Updater.xml`.
- Deklarierte Abhängigkeiten, jeweils Version `10.0.7`: `Microsoft.Extensions.Configuration.Binder`, `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Hosting.Abstractions`, `Microsoft.Extensions.Http`, `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.Options`.
- Autor laut Nuspec: `Softwareschmiede`.

Die vorhandene Projektdokumentation bestätigt, dass NuGet das `net10.0`-Asset als nächstniedrigeres kompatibles Asset für `net11.0` auflöst; Bezug besteht in `Rezepte.Web`, `Rezepte.Tests` und `Rezepte.Updater.TestHost` (`Docs/dependencies.md:50-52`). Dieselbe Dokumentation nennt für künftige Inkompatibilitäten die Anforderung eines `net11.0`-Assets beim Paket-Eigentümer (`Docs/dependencies.md:52`).

## Projektbesondere Build-Eigenschaften mit NuGet-/Testbezug

- Beide Testprojekte setzen `<IsTestingPlatformApplication>false</IsTestingPlatformApplication>`, damit `dotnet test` weiterhin über den VSTest-Pfad mit Filter-, TRX- und Coverage-Argumenten läuft (`Rezepte.Tests/Rezepte.Tests.csproj:9-12`, `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:9-12`).
- `Rezepte.Tests` referenziert alle Produkt-/Plugin-Projekte als `ProjectReference` (`Rezepte.Tests/Rezepte.Tests.csproj:41-47`).
- `Rezepte.Tests.Browser` referenziert `Rezepte.Web`, `Rezepte.Import.Plugins.Backup` und `Rezepte.Tests.PhotoImportPlugin` (`Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:29-36`) und bindet vier Hilfsdateien aus `Rezepte.Tests/TestHelpers` per Compile-Link ein (`Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:38-43`).
- Das Browser-Testprojekt enthält das MSBuild-Target `PublishRezepteWebForBrowserTests`, das `Rezepte.Web` vor der Testausführung publisht (`Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:45-47`).
- `Rezepte.Web` baut und kopiert die drei Import-Plugin-Projekte über eigene MSBuild-Targets in `plugins/`; zusätzlich wird pro Plugin-Verzeichnis ein `plugin-manifest.json` erzeugt (`Rezepte.Web/Rezepte.Web.csproj:61-109`).
