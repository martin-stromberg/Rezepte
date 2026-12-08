# Umsetzungsplan: Turnusmäßige NuGet-Paketprüfung

## Übersicht

Turnusmäßige Prüfung aller direkt referenzierten NuGet-Pakete der `Rezepte.sln` (11 Projekte, 36 `PackageReference`-Einträge, 27 Paket-IDs). Die Aktualitätsdaten wurden für diesen Plan am 2026-12-08 per `dotnet list Rezepte.sln package --outdated` gegen `nuget.org` und den lokalen Feed `lib/nuget` erhoben (Nachweis siehe Abschnitt „Paketbefund"). **Verbindlich ist jedoch die bei Ausführung erneut erhobene Lage (Umsetzungsschritt 1)** — der Planungsbefund dient als Erwartungswert und Entscheidungsvorlage, nicht als ausreichende Grundlage für Versionsänderungen. Es existieren unbedenklich erscheinende Patch-Updates (Risiko niedrig/mittel), deren Unbedenklichkeit vor der Umsetzung durch Release-Notes-/Changelog-/API-Vertragsprüfung zu belegen ist; sie werden — sofern die Erstprüfung sie bestätigt — in einem einzelnen Pull Request gegen `staging` umgesetzt. Betroffen sind ausschließlich `*.csproj`-Versionsangaben, `Docs/dependencies.md` sowie die Ergebnisartefakte PR-Body/Issue-Kommentar — keine Anwendungsklassen.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein direkt referenziertes NuGet-Paket (`PackageReference`) in den Projekten der `Rezepte.sln`; transitive Pakete nur bei Vulnerability-/Deprecation-Befund oder transitivem Konflikt durch ein direktes Update |
| Auslösende Ereignisse | Turnusmäßige (wöchentliche) Prüfung über `.github/workflows/review-nuget-packages.yml`; Ausgangsstand ist der aktuelle `staging`-Branch |
| Erwartete Wirkung | Ein PR gegen `staging` mit allen unbedenklichen Updates (Risiko niedrig/mittel) und dem Analysebericht im PR-Body; aufgeschobene Empfehlungen dokumentiert, Major-Update als Folge-Issue. Fallback: Bei Fehlen unbedenklicher Updates kein leerer PR, sondern Analysebericht als Issue-Kommentar (siehe Abschnitt „Alternativer Pfad") |
| Umgang mit fehlenden Objekten | `msTools.Updater` (lokaler Feed): keine Vergleichsdaten vorhanden → explizit „nicht bewertbar", keine Aktion. Pakete ohne auswertbare Quellen/Release Notes/Maintenance-Daten: „nicht bewertbar" statt geratener Risikoeinschätzung. Befunde aus `security-scan.yml` werden als Eingangsinformation genutzt, nicht dupliziert |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine npm-/GitHub-Actions-/SDK-/`TargetFramework`-Updates, kein CPM/Lockfile-Wechsel, keine generelle transitive Aktualisierung | Explizite Anforderung des Auftraggebers — damit durch den Auftraggeber bestätigt und nicht blockierend | bestätigt (2026-12-08) |
| 2 | `Serilog.Sinks.File` 8.0.0 (Major) wird nicht im PR umgesetzt | Laut Anforderung werden Major-Updates nicht im Turnus-PR umgesetzt, sondern dokumentiert/eskalieren als Folge-Issue — bewusster Ausschluss, keine offene Frage | bestätigt (2026-12-08) |
| 3 | `AngleSharp` bleibt auf 1.10.5 trotz verfügbarem 1.11.1 | Bestehende Projektentscheidung: dokumentierter Hold wegen Binärkompatibilität zur bunit-Build-Basis (`Docs/dependencies.md:39`) | bestätigt (2026-12-08) |
| 4 | Keine Anpassung des Issue-Templates in `.github/workflows/review-nuget-packages.yml` | Die Anforderung (`requirement.md:67`) führt dies ausdrücklich als **offenen** optionalen Punkt; es liegt **keine externe Bestätigung** vor. Festlegung allein aus dem Anforderungstext abgeleitet: Die Anpassung ist „nicht automatisch Teil der Aufgabe", daher wird sie in diesem Umsetzungs-PR **nicht** umgesetzt und lediglich als **optionaler Folgehinweis** im PR-Body erwähnt — nicht als bestätigte Nutzerentscheidung | prozessuale Festlegung, extern unbestätigt — nicht Teil dieses Umsetzungs-PRs |

## Paketbefund (erhoben am 2026-12-08 — Erwartungswert, bei Ausführung erneut zu verifizieren)

Quelle: `dotnet list Rezepte.sln package --outdated` gegen `nuget.org` + `lib/nuget` (Restore zuvor erfolgreich, alle Projekte auf dem neuesten Stand der Wiederherstellung). Vulnerability- und Deprecation-Scan des Inventory-Laufs (gleicher Tag) waren befundfrei: keine vulnerable, keine deprecated Pakete — weder direkt noch transitiv.

| Paket | Installiert | Neueste stabil | Update-Typ | Vulnerable/Deprecated | Risiko | Entscheidung |
|-------|-------------|----------------|------------|-----------------------|--------|--------------|
| `Serilog.AspNetCore` | 11.0.0 | 11.0.1 | Patch | nein/nein | mittel (Patch, produktionsrelevant) | **Aktualisieren im PR** — vorbehaltlich Release-Notes-Prüfung |
| `Serilog.Sinks.Console` | 6.1.1 | 6.1.2 | Patch | nein/nein | mittel (Patch, produktionsrelevant) | **Aktualisieren im PR** — vorbehaltlich Release-Notes-Prüfung |
| `Serilog.Sinks.File` | 7.0.0 | 8.0.0 | Major | nein/nein | hoch (Major-Sprung, Breaking-Change-Risiko nicht auswertbar) | **Aufschieben + Folge-Issue** |
| `xunit.v3` | 4.0.3 | 4.0.4 | Patch | nein/nein | niedrig (Test-only) | **Aktualisieren im PR** (in `Rezepte.Tests` und `Rezepte.Tests.Browser` synchron) — vorbehaltlich Release-Notes-Prüfung |
| `xunit.runner.visualstudio` | 4.0.1 | 4.0.2 | Patch | nein/nein | niedrig (Test-only) | **Aktualisieren im PR** (in beiden Testprojekten synchron) — vorbehaltlich Release-Notes-Prüfung |
| `Microsoft.Playwright` | 1.65.1 | 1.65.2 | Patch | nein/nein | niedrig (Test-only; Browser-Binaries werden in CI per `playwright.ps1` passend installiert) | **Aktualisieren im PR** — vorbehaltlich Release-Notes-Prüfung |
| `AngleSharp` | 1.10.5 | 1.11.1 | Minor | nein/nein | hoch im Projektkontext (dokumentierte Binärinkompatibilität zur bunit-Build-Basis, `Docs/dependencies.md:39`) | **Keine Aktion — Hold bleibt bestehen**, im Bericht begründet |
| `msTools.Updater` | 0.10.4 | nicht bewertbar | nicht bewertbar | nicht bewertbar (lokaler Feed, keine Vergleichsdaten; im Feed liegt ausschließlich `msTools.Updater.0.10.4.nupkg`) | nicht bewertbar | **Keine Aktion — als nicht bewertbar gekennzeichnet** |
| `Google.Cloud.Vision.V1` | 3.8.0 | 3.8.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell (.NET-11-Linie) |
| `Microsoft.EntityFrameworkCore.Design` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.EntityFrameworkCore.Sqlite` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.EntityFrameworkCore.InMemory` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.AspNetCore.Mvc.Testing` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.Extensions.Caching.Memory` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.Extensions.Caching.Abstractions` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.Extensions.Logging.Abstractions` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.Extensions.Logging` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.Extensions.Options` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.Extensions.Hosting` | 11.0.0 | 11.0.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `QuestPDF` | 2026.9.2 | 2026.9.2 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Microsoft.NET.Test.Sdk` | 18.12.0 | 18.12.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `FluentAssertions` | 8.11.0 | 8.11.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `Moq` | 4.21.0 | 4.21.0 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `bunit` | 2.15.2 | 2.15.2 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |
| `coverlet.collector` | 10.1.1 | 10.1.1 | kein Update | nein/nein | kein Update | Keine Aktion — aktuell |

Feststellungen zum Befund:

- **Kein Version-Drift:** Alle mehrfach referenzierten Pakete stehen projektübergreifend auf derselben Version (Inventory-Feststellung). Die Updates von `xunit.v3` und `xunit.runner.visualstudio` erfolgen synchron in beiden Testprojekten, damit kein neuer Drift entsteht. `coverlet.collector` hat ohnehin kein Update.
- **.NET-11-Linie:** Sämtliche `Microsoft.*`-/`System.*`-Pakete sind auf `11.0.0` und laut `dotnet list --outdated` ohne verfügbares stabiles Update innerhalb oder außerhalb der Linie — es gibt nichts zu vereinheitlichen und keine Linie zu vermischen.
- **Prereleases:** Keine der installierten Versionen ist ein Prerelease; Prerelease-Versionen werden daher nicht berücksichtigt.
- **Sicherheitsrelevante Major-Sprung-Situation:** Der Vulnerability-Scan ist befundfrei; die offene Frage 1 der Anforderung (Schwachstelle mit Major-Fix) ist für diese Instanz **nicht aktuell auslösend** und blockiert die Umsetzung nicht.
- **Vorläufigkeit der Risikoeinstufung:** Die Risikowerte „niedrig"/„mittel" der zur Aktualisierung vorgesehenen Pakete sind aus dem Update-Typ Patch abgeleitet und werden erst durch die Release-Notes-/Changelog-/API-Vertragsprüfung in Umsetzungsschritt 4 verbindlich. Bei Breaking Changes oder unklarem Risiko wird das jeweilige Update **nicht** umgesetzt.

## Verbindliches Vollständigkeitskriterium für den Analysebericht

Der Analysebericht (im PR-Body bzw. im alternativen Pfad als Issue-Kommentar) muss **alle** bei Ausführung ermittelten direkten Paket-IDs enthalten (Erwartungswert: 27; maßgeblich ist der in Umsetzungsschritt 1 erhobene Bestand). Jede Zeile muss folgende Pflichtspalten vollständig befüllen — der Platzhalter `—` ist in keiner Spalte zulässig:

| Spalte | Erlaubte Werte / Inhalt |
|--------|-------------------------|
| Paket-ID | Exakte ID aus `PackageReference` |
| Installierte Version | Version vor dem Update (bei umgesetzten Updates zusätzlich die Zielversion in der Spalte „Entscheidung" nennen) |
| Neueste relevante stabile Version | Neueste stabile Version laut `dotnet list --outdated`/NuGet, oder `nicht bewertbar` |
| Update-Typ | `Patch` / `Minor` / `Major` / `kein Update` / `nicht bewertbar` |
| Vulnerability-Status | `kein Befund` / konkreter Befund mit Advisory-ID / `nicht bewertbar` |
| Deprecation-Status | `nein` / `ja` inkl. Begründung und ggf. Nachfolgepaket / `nicht bewertbar` |
| Wartungsstatus | `aktiv` oder `fraglich`/`verwaist` mit Datum des letzten Releases und Repository-/Projektstatus, oder `nicht bewertbar` |
| Risiko | `niedrig` / `mittel` / `hoch` / `nicht bewertbar`; für Pakete ohne verfügbares Update verbindlich `kein Update` |
| Entscheidung | `aktualisiert` / `aufgeschoben` / `keine Aktion` mit Zielversion bzw. Grund |
| Kurze Begründung | Ein Satz je Zeile (z. B. „Patch, Test-only, Release Notes ohne Breaking Changes" oder „aktuell, kein stabiles Update verfügbar") |

Abnahme des Berichts: Bei der Umsetzung wird geprüft, dass die Tabelle alle ermittelten Paket-IDs enthält und jede Zeile alle Pflichtspalten mit erlaubten Werten befüllt hat; fehlt eine Angabe, ist der Bericht nicht vollständig und der PR wird nicht erstellt.

## Designentscheidungen

Keine — folgt bestehenden Mustern. Der Ablauf orientiert sich am dokumentierten Vorlauf (Issue #227/PR #230): Versionen direkt in den `*.csproj`-Dateien, Analysebericht im PR-Body, Folge-Issue für Major-Update.

## Programmabläufe

### A. Erneute Bestandsaufnahme, Recherche und Entscheidungsabgleich (vor jeder Versionsänderung)

1. **Paketbestand bei Ausführung erneut erheben** (gegen den aktuellen `staging`-Stand):
   - Alle direkten `PackageReference`-Einträge aus den `*.csproj`-Dateien der `Rezepte.sln` auslesen (inkl. `msTools.Updater` aus dem lokalen Feed `lib/nuget`).
   - `dotnet restore Rezepte.sln`, dann `dotnet list Rezepte.sln package --outdated`, `dotnet list Rezepte.sln package --vulnerable --include-transitive` und `dotnet list Rezepte.sln package --deprecated` ausführen und die Ausgaben als Text in den implementation-Nachweisen ablegen.
2. **Abgleich mit der Entscheidungstabelle (Paketbefund):**
   - Abweichungsregeln:
     - **Keine Abweichung** (gleiche Paketmenge, gleiche verfügbare Updates): Entscheidungstabelle gilt bestätigt, weiter mit Schritt A.3.
     - **Neue oder entfallene Paket-IDs, neue Updates, neue Vulnerability-/Deprecation-Befunde:** Entscheidungstabelle anpassen, bevor irgendeine Version geändert wird. Neue Patch-/Minor-Updates werden denselben Regeln unterworfen (Release-Notes-Prüfung, Risiko-Klassifikation); neue Major-Updates werden aufgeschoben und dokumentiert. Ein neuer Vulnerability-Befund, der einen Major-Sprung erfordert, wird nicht im Turnus-PR umgesetzt, sondern im Bericht eskaliert.
     - **Befund fundamental anders** (z. B. massenhafte neue Updates, Security-Befund mit unklarer Tragweite, Paketquellen nicht erreichbar): Umsetzung abbrechen, Befund als Issue-Kommentar an Issue #251 dokumentieren, keine Versionsänderungen.
3. **Ergänzende Schwachstellenrecherche (zusätzlich zum `dotnet list`-Scan):**
   - Für jede direkte Paket-ID die GitHub Advisory Database bzw. OSV abfragen, z. B. über die OSV-API (`POST https://api.osv.dev/v1/query` mit `package.name` + `ecosystem: NuGet`) oder die GitHub-Advisory-Datenbank-Abfrage (`/advisories?ecosystem=nuget`) — Paket für Paket oder als Batch-Query.
   - Ergebnis je Paket (`kein Befund` bzw. Advisory-ID(n) mit Schweregrad) erfassen und als Artefakt (Text/Tabelle mit Abrufdatum) in den implementation-Nachweisen und — in Kurzform als Vulnerability-Status-Spalte — im Analysebericht dokumentieren. Treffer auf installierten Versionen werden wie ein Scan-Befund behandelt (siehe Abweichungsregeln).
4. **Wartungs-/Upstream-Recherche für direkte Pakete:**
   - Je Paket: Datum des letzten Releases (NuGet-Versionsliste/Versionshistorie), Repository-/Projektstatus (verlinktes Repository auf nuget.org; letzte Commit-/Release-Aktivität, soweit ohne großen Aufwand auswertbar), Deprecation-Hinweise bzw. empfohlene Nachfolgepakete.
   - Ergebnis je Paket als `aktiv` / `fraglich` / `verwaist` / `nicht bewertbar` klassifizieren. Pakete ohne auswertbare Daten (insbesondere `msTools.Updater`) werden ausdrücklich als `nicht bewertbar` gekennzeichnet — kein Raten.
   - Nachweis: Tabelle mit letztem Release-Datum und Quelle (URL) je Paket in den implementation-Nachweisen; Wartungsstatus-Spalte im Analysebericht.
5. **Release-Notes-/Changelog-/API-Vertragsprüfung je zur Umsetzung vorgesehenem Update** — verbindlich für `Serilog.AspNetCore` (→ 11.0.1), `Serilog.Sinks.Console` (→ 6.1.2), `xunit.v3` (→ 4.0.4), `xunit.runner.visualstudio` (→ 4.0.2), `Microsoft.Playwright` (→ 1.65.2) sowie für jedes weitere Update, das der Abgleich in Schritt A.2 neu hinzufügt:
   - Quellen je Paket: GitHub-Releases/Changelog des verlinkten Repositories bzw. NuGet-Release-Notes des Pakets; je Paket das Ergebnis festhalten: `keine Breaking Changes/Verhaltensänderungen erkennbar` mit Quellen-URL, oder Fundstellen.
   - Entscheidungsregel: Bei Breaking Changes, relevanten Verhaltensänderungen oder **unklarem Risiko** (keine auswertbaren Release Notes) wird das betroffene Update **nicht** umgesetzt, sondern im Bericht als aufgeschoben mit Begründung dokumentiert. Die Einordnung niedrig/mittel wird erst durch diesen Schritt verbindlich.
   - Nachweis: Tabelle „Paket — geprüfte Versionen — Quelle(n) — Ergebnis — Entscheidung" in den implementation-Nachweisen und als Kurzbegründung im Analysebericht.

### B. Paketaktualisierung und Verifikation (nur für bestätigte unbedenkliche Updates)

1. Versionsangaben in den `*.csproj`-Dateien gemäß der nach Abschnitt A bestätigten/angepassten Entscheidungstabelle anheben (Erwartungswert bei unveränderter Lage):
   - `Rezepte.Web/Rezepte.Web.csproj`: `Serilog.AspNetCore` → `11.0.1`, `Serilog.Sinks.Console` → `6.1.2`
   - `Rezepte.Tests/Rezepte.Tests.csproj`: `xunit.v3` → `4.0.4`, `xunit.runner.visualstudio` → `4.0.2`
   - `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj`: `xunit.v3` → `4.0.4`, `xunit.runner.visualstudio` → `4.0.2`, `Microsoft.Playwright` → `1.65.2`
2. `dotnet restore Rezepte.sln` — muss ohne Fehler und ohne transitive Konflikte durchlaufen.
3. `dotnet build Rezepte.sln --configuration Release --no-restore -p:TreatWarningsAsErrors=true` — 0 Warnungen, 0 Fehler, keine neuen Warnungen (insb. keine `NU1603`/Updater-Auflösungswarnungen).
4. `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category!=OsInterface"` — alle Tests bestanden (Baseline: 895 bestanden, 0 fehlgeschlagen, 2 Windows-bedingt übersprungen).
5. `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --configuration Release --no-build --filter "Category=OsInterface"` — 15/15.
6. `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj --configuration Release --no-build` — 58/58 (relevant, weil `Microsoft.Playwright` und die xunit-Testinfrastruktur aktualisiert werden und `Serilog.AspNetCore` den Anwendungsstart betrifft; ggf. vorher Playwright-Chromium über das erzeugte `playwright.ps1` aktualisieren).
7. `dotnet list Rezepte.sln package --vulnerable --include-transitive` und `dotnet list Rezepte.sln package --deprecated` — befundfrei.
8. `Docs/dependencies.md` aktualisieren: neue Serilog-/Test-Stack-Versionen, Stand-Datum, Befund des Laufs (AngleSharp-Hold, `msTools.Updater` nicht bewertbar, `Serilog.Sinks.File` 8.0.0 aufgeschoben).
9. Analysebericht gemäß dem verbindlichen Vollständigkeitskriterium (siehe eigenen Abschnitt) erstellen und in den PR-Body aufnehmen; Vollständigkeit prüfen (alle Paket-IDs, alle Pflichtspalten, erlaubte Werte).
10. Folge-Issue für `Serilog.Sinks.File` 7.0.0 → 8.0.0 (Major) anlegen: Breaking Changes aus Release Notes ermitteln, Migration prüfen.
11. Einzelnen PR gegen `staging` erstellen; Commit-Message mit `Closes #251` (Issue-Nummer vor Commit verifizieren). PR-Body enthält zusätzlich den **optionalen Folgehinweis** zur Issue-Template-Frage (ausdrücklich als unbestätigt/optional gekennzeichnet, nicht als Nutzerentscheidung).

Beteiligte Artefakte: `Rezepte.Web/Rezepte.Web.csproj`, `Rezepte.Tests/Rezepte.Tests.csproj`, `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj`, `Docs/dependencies.md`

### C. Alternativer Pfad: keine unbedenklichen Updates

Falls der Abgleich in Abschnitt A ergibt, dass **keine** unbedenklichen Updates vorliegen (keine Updates verfügbar, alle Updates nach Release-Notes-Prüfung risikoreich/unklar oder aufgeschoben), wird **kein leerer PR** erstellt. Stattdessen:

1. `Docs/dependencies.md` und `*.csproj` bleiben unverändert.
2. Der vollständige Analysebericht gemäß Vollständigkeitskriterium wird als **Kommentar an Issue #251** veröffentlicht (`gh issue comment 251`), ergänzt um eine kurze Begründung, warum kein PR erstellt wurde (z. B. „keine unbedenklichen Updates vorhanden; alle verfügbaren Updates aufgeschoben, siehe Tabelle").
3. Aufgeschobene Empfehlungen und ggf. Folge-Issues (z. B. `Serilog.Sinks.File`-Major) werden im Kommentar dokumentiert/verlinkt.
4. Abschluss der Aufgabe ohne PR.

## Neue Klassen

Keine.

## Änderungen an bestehenden Klassen

Keine — Wartungs-/Betriebsaufgabe ohne Anwendungscodeänderung.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine.

## Konfigurationsänderungen

Keine. Die Paketquellen (`nuget.org`, `lib/nuget`) bleiben unverändert.

## Seiteneffekte und Risiken

- **Geänderte Paketlage zwischen Planung und Umsetzung:** Die Entscheidungstabelle des Plans ist ein Erwartungswert; Umsetzungsschritt A.1/A.2 gleicht die tatsächliche Lage erneut ab und passt Entscheidungen an oder bricht ab. Damit ist die Aktualität verbindlich abgesichert.
- **Playwright-Browser-Version:** `Microsoft.Playwright` 1.65.1 → 1.65.2 kann eine neue Browser-Revision erwarten. Lokal muss ggf. `playwright.ps1 install chromium` erneut laufen; in CI geschieht das automatisch in der Browser-Lane. Risiko nach Release-Notes-Prüfung niedrig, wird durch Browser-Testlauf verifiziert.
- **Serilog-Verhaltensänderung:** Patch-Updates produktionsrelevanter Logging-Pakete; die Release-Notes-Prüfung (A.5) ist der fachliche Nachweis, der vollständige Testlauf inkl. Browser-Suite (Anwendungsstart mit echtem Serilog-Setup) der technische.
- **`msTools.Updater`:** Fehlende Vergleichsdaten bleiben ein strukturelles Risiko (kein automatisierbarer Aktualitätscheck möglich); wird im Bericht transparent gemacht, siehe offener Punkt 2.
- **Transitive Konflikte:** Nicht erwartet (nur Patch-Updates); Restore in Schritt B.2 ist der Nachweis.
- **Lizenzrisiken:** Keine neuen Drittanbieter-Pakete, keine Major-Versionswechsel im PR — keine absehbaren Lizenzänderungen. Patch-Updates ändern typischerweise keine Lizenz; die endgültige Lizenzprüfung erfolgt ohnehin in `/license-check`.

## Umsetzungsreihenfolge

1. **Erneute Bestandsaufnahme und Entscheidungsabgleich**
   - Voraussetzungen: keine
   - Beschreibung: A.1 und A.2 — Paketbestand, `--outdated`-, `--vulnerable`-, `--deprecated`-Scans gegen den aktuellen `staging`-Stand erheben, Ausgaben als implementation-Nachweise ablegen, mit der Entscheidungstabelle abgleichen und ggf. anpassen/abbrechen gemäß Abweichungsregeln
   - Nachweis: Scan-Ausgaben + dokumentiertes Abgleichsergebnis

2. **Ergänzende Advisory-Recherche**
   - Voraussetzungen: Schritt 1
   - Beschreibung: A.3 — GitHub Advisory Database/OSV-Abfrage je direkter Paket-ID; Ergebnis-Tabelle mit Abrufdatum als implementation-Nachweis; Treffer lösen die Abweichungsregeln aus
   - Nachweis: Advisory-Ergebnistabelle (Quelle, Datum, je Paket Befund/kein Befund)

3. **Wartungs-/Upstream-Recherche**
   - Voraussetzungen: Schritt 1
   - Beschreibung: A.4 — letztes Release, Repository-/Projektstatus, Deprecation/Nachfolgepakete je direktem Paket; Klassifikation `aktiv`/`fraglich`/`verwaist`/`nicht bewertbar`
   - Nachweis: Wartungs-Tabelle mit Quellen-URLs in den implementation-Nachweisen

4. **Release-Notes-/Changelog-/API-Vertragsprüfung der Update-Kandidaten**
   - Voraussetzungen: Schritt 1 (bestätigte/angepasste Update-Liste)
   - Beschreibung: A.5 — für `Serilog.AspNetCore`, `Serilog.Sinks.Console`, `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.Playwright` (sowie ggf. neu hinzugekommene Kandidaten) Release Notes/Changelogs auswerten; bei Breaking Changes oder unklarem Risiko Update aus der Umsetzungsliste streichen und als aufgeschoben dokumentieren. Erst nach diesem Schritt ist die Risikoeinstufung verbindlich.
   - Nachweis: Tabelle „Paket — Quelle(n) — Ergebnis — Entscheidung" in den implementation-Nachweisen

5. **Entscheidung PR-Pfad oder alternativer Pfad**
   - Voraussetzungen: Schritte 1–4
   - Beschreibung: Liegt mindestens ein bestätigtes unbedenkliches Update vor → weiter mit Schritt 6 (PR-Pfad). Andernfalls → alternativer Pfad C: Analysebericht als Kommentar an Issue #251 mit Begründung, Abschluss ohne PR
   - Nachweis: Dokumentierte Verzweigungsentscheidung

6. **Versionsangaben in den drei `*.csproj`-Dateien anheben**
   - Voraussetzungen: Schritte 1–5 (PR-Pfad), Update-Liste durch Schritt 4 bestätigt
   - Beschreibung: `Serilog.AspNetCore` → `11.0.1` und `Serilog.Sinks.Console` → `6.1.2` in `Rezepte.Web/Rezepte.Web.csproj`; `xunit.v3` → `4.0.4` und `xunit.runner.visualstudio` → `4.0.2` in `Rezepte.Tests/Rezepte.Tests.csproj` und `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj` jeweils synchron; `Microsoft.Playwright` → `1.65.2` in `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj` — jeweils nur für in Schritt 4 freigegebene Updates

7. **Restore und Release-Build verifizieren**
   - Voraussetzungen: Schritt 6
   - Beschreibung: `dotnet restore Rezepte.sln`, danach `dotnet build Rezepte.sln --configuration Release --no-restore -p:TreatWarningsAsErrors=true`; Erwartung: 0 Warnungen, 0 Fehler, keine neuen Warnungen gegenüber Inventory-Baseline

8. **Testläufe verifizieren**
   - Voraussetzungen: Schritt 7; lokal ggf. Playwright-Chromium-Installation per `playwright.ps1` für die Browser-Suite
   - Beschreibung: deterministische Lane, OsInterface-Teilmenge und Browser-Suite wie in den Programmabläufen beschrieben; Erwartung: keine neuen Fehlschläge gegenüber Baseline (895/0/2, 15/15, 58/58)

9. **Vulnerability- und Deprecation-Scan nach den Updates**
   - Voraussetzungen: Schritt 7
   - Beschreibung: `dotnet list Rezepte.sln package --vulnerable --include-transitive` und `--deprecated`; Erwartung: befundfrei

10. **`Docs/dependencies.md` aktualisieren**
    - Voraussetzungen: Schritte 6–9 (verifizierte Versionen)
    - Beschreibung: Versionen von `Serilog.AspNetCore`/`Serilog.Sinks.Console`/`xunit.v3`/`xunit.runner.visualstudio`/`Microsoft.Playwright` eintragen, Stand-Datum anheben, Befunde des Laufs dokumentieren (AngleSharp-Hold unverändert, `Serilog.Sinks.File` 8.0.0 aufgeschoben, `msTools.Updater` nicht bewertbar)

11. **Folge-Issue für `Serilog.Sinks.File` 8.0.0 anlegen**
    - Voraussetzungen: keine
    - Beschreibung: Issue mit Aufgabe, Release Notes/Breaking Changes von `Serilog.Sinks.File` 8.0.0 auszuwerten und die Migration durchzuführen; Verweis im PR-Body

12. **Analysebericht erstellen und PR gegen `staging` eröffnen**
    - Voraussetzungen: Schritte 6–11
    - Beschreibung: Analysebericht gemäß Vollständigkeitskriterium (alle Paket-IDs, alle Pflichtspalten, erlaubte Werte, kurze Begründung je Zeile) in den PR-Body; Commit-Message mit `Closes #251` (Issue-Nummer vorher per `gh issue list` verifizieren); aufgeschobene Empfehlungen, Verweis auf das Folge-Issue und den optionalen, ausdrücklich unbestätigten Folgehinweis zur Issue-Template-Frage aufnehmen; PR-Checks per `gh pr checks --watch --fail-fast` überwachen

## Tests

### Neue Tests

Keine — die Anforderung ist eine Wartungsaufgabe ohne Verhaltensänderung; die bestehenden Suiten dienen als Regressionsnachweis.

### Betroffene bestehende Tests

Keine. Es werden keine Signaturen, Verhalten oder Datenstrukturen der Anwendung geändert.

### E2E-Tests (primärer Funktionsnachweis)

Keine neuen E2E-Tests erforderlich: Die Anforderung berührt keinen Benutzerfluss — es gibt keine neue oder geänderte Benutzerinteraktion. Die bestehende Browser-Suite (`Rezepte.Tests.Browser`, 58 Tests) wird als Regressionsnachweis vollständig ausgeführt, weil mit `Microsoft.Playwright` und den xunit-Paketen die Testinfrastruktur selbst und mit `Serilog.AspNetCore` der produktive Anwendungsstart betroffen sind. Ein bloßer Verzicht auf die Browser-Lane wäre hier nicht begründbar, da genau diese Pakete aktualisiert werden.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: unbedenkliche Updates im PR | Turnus-Review (Issue #251) | `staging`-Stand mit veralteten Patch-Versionen; alle Paketquellen erreichbar | Erneute Bestandsaufnahme + Abgleich → Advisory-/Wartungs-/Release-Notes-Recherche → Versionsangaben anheben → restore → Release-Build → alle drei Test-Lanes → vulnerable-/deprecated-Scan → PR gegen `staging` mit Analysebericht | PR mit den freigegebenen Paket-Versionserhöhungen in 3 Projekten; Build 0 Warnungen/0 Fehler; Tests ohne neue Fehlschläge (Baseline 895/0/2, 15/15, 58/58); Scan befundfrei; CI-Checks grün | Lokale Kommando-Ausgaben + grüne PR-Checks (`pr-staging-ci.yml`: static-checks inkl. Security-Gate, build-and-test, browser-tests best-effort) |
| 2 | Major-Update nicht im PR | Analysebefund `Serilog.Sinks.File` 8.0.0 | installiert 7.0.0 | Bewertung als Risiko hoch → Dokumentation im PR-Body + Folge-Issue | Folge-Issue existiert und ist im PR-Body verlinkt; `Serilog.Sinks.File` bleibt auf 7.0.0 | PR-Body + `gh issue list` |
| 3 | Nicht bewertbares Paket | Analysebefund `msTools.Updater` | lokaler Feed enthält nur 0.10.4, keine externe Quelle | Keine Versionsänderung; Kennzeichnung „nicht bewertbar" mit Begründung im Bericht (Aktualität, Wartung, Release Notes) | Analysebericht weist `msTools.Updater` explizit als nicht bewertbar aus statt eine Risikoeinschätzung zu raten | PR-Body |
| 4 | Scan-Befund nach Updates | Vulnerability-/Deprecation-Scan | Updates angewendet | `dotnet list package --vulnerable --include-transitive` / `--deprecated` | Befundfrei; andernfalls wird das verursachende Update aus dem PR entfernt und als aufgeschoben dokumentiert | Scan-Ausgabe im Verifikationsprotokoll |
| 5 | Erste Bestandsaufnahme weicht vom Planbefund ab | Umsetzungsschritt 1 (erneute Erhebung) | z. B. neue Updates, neue Befunde, geänderte Paketmenge seit 2026-12-08 | Abgleich mit Entscheidungstabelle; Anpassung der Entscheidungen vor jeder Versionsänderung; bei fundamentaler Abweichung Abbruch mit Issue-Kommentar | Keine Versionsänderung auf veralteter Datenbasis; angepasste Entscheidungen sind im Analysebericht nachvollziehbar | Scan-Ausgaben + dokumentiertes Abgleichsergebnis in den implementation-Nachweisen |
| 6 | Keine unbedenklichen Updates vorhanden | Umsetzungsschritt 5 (Verzweigungsentscheidung) | Erneute Lage ergibt keine freigegebenen Updates (nichts verfügbar oder alle risikoreich/unklar/aufgeschoben) | Alternativer Pfad C: kein PR; Analysebericht als Kommentar an Issue #251 mit kurzer Begründung | Kein leerer PR existiert; Issue #251 enthält den vollständigen Analysebericht gemäß Vollständigkeitskriterium und die Begründung | `gh issue view 251 --comments` |
| 7 | Release-Notes-Prüfung entlarvt Risiko | Umsetzungsschritt 4 | Update-Kandidat zeigt Breaking Changes oder nicht auswertbare Release Notes | Update wird nicht umgesetzt, sondern als aufgeschoben mit Begründung und Quelle dokumentiert | Die fragliche Paketversion bleibt unverändert; Bericht enthält Entscheidung `aufgeschoben` mit Begründung und Quellenangabe | implementation-Nachweise + PR-Body/Issue-Kommentar |
| 8 | Analysebericht vollständig | Umsetzungsschritt 12 | Bericht erstellt | Prüfung: alle ermittelten Paket-IDs enthalten; alle Pflichtspalten (installierte Version, neueste relevante stabile Version, Update-Typ, Vulnerability-/Deprecation-/Wartungsstatus, Risiko aus {niedrig, mittel, hoch, nicht bewertbar, kein Update}, Entscheidung, kurze Begründung) je Zeile befüllt; kein `—`-Platzhalter | Bericht erfüllt das Vollständigkeitskriterium; andernfalls wird der PR nicht erstellt | Sichtprüfung PR-Body bzw. Issue-Kommentar gegen das Vollständigkeitskriterium |

## Offene Punkte

Es bestehen keine unbestätigten Scope-Ausschlüsse und keine entscheidungsblockierenden offenen Punkte mehr. Die folgenden Einträge sind sämtlich **nicht blockierend / entschieden** und dienen als Dokumentation bzw. als künftige Prozessverbesserungen:

| # | Punkt | Status | Festlegung / Hinweis |
|---|-------|--------|----------------------|
| 1 | Schwachstelle, deren Fix einen Major-Sprung erfordert: sofort umsetzen oder eskalieren? | nicht blockierend / entschieden — in dieser Instanz nicht auslösend | Der Vulnerability-Scan ist befundfrei; die Bedingung tritt nicht ein, daher ist keine Nutzerentscheidung erforderlich und nichts blockiert. Als künftige Prozessverbesserung empfohlen: Sicherheit priorisieren, d. h. sicherheitsrelevante Major-Updates in einem dedizierten PR (nicht im Turnus-PR) zeitnah umsetzen. Tritt der Fall bei der erneuten Erhebung doch ein, gilt: nicht im Turnus-PR umsetzen, im Bericht eskalieren. |
| 2 | Wie werden neue `msTools.Updater`-Versionen in `lib/nuget` bereitgestellt und geprüft? | nicht blockierend / entschieden — für diese Instanz exakt wie von der Anforderung verlangt behandelt | Mangels Vergleichsdaten ist das Paket nicht bewertbar; das ist die von der Anforderung vorgegebene Behandlung und keine Implementierungsblockade. Künftige Prozessverbesserung: Beim Paket-Eigentümer (Softwareschmiede) einen Release-Prozess etablieren, der neue `.nupkg`-Versionen in `lib/nuget` legt; bis dahin bleibt die Aktualitätsbewertung ausgesetzt. |
| 3 | Ein PR oder Gruppierung nach Bereich? | nicht blockierend / entschieden | Ein einzelner PR ist durch die Anforderung als Standard vorgegeben und wegen des kleinen Umfangs (6 Versionserhöhungen in 3 Projekten, alles Patch-Updates) ausreichend, überschaubar und gemeinsam reviewbar. |
| 4 | Soll das Issue-Template in `.github/workflows/review-nuget-packages.yml` an die präzisierte Fassung angeglichen werden? | **extern unbestätigt — ausdrücklich offene Frage der Anforderung; nicht Teil dieses Umsetzungs-PRs** | Die Anforderung (`requirement.md:67`) führt dies als offenen optionalen Punkt und stellt klar, dass eine Anpassung nicht automatisch Teil der Aufgabe ist. Es liegt keine Nutzerentscheidung vor. Konsequenz für diesen Lauf: keine Template-Änderung im PR; lediglich ein als optional und unbestätigt gekennzeichneter Folgehinweis im PR-Body. Es wird nicht als bestätigte Nutzerentscheidung dargestellt. |
| 5 | Gilt die „nicht bewertbar"-Regel als verbindliche Festlegung? | nicht blockierend / entschieden — verbindlich | Die „nicht bewertbar"-Regel ist verbindlich und in diesem Plan in der Scope-Klärung, im Vollständigkeitskriterium und im Akzeptanzszenario 3 verankert. |
