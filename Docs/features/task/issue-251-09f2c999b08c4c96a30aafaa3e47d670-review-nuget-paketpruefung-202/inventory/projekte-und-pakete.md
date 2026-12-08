# Projekte und direkte NuGet-Referenzen

Reine Faktenerhebung zum Stand des Branches; keine Bewertung der Aktualität oder des Risikos.

## Projekte der `Rezepte.sln`

Die Solution enthält 11 Projekte (`Rezepte.sln:6-32`):

| Projekt | Projektdatei | Solution-Zeile | Direkte `PackageReference`-Einträge |
|---------|--------------|----------------|-----------------------------------:|
| `Rezepte.Web` | `Rezepte.Web/Rezepte.Web.csproj` | `Rezepte.sln:6` | 9 |
| `Rezepte.Tests` | `Rezepte.Tests/Rezepte.Tests.csproj` | `Rezepte.sln:8` | 12 |
| `Rezepte.Import.Abstractions` | `Rezepte.Import.Abstractions/Rezepte.Import.Abstractions.csproj` | `Rezepte.sln:10` | 0 |
| `Rezepte.Tests.PluginFixture` | `Rezepte.Tests.PluginFixture/Rezepte.Tests.PluginFixture.csproj` | `Rezepte.sln:12` | 0 |
| `Rezepte.Import.Plugins.Backup` | `Rezepte.Import.Plugins.Backup/Rezepte.Import.Plugins.Backup.csproj` | `Rezepte.sln:14` | 0 |
| `Rezepte.Import.Plugins.AIFoto` | `Rezepte.Import.Plugins.AIFoto/Rezepte.Import.Plugins.AIFoto.csproj` | `Rezepte.sln:16` | 5 |
| `Rezepte.Import.Plugins.AIUrl` | `Rezepte.Import.Plugins.AIUrl/Rezepte.Import.Plugins.AIUrl.csproj` | `Rezepte.sln:21` | 2 |
| `Rezepte.Import.PluginSdk` | `Rezepte.Import.PluginSdk/Rezepte.Import.PluginSdk.csproj` | `Rezepte.sln:26` | 0 |
| `Rezepte.Tests.Browser` | `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj` | `Rezepte.sln:28` | 6 |
| `Rezepte.Updater.TestHost` | `Rezepte.Updater.TestHost/Rezepte.Updater.TestHost.csproj` | `Rezepte.sln:30` | 2 |
| `Rezepte.Tests.PhotoImportPlugin` | `Rezepte.Tests.PhotoImportPlugin/Rezepte.Tests.PhotoImportPlugin.csproj` | `Rezepte.sln:32` | 0 |

**Summe:** 36 direkte `PackageReference`-Einträge, 27 unterschiedliche Paket-IDs. Maschinell extrahierter Rohnachweis: [package-reference-inventory.txt](test-results/package-reference-inventory.txt).

## Direkte Paketreferenzen je Projekt

### `Rezepte.Web`

| Paket | Installierte Version | Quelle |
|-------|----------------------|--------|
| `Google.Cloud.Vision.V1` | `3.8.0` | `Rezepte.Web/Rezepte.Web.csproj:13` |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `11.0.0` | `Rezepte.Web/Rezepte.Web.csproj:14` |
| `Microsoft.EntityFrameworkCore.Design` | `11.0.0` | `Rezepte.Web/Rezepte.Web.csproj:15-18` |
| `Microsoft.EntityFrameworkCore.Sqlite` | `11.0.0` | `Rezepte.Web/Rezepte.Web.csproj:19` |
| `QuestPDF` | `2026.9.2` | `Rezepte.Web/Rezepte.Web.csproj:20` |
| `Serilog.AspNetCore` | `11.0.0` | `Rezepte.Web/Rezepte.Web.csproj:21` |
| `Serilog.Sinks.Console` | `6.1.1` | `Rezepte.Web/Rezepte.Web.csproj:22` |
| `Serilog.Sinks.File` | `7.0.0` | `Rezepte.Web/Rezepte.Web.csproj:23` |
| `msTools.Updater` | `0.10.4` | `Rezepte.Web/Rezepte.Web.csproj:24` |

### `Rezepte.Tests`

| Paket | Installierte Version | Quelle |
|-------|----------------------|--------|
| `Microsoft.NET.Test.Sdk` | `18.12.0` | `Rezepte.Tests/Rezepte.Tests.csproj:15` |
| `xunit.v3` | `4.0.3` | `Rezepte.Tests/Rezepte.Tests.csproj:16` |
| `xunit.runner.visualstudio` | `4.0.1` | `Rezepte.Tests/Rezepte.Tests.csproj:17-20` |
| `FluentAssertions` | `8.11.0` | `Rezepte.Tests/Rezepte.Tests.csproj:21` |
| `Microsoft.AspNetCore.Mvc.Testing` | `11.0.0` | `Rezepte.Tests/Rezepte.Tests.csproj:22` |
| `Microsoft.EntityFrameworkCore.InMemory` | `11.0.0` | `Rezepte.Tests/Rezepte.Tests.csproj:23` |
| `Microsoft.Extensions.Caching.Memory` | `11.0.0` | `Rezepte.Tests/Rezepte.Tests.csproj:24` |
| `Moq` | `4.21.0` | `Rezepte.Tests/Rezepte.Tests.csproj:25` |
| `msTools.Updater` | `0.10.4` | `Rezepte.Tests/Rezepte.Tests.csproj:26` |
| `bunit` | `2.15.2` | `Rezepte.Tests/Rezepte.Tests.csproj:27` |
| `AngleSharp` | `1.10.5` | `Rezepte.Tests/Rezepte.Tests.csproj:28` |
| `coverlet.collector` | `10.1.1` | `Rezepte.Tests/Rezepte.Tests.csproj:29-32` |

### `Rezepte.Tests.Browser`

| Paket | Installierte Version | Quelle |
|-------|----------------------|--------|
| `Microsoft.NET.Test.Sdk` | `18.12.0` | `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:15` |
| `xunit.v3` | `4.0.3` | `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:16` |
| `xunit.runner.visualstudio` | `4.0.1` | `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:17-20` |
| `FluentAssertions` | `8.11.0` | `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:21` |
| `Microsoft.Playwright` | `1.65.1` | `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:22` |
| `coverlet.collector` | `10.1.1` | `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj:23-26` |

### `Rezepte.Import.Plugins.AIFoto`

| Paket | Installierte Version | Quelle |
|-------|----------------------|--------|
| `Google.Cloud.Vision.V1` | `3.8.0` | `Rezepte.Import.Plugins.AIFoto/Rezepte.Import.Plugins.AIFoto.csproj:15` |
| `Microsoft.Extensions.Caching.Abstractions` | `11.0.0` | `Rezepte.Import.Plugins.AIFoto/Rezepte.Import.Plugins.AIFoto.csproj:16` |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | `11.0.0` | `Rezepte.Import.Plugins.AIFoto/Rezepte.Import.Plugins.AIFoto.csproj:17` |
| `Microsoft.Extensions.Logging.Abstractions` | `11.0.0` | `Rezepte.Import.Plugins.AIFoto/Rezepte.Import.Plugins.AIFoto.csproj:18` |
| `Microsoft.Extensions.Options` | `11.0.0` | `Rezepte.Import.Plugins.AIFoto/Rezepte.Import.Plugins.AIFoto.csproj:19` |

Zusätzlicher Fakt: Die `Microsoft.Extensions.*`-Bezüge sind laut Projektdatei bewusst explizit gehalten; `NU1510` ist deshalb projektweise unterdrückt (`Rezepte.Import.Plugins.AIFoto/Rezepte.Import.Plugins.AIFoto.csproj:8-10`).

### `Rezepte.Import.Plugins.AIUrl`

| Paket | Installierte Version | Quelle |
|-------|----------------------|--------|
| `Microsoft.Extensions.DependencyInjection.Abstractions` | `11.0.0` | `Rezepte.Import.Plugins.AIUrl/Rezepte.Import.Plugins.AIUrl.csproj:13` |
| `Microsoft.Extensions.Logging` | `11.0.0` | `Rezepte.Import.Plugins.AIUrl/Rezepte.Import.Plugins.AIUrl.csproj:14` |

Zusätzlicher Fakt: Auch hier ist `NU1510` für die explizit gehaltenen `Microsoft.Extensions.*`-Bezüge unterdrückt (`Rezepte.Import.Plugins.AIUrl/Rezepte.Import.Plugins.AIUrl.csproj:8-10`).

### `Rezepte.Updater.TestHost`

| Paket | Installierte Version | Quelle |
|-------|----------------------|--------|
| `Microsoft.Extensions.Hosting` | `11.0.0` | `Rezepte.Updater.TestHost/Rezepte.Updater.TestHost.csproj:19` |
| `msTools.Updater` | `0.10.4` | `Rezepte.Updater.TestHost/Rezepte.Updater.TestHost.csproj:20` |

## Mehrfachverwendung und Version-Drift

Mehrfach referenzierte Pakete:

| Paket | Verwendungen | Versionen | Version-Drift |
|-------|-------------:|-----------|---------------|
| `msTools.Updater` | 3 (`Rezepte.Web`, `Rezepte.Tests`, `Rezepte.Updater.TestHost`) | `0.10.4` | nein |
| `coverlet.collector` | 2 (`Rezepte.Tests`, `Rezepte.Tests.Browser`) | `10.1.1` | nein |
| `FluentAssertions` | 2 (`Rezepte.Tests`, `Rezepte.Tests.Browser`) | `8.11.0` | nein |
| `Google.Cloud.Vision.V1` | 2 (`Rezepte.Web`, `Rezepte.Import.Plugins.AIFoto`) | `3.8.0` | nein |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 2 (`Rezepte.Import.Plugins.AIFoto`, `Rezepte.Import.Plugins.AIUrl`) | `11.0.0` | nein |
| `Microsoft.NET.Test.Sdk` | 2 (`Rezepte.Tests`, `Rezepte.Tests.Browser`) | `18.12.0` | nein |
| `xunit.runner.visualstudio` | 2 (`Rezepte.Tests`, `Rezepte.Tests.Browser`) | `4.0.1` | nein |
| `xunit.v3` | 2 (`Rezepte.Tests`, `Rezepte.Tests.Browser`) | `4.0.3` | nein |

**Feststellung zum Ist-Stand:** Es gibt keinen Version-Drift bei mehrfach referenzierten Paketen; jede mehrfach verwendete Paket-ID ist überall mit derselben Version eingetragen.

## Projekte ohne direkte Paketreferenzen

- `Rezepte.Import.Abstractions` enthält keine `PackageReference`-Einträge (`Rezepte.Import.Abstractions/Rezepte.Import.Abstractions.csproj:1-14`).
- `Rezepte.Import.PluginSdk` enthält keine `PackageReference`-Einträge, aber einen Projektbezug auf `Rezepte.Import.Abstractions` (`Rezepte.Import.PluginSdk/Rezepte.Import.PluginSdk.csproj:12-14`).
- `Rezepte.Import.Plugins.Backup` enthält keine `PackageReference`-Einträge, aber einen Projektbezug auf `Rezepte.Import.Abstractions` (`Rezepte.Import.Plugins.Backup/Rezepte.Import.Plugins.Backup.csproj:9-11`).
- `Rezepte.Tests.PhotoImportPlugin` enthält keine `PackageReference`-Einträge, aber einen Projektbezug auf `Rezepte.Import.Abstractions` (`Rezepte.Tests.PhotoImportPlugin/Rezepte.Tests.PhotoImportPlugin.csproj:11-13`).
- `Rezepte.Tests.PluginFixture` enthält keine `PackageReference`-Einträge, aber einen Projektbezug auf `Rezepte.Import.Abstractions` (`Rezepte.Tests.PluginFixture/Rezepte.Tests.PluginFixture.csproj:11-13`).
