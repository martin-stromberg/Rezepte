# Lizenzprüfung der Abhängigkeiten

## Ergebnis

**Status:** Keine Unstimmigkeiten

## Projektlizenz und Vertriebsmodell

- Projektlizenz: MIT (Quelle: `LICENSE`)
- Vertriebsmodell: Weitergabe/Open-Source-Release (Quelle: `README.md`; Einstufung aus `license-check.1.md` übernommen)

Fünfter Durchlauf für Issue #287, Stand `0404c68`. Vorherige Läufe: `license-check.1.md` bis `license-check.4.md`.

## Diff-Prüfung

Geprüfte Manifestdateien: `*.csproj`, `*.props`, `*.targets`, `*package.json`, `*package-lock.json`, `*packages.lock.json`, `*.config`, `dotnet-tools.json` und `global.json`.

**Neue Commits seit dem letzten Lauf** (`787432c`, `28fa7de`, `7a24097`, `db70744`, `14d4d03`, `12f515e`, `a0c273e`, `0404c68`, einzeln gegen den jeweiligen Vorgänger verglichen):

- Keiner der acht Commits ändert eine Manifestdatei; die `.csproj`-Diffs sind durchgehend leer.
- Geändert sind nur `.cs`- und `.razor`-Dateien, drei projekteigene Texte in `UiStrings.resx` und Dokumentation (`plan.md`, Umbenennung von `review-usability.md` und deren Rücknahme).
- Die neuen `using`-Direktiven verweisen nur auf .NET-/ASP.NET-Core-Namespaces, projekteigene Namespaces und bereits referenzierte Testpakete (bunit, FluentAssertions, Moq, xunit).

**Gesamter Branch** (Arbeitsstand gegen Merge-Base `956353d` mit `origin/staging`):

- Einziger Treffer ist weiterhin `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj` mit zwei `<Compile Include>`-Verlinkungen auf projekteigene Quelldateien.
- Keine `PackageReference` und kein npm-Paket wurde hinzugefügt, entfernt oder in der Version geändert.
- `Rezepte.Web/wwwroot`, `Rezepte.Web/Assets`, `THIRD-PARTY-NOTICES.md` und `LICENSE` sind unverändert.

## Abhängigkeiten

Die direkten NuGet-Pakete und Versionen wurden mit `dotnet list Rezepte.sln package` neu ermittelt und stimmen mit `license-check.4.md` überein. Alle Lizenzangaben sind aus den vorherigen Läufen übernommen. Die transitiven NuGet-Pakete stehen in `license-check.1.md`.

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

### npm-Pakete (Root-`package.json`, Release-Tooling)

| Paket | Version | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| @semantic-release/commit-analyzer | 13.0.1 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/github | 12.0.9 | Nein | MIT | Permissiv | Unauffällig |
| @semantic-release/release-notes-generator | 14.1.1 | Nein | MIT | Permissiv | Unauffällig |
| conventional-changelog-conventionalcommits | 9.3.1 | Nein | ISC | Permissiv | Unauffällig |
| semantic-release | 25.0.9 | Nein | MIT | Permissiv | Unauffällig |

### npm-Pakete (`scripts/screenshots/package.json`, Dokumentations-Tooling)

Die Pakete bestanden schon vor diesem Branch. Lizenzangaben aus `license-check.3.md` übernommen.

| Paket | Version | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| playwright | 1.62.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| playwright-core (transitiv) | 1.62.0 | Nein | Apache-2.0 | Permissiv | Unauffällig |
| pngjs | 7.0.0 | Nein | MIT | Permissiv | Unauffällig |
| gifenc | 1.0.3 | Nein | MIT | Permissiv | Unauffällig |

### Vendorisierte Frontend-Assets

| Paket | Version | Neu/geändert | Lizenz | Kategorie | Bewertung |
|---|---|---|---|---|---|
| Bootstrap | 5.3.3 | Nein | MIT | Permissiv | Unauffällig |
| Bootstrap Icons | 1.11.3 | Nein | MIT | Permissiv | Unauffällig |
| Cropper.js | 1.5.13 | Nein | MIT | Permissiv | Unauffällig |
| Noto Emoji (Schriftdatei, `Rezepte.Web/Assets/Fonts/NotoEmoji-Regular.ttf`) | — | Nein | SIL Open Font License (OFL) | Permissiv | Unauffällig (keine Paketmanager-Abhängigkeit, lt. `Docs/dependencies.md` mit beiliegender `OFL.txt`) |

## Unstimmigkeiten

Keine. `FluentAssertions` und `QuestPDF` sind nur bedingt kostenlos nutzbar. Die Einstufung als unauffällig setzt voraus, dass das Projekt ein öffentliches, nicht kommerziell vertriebenes Open-Source-Projekt bleibt.

## Einschränkungen der Prüfung

- Lizenzmetadaten der NuGet- und npm-Pakete und transitive NuGet-Abhängigkeiten wurden nicht neu erhoben, da sich keine Paketreferenz geändert hat.
- Transitive npm-Abhängigkeiten des Release-Toolings wurden nicht geprüft; ebenso nicht `fsevents` 2.3.2 (optionale Abhängigkeit von `playwright`). Beides wird nicht mit der Anwendung ausgeliefert.
- Keine rechtliche Prüfung durch eine Juristin/einen Juristen; reine technische Sichtung der Lizenzmetadaten.
