# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: MIT (Quelle: `LICENSE`, zusätzlich bestätigt durch `README.md`-Badge und `<PackageLicenseExpression>`-übliche Angabe in den `.csproj`-Dateien, die keine abweichende Lizenz setzen)
- Vertriebsmodell: Weitergabe / Open-Source-Release (Quelle: `README.md` — öffentliches GitHub-Repository `github.com/martin-stromberg/Rezepte`, GitHub Page mit Download-Links, self-contained Release-Artefakte über `release.yml`/`install.md`; keine SaaS-/Netzwerkdienst-Betriebsform erkennbar, keine Hinweise auf kommerziellen Vertrieb oder Lizenzverkauf). Kein Netzwerkdienst-Betrieb durch das Projekt selbst, daher AGPL-Fallstricke nicht einschlägig.

Issue #287 selbst ändert keine Paketreferenzen (siehe unten); die Prüfung deckt dennoch den gesamten aktuellen Abhängigkeitsbestand ab, wie im Kommando gefordert.

## Diff-Prüfung (Basis: `origin/staging`)

`git diff --name-only --diff-filter=AM $(git merge-base HEAD origin/staging) -- "**/*.csproj" "**/package.json" "**/package-lock.json" "**/packages.config" "**/Directory.Packages.props"` liefert **keine Treffer**. Der vollständige Diff gegen den Merge-Base (`956353d`) bestätigt zusätzlich, dass keine Manifestdatei (`.csproj`, `package.json`, `package-lock.json`) im Branch verändert wurde — die Plan-Annahme "keine neuen Pakete, keine Versionsänderungen" ist damit verifiziert, nicht nur angenommen. Alle unten gelisteten Pakete sind daher als „Neu/geändert in diesem Branch" = **Nein** markiert.

## Abhängigkeiten

Ermittelt über `dotnet list Rezepte.sln package --include-transitive` (alle 11 `.csproj`-Projekte) sowie `npm view <paket> license` für die 5 npm-`devDependencies` aus `package.json`. Lizenzquelle je NuGet-Paket: `<license>`-Element im `.nuspec` im lokalen NuGet-Cache (`%USERPROFILE%\.nuget\packages`); bei `FluentAssertions` und `QuestPDF` zusätzlich die mitgelieferte `LICENSE`/`LICENSE.md`-Volltextdatei, da das `.nuspec`-Element nur auf eine Datei verweist.

### Direkte NuGet-Pakete

| Paket | Version | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| Google.Cloud.Vision.V1 | 3.8.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Microsoft.AspNetCore.App.Internal.Assets | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Bcl.Cryptography | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Design | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Sqlite | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| msTools.Updater | 0.10.4 | Nein | MIT | Permissiv | Unauffällig (Eigenpaket desselben Autors/„Softwareschmiede", lokaler Feed) |
| OpenTelemetry.Exporter.OpenTelemetryProtocol | 1.21.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| OpenTelemetry.Extensions.Hosting | 1.21.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| QuestPDF | 2026.9.2 | Nein | Source-available Community License (Xceed-ähnliches Modell, Hersteller „QuestPDF"/Marcin Ziąbek) | Proprietär/Kommerziell (bedingt kostenlos) | Unauffällig: Community-License-Katalog Kategorie 5 „Open-source projects" greift — Rezepte ist unter einer OSI-anerkannten Lizenz (MIT) öffentlich auf GitHub veröffentlicht und nicht erkennbar nur als Vehikel einer kommerziellen Organisation strukturiert. Zusätzlich dürfte auch Kategorie 6 (Kleinunternehmen < 1 Mio. USD Jahresumsatz) greifen. Einstufung beruht auf Selbstzertifizierung des Lizenznehmers; bei Wegfall der Open-Source-Eigenschaft oder bei Umsatz/Rechtsform-Änderung ist die Lizenzpflicht neu zu bewerten (90-Tage-Übergangsfrist laut Lizenztext). |
| Serilog.AspNetCore | 11.0.1 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Sinks.Console | 6.1.2 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Sinks.File | 8.0.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| AngleSharp | 1.10.5 | Nein | MIT | Permissiv | Unauffällig |
| bunit | 2.15.2 | Nein | MIT | Permissiv | Unauffällig |
| coverlet.collector | 10.1.1 | Nein | MIT | Permissiv | Unauffällig |
| FluentAssertions | 8.11.0 | Nein | Xceed Community License Agreement (Non-Commercial Use) | Proprietär/Kommerziell (bedingt kostenlos) | Unauffällig: Lizenztext nennt als Beispiel für zulässige „Non-Commercial Use" ausdrücklich „The Software is used in developing or testing open-source software or open-source projects." Rezepte ist MIT-lizenziert und öffentlich; die Nutzung beschränkt sich zudem auf die Testprojekte (`Rezepte.Tests`, `Rezepte.Tests.Browser`), es wird nicht ausgeliefert. Einstufung beruht auf Selbstzertifizierung; bei kommerzieller Vermarktung des Projekts wäre eine kostenpflichtige Lizenz von Xceed erforderlich. |
| Microsoft.AspNetCore.Mvc.Testing | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.InMemory | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Caching.Memory | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.NET.Test.Sdk | 18.12.0 | Nein | MIT | Permissiv | Unauffällig |
| Moq | 4.21.0 | Nein | BSD-3-Clause | Permissiv | Unauffällig |
| xunit.runner.visualstudio | 4.0.2 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3 | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Microsoft.Playwright | 1.65.2 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Caching.Abstractions | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.DependencyInjection.Abstractions | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Logging.Abstractions | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Options | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Logging | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Hosting | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |

### Transitive NuGet-Pakete (konsolidiert über alle Projekte)

| Paket | Version | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| Google.Api.CommonProtos | 2.17.0 | Nein | BSD-3-Clause | Permissiv | Unauffällig |
| Google.Api.Gax | 4.12.1 | Nein | BSD-3-Clause | Permissiv | Unauffällig |
| Google.Api.Gax.Grpc | 4.12.1 | Nein | BSD-3-Clause | Permissiv | Unauffällig |
| Google.Apis | 1.72.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Google.Apis.Auth | 1.72.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Google.Apis.Core | 1.72.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Google.LongRunning | 3.5.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Google.Protobuf | 3.31.1 | Nein | BSD-3-Clause | Permissiv | Unauffällig |
| Grpc.Auth | 2.71.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Grpc.Core.Api | 2.71.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Grpc.Net.Client | 2.71.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Grpc.Net.Common | 2.71.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Humanizer.Core | 3.0.10 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Bcl.AsyncInterfaces | 6.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Build.Framework | 18.9.6 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.CodeAnalysis.Analyzers | 5.9.0-1.26328.17 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.CodeAnalysis.Common | 5.9.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.CodeAnalysis.CSharp | 5.9.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.CodeAnalysis.CSharp.Workspaces | 5.9.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.CodeAnalysis.Workspaces.Common | 5.9.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.CodeAnalysis.Workspaces.MSBuild | 5.9.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Data.Sqlite.Core | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Abstractions | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Analyzers | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Relational | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.EntityFrameworkCore.Sqlite.Core | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.DependencyModel | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.Abstractions | 8.19.2 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.JsonWebTokens | 8.19.2 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.Logging | 8.19.2 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.Protocols | 8.19.2 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.Protocols.OpenIdConnect | 8.19.2 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.IdentityModel.Tokens | 8.19.2 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.NET.StringTools | 18.9.6 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.VisualStudio.SolutionPersistence | 1.0.52 | Nein | MIT | Permissiv | Unauffällig |
| Mono.TextTemplating | 3.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Newtonsoft.Json | 13.0.4 | Nein | MIT | Permissiv | Unauffällig |
| OpenTelemetry | 1.21.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| OpenTelemetry.Api | 1.21.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| OpenTelemetry.Api.ProviderBuilderExtensions | 1.21.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog | 4.4.2 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Extensions.Hosting | 11.0.1 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Extensions.Logging | 11.0.1 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Formatting.Compact | 3.1.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Settings.Configuration | 11.0.1 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Serilog.Sinks.Debug | 3.0.1 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| SQLite | 3.53.4 | Nein | Public Domain | Permissiv | Unauffällig |
| SQLitePCLRaw.bundle_e_sqlite3 | 3.0.5 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| SQLitePCLRaw.config.e_sqlite3 | 3.0.5 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| SQLitePCLRaw.core | 3.0.5 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| SQLitePCLRaw.provider.e_sqlite3 | 3.0.5 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| System.CodeDom | 7.0.0 | Nein | MIT | Permissiv | Unauffällig |
| System.Composition | 10.0.1 | Nein | MIT | Permissiv | Unauffällig |
| System.Composition.AttributedModel | 10.0.1 | Nein | MIT | Permissiv | Unauffällig |
| System.Composition.Convention | 10.0.1 | Nein | MIT | Permissiv | Unauffällig |
| System.Composition.Hosting | 10.0.1 | Nein | MIT | Permissiv | Unauffällig |
| System.Composition.Runtime | 10.0.1 | Nein | MIT | Permissiv | Unauffällig |
| System.Composition.TypedParts | 10.0.1 | Nein | MIT | Permissiv | Unauffällig |
| System.IdentityModel.Tokens.Jwt | 8.19.2 | Nein | MIT | Permissiv | Unauffällig |
| System.Management | 7.0.2 | Nein | MIT | Permissiv | Unauffällig |
| AngleSharp.Css | 1.4.1 | Nein | MIT | Permissiv | Unauffällig |
| AngleSharp.Diffing | 1.1.1 | Nein | MIT | Permissiv | Unauffällig |
| Castle.Core | 5.2.1 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| Microsoft.ApplicationInsights | 2.23.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Authorization | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Components | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Components.Analyzers | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Components.Authorization | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Components.Forms | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Components.Web | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Components.WebAssembly | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Components.WebAssembly.Authentication | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.Metadata | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.AspNetCore.TestHost | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.CodeCoverage | 18.12.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Configuration | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Configuration.Binder | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Configuration.CommandLine | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Configuration.EnvironmentVariables | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Configuration.FileExtensions | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Configuration.Json | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Configuration.UserSecrets | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.DependencyInjection | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Diagnostics | 11.0.1 / 10.0.7 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.FileProviders.Physical | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.FileSystemGlobbing | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Http | 10.0.7 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Localization.Abstractions | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Logging.Configuration | 11.0.1 / 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Logging.Console | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Logging.Debug | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Logging.EventLog | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Logging.EventSource | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Options.ConfigurationExtensions | 11.0.1 / 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Extensions.Validation | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.JSInterop | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.JSInterop.WebAssembly | 11.0.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Testing.Extensions.Telemetry | 2.5.3 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Testing.Extensions.TrxReport.Abstractions | 2.5.3 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Testing.Platform | 2.5.3 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Testing.Platform.MSBuild | 2.5.3 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.TestPlatform.ObjectModel | 18.12.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.TestPlatform.TestHost | 18.12.0 | Nein | MIT | Permissiv | Unauffällig |
| Microsoft.Win32.Registry | 5.0.0 | Nein | MIT | Permissiv | Unauffällig |
| System.Diagnostics.EventLog | 11.0.1 | Nein | MIT | Permissiv | Unauffällig |
| System.Security.AccessControl | 6.0.1 | Nein | MIT | Permissiv | Unauffällig |
| xunit.analyzers | 2.4.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3.assert | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3.common | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3.core.mtp-v2 | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3.extensibility.core | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3.mtp-v2 | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3.runner.common | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| xunit.v3.runner.inproc.console | 4.0.4 | Nein | Apache-2.0 | Permissiv | Unauffällig |

### npm-Pakete (devDependencies, `package.json`, reines Build-/Release-Tooling, wird nicht mit der Anwendung ausgeliefert)

| Paket | Version | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| @semantic-release/commit-analyzer | 13.0.1 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/github | 12.0.9 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/release-notes-generator | 14.1.1 | Nein | MIT | Permissiv | Unauffällig |
| conventional-changelog-conventionalcommits | 9.3.1 | Nein | ISC | Permissiv | Unauffällig |
| semantic-release | 25.0.9 | Nein | MIT | Permissiv | Unauffällig |

### Vendorisierte Frontend-Assets (nicht paketmanager-verwaltet zur Laufzeit, aber mitausgeliefert — dokumentiert in `THIRD-PARTY-NOTICES.md`)

| Paket | Version | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| Bootstrap | 5.3.3 | Nein | MIT | Permissiv | Unauffällig |
| Bootstrap Icons | 1.11.3 | Nein | MIT | Permissiv | Unauffällig |
| Cropper.js | 1.5.13 | Nein | MIT | Permissiv | Unauffällig |
| Noto Emoji (Schriftdatei, `Rezepte.Web/Assets/Fonts/NotoEmoji-Regular.ttf`) | — | Nein | SIL Open Font License (OFL) | Permissiv | Unauffällig (keine Paketmanager-Abhängigkeit, lt. `Docs/dependencies.md` mit beiliegender `OFL.txt`) |

## Unstimmigkeiten

Keine. `FluentAssertions` und `QuestPDF` sind formal source-available/proprietär lizenziert, aber nach den jeweiligen Lizenztexten für dieses Projekt (öffentliches, MIT-lizenziertes Open-Source-Projekt ohne erkennbaren kommerziellen Vertrieb) kostenlos nutzbar; siehe Begründung in der jeweiligen Tabellenzeile. Beide Einstufungen beruhen auf Selbstzertifizierung gegenüber dem jeweiligen Lizenzgeber und sollten neu bewertet werden, falls sich Rechtsform, Umsatzmodell oder Open-Source-Status des Projekts ändern.

## Einschränkungen der Prüfung

- Transitive Abhängigkeiten wurden für NuGet vollständig über `dotnet list Rezepte.sln package --include-transitive` erfasst und einzeln gegen die `.nuspec`-Lizenzmetadaten im lokalen NuGet-Cache geprüft (keine Stichprobe).
- Transitive npm-Abhängigkeiten wurden **nicht** geprüft, da `node_modules` in dieser Umgebung nicht installiert ist und `npm ls --all` daher keine Baumdaten liefern kann; eine Installation (`npm ci`) wurde nicht durchgeführt, um das Arbeitsverzeichnis nicht zu verändern. Dies betrifft ausschließlich Build-/Release-Tooling (`semantic-release` und Plugins), das nicht Teil der ausgelieferten Anwendung ist und zur Build-/CI-Zeit auf dem CI-Runner läuft, nicht beim Endnutzer.
- Die Lizenzeinstufung von `FluentAssertions` und `QuestPDF` als „Unauffällig" setzt voraus, dass die aktuelle Selbsteinschätzung des Vertriebsmodells (offenes, nicht-kommerzielles Open-Source-Projekt) zutrifft; dies ist keine rechtsverbindliche Prüfung und sollte bei jeder wesentlichen Änderung des Geschäftsmodells erneut betrachtet werden.
- Keine rechtliche Prüfung durch eine Juristin/einen Juristen; reine technische Sichtung der Lizenzmetadaten.
