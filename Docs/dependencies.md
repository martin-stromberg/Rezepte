# Abhängigkeits- und Sicherheitsstrategie

Stand: 2026-12-13

## Behobene transitive Sicherheitsbefunde

Die Anwendung verwendet SQLite über `Microsoft.EntityFrameworkCore.Sqlite`. Das
Security-Scan-Gate hatte `SQLitePCLRaw.lib.e_sqlite3` `2.1.11` mit hoher
Schwere sowie `AngleSharp` `1.2.0` in den Testprojekten gemeldet.

Die direkten Ursprungspakete wurden aktualisiert:

- `Microsoft.EntityFrameworkCore.Sqlite` in `Rezepte.Web`: `11.0.1`
- `bunit` in `Rezepte.Tests`: `2.15.2`
- direkter `AngleSharp`-Pin in `Rezepte.Tests`: `1.10.5`

Die aktuelle Restore-Aufloesung verwendet `SQLitePCLRaw.lib.e_sqlite3`
`2.1.13` in Web-, Unit- und Browsertestprojekt sowie `AngleSharp` `1.10.5` im
Testprojekt. Der abschliessende Aufruf
`dotnet list Rezepte.sln package --vulnerable --include-transitive` meldet
keine verbleibenden verwundbaren Pakete.

## Paketstrategie

- Es wird keine direkte `PackageReference` auf `SQLitePCLRaw.lib.e_sqlite3` ergänzt. Die sichere transitive Version wird über das kompatible EF-Core-/SQLite-Update bezogen.
- Direkte Paketupdates sind projektbezogen zu prüfen. Nach jedem Update sind Restore, Build, Tests und der Vulnerability-Scan für die gesamte Solution auszuführen.
- `NU1903` wird nicht per Projektdatei unterdrückt. Der Security-Scan bleibt ein blockierender CI-Schritt.
- Neben dem blockierenden Security-Gate und dem wöchentlichen `security-scan.yml`-Lauf erzeugt der Workflow `.github/workflows/review-nuget-packages.yml` wöchentlich ein NuGet-Prüf-Issue (Updates, Schwachstellen, Pflegezustand, Breaking Changes) mit `@softwarewerkstatt`-Prüfauftrag; Details stehen in [help/github-actions.md](help/github-actions.md).
- Die Nutzung von SQLite bleibt bestehen; ein Datenbank- oder Providerwechsel waere eine fachliche Architekturentscheidung und ist nicht Teil des .NET-11-Upgrades.
- `Microsoft.*`-Direktreferenzen werden auf einem einheitlichen Stand innerhalb der .NET-11-Linie gehalten (aktuell `11.0.1`, Security-Patchstand vom 2026-12-08, Issue #269); der wöchentliche Review-Lauf gleicht Drift zwischen den Projekten aus. `global.json` verlangt mindestens SDK `11.0.101`, das die Runtime `11.0.1` mitbringt.
- `Serilog.AspNetCore` wurde major-parallel zur .NET-Linie auf `11.0.0` angehoben und liegt nach dem Turnus-Review 2026-12-08 (Issue #251) auf `11.0.1`; `Serilog.Sinks.Console` liegt auf `6.1.2`. `Serilog.Sinks.File` wurde am 2026-12-09 (Issue #256) evidenzbasiert von `7.0.0` auf `8.0.0` migriert. Migrationsnachweise: Die binäre öffentliche API des v7-`net9.0`- und des v8-`net10.0`-Assets ist mengen- und signaturgleich (reflection-basierter Vergleich, 40 Member je Seite, keine Differenz); die dokumentierten XML-API-Member sind ebenfalls identisch (je 41). Unter `net11.0` wird das `lib/net10.0`-Asset NuGet-konform aufgelöst; im Paketgraph verbleibt keine `7.0.0`-Auflösung und `Serilog` bleibt einheitlich `4.4.2` (v8-Untergrenze). Die Major-Einstufung geht auf die Versionierungsentscheidung beim Umzug in das `serilog/serilog`-Monorepository zurück (Release-Tag 2026-12-04), nicht auf einen benannten Breaking Change. Relevante Verhaltensänderung: `Fatal`-Events werden seit v8 zusätzlich mit `FlushToDisk()` bis auf den Underlying Stream geflusht; die produktive Konfiguration (`buffered: false`, tägliche Rollierung, Sieben-Tage-Retention) ist unverändert und wurde über direkte Smoke-Tests verifiziert (Datei-Erzeugung, Rollierung, Retention, `Fatal`-Flush). Beide Paketversionen stehen unter `Apache-2.0`. Betriebliche Hinweise stehen in [help/logging.md](help/logging.md).
- `OpenTelemetry.Extensions.Hosting` und `OpenTelemetry.Exporter.OpenTelemetryProtocol` stehen auf `1.21.0` (Issue #273), der ersten stabilen Version mit eigenem `net11.0`-Asset; beide unter `Apache-2.0`, ohne bekannte Schwachstellen. Sie werden nur benutzt, wenn ein OTLP-Endpoint konfiguriert ist; die OpenTelemetry-Anbindung ist experimentell. Eine Instrumentierungsbibliothek (`OpenTelemetry.Instrumentation.AspNetCore`) ist nicht nötig, weil ASP.NET Core 11 Spans und Metriken selbst erzeugt. Betriebshinweise stehen in [help/logging.md](help/logging.md#opentelemetry-optional).

## Runtime-Patchstand der Release-Artefakte (Issue #269)

Die self-contained Artefakte bündeln die .NET-Runtime des Build-SDKs. Paket-Scans (`dotnet list package --vulnerable`) erfassen diese Runtime nicht; deshalb prüft `scripts/Test-RuntimePatchLevel.ps1` nach jedem Publish und vor dem Paketieren die tatsächlich gebündelte Version:

- Geprüft werden `runtimeOptions.includedFrameworks` in `Rezepte.Web.runtimeconfig.json` für `linux-x64` und `win-x64`, jeweils `Microsoft.NETCore.App` und `Microsoft.AspNetCore.App`.
- Referenz sind die offiziellen Release-Metadaten `https://builds.dotnet.microsoft.com/dotnet/release-metadata/11.0/releases.json`; verglichen wird semantisch (SemVer, Vorabversionen sind älter als die zugehörige stabile Version). Log und Job-Summary zeigen erwartete und tatsächliche Version je Artefakt und Framework.
- **Sicherheits-Release fehlt** (gebündelte Version älter als das neueste Release mit `security: true`): Releases (`release.yml`) und Release Candidates (`staging-ci.yml`) schlagen fehl.
- **Nur Nicht-Sicherheits-Patch fehlt** (älter als `latest-runtime`, aber nicht älter als das neueste Sicherheits-Release): nur Warnung, der Build läuft weiter.
- **Metadaten nicht abrufbar** (Netzwerkfehler, ungültige Antwort): Releases und Release Candidates schlagen fehl (fail-closed); ein erneuter Lauf genügt, sobald die Metadaten erreichbar sind.
- **Asset-Reparatur** bestehender Releases (`release_action == upload-existing`): Die Prüfung läuft nur im Modus `Warn`, weil das Artefakt bewusst aus dem historischen Tag-Commit neu gebaut wird; Befunde erscheinen als Warnung.
- **Wöchentlicher Security-Scan** (`security-scan.yml`): publiziert `linux-x64` self-contained mit dem aktuellen SDK und meldet den Runtime-Stand im Modus `Warn` (Warnung und Job-Summary), ohne den Scan fehlschlagen zu lassen.
- Die SDK-Auswahl ist über `global.json` (`11.0.101`, `rollForward: latestFeature`) nach unten abgesichert; die Artefaktprüfung bleibt die verbindliche Kontrolle, weil sie die tatsächlich ausgelieferte Runtime misst.
- Framework-abhängige Installationen sind davon nicht abgedeckt; der Server-Betrieb muss die Shared Frameworks selbst patchen (siehe [install.md](install.md), Schritt 1).
- Tests: `RuntimePatchLevelScriptTests` (positiv/negativ, semantischer Vergleich, Vorabversionen, fehlende Frameworks, nicht abrufbare Metadaten).

## Frontend-Assets (Issue #271)

Bootstrap, Bootstrap Icons und Cropper.js werden nicht mehr von `cdn.jsdelivr.net`/`unpkg.com` geladen, sondern versionsgepinnt lokal unter `Rezepte.Web/wwwroot/lib` ausgeliefert (Build- und Publish-Output, über `MapStaticAssets` mit Fingerprint via `@Assets[...]` eingebunden). Zur Laufzeit lädt die Anwendung damit keine Scripts, Styles oder Fonts von Drittanbietern; die CSP aus #66 kommt ohne externe Quellen aus.

| Paket | Version | Dateien |
|---|---|---|
| `bootstrap` | `5.3.3` | `dist/css/bootstrap.min.css`, `dist/js/bootstrap.bundle.min.js` (für Navbar-Collapse, Dropdowns und Accordions nötig) |
| `bootstrap-icons` | `1.11.3` | `font/bootstrap-icons.min.css`, `font/fonts/bootstrap-icons.woff2`/`.woff` |
| `cropperjs` | `1.5.13` | `dist/cropper.min.css`, `dist/cropper.min.js` (UMD, globales `Cropper`) |

- **Quelle und Prüfsummen:** `scripts/frontend-assets.json` pinnt je Paket Version, npm-Tarball-Integrität (`sha512`) und die SHA-256-Hashes der übernommenen Dateien. Die Bootstrap-Dateien sind byte-identisch mit den bisher per SRI (`sha384`) geprüften CDN-Dateien. `.gitattributes` schließt `wwwroot/lib` von der Zeilenende-Normalisierung aus.
- **Aktualisierung:** Version und `integrity` (`npm view <paket>@<version> dist.integrity`) im Manifest ändern, ggf. die Dateiliste anpassen und `pwsh scripts/Update-FrontendAssets.ps1` ausführen. Das Skript lädt den Tarball von `registry.npmjs.org`, bricht bei abweichender Integrität ab, ersetzt `wwwroot/lib/<paket>` und schreibt die neuen SHA-256-Hashes ins Manifest. `pwsh scripts/Update-FrontendAssets.ps1 -Verify` prüft den Stand ohne Netzwerkzugriff. `package.json` bleibt dem Release-Prozess vorbehalten.
- **Lizenzen:** Alle drei Pakete stehen unter MIT; der Lizenztext liegt je Paket unter `wwwroot/lib/<paket>/LICENSE`, die Übersicht in `THIRD-PARTY-NOTICES.md`.
- **Cropper-Fallback:** Der dynamische Import von `unpkg.com` in `imageCropper.js` entfällt; ist `window.Cropper` nicht geladen, wird ein Fehler protokolliert und der Zuschnitt meldet `false`.
- **Tests:** `FrontendAssetsTests` sucht in `Components/**/*.razor` und `wwwroot/**/*.js|css|html` nach externen `<script src>`, `<link href>`, `import(...)`, `@import` und `url(...)`, prüft die Hashes gegen das Manifest und die Auflösung der Icon-Fonts.

## Test-Stack (xunit.v3/bunit, Issue #228)

Der Test-Stack wurde im Zuge der .NET-11-Migration umgestellt:

- `xunit` `2.9.3` → `xunit.v3` in `Rezepte.Tests` und `Rezepte.Tests.Browser`; nach dem Turnus-Review 2026-12-08 (Issue #251) liegen `xunit.v3` synchron in beiden Testprojekten auf `4.0.4` und `xunit.runner.visualstudio` auf `4.0.2` (letzteres ist laut xunit-Release-Notes für `xunit.v3` ≥ 4.0.3 erforderlich, um einen JSON-Parsing-Fehler des Adapters zu beheben). `Microsoft.NET.Test.Sdk` `18.12.0` bleibt unverändert — `dotnet test` läuft weiterhin über den VSTest-Pfad (bewusst kein `test.runner`-Eintrag in `global.json`, damit die CI-Filter-, TRX- und Coverage-Aufrufe unverändert bleiben).
- `Xunit.SkippableFact` wurde entfernt; Laufzeit-Skips nutzen das in `xunit.v3` eingebaute `Assert.SkipUnless`.
- `bunit` `1.40.0` → `2.15.2`; `AngleSharp` bleibt als direkter Pin auf `1.10.5` — dieselbe Minor-Linie wie die von `bunit` 2.x deklarierte `AngleSharp`-Untergrenze (`>= 1.10.1`). Ein Sprung auf `1.11.x` ist bewusst unterblieben, um Binärkompatibilität zur bunit-Build-Basis sicherzustellen. Der Hold gilt auch nach dem Review 2026-12-08 fort (verfügbar wäre `1.11.1`).
- Übrige Test-Pakete: `coverlet.collector` `10.1.1`, `Microsoft.Playwright` `1.65.2` (Turnus-Review 2026-12-08), `Moq` `4.21.0`, `FluentAssertions` `8.11.0`.

## QuestPDF-Font-Strategie (Issue #229)

`QuestPDF` wurde auf `2026.9.2` angehoben; die Font-Auflösung ist deterministisch konfiguriert (`Rezepte.Web/Configuration/QuestPdfConfiguration.cs`, aufgerufen aus `Program.cs` vor `builder.Build()`):

- `Settings.License = LicenseType.Community`, `UseSystemFonts = false`, `ThrowOnMissingFontFamilies = true`, `ThrowOnMissingTextGlyphs = false`.
- Basisschrift ist das im QuestPDF-Paket gebündelte Lato (`QuestPDF.Fonts.Lato.br`), Emoji-Fallback ist die deployte monochrome Noto-Emoji-Schrift (`Rezepte.Web/Assets/Fonts/NotoEmoji-Regular.ttf`, OFL-Lizenz — `OFL.txt` liegt bei; kopiert nach `Fonts/` im Build- und Publish-Output). `DefaultTextStyle` setzt `FontFamily("Lato", "Noto Emoji")`.
- Fehlende Font-Familien sind Konfigurationsfehler und werfen (Fail-fast); fehlende Einzelglyphen aus Nutzerdaten rendern als Tofu-Platzhalter statt das PDF komplett ausfallen zu lassen.

## msTools.Updater

Das lokale Paket `lib/nuget/msTools.Updater.0.10.4.nupkg` enthält ausschließlich ein `lib/net10.0`-Asset. NuGet löst es als nächstniedrigeres kompatibles `netcoreapp`-Asset NuGet-konform für `net11.0` auf (verifiziert über Restore/Build). Bezug in `Rezepte.Web`, `Rezepte.Tests` und `Rezepte.Updater.TestHost`. Bei künftigen Inkompatibilitäten ist ein `net11.0`-Asset vom Paket-Eigentümer anzufordern. Aktualität und Pflegezustand sind nicht automatisiert bewertbar (lokaler Feed ohne Vergleichsdaten, keine externe Quelle); der Turnus-Review kennzeichnet das Paket daher jeweils als „nicht bewertbar" (Stand Review 2026-12-08: ausschließlich `msTools.Updater.0.10.4.nupkg` im Feed).

## Risikoakzeptanz

Für die beiden im Security-Scan gemeldeten Pakete besteht nach der
Aktualisierung keine dokumentierte Risikoakzeptanz mehr. Vor produktiven
Releases muss der Vulnerability-Check weiterhin erneut ausgeführt werden.
