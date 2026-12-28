# Plan-Review

## Ergebnis

**Status:** Offene Aufgaben vorhanden

Geprüft wurde `e8f9f77..HEAD` (Commits `ef85d6f`, `f9ff678`, `69f33a0`, `1f80047`) gegen `plan.md`. Der Kern ist umgesetzt: zentrale Launcher in beiden Technologien, Schalter `--test-type`, Guard-Test, Regressionstest, beide Testfehler-Korrekturen und die drei Dokumente. Offen sind Lücken in der Guard-Prüfung, unvollständige Verifikation und Abnahme sowie fehlende Dokumentation von Belegen und Analyseergebnissen.

Eigener Testlauf für dieses Review: `ChromiumLaunchGuardTests`, `HealthEndpoint*` und `PluginManagerTests` mit `--no-build` (Build von 08:18, nach dem letzten Commit): 72 bestanden, 0 fehlgeschlagen. Danach blieb kein Plugin-Verzeichnis im Test-Output zurück. Die Browser-Suite und das Screenshot-Skript wurden für das Review nicht erneut ausgeführt; dafür wurden vorhandene TRX-Dateien und Bestandslisten ausgewertet.

## Umgesetzte Planelemente

### Launch-Standard

- [x] `ChromiumLauncher` (statische Klasse, `internal`) — angelegt, `Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs`
- [x] Feld `Args` mit `--test-type` in `ChromiumLauncher` — vorhanden, Zeile 18
- [x] Methode `LaunchAsync(IPlaywright)` in `ChromiumLauncher` — vorhanden, Zeile 25; headless, kein `Channel`
- [x] Methode `LaunchPersistentContextAsync(IPlaywright, …, fullChromium)` in `ChromiumLauncher` — vorhanden, Zeile 44; Parameter für den vollen Chromium wie geplant
- [x] `PlaywrightBrowserFixture.InitializeAsync` — umgestellt, `PlaywrightBrowserFixture.cs` Zeile 38; Fehlerbehandlung und öffentliche Schnittstelle unverändert
- [x] `chromium-launcher.js` (CommonJS-Modul) mit `launchChromium` und `ARGS` — angelegt, `scripts/screenshots/chromium-launcher.js`
- [x] `generate-screenshots.js` — umgestellt, Zeilen 2 und 112; kein direkter `playwright`-Import mehr
- [x] Freigabe 1 angewendet, Schalter festgelegt — `Docs/testing.md`, Abschnitt „Chromium-Launch-Standard“ (Einschränkung für Revision 1234 siehe „Offene Aufgaben“)

### Guard- und Regressionstests

- [x] `ChromiumLaunchScanner` (statische Hilfsklasse) — angelegt, `Rezepte.Tests/TestHelpers/ChromiumLaunchScanner.cs` (R2 und R3 teilweise, siehe unten)
- [x] `ChromiumLaunchGuardTests` — angelegt, `Rezepte.Tests/Deployment/ChromiumLaunchGuardTests.cs`, ohne Kategorie `OsInterface`; bekannte Grenzen im Klassenkommentar genannt
- [x] `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` — vorhanden, Zeile 49; prüft, dass Dateien beider Technologien gefunden wurden
- [x] `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` — vorhanden, Zeile 99
- [x] `FindViolations_UnprotectedLaunch_IsReported` — vorhanden, Zeile 128; alle im Plan genannten Beispiele enthalten
- [x] `ChromiumJumpListTests` mit Kategorie `OsInterface` — angelegt, `Rezepte.Tests.Browser/ChromiumJumpListTests.cs`; Bestandsvergleich über Name, Größe, Änderungszeit und Hash, Zuordnung über den Profilnamen, Überspringen ohne Windows oder Chromium, Aufräumen nur eigener Dateien

### Testfehler T1 (Health)

- [x] `PluginManager`: optionaler Konstruktorparameter `applicationDirectory`, Standard `AppContext.BaseDirectory` — `PluginManager.cs` Zeilen 33 und 40; Verwendung in `GetPluginRoots`, Zeile 413
- [x] `InitializeAsync_ShouldDiscoverExternalPluginFromApplicationBaseDirectory` — eigenes Verzeichnis, `PluginManagerTests.cs` Zeile 65
- [x] `InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot` — eigenes Verzeichnis, Zeile 951; Assertions unverändert
- [x] `CreateServices` — reicht das Anwendungsverzeichnis durch, Zeile 1108
- [x] Health-Testfälle — bestehen (eigener Lauf); laut Commit `ef85d6f` auch in zwei vollständigen Läufen ohne Bereinigung dazwischen

### Testfehler T2 (Plugin-Workspace)

- [x] Erweiterungspunkt `ResolveStartDirectory` in `RezepteAppFixture` — Zeile 499, Standard ist das Publish-Verzeichnis
- [x] `PluginWorkspaceAppFixture` startet aus eigener Kopie — Zeilen 59 und 170; nur `Rezepte.Import.Plugins.*`, Laufzeitordner ausgenommen, `CleanupPluginArtifacts` entfernt, Kopie wird in `DisposeAsync` gelöscht
- [x] `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` — `PluginWorkspaceBrowserTests.cs` Zeile 114; legt das Test-Verzeichnis selbst an und startet keine zweite Anwendung
- [x] Ursache reproduziert und Behebung belegt — vorher: Lauf 1 58/58, Lauf 2 57/58 mit genau dem gemeldeten Fehler; nachher: drei Läufe je 59/59 (TRX in `Rezepte.Tests.Browser/TestResults`)
- [x] Je Testfehler ein eigener Commit; kein `Skip`, `Flaky`-Trait, Retry und keine abgeschwächte Assertion im Diff

### Abnahme und Dokumentation

- [x] Browser-Suite mit Schalter — drei Läufe je 60/60; Bestand von `CustomDestinations` vor und nach den Läufen identisch (69 Einträge)
- [x] `Docs/testing.md` — Launch-Standard (Zeile 35) sowie Regel zu Test-Plugins mit Ausnahmen und Aufräumanleitung (Zeile 48)
- [x] `Docs/screenshot-generation.md` — neues Modul (Zeile 17) und Pflicht zur Nutzung von `launchChromium` (Zeile 73)
- [x] `Docs/help/os-interface-tests.md` — Vergaben (Zeile 66) und Timeout-Inventar (Zeile 261)

### Scope-Ausschlüsse

- [x] 1 und 2 — kein Code zum Aufräumen fremder Profile oder Jumplists im Diff; der ursprüngliche Bestand (69 Einträge) ist nach allen Läufen unverändert
- [x] 3 — keine Absicherung fremder Browserstarts im Diff
- [x] 6 — keine Änderung an `package.json`, Projekt- oder Lockfiles
- [x] 7 — `PluginIntegrityAppFixture.cs`, `ImportPhotoAppFixture.cs` und `PathBaseImportAppFixture` unverändert

## Offene Aufgaben

### Code und Tests

- [ ] **Regel R2 in `ChromiumLaunchScanner`** — teilweise umgesetzt. Der Plan wertet jeden Empfänger außer `ChromiumLauncher` als Verstoß. `LaunchCallPattern` (Zeile 26) erkennt aber nur Empfänger, die direkt mit einem Bezeichner enden. Mit denselben Regex-Mustern nachgestellt, bleiben unerkannt:
  - `playwright["chromium"].LaunchAsync()` — der Indexer existiert in `Microsoft.Playwright` 1.65.2 und liefert `IBrowserType`; der Guard ist damit in einer Zeile umgehbar
  - `browserType!.LaunchAsync(new() { … })` und `browserType?.LaunchPersistentContextAsync(…)`
  - `GetBrowserType().LaunchAsync()`
- [ ] **Regel R3 in `ChromiumLaunchScanner`** — teilweise umgesetzt. `JavaScriptPlaywrightImportPattern` (Zeile 29) erkennt keine Importe mit Zeilenumbruch vor dem Paketnamen, keine Template-Literale und kein `import 'playwright'` ohne `from`.
- [ ] **Regel R4 in `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks`** — teilweise umgesetzt. Die Übergabe der Argumentliste an jeden Start wird für JavaScript gar nicht geprüft: Entfiele `args: ARGS` in `launchChromium`, bliebe der Test grün. Für .NET wird nur die feste Anzahl 2 geprüft; ein dritter Start ohne `Args` fiele nicht auf.
- [ ] **`FindViolations_CentralLauncherUsage_IsNotReported`** — teilweise umgesetzt. Das geplante Beispiel „unbeteiligter Code“ fehlt.
- [ ] **Beleg in den Launchern** — fehlt. Laut Plan nennt die XML-Dokumentation von `ChromiumLauncher` Zweck, Beleg und verworfenen Schalter, der Modulkommentar in `chromium-launcher.js` den Beleg. Vorhanden ist nur der Zweck. Suche nach `disable-custom-jumplist`, `JumpListUpdater`, `kTestType` und `1255` in beiden Dateien: kein Treffer.

### Verifikation und Abnahme

- [ ] **Matrix für Revision 1234 (JavaScript)** — teilweise umgesetzt. Dokumentiert sind nur V1 (dreimal) und V4 (einmal), beide ohne Jumplist. Für V2, V3, V5 und V6 liegt kein Ergebnis vor. Die Entscheidungsregel erlaubt den Rückzug auf den Quelltextbeleg erst nach Wartezeit **und mehreren geladenen Seiten**; das verwendete Prüfskript lädt nur eine Seite. Die Bestätigung, dass npm-Paket 1.62.0 tatsächlich Revision 1234 startet, ist nicht festgehalten.
- [ ] **Matrix für Revision 1255 (.NET)** — teilweise umgesetzt. V2 (`--disable-custom-jumplist`) lief einmal statt dreimal. V1 und V3 sind mit je 3/3 vollständig.
- [ ] **Nebenwirkungen Teil A** — teilweise umgesetzt. Telemetrie und unterdrückte Hinweise zu nicht unterstützten Schaltern sind weder im Commit `69f33a0` noch in `Docs/testing.md` bewertet. Der Vergleich von `navigator.webdriver`, User-Agent und Version ist nicht je Revision ausgewiesen; für Revision 1234 liegt kein Nachweis vor.
- [ ] **Screenshot-Vorher-Stand, Nebenwirkungen Teil B und Abnahme des Screenshot-Skripts** — teilweise umgesetzt. Das Skript bricht bei der Kalenderseite ab. Erzeugt und verglichen wurden 4 von 7 Bildern (`register`, `home`, `cookbooks`, `recipes`); `calendar`, `shopping-list` und `recipe-detail` fehlen. Das Pflichtszenario „läuft vollständig durch“ ist nicht erfüllt, Freigabe 2 wurde trotzdem erteilt. Zur Ursache siehe „Hinweise“.
- [ ] **Start mit `PWDEBUG=1` je Stack** — nicht nachgewiesen. Für .NET gibt es identische Bestandslisten vorher und nachher, für JavaScript nur eine Vorher-Liste. Weder Commits noch Dokumentation nennen ein Ergebnis (Suche nach `PWDEBUG`: kein Treffer).
- [ ] **Überspringen bei leerem `PLAYWRIGHT_BROWSERS_PATH`** — nicht nachgewiesen. Ein leeres Verzeichnis dafür wurde angelegt, ein Ergebnis ist nirgends festgehalten.

### Dokumentation

- [ ] **Analyseergebnis T1 im Plan** — fehlt. `plan.md` ist seit `e8f9f77` unverändert und bezeichnet die Ursache weiter als „noch nicht nachgewiesen“. Das Ergebnis steht nur in der Commit-Nachricht `ef85d6f`.
- [ ] **Analyse T2 einschließlich Mitverursacher** — teilweise umgesetzt. Die Hauptursache ist reproduziert (Commit `f9ff678`), aber nicht im Plan festgehalten. Zu den Analyseschritten 3 und 4 (vorab abgelegter Rest; gemeinsamer Lauf mit `ImportFileUploadTests` und `PluginIntegrityBrowserTests`) liegt kein Ergebnis vor.
- [ ] **Pflichtangaben für den PR gegen `staging`** — noch nicht zusammengestellt. Das ist Schritt 14 des Plans und im Ablauf erst nach den Reviews vorgesehen.

## Hinweise

- **Reihenfolge:** Zuerst die Guard-Lücken und die Belege in den Launchern schließen, danach die Läufe nachholen. So gelten die Abnahmeergebnisse für den endgültigen Stand.
- **Ursache des Skriptabbruchs:** Sie hängt vom Datum ab, nicht vom Schalter; das unveränderte Skript lieferte ebenfalls nur 4 Bilder. `DemoDataSeeder.SeedCalendarAsync` plant fünf Termine ab dem Folgetag, `Calendar.razor` zeigt nur den laufenden Monat, und das Skript wartet auf genau fünf Einträge. Am 27.12. liegt der fünfte Termin am 1. Januar. Dies ist aus dem Quelltext abgeleitet, nicht durch einen Lauf an einem anderen Datum bestätigt. Demnach lässt sich die Abnahme ab dem 1. Januar ohne Codeänderung nachholen. Eine Korrektur des Skripts steht nicht im Plan und braucht eine Entscheidung des Anwenders. Bis dahin gehört die Einschränkung in den PR.
- **Aussagen in `Docs/testing.md` zu Revision 1234:** „In keiner Variante (mit oder ohne Schalter)“ geht über die dokumentierten Läufe hinaus (nur V1 und V4). „In beiden eingesetzten Revisionen nachweislich wirkungslos“ stützt sich für 1234 nur auf die Zeichenkettensuche (B3), nicht auf eine Messung. Beides nachholen oder abschwächen.
- **Rot-Nachweise:** Dass `ChromiumJumpListTests`, die Guard-Tests und `ApplicationDirectory_…` vor der jeweiligen Änderung fehlschlugen, ist im Repository nicht dokumentiert. Für `ChromiumJumpListTests` ist V4 ohne Schalter (Revision 1255) ein gleichwertiger Beleg.
- **Rest des Verifikationslaufs:** In `%TEMP%\jumplist-verify-profiles` liegt noch das leere Verzeichnis `pwdebug-v5-1234`. Laut Scope-Klärung sind eigene Profilverzeichnisse zu entfernen.
- **Aufgabentabelle:** `…-playwright-chromium-jumplists-tasks.md` wurde aktualisiert: 25 Aufgaben erledigt, 16 offen.
