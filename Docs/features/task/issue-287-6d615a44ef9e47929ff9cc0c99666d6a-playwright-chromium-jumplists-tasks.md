# Tasks: Vermeidung von Chromium-Jumplist-Artefakten bei automatisierten Browsern

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Verifikation | Matrix V1 bis V6 für Chromium-Revision 1255 (.NET, Playwright 1.65.2) ausführen | Offen | — |
| 2 | Verifikation | Matrix V1 bis V6 für Chromium-Revision 1234 (npm, Playwright 1.62.0) ausführen und die gestartete Revision bestätigen | Offen | — |
| 3 | Verifikation | Freigabe 1 (Wirksamkeit) anwenden und wirksamen Schalter festlegen | Offen | — |
| 4 | Verifikation | Nebenwirkungen von `--test-type` Teil A zusammen mit der Matrix bewerten (Quelltextverwendungen, Telemetrie, unterdrückte Hinweise, `navigator.webdriver`, User-Agent) und Freigabe 2 anwenden | Offen | — |
| 5 | Launch-Standard .NET | `ChromiumLauncher` mit `LaunchAsync` anlegen | Offen | — |
| 6 | Launch-Standard .NET | `ChromiumLauncher.LaunchPersistentContextAsync` für den Regressionstest ergänzen | Offen | — |
| 7 | Launch-Standard .NET | `PlaywrightBrowserFixture.InitializeAsync` auf `ChromiumLauncher.LaunchAsync` umstellen | Offen | — |
| 8 | Launch-Standard .NET | Schalter nach positiver Freigabe 2 in der Argumentliste von `ChromiumLauncher` verankern und Beleg dokumentieren | Offen | — |
| 9 | Launch-Standard JavaScript | `scripts/screenshots/chromium-launcher.js` mit `launchChromium` anlegen | Offen | — |
| 10 | Launch-Standard JavaScript | `generate-screenshots.js` auf `launchChromium` umstellen und direkten `playwright`-Import entfernen | Offen | — |
| 11 | Tests | `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` inkl. Hilfsmethode für den Bestandsvergleich in `ChromiumJumpListTests` schreiben (zuerst fehlschlagend) | Offen | — |
| 12 | Tests | `ChromiumLaunchScanner` nach den Regeln R1 bis R3 und R5 anlegen; Aufrufe über `ChromiumLauncher` von direkten Playwright-Aufrufen unterscheiden | Offen | — |
| 13 | Tests | `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` schreiben | Offen | — |
| 14 | Tests | `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` schreiben | Offen | — |
| 15 | Tests | `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` schreiben | Offen | — |
| 16 | Tests | `FindViolations_UnprotectedLaunch_IsReported` schreiben | Offen | — |
| 17 | Tests | `FindViolations_CentralLauncherUsage_IsNotReported` schreiben | Offen | — |
| 18 | Abnahme | Vollständige Browser-Suite unter Windows mit Bestandsvergleich von `CustomDestinations` ausführen | Offen | — |
| 19 | Abnahme | `generate-screenshots.js` unter Windows mit Bestandsvergleich ausführen und Bilder zurücksetzen | Offen | — |
| 20 | Abnahme | Je Stack einen Start mit `PWDEBUG=1` und Bestandsvergleich prüfen | Offen | — |
| 21 | Dokumentation | `Docs/testing.md` um den Launch-Standard ergänzen | Offen | — |
| 22 | Dokumentation | `Docs/screenshot-generation.md` um `chromium-launcher.js` ergänzen | Offen | — |
| 23 | Dokumentation | `Docs/help/os-interface-tests.md` um `ChromiumJumpListTests` ergänzen (Vergaben und Timeout-Inventar) | Offen | — |
| 24 | Dokumentation | Pflichtangaben für den PR gegen `staging` zusammenstellen | Offen | — |
| 25 | Testfehler Health | Ursachenanalyse T1 ausführen und Ergebnis im Plan festhalten | Offen | — |
| 26 | Testfehler Health | Optionalen Konstruktorparameter für das Anwendungsverzeichnis in `PluginManager` ergänzen (vorläufig, abhängig von T1) | Offen | — |
| 27 | Testfehler Health | `InitializeAsync_ShouldDiscoverExternalPluginFromApplicationBaseDirectory` auf ein eigenes Verzeichnis umstellen (vorläufig, abhängig von T1) | Offen | — |
| 28 | Testfehler Health | Reste im Test-Output löschen und Unit-Tests ohne `OsInterface` zweimal nacheinander fehlerfrei ausführen | Offen | — |
| 29 | Testfehler Plugin-Workspace | Ursachenanalyse T2 einschließlich `PluginIntegrityAppFixture` und `ImportPhotoAppFixture` als mögliche Mitverursacher ausführen und Ergebnis im Plan festhalten | Offen | — |
| 30 | Testfehler Plugin-Workspace | `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` schreiben (vorläufig, zuerst fehlschlagend) | Offen | — |
| 31 | Testfehler Plugin-Workspace | Erweiterungspunkt für das Startverzeichnis in `RezepteAppFixture` ergänzen (vorläufig, abhängig von T2) | Offen | — |
| 32 | Testfehler Plugin-Workspace | `PluginWorkspaceAppFixture` auf eine eigene Kopie des Publish-Verzeichnisses umstellen (vorläufig, abhängig von T2) | Offen | — |
| 33 | Testfehler Plugin-Workspace | Vollständige Browser-Suite dreimal nacheinander fehlerfrei ausführen | Offen | — |
| 34 | Abnahme | Neue Ausgangsbasis (Unit-Tests beider Lanes, Browser-Suite) vor der Jumplist-Änderung festhalten | Offen | — |
| 35 | Dokumentation | `Docs/testing.md` um die Regel zu Plugins in gemeinsamen Ausgabeordnern samt bestehenden Ausnahmen ergänzen | Offen | — |
| 36 | Testfehler Health | `InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot` auf ein eigenes Verzeichnis umstellen (vorläufig, abhängig von T1) | Offen | — |
| 37 | Abnahme | Vorher-Stand der Screenshots mit dem unveränderten `generate-screenshots.js` erzeugen, außerhalb des Repositories sichern und `Docs/screenshots/` zurücksetzen | Offen | — |
| 38 | Verifikation | Nebenwirkungen Teil B vor dem Einchecken des Schalters bewerten (Browser-Suite und Screenshots gegen die Ausgangsbasis) und Freigabe 2 anwenden | Offen | — |
| 39 | Launch-Standard JavaScript | Schalter nach positiver Freigabe 2 in der Argumentliste von `chromium-launcher.js` verankern und Beleg dokumentieren | Offen | — |
| 40 | Testfehler Plugin-Workspace | Entscheidung des Anwenders zu Scope-Ausschluss 7 einholen und im Plan vermerken | Offen | — |
| 41 | Abnahme | Überspringen der Browsertests ohne installiertes Chromium mit leerem `PLAYWRIGHT_BROWSERS_PATH` prüfen | Offen | — |
