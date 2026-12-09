# Bestandsaufnahme: Paketgraph und NuGet-Auflösung

## Projekt- und Feed-Grundlagen

| Fakt | Nachweis |
|------|----------|
| `Rezepte.Web` targetet `net11.0`. | `Rezepte.Web/Rezepte.Web.csproj`, Zeile 4 |
| Direkte Serilog-Referenzen: `Serilog.AspNetCore` `11.0.1`, `Serilog.Sinks.Console` `6.1.2`, `Serilog.Sinks.File` `7.0.0`. | `Rezepte.Web/Rezepte.Web.csproj`, Zeilen 21–23 |
| NuGet-Quellen sind der lokale Feed `lib/nuget` und `https://api.nuget.org/v3/index.json`. | `NuGet.config`, Zeilen 3–6 |
| `global.json` fordert SDK `11.0.100` mit `rollForward: latestFeature`; verwendet wurde SDK `11.0.101`. | `global.json`, Zeilen 1–7; `dotnet --info` |
| Central Package Management oder NuGet-Lockfiles sind im Repository nicht vorhanden. | Dateisuche nach `Directory.Packages.props` und `packages.lock.json` ohne Treffer |

## Restore-Ausgangszustand

`dotnet restore Rezepte.sln` war erfolgreich (Exit-Code 0). Nachweis: [01-restore.txt](test-results/01-restore.txt).

Die vollständige Paketliste von `Rezepte.Web` wurde mit `dotnet list Rezepte.Web/Rezepte.Web.csproj package --include-transitive` gesichert: [02-package-graph-web.txt](test-results/02-package-graph-web.txt). Die Serilog-spezifische Extraktion aus `Rezepte.Web/obj/project.assets.json` liegt in [02a-serilog-assets.txt](test-results/02a-serilog-assets.txt).

## Aufgelöster Serilog-Paketgraph vor der Migration

| Paket | Aufgelöste Version | unmittelbar deklarierte relevante Abhängigkeiten im Restore | Asset unter `net11.0` |
|-------|--------------------|--------------------------------------------------------------|------------------------|
| `Serilog.AspNetCore` | `11.0.1` | `Serilog` `4.4.2`, `Serilog.Extensions.Hosting` `11.0.1`, `Serilog.Formatting.Compact` `3.1.0`, `Serilog.Settings.Configuration` `11.0.1`, `Serilog.Sinks.Console` `6.1.2`, `Serilog.Sinks.Debug` `3.0.1`, `Serilog.Sinks.File` `7.0.0` | `lib/net11.0/Serilog.AspNetCore.dll` |
| `Serilog.Sinks.File` | `7.0.0` | `Serilog` `4.2.0` | `lib/net9.0/Serilog.Sinks.File.dll` |
| `Serilog.Sinks.Console` | `6.1.2` | `Serilog` `4.4.2` | `lib/net10.0/Serilog.Sinks.Console.dll` |
| `Serilog.Sinks.Debug` | `3.0.1` | `Serilog` `4.4.2` | `lib/net10.0/Serilog.Sinks.Debug.dll` |
| `Serilog` | `4.4.2` | keine Paketabhängigkeit im Assets-File | `lib/net10.0/Serilog.dll` |
| `Serilog.Extensions.Hosting` | `11.0.1` | `Serilog` `4.4.2`, `Serilog.Extensions.Logging` `11.0.1` | `lib/net11.0/Serilog.Extensions.Hosting.dll` |
| `Serilog.Extensions.Logging` | `11.0.1` | `Serilog` `4.4.2` | `lib/net11.0/Serilog.Extensions.Logging.dll` |
| `Serilog.Formatting.Compact` | `3.1.0` | `Serilog` `4.4.2` | `lib/net10.0/Serilog.Formatting.Compact.dll` |
| `Serilog.Settings.Configuration` | `11.0.1` | `Microsoft.Extensions.DependencyModel` `11.0.0`, `Serilog` `4.4.2` | `lib/net11.0/Serilog.Settings.Configuration.dll` |

Feststellungen zum Ist-Stand:

- `Serilog.AspNetCore` `11.0.1` deklariert transitiv `Serilog.Sinks.File` `7.0.0`; dieselbe Version ist in `Rezepte.Web` auch direkt referenziert.
- Im Ist-Stand gibt es daher keine Abweichung zwischen direkter und transitiver `Serilog.Sinks.File`-Anforderung.
- `Serilog.Sinks.File` `7.0.0` wird unter `net11.0` mit seinem höchsten vorhandenen .NET-Asset `lib/net9.0` aufgelöst.
- Der übrige Serilog-Core-Stand ist bereits `Serilog` `4.4.2`.

## Isolierte net11.0-Probe für `Serilog.Sinks.File` `8.0.0`

Zur reinen Feststellung der NuGet-Asset-Auswahl wurde außerhalb des Repositories ein temporäres Probeprojekt ohne Produktivcode mit `TargetFramework` `net11.0` und denselben drei direkten Serilog-Paketversionen restauriert, jedoch `Serilog.Sinks.File` `8.0.0` statt `7.0.0`. Der Restore endete mit Exit-Code 0.

Ergebnis der Probe:

- `Serilog.Sinks.File` löst als `8.0.0` auf.
- Das ausgewählte Compile-Asset ist `lib/net10.0/Serilog.Sinks.File.dll`.
- `Serilog` löst einheitlich als `4.4.2` auf.
- `Serilog.AspNetCore` `11.0.1` zeigt weiterhin seine deklarierte transitive Untergrenze `Serilog.Sinks.File` `7.0.0`; die tatsächlich ausgewählte Package-Version im Graphen ist `8.0.0`.
- In der Probe gab es keine verbleibende Auflösung von `Serilog.Sinks.File` `7.0.0`.

Nachweis: [net11-resolution-probe.txt](upstream-evidence/net11-resolution-probe.txt). Die Probe ersetzt keinen späteren Restore der echten Solution nach einer Migration; sie dokumentiert nur die NuGet-Auswahl in einem isolierten net11.0-Projekt.

## Paketmetadaten der untersuchten Versionen

Aus den offiziellen `.nupkg`-Dateien:

| Fakt | `7.0.0` | `8.0.0` |
|------|---------|---------|
| Lizenzexpression | `Apache-2.0` | `Apache-2.0` |
| enthaltene `lib`-TFMs | `net462`, `net471`, `net6.0`, `net8.0`, `net9.0`, `netstandard2.0` | `net462`, `net471`, `net6.0`, `net8.0`, `net9.0`, `net10.0`, `netstandard2.0` |
| Serilog-Mindestabhängigkeit in allen Gruppen | `4.2.0` | `4.4.2` |
| Repository-Metadatum | `https://github.com/serilog/serilog-sinks-file`, Commit `23c732a8658a0df2a5434fe69b0011800b14f0da` | `https://github.com/serilog/serilog`, Commit `4591c03ab076027498ce064ed89b549e9979f0a6` |

Nachweise: [nupkg-facts.txt](upstream-evidence/nupkg-facts.txt), [nuget-registration-facts.txt](upstream-evidence/nuget-registration-facts.txt).
