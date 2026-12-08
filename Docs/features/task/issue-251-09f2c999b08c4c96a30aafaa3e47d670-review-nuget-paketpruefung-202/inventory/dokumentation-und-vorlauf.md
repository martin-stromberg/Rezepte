# Abhängigkeitsdokumentation und Vorlauf

Reine Faktenerhebung aus Repository und GitHub; keine Bewertung oder Planung. Die externen GitHub-Fakten wurden per `gh` am 2026-12-08 gesichert: [github-facts.txt](test-results/github-facts.txt).

## Vorhandene Abhängigkeitsdokumentation

`Docs/dependencies.md` trägt den Stand `2026-11-24` (`Docs/dependencies.md:1-3`) und enthält folgende relevante Feststellungen:

- Frühere transitive Security-Befunde betrafen `SQLitePCLRaw.lib.e_sqlite3` `2.1.11` und `AngleSharp` `1.2.0`; die direkten Ursprungspakete wurden auf `Microsoft.EntityFrameworkCore.Sqlite` `11.0.0`, `bunit` `2.15.2` und direktes `AngleSharp` `1.10.5` aktualisiert (`Docs/dependencies.md:5-16`).
- Die dokumentierte Restore-Auflösung nutzt `SQLitePCLRaw.lib.e_sqlite3` `2.1.13` sowie `AngleSharp` `1.10.5`; der dokumentierte abschließende Vulnerability-Scan war befundfrei (`Docs/dependencies.md:17-21`).
- Paketstrategie: kein direkter Pin auf `SQLitePCLRaw.lib.e_sqlite3`; nach jedem direkten Update sind Restore, Build, Tests und Vulnerability-Scan für die gesamte Solution auszuführen; `NU1903` wird nicht projektseitig unterdrückt; der Security-Scan bleibt blockierend (`Docs/dependencies.md:23-28`).
- `Microsoft.*`-Direktreferenzen werden innerhalb der .NET-11-Linie einheitlich gehalten, aktuell `11.0.0`; der wöchentliche Review-Lauf soll Drift ausgleichen (`Docs/dependencies.md:30`).
- `Serilog.AspNetCore` ist `11.0.0`; die Sinks sind `Serilog.Sinks.Console` `6.1.1` und `Serilog.Sinks.File` `7.0.0` (`Docs/dependencies.md:31`).
- Der aktuelle Test-Stack ist `xunit.v3` `4.0.3`, `xunit.runner.visualstudio` `4.0.1`, `Microsoft.NET.Test.Sdk` `18.12.0`, `bunit` `2.15.2`, `AngleSharp` `1.10.5`, `coverlet.collector` `10.1.1`, `Microsoft.Playwright` `1.65.1`, `Moq` `4.21.0`, `FluentAssertions` `8.11.0` (`Docs/dependencies.md:33-40`).
- `Xunit.SkippableFact` wurde entfernt; Laufzeit-Skips verwenden `Assert.SkipUnless` aus `xunit.v3` (`Docs/dependencies.md:37-38`).
- `AngleSharp` bleibt bewusst auf `1.10.5`; ein Sprung auf `1.11.x` wurde wegen Binärkompatibilität zur bunit-Build-Basis unterlassen (`Docs/dependencies.md:39`).
- QuestPDF ist `2026.9.2`; die Font-Auflösung ist zentral in `Rezepte.Web/Configuration/QuestPdfConfiguration.cs` konfiguriert, mit gebündeltem Lato und deployter Noto-Emoji-Schrift (`Docs/dependencies.md:42-48`).
- `msTools.Updater` `0.10.4` enthält nur ein `lib/net10.0`-Asset, wird aber NuGet-konform für `net11.0` aufgelöst und ist in `Rezepte.Web`, `Rezepte.Tests` und `Rezepte.Updater.TestHost` bezogen (`Docs/dependencies.md:50-52`).

## Vorheriger NuGet-Review: Issue #227 und PR #230

Repository-Nachweis: `Docs/features/task-issue-227-dbc4120f07334ed8be42a585c6b7ddaf-review-nuget-paketpruefung-202-tasks.md`.

Fakten aus diesem Aufgabenprotokoll:

- Der damalige Lauf ermittelte 37 Referenzen und 28 Pakete (`Docs/features/task-issue-227-dbc4120f07334ed8be42a585c6b7ddaf-review-nuget-paketpruefung-202-tasks.md:7`).
- Er vereinheitlichte damalige `Microsoft.*`-Versionen auf `10.0.15` und aktualisierte Testpakete (`Docs/features/task-issue-227-dbc4120f07334ed8be42a585c6b7ddaf-review-nuget-paketpruefung-202-tasks.md:8-18`).
- Damalige Verifikation: Solution-Build ohne Warnungen/Fehler, `Rezepte.Tests` 774/774, `Rezepte.Tests.Browser` 35/35, Vulnerability-Scan befundfrei (`Docs/features/task-issue-227-dbc4120f07334ed8be42a585c6b7ddaf-review-nuget-paketpruefung-202-tasks.md:19-22`).
- `xunit.v3`/`bunit`/`AngleSharp` wurde als Folge-Issue #228 angelegt (`Docs/features/task-issue-227-dbc4120f07334ed8be42a585c6b7ddaf-review-nuget-paketpruefung-202-tasks.md:24`).
- PR #230 wurde gegen `staging` erstellt und enthielt den Analysebericht im Body (`Docs/features/task-issue-227-dbc4120f07334ed8be42a585c6b7ddaf-review-nuget-paketpruefung-202-tasks.md:25`).
- Die QuestPDF-Font-/Settings-Migration wurde als Folge-Issue #229 angelegt (`Docs/features/task-issue-227-dbc4120f07334ed8be42a585c6b7ddaf-review-nuget-paketpruefung-202-tasks.md:26`).

GitHub-Fakten (Nachweis: [github-facts.txt](test-results/github-facts.txt)):

- Issue #227 `[Review] NuGet-Paketprüfung – 2026-11-23` ist geschlossen, `closedAt=2026-11-24T03:09:44Z`.
- PR #230 `chore: Turnusmäßige NuGet-Paketprüfung — Updates und Drift-Vereinheitlichung (Issue #227)` ist gemergt, Base `staging`, `mergedAt=2026-11-24T02:58:20Z`, Merge-Commit `d90e0180af6dd034ee0502a7efa7e64b9d2b72a7`.
- Der PR-Body dokumentierte damals 24 Version-Bumps, Drift-Vereinheitlichung auf `10.0.15` und vier aufgeschobene Empfehlungen: `xunit`→`xunit.v3`, `bunit`→2.x + `AngleSharp`→1.10.x als Folge-Issue #228 sowie `QuestPDF`→2026.9.x als Folge-Issue #229.

## Aufgeschobene Folge-Issues #228 und #229

GitHub-Fakten (Nachweis: [github-facts.txt](test-results/github-facts.txt)):

- Issue #228 `Test-Stack-Migration: xunit.v3 + bunit 2.x (+ AngleSharp)` ist geschlossen, `closedAt=2026-11-27T09:52:03Z`.
- Issue #229 `QuestPDF 2026.9.x: Font-/Settings-Migration vor Update` ist geschlossen, `closedAt=2026-11-27T09:52:04Z`.

Der spätere Umsetzungsnachweis liegt im Repository unter `Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md`; die Datei beschreibt die .NET-11-Migration als gebündelt mit #228 und #229 (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:1`). Relevante Ist-Fakten daraus:

- `global.json` wurde mit SDK `11.0.100` angelegt; bewusst ohne `test.runner`, damit VSTest aktiv bleibt (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:5`).
- Die Projektdateien und `Directory.Build.props` wurden auf `net11.0` migriert (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:6-15`).
- Die damaligen `Microsoft.*`-Pakete wurden von `10.0.15` auf `11.0.0` angehoben; `QuestPDF` wurde auf `2026.9.2` angehoben (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:16-22`).
- Für #228 wurden `xunit` 2.9.3 durch `xunit.v3` 4.0.3 ersetzt, `Xunit.SkippableFact` entfernt sowie `bunit` `2.15.2` und `AngleSharp` `1.10.5` gesetzt (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:23-25`).
- Für #228 wurden die Browser- und bUnit-Codeverwendungen migriert; die VSTest-Lanes wurden mit 763/763 und 15/15 verifiziert (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:30-34`).
- Für #229 wurden Noto-Emoji-Font-Assets, `QuestPdfConfiguration`, Programmaufruf und PDF-Tests ergänzt (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:35-40`).
- `msTools.Updater` `0.10.4` wurde im .NET-11-Lauf bewusst behalten; Restore/Build verifizierten die Auflösung des `net10.0`-Assets (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:26`).
- Der damalige Gesamtverify verzeichnete `Rezepte.Tests` 778/778 und `Rezepte.Tests.Browser` 35/35, Formatverify grün, TWAE-Build 0/0 und befundfreien Vulnerability-Scan (`Docs/features/task-issue-233-a6a76b9511a848bcb7504e6cb9647419-net11-tasks.md:59`).

Zusätzliche GitHub-Fakten: Issue #233 `.NET11` ist geschlossen; PR #235 `feat: Migrate solution to .NET 11` ist gegen `staging` gemergt, `mergedAt=2026-11-24T19:31:00Z` ([github-facts.txt](test-results/github-facts.txt)).
