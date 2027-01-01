# Tests und Qualitätssicherung

## Tests ausführen

```powershell
dotnet test
```

`Rezepte.Tests` deckt zentrale Services wie Benutzer, Kochbücher, Rezepte, Einstellungen und KI-Nutzung ab. `Rezepte.Tests.Browser` enthält Browser-/E2E-Tests (u. a. für den security.txt-Flow inklusive Admin-UI und öffentlichen Endpunkten).

## Test-Lanes

Umgebungssensitive Tests (Kindprozesse, Sockets, Playwright, externe Toolchains) sind über `[Trait("Category", "OsInterface")]` markiert und laufen in der CI getrennt von der deterministischen Lane: Die blockierende Lane führt `Rezepte.Tests` mit `Category!=OsInterface` aus, die best-effort-Lane führt `Rezepte.Tests.Browser` und die `OsInterface`-Teilmenge von `Rezepte.Tests` nicht-blockierend aus. Lokale `dotnet test`-Aufrufe ohne Filter führen unverändert alles aus — die Filter wirken nur in den Workflows.

```powershell
# Nur deterministische Tests (blockierende Lane)
dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category!=OsInterface"

# Nur umgebungssensitive Tests in Rezepte.Tests
dotnet test Rezepte.Tests/Rezepte.Tests.csproj --filter "Category=OsInterface"
```

Zur Kennzeichnung `Flaky`-markierter Tests, dem automatischen Einmal-Retry und den Analyzer-Skripten siehe [Umgebungssensitive Tests](help/os-interface-tests.md).

## Browser-Tests

Für Browser-Tests muss zusätzlich Playwright-Chromium installiert sein:

```powershell
dotnet build Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release
pwsh (Get-ChildItem Rezepte.Tests.Browser/bin/Release -Recurse -Filter playwright.ps1 | Select-Object -First 1 -ExpandProperty FullName) install --with-deps chromium
dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release --no-build
```

## Chromium-Launch-Standard (Jumplist-Vermeidung)

Jeder automatisierte Chromium-Start läuft über einen zentralen Launcher: `ChromiumLauncher` (`Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs`) für .NET, `chromium-launcher.js` (`scripts/screenshots/chromium-launcher.js`) für JavaScript. Beide setzen denselben Schalter, `--test-type`. Direkte Zugriffe auf `IPlaywright.Chromium`/`IBrowserType` bzw. direkte Imports von `playwright` außerhalb dieser beiden Dateien verhindert `ChromiumLaunchGuardTests` (`Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`); **neue Tests und Skripte müssen die zentralen Launcher verwenden**, sonst schlägt die blockierende Lane fehl.

Ohne diesen Schalter schreibt ein mit einem persistenten, nicht-privaten Profil gestarteter Chromium unter Windows eine Sprunglisten-Datei nach `%AppData%\Microsoft\Windows\Recent\CustomDestinations`. Für die eingesetzten Revisionen gilt:

- **Revision 1255** (`Microsoft.Playwright` 1.65.2, .NET-Browsertests): Laufzeit-verifiziert — ein voller Chromium mit persistentem Profil schrieb ohne Schalter zuverlässig eine neue, dem Profil zuordenbare Datei (3/3 Läufe), mit `--disable-custom-jumplist` weiterhin (1/1, bestätigt die Wirkungslosigkeit dieses Schalters), mit `--test-type` zuverlässig keine (3/3). Das Default-Headless-Shell-Profil und ein nicht-persistenter (privater) Kontext schrieben auch ohne Schalter keine Datei.
- **Revision 1234** (npm `playwright` 1.62.0, Screenshot-Skript): Nur zwei der sechs Matrixläufe wurden tatsächlich durchgeführt: ein voller Chromium mit persistentem Profil ohne Schalter (3/3 Läufe, je **eine** geladene Seite) und derselbe Start im neuen Headless-Modus ohne Schalter (1/1 Lauf); keiner davon erzeugte auf der zur Verifikation genutzten Maschine eine Sprunglisten-Datei. Weil der Plan vor dem reinen Quelltextbeleg mehrere geladene Seiten verlangt, wurde V1 zusätzlich mit **drei** nacheinander geladenen Seiten im selben persistenten Profil wiederholt (1 Lauf) — auch dabei entstand keine zuordenbare Datei. Die übrigen Matrixläufe (`--disable-custom-jumplist`, `--test-type`, V5 — der headed `launch`/`newContext`-Lauf, der den unter `PWDEBUG=1` verwendeten Startstellen entspricht — und Headless-Shell-Standardaufruf) wurden für diese Revision **nicht** ausgeführt. Die Wirksamkeit von `--test-type` stützt sich für diese Revision deshalb weiterhin auf den Chromium-Quelltext: `JumpListUpdater::IsEnabled()` liefert `false`, sobald `switches::kTestType` gesetzt ist (an Revision 1234s eigenem Chromium-Tag, 151.0.7922.34, geprüft — nicht am Tag von Revision 1255). Dass selbst der Mehrseiten-Lauf ohne Schalter keine Datei erzeugt, ist eine auf dieser Maschine bestätigte Messgrenze, kein Beleg dafür, dass Revision 1234 grundsätzlich keine Jumplist-Dateien schreibt.

`--disable-custom-jumplist` wird deshalb nirgends gesetzt (`ChromiumLaunchGuardTests` erzwingt das); der Schalter existiert im aktuellen Chromium-Quelltext nicht mehr. Für Revision 1255 ist seine Wirkungslosigkeit laufzeit-gemessen (siehe oben, 1/1 Lauf erzeugte trotz Schalter eine Datei); für Revision 1234 beruht das nur auf einer Zeichenkettensuche in der Binary (der Schalter kommt darin nicht vor), nicht auf einer eigenen Messung.

Geprüfte Nebenwirkungen von `--test-type`: keine Änderung von `navigator.webdriver`, User-Agent oder Browser-Version — laufzeit-gemessen für beide Revisionen identisch bestätigt, sowohl in der Headless-Shell als auch im vollen Chromium. Dokumentierte Effekte (u. a. übersprungene `StartPageService`-/Chromecast-Initialisierung, deaktivierte Hintergrundseiten-Erweiterungen, entspannte Shutdown-Prüfungen, geringfügig andere Exit-Codes) berühren keine Sicherheits-, Sandbox- oder CSP/Cookie-relevanten Prüfungen. Unterdrückte Hinweisleisten und Telemetrie wurden ebenfalls geprüft: `infobar_utils.cc` blendet mit `--test-type` an beiden Chromium-Tags einen Teil der Start-Hinweisleisten aus (für ein automatisiertes, nicht sichtbares Headless-Fenster folgenlos); eine Codesuche nach `switches::kTestType` im Hauptzweig fand keine Stelle, die dadurch Telemetrie einschaltet (einzige Auffälligkeit war RLZ ohne Verzögerung, das an beiden Tags nur in Chrome-Markenbuilds einkompiliert wird — Chrome for Testing ist kein solcher Build). Playwright selbst setzt `--test-type` bereits eigenständig für seine App-Fenster (`coreBundle.js`, 1.62.0 Zeile 33647, 1.65.2 Zeile 35593), sodass der zentrale Launch-Standard hier keinen grundsätzlich neuen Code-Pfad aktiviert, sondern ihn auf die profilbehafteten Starts ausweitet. `ChromiumJumpListTests` (Kategorie `OsInterface`, siehe [Umgebungssensitive Tests](help/os-interface-tests.md)) ist der Regressionstest dafür; er sollte nach jedem Playwright-Update unter Windows erneut laufen, weil ein neuer Chromium-Build die Wirkung ändern kann.

Ein einzelner vollständiger `PWDEBUG=1`-Start je Stack über den jeweiligen zentralen Launcher (nicht die volle Testsuite) wurde durchgeführt:

- **Revision 1255 (.NET, `Microsoft.Playwright` 1.65.2):** Ein `LaunchAsync`/`NewPageAsync`/`GotoAsync`/`CloseAsync`-Durchlauf mit `--test-type` pausiert unter `PWDEBUG=1` bei `goto` im Playwright Inspector und wartet auf eine Eingabe, wie es die Codestellen in `coreBundle.js` nahelegen. Nach dessen manuellem Schließen läuft die Seite normal weiter (12 s im zuletzt gemessenen Lauf) und der Browser schließt regulär (Exit-Code 0).
- **Revision 1234 (npm `playwright` 1.62.0, Screenshot-Skript):** Derselbe Durchlauf (`launch`/`newPage`/`goto`/`close`) über `chromium-launcher.js` pausiert unter `PWDEBUG=1` ebenfalls bei `goto` im Playwright Inspector. Auch hier läuft der Start nach dessen manuellem Schließen normal zu Ende; ein externer Timeout oder Kill ist nicht nötig.

Die beiden eingesetzten Playwright-Versionen verhalten sich bei `PWDEBUG=1` also gleich: Beide öffnen bei `goto` den Playwright Inspector und pausieren dort, bis er geschlossen wird. Für keine der beiden Revisionen ist das auf den tatsächlich gesetzten Schalter (`--test-type`) zurückzuführen — ein eigener Lauf ohne Schalter pausierte bei Revision 1255 ebenso. Bestandsvergleich: Für beide vollständigen Durchläufe war der Inhalt von `CustomDestinations` vor und nach dem Lauf identisch (Name, Größe, Zeit und Hash); es entstand keine neue, dem Testprofil zugeordnete Datei.

### Test-Plugins und gemeinsame Ausgabeordner

**Neue Tests dürfen keine Plugin-Verzeichnisse oder -Dateien in gemeinsam genutzte Ausgabeordner schreiben** — weder in `AppContext.BaseDirectory/plugins` eines Testprojekts noch in das gemeinsame Publish-Verzeichnis (`Rezepte.Web/bin/<Configuration>/<Tfm>/publish/plugins`). Unter Windows bleiben dort geladene Plugin-DLLs gesperrt, sodass Aufräumversuche scheitern und Reste nachfolgende Läufe beeinflussen können (siehe `PluginManager`, das für dieses Problem einen injizierbaren Parameter für das Anwendungsverzeichnis erhalten hat, und `PluginWorkspaceAppFixture`, die aus einer eigenen temporären Kopie des Publish-Verzeichnisses startet). Neue Tests verwenden stattdessen ein eigenes temporäres Verzeichnis.

Bestehende Ausnahme: `PluginIntegrityAppFixture` sowie `ImportPhotoAppFixture` (und die davon abgeleitete `PathBaseImportAppFixture`) schreiben weiterhin in das gemeinsame Publish-Verzeichnis. Das ist eine bewusste, vom Anwender bestätigte Scope-Entscheidung (Issue #287) und kein Zielzustand.

Alte Reste im Test-Output lassen sich bei Bedarf manuell entfernen, sobald kein Testlauf aktiv ist (Windows kann Verzeichnisse mit noch geladenen DLLs nicht löschen):

```powershell
Remove-Item -Recurse -Force Rezepte.Tests/bin/Release/net11.0/plugins
Remove-Item -Recurse -Force Rezepte.Web/bin/Release/net11.0/publish/plugins/Rezepte.E2E.*
```

## NuGet-Sicherheitscheck

Vor Pull Requests mit Paketänderungen sollte der vollständige transitive NuGet-Sicherheitscheck ausgeführt werden:

```powershell
dotnet list Rezepte.sln package --vulnerable --include-transitive
```

Der Check ist in der CI ein blockierendes Gate. Die aktuelle Auflösung und der Sicherheitsnachweis für die Dependencies stehen in [Docs/dependencies.md](dependencies.md); CI-Ablauf und Fehlerbehebung sind in [Docs/help/github-actions.md](help/github-actions.md) dokumentiert.

## Git-Hooks

Das Repository enthält unter `.githooks/` Git-Hooks, die automatisierte Qualitätsprüfungen vor jedem Commit und Push ausführen. Sie sperren direkte Änderungen auf `main` und `staging` und verhindern, dass unformatierter, unlokalisierter oder unzureichend dokumentierter Code eingecheckt wird.

Aktivierung nach dem Klonen:

```powershell
# Windows
install-hooks.cmd

# Linux/macOS
./install-hooks.sh
```

Das Skript führt `git config --local core.hooksPath .githooks` aus. Danach zeigt `git config --local core.hooksPath` auf `.githooks`.

`pre-commit` prüft gestagte Dateien u. a. mit `translation-check.py`, `csproj-xmldoc-check.py`, `razor-l10n-check.py`, `dotnet format --verify-no-changes` und `check-encoding.ps1 -Staged`. `pre-push` läuft repo-weit mit `no-notimplemented-check.py --all --strict`, `razor-usage-check.py --all --strict` und `enum-coverage-check.py --all --strict`.

`razor-l10n-check.py` meldet zusätzlich zu seinen ursprünglichen Prüfungen neu eingeführten unlokalisierten Text, ohne den dokumentierten Altbestand (`AGENTS.md`-Ausnahme A17) zu melden — dafür vergleicht es die gestagte Fassung je Datei mit ihrer `HEAD`-Fassung, umbenennungssicher; mit `--all` liefert es für diesen Altbestand statt einer Blockade nur einen Bericht (Exit 0), ein Verstoß gegen die ursprünglichen Regeln bleibt aber auch mit `--all` Exit 1. `translation-check.py` meldet fehlende Übersetzungsschlüssel unabhängig vom `HEAD`-Stand; es kennt keinen Altbestand und bleibt mit `--all` ebenso blockierend wie im gestagten Modus. Ungenutzte Schlüssel erkennt keines der beiden Skripte. Details, Beispiele und die `l10n-ignore: <Grund>`-Eskapierung stehen in [Docs/help/git-hooks/beschreibung.md](help/git-hooks/beschreibung.md) und [Docs/help/git-hooks/ablauf-technisch.md](help/git-hooks/ablauf-technisch.md).

Alle Projekte der Solution sind so konfiguriert, dass fehlende XML-Dokumentation öffentlicher Member als Build-Fehler behandelt wird (`<GenerateDocumentationFile>true</GenerateDocumentationFile>` und `<WarningsAsErrors>CS1591</WarningsAsErrors>`). UI-Texte in Razor-Komponenten werden über `IStringLocalizer<UiStrings>` aus `Rezepte.Web/Resources/UiStrings.resx` aufgelöst.

Details stehen in [Docs/help/git-hooks/index.md](help/git-hooks/index.md).
