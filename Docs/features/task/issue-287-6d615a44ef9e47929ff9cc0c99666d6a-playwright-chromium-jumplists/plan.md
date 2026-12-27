# Umsetzungsplan: Vermeidung von Chromium-Jumplist-Artefakten bei automatisierten Browsern

## Übersicht

Beide Chromium-Startstellen des Repositories (`PlaywrightBrowserFixture` in .NET, `generate-screenshots.js` in JavaScript) starten Chromium künftig nur noch über je einen zentralen Launcher mit demselben fachlichen Launch-Standard. Primärer Schalter-Kandidat ist `--test-type`. Er wird erst verankert, wenn ein kontrollierter Windows-Vergleich mit Positivkontrolle die Wirksamkeit belegt **und** die Nebenwirkungen als akzeptabel bewertet sind. Ein Guard-Test in der blockierenden CI-Lane verhindert künftige ungeschützte Starts in beiden Technologien.

Zusätzlich behebt die Umsetzung auf Wunsch des Anwenders zwei vorbestehende Testfehler ohne Bezug zum Browserstart: HTTP 503 in den Health-Tests und den zustandsabhängigen Fehler in `PluginWorkspaceBrowserTests`. Diese Teilaufgabe ist von der Jumplist-Änderung getrennt und beginnt je Fehler mit einer Ursachenanalyse (siehe „Teilaufgabe: Vorbestehende Testfehler“).

## Ausgangsbefunde der Planung

Bei der Planung wurden folgende Fakten rein lesend ermittelt. Sie ergänzen `inventory.md` und bestimmen das Vorgehen.

| # | Befund | Quelle | Folge für den Plan |
|---|--------|--------|--------------------|
| B1 | Bei `headless: true` ohne `channel` startet Playwright nicht `chrome.exe`, sondern die separate Binary `chrome-headless-shell.exe`. | `getExecutableName` in `lib/coreBundle.js` des Treibers, NuGet 1.62.0 und 1.65.2 | Die heutigen Starts des Repositories laufen in der Headless-Shell. |
| B2 | Die Headless-Shell-Binaries 1234 und 1255 enthalten die Zeichenkette `JumpList` nicht (ASCII und UTF-16). Die `chrome.dll` beider Revisionen enthält sie. | Zeichenkettensuche in `%LOCALAPPDATA%\ms-playwright` | Starke Indizien, aber kein Beweis, dass die heutigen Starts keine Jumplists schreiben können. Passt zur Messung „0 neue Dateien“. |
| B3 | `--disable-custom-jumplist` kommt in keiner der vier untersuchten Binaries vor. `test-type` kommt in allen vier Dateien vor. | wie B2 | `--disable-custom-jumplist` ist in den eingesetzten Builds wirkungslos und scheidet aus. |
| B4 | `JumpListUpdater::IsEnabled()` liefert `false`, sobald `switches::kTestType` gesetzt ist. Das gilt für beide eingesetzten Versionen, 151.0.7922.34 und 159.0.8154.6. | `chrome/browser/win/jumplist_updater.cc` an den Chromium-Tags | `--test-type` ist der primäre Kandidat. Der Laufzeitnachweis steht aus. |
| B5 | Der Jumplist-Dienst wird nur für reguläre Profile und Gastprofile angelegt (`ProfileSelection::kOriginalOnly`), nicht für Off-the-Record-Profile. | `chrome/browser/win/jumplist_factory.cc` am Tag 159.0.8154.6 | Die Positivkontrolle muss einen persistenten Kontext verwenden. `browser.newContext()` allein reicht voraussichtlich nicht. |
| B6 | `PWDEBUG=1` setzt in beiden Treiberversionen `headless = false`, auch wenn der Aufrufer `headless: true` übergibt. | `lib/coreBundle.js`, 1.62.0 Z. 39627 und 1.65.2 Z. 41700 | Auch die heutigen Startstellen können `chrome.exe` starten. Der Schalter hat damit einen realen Zweck und ist keine Formalie. |
| B7 | Im Live-Bestand (69 Einträge) verweisen vier Dateien auf automatisierte Browser: drei auf `msedge.exe` mit `playwright_chromiumdev_profile-*` (22.12.2026), eine auf `chromium-1255\chrome-win64\chrome.exe` (19.11.2026). Keine verweist auf die Headless-Shell. | Inhaltsauswertung von `CustomDestinations` | Jumplists entstehen durch volle Browser. Dieses Repository startet kein Edge; diese drei Dateien stammen also nicht aus seinen Startstellen. |
| B8 | In `%TEMP%` liegen 268 `playwright_chromiumdev_profile-*`, dazu 3 Firefox- und 3 WebKit-Profile. Fünf der Chromium-Profile enthalten Ordner `JumpListIcons*`. | Verzeichnisauswertung | Das Temp-Verzeichnis wird auch von anderen Playwright-Nutzern befüllt. Das ist maßgeblich für die Scope-Entscheidung zum Aufräumen. |
| B9 | Die eingecheckten Bilder in `Docs/screenshots/` stammen vom 2026-09-09 (Commit `598011c`), also aus der Zeit vor der Migration auf .NET 11. Das Skript schreibt fest nach `Docs/screenshots/`. | `git log`, `generate-screenshots.js` | Sie taugen nicht als Vorher-Stand. Er wird mit dem unveränderten Skript eigens erzeugt (Schritt 5). |
| B10 | Der einzige Zugriff auf `IPlaywright.Chromium` und der einzige `LaunchAsync`-Aufruf im C#-Code stehen in `PlaywrightBrowserFixture`. | Quelltextsuche | Die Guard-Regel kann den Zugriff auf `.Chromium` und den Empfänger des Aufrufs prüfen, ohne bestehenden Code fälschlich zu melden. |

**Einordnung:** Dass die 1.984 Dateien aus dem Issue durch dieses Repository entstanden sind, ist nicht belegt. Der ursprüngliche Dateibestand liegt nicht mehr vor. Der PR muss das so benennen und darf die Änderung nicht als nachgewiesene Behebung der Ursache dieser Dateiflut darstellen.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein temporäres Chromium-Profil, das durch einen automatisierten Browserstart dieses Repositories unter Windows entsteht |
| Auslösende Ereignisse | Ausführung der .NET-Browsertests über `PlaywrightBrowserFixture`; Ausführung von `scripts/screenshots/generate-screenshots.js`; jeweils auch mit `PWDEBUG=1` |
| Erwartete Wirkung | Keine neue oder geänderte Datei in `%AppData%\Microsoft\Windows\Recent\CustomDestinations`, die dem Testprofil zugeordnet ist; die Jumplist-Änderung selbst verändert keine Testergebnisse. Die beiden vorbestehenden Testfehler sind behoben. |
| Umgang mit fehlenden Objekten | **Temporäres Profil:** erzeugen (durch Playwright). **Chromium-Binary fehlt:** .NET-Tests wie bisher überspringen, das Skript bricht mit der Playwright-Fehlermeldung ab. **Ordner `CustomDestinations` fehlt:** als leerer Bestand werten, nicht anlegen. **Vorhandene Jumplist-Dateien und verwaiste Profile:** unverändert lassen. **Plugin-Verzeichnisse früherer Testläufe im eigenen Build- und Publish-Output:** verwerfen. |

### Entscheidung zum Aufräumen (Aufgabe 6 des Issues)

**Entscheidung: Das Aufräumen verwaister Playwright-Profile und vorhandener Jumplist-Dateien ist nicht Bestandteil dieses Issues.** Es wird bei Bedarf in einem eigenen Issue behandelt. Gründe:

- Die Profile in `%TEMP%` stammen nachweislich nicht nur aus diesem Repository (B7, B8) und tragen kein Merkmal, das sie einem Repository zuordnet. Eine automatische Löschung könnte laufende Sitzungen anderer Projekte treffen.
- `CustomDestinations` enthält überwiegend Sprunglisten regulärer Anwendungen, darunter vom Nutzer angeheftete Einträge. Ein Testlauf darf diese Benutzerdaten nicht verändern.
- Das Akzeptanzkriterium verlangt, dass keine neuen Dateien entstehen, und keine Bereinigung.

Eingeschlossen ist nur das Entfernen der Artefakte, die der eigene Verifikationslauf erzeugt: eigene Profilverzeichnisse sowie Jumplist-Dateien, die im Vorher-Bestand fehlen **und** auf das eindeutige Profil dieses Laufs verweisen.

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Kein Aufräumen verwaister temporärer Playwright-Profile | Siehe Entscheidung oben | bestätigt (Anwender, 2026-12-27) |
| 2 | Kein Löschen vorhandener `CustomDestinations`-Dateien | Siehe Entscheidung oben | bestätigt (Anwender, 2026-12-27) |
| 3 | Browserstarts anderer Repositories und manuell gestartete Browser (z. B. Edge mit Playwright-Profil, `playwright codegen`) werden nicht abgesichert | Liegen außerhalb des Repository-Codes; der Launch-Standard kann sie nicht erreichen | bestätigt (Anwender, 2026-12-27) |
| 6 | Keine Angleichung der Playwright-Versionen (1.65.2 / 1.62.0), kein neues Lockfile | Nicht gefordert; der Schalter wird für beide Builds getrennt verifiziert | bestätigt (Anwender, 2026-12-27) |
| 7 | `PluginIntegrityAppFixture` und `ImportPhotoAppFixture` (mit der abgeleiteten `PathBaseImportAppFixture`) werden nicht auf ein eigenes Anwendungsverzeichnis umgestellt; sie schreiben weiter nach `publish/plugins`. In die **Analyse** T2 sind sie einbezogen. | Der Auftrag umfasst nur die zwei benannten Testfehler. Die eigene Kopie für `PluginWorkspaceAppFixture` schützt den betroffenen Test, egal welche andere Fixture den gemeinsamen Ordner verändert. Tests dieser beiden Fixtures sind in keinem gültigen Lauf fehlgeschlagen. Restrisiko siehe „Seiteneffekte und Risiken”. | bestätigt (Anwender, 2026-12-27) |

Die früheren Ausschlüsse 4 und 5 hat der Anwender am 2026-12-27 aufgehoben. Die Korrektur beider Testfehler gehört damit zum Umfang. Die Nummern der übrigen Ausschlüsse bleiben unverändert.

## Teilaufgabe: Vorbestehende Testfehler

Die Ursachen sind noch nicht nachgewiesen. Bei der Planung wurden Quelltext, Logs und Build-Verzeichnisse nur gelesen; daraus ergibt sich je Fehler eine Haupthypothese. **Ein Fix beginnt erst, wenn die jeweilige Analyse die Hypothese bestätigt hat.** Die unten genannten Fixes sind deshalb vorläufig.

Beide Hypothesen haben denselben Kern: Tests legen Plugin-Verzeichnisse in gemeinsam genutzten Ausgabeordnern ab. Windows sperrt geladene DLLs gegen Löschen, das Aufräumen scheitert, und die Reste beeinflussen andere Tests oder spätere Läufe.

### T1: Health-Tests liefern 503 statt 200

Betroffen sind acht Testfälle in `HealthEndpointTests` und `HealthEndpointPathBaseTests`, reproduzierbar in den Läufen 10 und 13.

| # | Befund | Quelle |
|---|--------|--------|
| H1 | In `Rezepte.Tests/bin/Release/net11.0/plugins` liegen drei Verzeichnisse `Rezepte.Tests.PluginFixture.{guid}` ohne `plugin-manifest.json`. Zwei stammen von 00:17, also vor Lauf 10, das dritte von 00:22:22 aus Lauf 10. | Verzeichnisauswertung |
| H2 | `PluginManagerTests.InitializeAsync_ShouldDiscoverExternalPluginFromApplicationBaseDirectory` legt genau solche Verzeichnisse unter `AppContext.BaseDirectory` an, lädt die DLLs in den Testprozess und löscht danach nur nach Möglichkeit. Für eines der drei Verzeichnisse ist das Scheitern protokolliert („Access to the path … is denied“). | `PluginManagerTests.cs`, Log `verworfen-parallel/02-unit-nonosinterface.log` |
| H3 | `PluginManager.GetPluginRoots` durchsucht neben dem Content-Root auch `AppContext.BaseDirectory/plugins`. Die Anwendung in den Health-Tests findet die Reste daher ebenfalls. | `PluginManager.cs` |
| H4 | `appsettings.json` setzt `PluginIntegrity:Mode` auf `Enforce`. Ein Verzeichnis ohne Manifest erhält dann `IntegrityFailed`, und `PluginHealthCheck` meldet dafür `Unhealthy`, also 503. | `PluginManager.cs`, `PluginHealthCheck.cs` |
| H5 | `PluginManagerTests.InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot` (Zeile 950) kopiert ebenfalls Plugin-DLLs nach `AppContext.BaseDirectory/plugins`, in ein Verzeichnis `.hidden-{guid}`. `GetPluginDirectories` schließt Verzeichnisse mit führendem Punkt in jedem Plugin-Root aus. Ihre DLLs werden nicht geladen, und im Test-Output liegt kein solcher Rest. | `PluginManagerTests.cs`, `PluginManager.cs`, Verzeichnisauswertung |

**Haupthypothese:** Verwaiste Test-Plugins im Test-Output lösen den 503 aus. Das Verhalten von `PluginHealthCheck` ist dann korrekt, der Fehler liegt in der Testisolation. Der Test aus H5 kommt als Ursache nicht in Betracht.

**Analyse:**

1. Im fehlschlagenden Test die `PluginSettings`-Einträge mit `IntegrityFailed` samt `IntegrityArtifactPath` ausgeben (temporär, nicht einchecken). Ebenso festhalten, welche der beiden Prüfungen `database` und `plugins` den Status `Unhealthy` liefert.
2. Gegenprobe: Die Verzeichnisse `Rezepte.Tests.PluginFixture.*` aus dem Test-Output verschieben und die Health-Tests isoliert ausführen. Erwartet: alle bestehen. Verzeichnisse zurücklegen; erwartet: dieselben acht Fälle schlagen fehl.
3. Herkunft: Mit leerem `plugins`-Verzeichnis nur den Test aus H2 ausführen. Prüfen, ob ein Verzeichnis zurückbleibt und die Health-Tests danach fehlschlagen.

**Entscheidungsregel:**

- **Alle drei Schritte wie erwartet:** Hypothese bestätigt, vorläufigen Fix umsetzen.
- **Schritt 2 wie erwartet, Schritt 3 nicht:** Die Verzeichnisse sind die Ursache, stammen aber aus einer anderen Quelle. Diese zuerst bestimmen und den Fix dort ansetzen.
- **Der 503 bleibt ohne die Verzeichnisse bestehen oder stammt aus `database`:** Hypothese widerlegt. Ursache anhand der Ausgabe aus Schritt 1 weiterverfolgen und diesen Abschnitt vor dem Fix anpassen.

**Vorläufiger Fix:** `PluginManager` erhält einen optionalen Konstruktorparameter für das Anwendungsverzeichnis, Standard `AppContext.BaseDirectory`. Vorbild ist `systemTempPath` in `PluginWorkspaceProvider`. Der Test aus H2 verwendet damit ein eigenes temporäres Verzeichnis statt des gemeinsamen Ordners. Vorhandene Reste im Test-Output werden einmalig gelöscht.

**Entscheidung zum Test aus H5: umstellen.** `InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot` erhält im selben Schritt ein eigenes Anwendungsverzeichnis. Er ist zwar nicht Ursache des 503, verstößt aber gegen die neue Testregel in `Docs/testing.md`. Die Umstellung nutzt denselben Konstruktorparameter. Die Aussage des Tests bleibt erhalten: Das eigene Verzeichnis ist weiterhin ein nicht verwalteter Plugin-Root neben dem Content-Root. Wird die Hypothese T1 widerlegt und der Parameter deshalb nicht eingeführt, bleibt der Test unverändert und wird in `Docs/testing.md` als begründete Ausnahme genannt.

**Analyseergebnis (bestätigt, Commit `ef85d6f`):** Hypothese bestätigt. `InitializeAsync_ShouldDiscoverExternalPluginFromApplicationBaseDirectory` und `InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot` legten Plugin-DLLs unter `AppContext.BaseDirectory/plugins` ab, dem gemeinsamen Test-Output von `Rezepte.Tests`. Windows hält die DLLs nach dem Test geladen, das Aufräumen scheitert, und ohne Manifest bleibt ein Verzeichnis mit `IntegrityFailed`-Status zurück. Mit `PluginIntegrity:Mode=Enforce` fand die In-Process-`WebApplicationFactory` der Health-Tests über `PluginManager.GetPluginRoots` denselben Ordner und meldete `Unhealthy` (Prüfung `plugins`, nicht `database`) — daher 503 in allen acht Fällen. Reproduktion: Mit den Resten entfernt bestanden alle acht Health-Tests; ein einzelner Lauf des Tests aus H2 allein erzeugte einen neuen verwaisten Ordner und reproduzierte damit allein schon dieselben 503. Der Test aus H5 (`InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot`) war nicht an der Ursache beteiligt (dot-Verzeichnisse werden von `GetPluginDirectories` ausgeschlossen), wurde aber wie vorgesehen wegen der neuen Testregel mit umgestellt. Nachweislauf: zwei aufeinanderfolgende Läufe der vollständigen Unit-Lane ohne Bereinigung dazwischen, beide 1051 bestanden / 2 übersprungen / 0 fehlgeschlagen.

### T2: `CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback`

Der Test schlug im vollständigen Lauf 12 fehl („Access to the path 'Rezepte.Import.Abstractions.dll' is denied“) und bestand isoliert in Lauf 14.

| # | Befund | Quelle |
|---|--------|--------|
| P1 | Alle App-Fixtures starten die Anwendung aus demselben Publish-Verzeichnis und teilen sich damit `publish/plugins` samt `.install-state.json`. Die Fixtures für Workspace, Integrity und Foto-Import legen dort eigene Plugins ab. | `RezepteAppFixture.ResolveApplicationDllPath` und abgeleitete Fixtures |
| P2 | Die Collections laufen parallel: In Lauf 12 überschneiden sich die Tests von `PluginWorkspace`, `PluginSettings` und `PluginIntegrity` ab 00:24:17, die des Foto-Imports ab 00:24:19. | `browser.trx` |
| P3 | Die Anwendung der Workspace-Fixture konnte `Rezepte.E2E.TestPlugin@v9.9.9` um 00:24:23 nicht löschen. Um 00:24:25 scheiterte auch ein **zweiter** Anwendungsprozess am Löschen desselben Verzeichnisses. Derselbe Fehler trat schon um 00:20:10 im verworfenen Parallellauf auf. | `browser-app-logs` |
| P4 | `PluginPackageInstaller.ReplaceDirectories` löscht ein vorhandenes Zielverzeichnis vor dem Kopieren und bricht ab, wenn das scheitert. | `PluginPackageInstaller.cs` |
| P5 | Das Aufräumen der Fixtures scheitert nachweislich gelegentlich: `Rezepte.E2E.NoManifestPlugin` und `Rezepte.E2E.TamperedPlugin` liegen noch in `publish/plugins`. | Verzeichnisauswertung |
| P6 | `ImportPhotoAppFixture` und `PathBaseImportAppFixture` starten die Anwendung mit `PluginIntegrity:Mode=Disabled`. Sie lädt dann ungeprüft jedes nicht ausgeschlossene Plugin-Verzeichnis und sperrt dessen DLLs. | `ImportPhotoAppFixture.cs`, `PluginManager.cs` |
| P7 | `PluginIntegrityAppFixture` löscht vor dem Start und nach dem Ende die gemeinsame `.install-state.json`. Damit gehen auch Löschvormerkungen anderer Anwendungsprozesse verloren, die einen Rest bis dahin vom Laden ausschließen. | `PluginIntegrityAppFixture.cs`, `PluginDirectoryRegistry.cs` |

**Haupthypothese:** `Rezepte.E2E.TestPlugin@v9.9.9` war bereits vorhanden und durch einen Anwendungsprozess geladen, deshalb scheiterte das Ersetzen. Offen ist, ob es aus einem früheren Lauf stammte und ob die eigene oder eine parallel laufende Anwendung die Datei sperrte. Als Mitverursacher kommen nach P6 und P7 die Fixtures für Foto-Import und Integrity in Betracht: Die eine kann einen Rest laden, die andere hebt seine Löschvormerkung auf.

**Analyse:**

1. Ausgangslage herstellen: Testreste aus `publish/plugins` entfernen, Anwendung neu veröffentlichen.
2. Vollständige Browser-Suite dreimal nacheinander ausführen. Vor und nach jedem Lauf den Inhalt von `publish/plugins` einschließlich `.install-state.json` festhalten und die App-Logs sichern.
3. Rest nachstellen: `Rezepte.E2E.TestPlugin@v9.9.9` mit gültigem Manifest vor dem Start ablegen und nur `PluginWorkspaceBrowserTests` ausführen. Ein Fehlschlag belegt die Wirkung eines Rests samt Sperre durch die eigene Anwendung.
4. Mitverursacher prüfen: denselben Rest ohne Manifest ablegen und `PluginWorkspaceBrowserTests` einmal zusammen mit `ImportFileUploadTests` und einmal zusammen mit `PluginIntegrityBrowserTests` ausführen. So wird sichtbar, ob diese Fixtures an der Sperre beteiligt sind.
5. Bei einem Fehlschlag den sperrenden Prozess und die auslösende Stelle bestimmen. Dafür bei Bedarf die Ausnahme mit Stacktrace vorübergehend protokollieren (nicht einchecken).

**Entscheidungsregel:**

- **Rest oder parallele Anwendung als Ursache belegt:** Hypothese bestätigt, vorläufigen Fix umsetzen. Er deckt beide Varianten ab, auch wenn Foto-Import oder Integrity beteiligt sind.
- **Fehler tritt auch mit sauberem, nicht geteiltem Verzeichnis auf:** Die Ursache liegt im Produktcode, etwa in der Sperre durch die Paketprüfung. Dann einen reproduzierenden Unit-Test für die betroffene Klasse schreiben, dort beheben und diesen Abschnitt vorher anpassen.
- **Fehler lässt sich gar nicht auslösen:** Keinen Fix auf Verdacht als nachgewiesene Behebung ausgeben. Schritt 4 der Umsetzungsreihenfolge entfällt, die Jumplist-Änderung läuft weiter. Ergebnis und Versuche dem Anwender melden und im PR als ungelöst nennen.

**Vorläufiger Fix:** `PluginWorkspaceAppFixture` startet die Anwendung aus einer eigenen temporären Kopie des Publish-Verzeichnisses. Von den Plugins werden nur die ausgelieferten `Rezepte.Import.Plugins.*` übernommen, damit weder Reste noch gleichzeitig angelegte Test-Plugins oder die gemeinsame `.install-state.json` in die Kopie gelangen. Laufzeitordner der Anwendung (`logs`, `data-protection-keys`, `exports`, `updates`) werden nicht kopiert, weil parallel laufende Anwendungen dort schreiben. Nur die Collections nacheinander laufen zu lassen reicht nicht, weil Reste früherer Läufe weiter wirken würden.

**Entscheidung zu den übrigen Fixtures:** `PluginIntegrityAppFixture`, `ImportPhotoAppFixture` und `PathBaseImportAppFixture` gehören zur Analyse, werden aber nicht umgestellt (Ausschluss 7, bestätigt durch den Anwender am 2026-12-27).

**Analyseergebnis (bestätigt, Commit `f9ff678`):** Hypothese bestätigt, erste Variante (eigener Rest). Alle App-Fixtures starten aus demselben `publish/plugins`. Nach einem vollständigen Lauf blieb `Rezepte.E2E.TestPlugin@v9.9.9` gesperrt zurück (seine DLL bleibt über den Collectible-LoadContext geladen, bis der GC ihn einsammelt; das Best-Effort-Aufräumen scheiterte dadurch lautlos). Im zweiten Lauf scheiterte `PluginPackageInstaller.ReplaceDirectories` beim Versuch, denselben gesperrten Ordner vor der erneuten Installation derselben Version zu löschen — exakt der gemeldete Fehler „Access to the path 'Rezepte.Import.Abstractions.dll' is denied.“. Reproduziert durch zweimaligen Lauf der vollständigen Browser-Suite in Folge (scheitert im zweiten Lauf reproduzierbar ohne den Fix). Die Analyseschritte 3 und 4 (gezieltes Ablegen eines Rests vor dem Start und gemeinsamer Lauf mit `ImportFileUploadTests` bzw. `PluginIntegrityBrowserTests`, um `ImportPhotoAppFixture`/`PluginIntegrityAppFixture` als Mitverursacher einzeln zu isolieren) wurden **nicht** gesondert ausgeführt; die Reproduktion über zwei volle Suite-Läufe deckt die Ursache bereits ab und war für die Entscheidungsregel ausreichend. Das bleibt ein offener Punkt, falls eine isolierte Aussage zu den einzelnen Mitverursachern künftig gebraucht wird. Nachweislauf nach dem Fix: drei aufeinanderfolgende vollständige Läufe der Browser-Suite, je 59/59 (unverändertem Code zufolge scheiterte Lauf 2 reproduzierbar mit dem gemeldeten Fehler).

### Regeln für beide Fehler

- Keine Abschwächung von Assertions, kein `Skip`, kein `Flaky`-Trait und kein Retry als Ersatz für die Behebung.
- `PluginHealthCheck` meldet für `IntegrityFailed` weiterhin 503. Das ist durch `Ready_ShouldReturn503WhenPluginIntegrityFailed` als gewolltes Verhalten festgelegt.
- Das Analyseergebnis wird in diesem Abschnitt und im PR festgehalten.
- Jeder Fehler erhält einen eigenen Commit, getrennt von der Jumplist-Änderung.

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Zentraler Standard in .NET | Statische Klasse `ChromiumLauncher` als Gateway: Sie hält Argumentliste und Optionen und führt den Start selbst aus. Ihre Methoden nehmen `IPlaywright` entgegen, nicht `IBrowserType`. | Eine reine Konstante ließe sich am Aufrufort vergessen. Weil Aufrufer nie auf `IPlaywright.Chromium` zugreifen müssen, ist jeder solche Zugriff ein eindeutig erkennbarer Verstoß. |
| Guard-Regel für .NET | Der Scanner bewertet den Empfänger des Aufrufs, nicht nur den Methodennamen | `ChromiumLauncher.LaunchAsync` und `IBrowserType.LaunchAsync` heißen gleich. Ein reines Namensverbot würde die eigene Lösung melden. |
| Zentraler Standard in JavaScript | CommonJS-Modul `scripts/screenshots/chromium-launcher.js` als einzige Datei, die `playwright` importiert | Der Import ist leichter und zuverlässiger zu prüfen als Varianten von `chromium.launch`, etwa bei Aliasen oder Destrukturierung. |
| Gemeinsamer Standard über beide Stacks | Je Stack eine Argumentliste, der Guard-Test erzwingt Gleichheit | Unterschiedliche Pakete; eine gemeinsame JSON-Datei brächte nur zusätzliches Laden und Fehlerbehandlung. |
| Schalter | `--test-type` ohne Wert, vorbehaltlich beider Freigaben (Wirksamkeit und Nebenwirkungen) | Chromium prüft nur das Vorhandensein (`HasSwitch`, B4). `--disable-custom-jumplist` wird nicht gesetzt (B3). |
| Zeitpunkt der Verankerung | Schalter zunächst nur im Arbeitsverzeichnis setzen, bewerten, erst danach einchecken | So laufen Browser-Suite und Screenshots mit Schalter, bevor er endgültig feststeht. |
| Headless-Verhalten | Fixture und Skript: weiterhin `true`, kein `Channel`. `LaunchPersistentContextAsync` erhält einen Parameter für den vollen Chromium, dessen Modus aus V4 folgt. | Die Headless-Shell enthält nach B2 keinen Jumplist-Code. Der Schalter sichert zusätzlich alle Starts des vollen Browsers ab (B6). Der Regressionstest ist nur mit vollem Chromium aussagekräftig. |
| Ort des Guard-Tests | `Rezepte.Tests`, ohne Kategorie `OsInterface` | Läuft damit in der blockierenden Lane. Das Browser-Projekt läuft im PR nur best-effort. |
| Verifikation der Schalter | Temporäres Skript außerhalb des Repositories, nicht eingecheckt | Die Positivkontrolle startet Chromium absichtlich ohne Schutz und verstieße im Repository gegen den eigenen Standard. Vorgehen und Ergebnis stehen im PR. |
| Reihenfolge der Teilaufgaben | Testfehler zuerst, danach die Jumplist-Änderung | Eine grüne Ausgangsbasis macht Nebenwirkungen von `--test-type` eindeutig erkennbar. |
| Isolation der Tests (vorläufig, abhängig von der Analyse) | Eigene Verzeichnisse statt gemeinsamer Ausgabeordner | Aufräumen allein ist unter Windows unzuverlässig, solange DLLs geladen sind. |

## Programmabläufe

### Start der .NET-Browsertests

1. xUnit ruft `PlaywrightBrowserFixture.InitializeAsync` auf.
2. Die Fixture erstellt `IPlaywright` und übergibt es an `ChromiumLauncher.LaunchAsync`.
3. `ChromiumLauncher` startet Chromium headless mit der zentralen Argumentliste.
4. Eine `PlaywrightException` führt unverändert zu `BrowsersAvailable = false`.

Beteiligte Klassen/Komponenten: `PlaywrightBrowserFixture`, `ChromiumLauncher`

### Start des Screenshot-Skripts

1. `generate-screenshots.js` lädt `launchChromium` aus `chromium-launcher.js`.
2. Sobald die Anwendung antwortet, ruft das Skript `launchChromium()` auf.
3. Der übrige Ablauf bleibt unverändert.

Beteiligte Klassen/Komponenten: `generate-screenshots.js`, `chromium-launcher.js`

### Vorher-Stand der Screenshots erzeugen (vor der Umstellung des Skripts)

1. `npm install --no-package-lock` in `scripts/screenshots` ausführen. `node_modules` ist per `.gitignore` ausgeschlossen.
2. Sicherstellen, dass `generate-screenshots.js` dem eingecheckten Stand entspricht und die Anwendung mit den Fixes aus T1 und T2 veröffentlicht ist.
3. Bestand von `CustomDestinations` erfassen, das unveränderte Skript einmal ausführen, Bestand erneut erfassen.
4. Die sieben erzeugten PNG-Dateien in ein Verzeichnis außerhalb des Repositories kopieren. `demo.gif` entsteht nicht durch dieses Skript und gehört nicht zum Vergleich.
5. `Docs/screenshots/` auf den eingecheckten Stand zurücksetzen.

Der Vergleich erfolgt visuell auf Layout, Schrift und Vollständigkeit, nicht pixelgenau. Die Startseite zeigt zufällige Rezepte, der Kalender hängt vom Datum ab. Vorher- und Nachher-Lauf sollen deshalb möglichst am selben Tag stattfinden.

### Verifikation des wirksamen Schalters (vor der Verankerung)

Der Ablauf ist seriell unter Windows in einer interaktiven Sitzung auszuführen. Währenddessen dürfen keine anderen Playwright-Läufe aktiv sein.

1. Bestand von `CustomDestinations` erfassen: Name, Größe, Änderungszeit und Hash. Ein reiner Namensvergleich genügt nicht, weil er geänderte Dateien übersieht.
2. Je Lauf ein neues Profilverzeichnis mit eindeutigem Namen anlegen, Chromium starten, eine lokale Seite laden, mindestens 10 Sekunden warten, regulär schließen. Chromium verzögert Jumplist-Aktualisierungen um bis zu 2 Sekunden.
3. Bestand erneut erfassen. Neue oder geänderte Dateien dem Lauf nur dann zuordnen, wenn ihr Inhalt auf das eindeutige Profilverzeichnis verweist. Änderungen anderer Anwendungen getrennt ausweisen.
4. Die Matrix abarbeiten, jede Zeile für Revision 1255 (.NET-Paket 1.65.2) **und** Revision 1234 (npm-Paket 1.62.0). Die tatsächlich gestartete Binary und Version je Lauf protokollieren.

| Lauf | Binary / Modus | Argumente | Erwartung | Zweck |
|------|----------------|-----------|-----------|-------|
| V1 | `chrome.exe`, headed, persistenter Kontext | keine | Neue Datei | Positivkontrolle |
| V2 | wie V1 | `--disable-custom-jumplist` | Neue Datei | Nachweis der Wirkungslosigkeit |
| V3 | wie V1 | `--test-type` | Keine Datei | Wirksamkeitsnachweis |
| V4 | `chrome.exe` im neuen Headless-Modus (`channel: 'chromium'`), persistenter Kontext | keine, danach `--test-type` | Zu messen | Entscheidet über den Modus des Regressionstests |
| V5 | `chrome.exe`, headed, `launch` und `newContext` | keine, danach `--test-type` | Zu messen | Entspricht den Startstellen unter `PWDEBUG=1` |
| V6 | `chrome-headless-shell.exe`, Standardaufruf | keine, danach `--test-type` | Keine Datei | Bestätigt B2 für den Normalbetrieb |

5. V1 bis V3 je Revision dreimal wiederholen, damit das Ergebnis nicht auf einem Einzellauf beruht.
6. Eigene Artefakte gemäß Scope-Klärung entfernen.

Bei Läufen mit `PWDEBUG=1` öffnet der Treiber zusätzlich ein eigenes Inspector-Fenster über einen getrennten Startpfad. Treffer sind deshalb dem richtigen Prozess zuzuordnen.

**Entscheidungsregel (Freigabe 1, Wirksamkeit):**

- **V1 erzeugt Dateien, V3 nicht:** Wirksamkeit von `--test-type` ist nachgewiesen. Weiter mit der Bewertung der Nebenwirkungen.
- **V1 und V3 erzeugen Dateien:** `--test-type` ist widerlegt. Umsetzung anhalten, wirksamen Schalter suchen und den Plan anpassen. Es wird kein wirkungsloser Schalter eingecheckt.
- **V1 erzeugt trotz Wartezeit und mehrerer geladener Seiten keine Datei:** Die Laufzeitwirkung ist auf dieser Maschine nicht messbar. Die Wirksamkeit gilt dann allein über den Quelltext (B4) als belegt. Der PR nennt diese Messgrenze ausdrücklich und bezeichnet das Akzeptanzkriterium „nachweislich wirksam“ als nur über den Quelltext belegt.
- **Abweichung zwischen den Revisionen:** Ergebnis je Stack getrennt werten; der Schalter muss in beiden wirken.

### Bewertung der Nebenwirkungen von `--test-type` (vor der Verankerung)

Die Bewertung erfolgt in zwei Teilen. Beide müssen abgeschlossen sein, bevor der Schalter eingecheckt wird.

**Teil A, zusammen mit der Schalter-Verifikation (Schritt 6), ohne Änderung am Repository:**

1. Verwendungen von `switches::kTestType` im Chromium-Quelltext an beiden Tags sichten und die für automatisierte Läufe relevanten auflisten. Zu prüfen sind insbesondere unterdrückte Hinweise (etwa zu nicht unterstützten Schaltern), Telemetrie, Exit-Codes und sicherheitsrelevantes Verhalten.
2. Je Revision mit und ohne Schalter vergleichen: `navigator.webdriver`, User-Agent und Browser-Version. Das gilt für die Headless-Shell und für den vollen Chromium.

**Teil B, mit dem Schalter nur im Arbeitsverzeichnis (Schritt 11):**

3. Vollständige Browser-Suite ausführen und mit der Ausgangsbasis aus Schritt 5 vergleichen.
4. Screenshot-Skript ausführen und die Bilder mit dem gesicherten Vorher-Stand aus Schritt 5 vergleichen.

**Entscheidungsregel (Freigabe 2, Nebenwirkungen):**

Nicht akzeptabel ist jede der folgenden Wirkungen:

- Ein Test, der in der Ausgangsbasis besteht, schlägt mit Schalter in zwei Läufen fehl und besteht ohne Schalter.
- Die Screenshots weichen in Layout oder Darstellung ab, und die Abweichung lässt sich nicht durch zufällige oder datumsabhängige Inhalte erklären.
- `navigator.webdriver`, User-Agent oder ein anderes für Seiten sichtbares Merkmal ändert sich so, dass Tests nicht mehr das Verhalten eines regulären Browsers prüfen.
- Der Schalter schaltet eine Schutz- oder Prüffunktion ab, auf die sich Browsertests stützen (etwa CSP oder Cookie-Regeln), oder löst zusätzliche Datenübertragung nach außen aus.

Alle übrigen Unterschiede, etwa unterdrückte Hinweisleisten, gelten als akzeptabel und werden im PR dokumentiert.

- **Keine unzulässige Nebenwirkung:** Schalter wird verankert.
- **Unzulässige Nebenwirkung in Teil A:** Umsetzung der Jumplist-Änderung anhalten, bevor Code entsteht.
- **Unzulässige Nebenwirkung in Teil B:** Schalter aus dem Arbeitsverzeichnis entfernen und nicht einchecken; Umsetzung anhalten.

In den beiden letzten Fällen folgt die Suche nach einer Alternative. Ausgangspunkte sind das ausdrückliche Festlegen auf die Headless-Shell (gestützt auf B2) und der Start ohne reguläres Profil (gestützt auf B5). Beide sind unverifiziert. Jede Alternative durchläuft Matrix und Nebenwirkungsbewertung vollständig, und der Plan wird vorher angepasst. Gibt es keine geeignete Alternative, entscheidet der Anwender anhand der dokumentierten Ergebnisse. Die Commits zu T1 und T2 bleiben davon unberührt.

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `ChromiumLauncher` (`Rezepte.Tests.Browser/Infrastructure/ChromiumLauncher.cs`) | Statische Klasse, `internal` | Einziger .NET-Startpunkt für Chromium. Enthält die Argumentliste, `LaunchAsync` für die Fixture und `LaunchPersistentContextAsync` für den Regressionstest; beide nehmen `IPlaywright` entgegen. Die XML-Dokumentation nennt Zweck, Beleg und verworfenen Schalter. |
| `chromium-launcher.js` (`scripts/screenshots/`) | CommonJS-Modul | Einziger JavaScript-Startpunkt. Exportiert `launchChromium` und kapselt den Import von `playwright`. |
| `ChromiumLaunchScanner` (`Rezepte.Tests/TestHelpers/`) | Statische Hilfsklasse | Prüft Dateiinhalte auf ungeschützte Starts und liefert Verstöße mit Datei und Zeile. Unterscheidet direkte Playwright-Aufrufe von Aufrufen über `ChromiumLauncher`. Getrennt vom Test, damit die Erkennung selbst testbar ist. |
| `ChromiumLaunchGuardTests` (`Rezepte.Tests/Deployment/`) | Testklasse | Regressionssicherung über alle Quelldateien des Repositories |
| `ChromiumJumpListTests` (`Rezepte.Tests.Browser/`) | Testklasse, Kategorie `OsInterface` | Regressionstest mit echtem Chromium unter Windows |

## Änderungen an bestehenden Klassen

### `PlaywrightBrowserFixture` (Klasse)

- **Geänderte Methoden:** `InitializeAsync` — ersetzt den direkten Aufruf von `Chromium.LaunchAsync` durch `ChromiumLauncher.LaunchAsync`. Fehlerbehandlung und öffentliche Schnittstelle bleiben gleich, daher sind die 15 Testklassen, 6 Collections und 2 Session-Helfer nicht anzupassen.

### `generate-screenshots.js` (Skript)

- **Geänderter Ablauf:** Der Import von `playwright` entfällt; der Start erfolgt über `launchChromium`.

### `PluginManager` (Klasse, Produktcode) — vorläufig, nur bei bestätigter Hypothese T1

- **Geänderter Konstruktor:** optionaler Parameter für das Anwendungsverzeichnis. Ohne Angabe gilt `AppContext.BaseDirectory`; das Verhalten im Betrieb bleibt gleich.
- **Geänderte Methoden:** `GetPluginRoots` — verwendet das übergebene Anwendungsverzeichnis.

### `RezepteAppFixture` und `PluginWorkspaceAppFixture` (Test-Fixtures) — vorläufig, nur bei bestätigter Hypothese T2

- **Neue Methode in `RezepteAppFixture`:** überschreibbarer Erweiterungspunkt, der das Startverzeichnis bestimmt. Standard ist unverändert das Publish-Verzeichnis.
- **Geänderte Methoden in `PluginWorkspaceAppFixture`:** legt über den Erweiterungspunkt die eigene Kopie an. `DisposeAsync` löscht sie nach dem Ende des Prozesses; `CleanupPluginArtifacts` entfällt.

`PluginIntegrityAppFixture`, `ImportPhotoAppFixture` und `PathBaseImportAppFixture` bleiben unverändert (Ausschluss 7, bestätigt durch den Anwender am 2026-12-27).

### Dokumentation

- `Docs/testing.md`: kurzer Abschnitt zum Launch-Standard mit Schalter, Begründung, Beleg und Pflicht zur Nutzung der zentralen Launcher. Dazu die Regel, dass **neue** Tests keine Plugins in gemeinsame Ausgabeordner schreiben dürfen, und eine Anleitung zum Entfernen alter Reste. Solange Ausschluss 7 gilt, nennt die Regel `PluginIntegrityAppFixture` und `ImportPhotoAppFixture` (mit `PathBaseImportAppFixture`) als bestehende Ausnahmen.
- `Docs/screenshot-generation.md`: neues Modul nennen; Hinweis, dass neue Skripte `launchChromium` verwenden müssen.
- `Docs/help/os-interface-tests.md`: `ChromiumJumpListTests` in die Liste der Vergaben und seine feste Wartezeit in das Timeout-Inventar aufnehmen.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine Eingabevalidierung. Der Guard-Test setzt folgende Quelltextregeln durch:

| # | Feld / Objekt | Regel | Fehlerfall |
|---|---------------|-------|------------|
| R1 | C#-Dateien außer `ChromiumLauncher.cs` | Kein Zugriff auf `IPlaywright.Chromium` (Memberzugriff `.Chromium`) und keine Verwendung von `IBrowserType`, `BrowserTypeLaunchOptions` oder `BrowserTypeLaunchPersistentContextOptions` | Test schlägt mit Datei und Zeile fehl |
| R2 | C#-Dateien außer `ChromiumLauncher.cs` | Memberzugriffe auf `LaunchAsync` und `LaunchPersistentContextAsync` nur mit dem Empfänger `ChromiumLauncher`, auch bei vorangestelltem Namespace oder Zeilenumbruch. Jeder andere Empfänger ist ein Verstoß, zum Beispiel `playwright.Chromium` oder eine Variable vom Typ `IBrowserType`. | Test schlägt mit Datei und Zeile fehl |
| R3 | JavaScript-/TypeScript-Dateien (`.js`, `.mjs`, `.cjs`, `.ts`) | Import von `playwright`, `playwright-core`, `@playwright/test` oder `puppeteer` (`require`, `import`, dynamischer Import) nur in `chromium-launcher.js` | Test schlägt mit Datei und Zeile fehl |
| R4 | Beide zentralen Launcher | Existieren, enthalten den verifizierten Schalter und übergeben die Argumentliste an jeden Start; Argumentlisten sind gleich | Test schlägt fehl |
| R5 | Alle geprüften Dateien | `--disable-custom-jumplist` wird nicht als Startargument gesetzt | Test schlägt fehl |

**Klarstellung zu R1 und R2:** Verboten ist der direkte Start über `IPlaywright.Chromium` beziehungsweise `IBrowserType`. Erlaubt ist der Aufruf der gleichnamigen Methoden von `ChromiumLauncher`.

| Beispiel außerhalb von `ChromiumLauncher.cs` | Bewertung |
|----------------------------------------------|-----------|
| `ChromiumLauncher.LaunchAsync(playwright)` in `PlaywrightBrowserFixture` | erlaubt |
| `ChromiumLauncher.LaunchPersistentContextAsync(...)` in `ChromiumJumpListTests` | erlaubt |
| `playwright.Chromium.LaunchAsync(...)` | Verstoß gegen R1 und R2 |
| `browserType.LaunchPersistentContextAsync(...)` | Verstoß gegen R2 |
| `var type = playwright.Chromium;` | Verstoß gegen R1 |

Kommentare werden vor der Prüfung ignoriert, damit Dokumentationsverweise keinen Fehlalarm auslösen. Ausgenommen sind `bin`, `obj`, `node_modules`, `.git`, `wwwroot/lib` sowie, mit exakten Pfaden, die Guard-Dateien selbst. Die Prüfung muss sicherstellen, dass sie tatsächlich Dateien beider Technologien gefunden hat, damit sie nicht leer besteht.

Bekannte Grenzen: Starts über die Playwright-CLI, über `Process.Start` mit einem Browserpfad, per Reflection sowie aus PowerShell-, Shell- oder Python-Skripten erkennt der Guard nicht. In solchen Skripten gibt es derzeit keine Chromium-Starts. Die Grenzen werden im Testkommentar und im PR genannt.

## Konfigurationsänderungen

Keine. Der Launch-Standard ist fester Bestandteil der Testinfrastruktur. Es kommen keine neuen Pakete hinzu und keine Versionen ändern sich.

## Seiteneffekte und Risiken

- **Alle Browsertests:** Sie laufen künftig mit `--test-type`. Verhaltensänderungen werden vor der Verankerung über den Vergleich mit dem Ausgangszustand geprüft (Freigabe 2).
- **Aussagekraft normaler Testläufe:** Ein Vorher-/Nachher-Vergleich nur mit der Headless-Shell zeigt schon ohne Änderung keine neuen Dateien. Er belegt die Wirksamkeit des Schalters nicht; dafür sind V1 bis V3 maßgeblich.
- **Eingriff in Benutzerdaten:** Die Positivkontrolle schreibt absichtlich einzelne Dateien in den echten `CustomDestinations`-Ordner. Gelöscht werden nur zweifelsfrei zugeordnete eigene Dateien; im Zweifel bleibt die Datei liegen und wird im Ergebnis genannt.
- **Sichtbares Fenster:** Headed-Läufe öffnen kurz ein Browserfenster. Der Regressionstest nutzt deshalb den neuen Headless-Modus, sofern V4 dort ohne Schalter eine Jumplist erzeugt.
- **CI:** Alle Workflows laufen auf `ubuntu-latest`. `ChromiumJumpListTests` wird dort übersprungen; dauerhaft wirksam ist in der CI der Guard-Test. Der Windows-Nachweis bleibt eine lokale Abnahme.
- **Künftige Playwright-Updates:** Ein neuer Chromium-Build kann die Wirkung ändern. `Docs/testing.md` verlangt daher, `ChromiumJumpListTests` nach Playwright-Updates unter Windows auszuführen.
- **Screenshot-Läufe:** Jeder Lauf überschreibt die versionierten Bilder in `Docs/screenshots/`. Sie werden nach jedem Lauf auf den eingecheckten Stand zurückgesetzt. `npm install` ist mit `--no-package-lock` auszuführen, weil ein Lockfile sonst als neue Datei erscheint.
- **Datenschutz im PR:** Keine Dateilisten, Benutzernamen oder absoluten Benutzerpfade veröffentlichen, nur Anzahlen und Pfade mit Umgebungsvariablen.
- **Produktcode durch T1:** Der vorläufige Fix ändert den Konstruktor von `PluginManager`. Die Auflösung über Dependency Injection und alle `PluginManagerTests` sind zu prüfen; die Anwendung ist vor den Browsertests neu zu veröffentlichen.
- **Standardwert nach T1 ohne eigenen Unit-Test:** Nach der Umstellung beider Tests aus H2 und H5 prüft kein Unit-Test mehr den Standardwert `AppContext.BaseDirectory` selbst. Ein solcher Test müsste wieder in den gemeinsamen Ordner schreiben. Der Standardwert wird im Code-Review geprüft.
- **Laufzeit und Speicher durch T2:** Das Publish-Verzeichnis ist rund 175 MB groß. Die Kopie verlängert den Start dieser einen Fixture.
- **Restrisiko durch Ausschluss 7:** `PluginIntegrityAppFixture` überschreibt beim Start ihre Test-Plugins im gemeinsamen Ordner. Hat eine parallel gestartete Anwendung mit `PluginIntegrity:Mode=Disabled` Reste davon bereits geladen, kann das Kopieren scheitern. Im verworfenen Parallellauf trat dieses Fehlerbild fünfmal auf, in gültigen seriellen Läufen bisher nicht. Tritt es in den Läufen der Schritte 3 bis 5, 11 oder 13 auf, wird es nicht durch Wiederholung übergangen, sondern dem Anwender mit der Empfehlung gemeldet, Ausschluss 7 aufzuheben.
- **Nachweis nur unter Windows:** Beide Hypothesen beruhen auf Windows-Dateisperren. Die CI läuft unter Ubuntu und kann die Behebung voraussichtlich nicht belegen; maßgeblich sind die lokalen Läufe.
- **Lizenzen:** Keine neuen Abhängigkeiten, kein Risiko erkennbar.

Eine Querschnittsliste entfällt, weil `inventory/querschnitt.md` nicht existiert und keine projektweite Konvention geändert wird.

## Umsetzungsreihenfolge

1. **Ursache der Health-Fehler (T1) analysieren**
   - Voraussetzungen: Keine
   - Beschreibung: Analyse T1 ausführen, Entscheidungsregel anwenden und Ergebnis im Plan festhalten. Noch keine dauerhafte Codeänderung.
2. **Health-Fehler beheben**
   - Voraussetzungen: Schritt 1 mit nachgewiesener Ursache
   - Beschreibung: Fix umsetzen, die Tests aus H2 und H5 auf eigene Anwendungsverzeichnisse umstellen und Reste im Test-Output einmalig löschen. Danach die Unit-Tests ohne `OsInterface` zweimal nacheinander ohne Bereinigung ausführen; auch der zweite Lauf muss fehlerfrei sein, und im Test-Output darf kein neues Plugin-Verzeichnis zurückbleiben. Eigener Commit.
3. **Ursache des Plugin-Workspace-Fehlers (T2) analysieren**
   - Voraussetzungen: Schritt 2; Chromium-Revision 1255; neu veröffentlichte Anwendung (`dotnet publish Rezepte.Web -c Release`)
   - Beschreibung: Analyse T2 einschließlich der Fixtures für Integrity und Foto-Import ausführen, Entscheidungsregel anwenden und Ergebnis im Plan festhalten. Noch keine dauerhafte Codeänderung.
4. **Plugin-Workspace-Fehler beheben**
   - Voraussetzungen: Schritt 3 mit nachgewiesener Ursache; Entscheidung des Anwenders zu Ausschluss 7
   - Beschreibung: Regressionstest schreiben und Fehlschlag nachweisen, dann den Fix umsetzen. Anschließend die vollständige Browser-Suite dreimal nacheinander fehlerfrei ausführen. Eigener Commit.
5. **Neue Ausgangsbasis und Vorher-Stand der Screenshots festhalten**
   - Voraussetzungen: Schritt 2; Schritt 4, sofern er nach der Entscheidungsregel T2 nicht entfällt; veröffentlichte Anwendung mit diesen Fixes; npm-Abhängigkeiten in `scripts/screenshots`; Chromium-Revision 1234; **unverändertes** `generate-screenshots.js`
   - Beschreibung: Unit-Tests (beide Lanes) und Browser-Suite seriell ausführen und Ergebnisse festhalten. Danach den Ablauf „Vorher-Stand der Screenshots erzeugen“ ausführen und die Bilder außerhalb des Repositories sichern. Beides ist der Vergleichsstand für die Jumplist-Änderung. Ohne gesicherte Bilder darf Schritt 10 nicht beginnen.
6. **Schalter verifizieren und Nebenwirkungen bewerten, Teil A**
   - Voraussetzungen: Chromium-Revisionen 1234 und 1255 im Playwright-Cache (vorhanden); npm-Paket `playwright` 1.62.0 in einem temporären Verzeichnis außerhalb des Repositories; interaktive Windows-Sitzung
   - Beschreibung: Matrix V1 bis V6 ausführen und Freigabe 1 anwenden. Im selben Schritt Quelltextsichtung sowie Vergleich von `navigator.webdriver`, User-Agent und Version durchführen und Freigabe 2 auf Teil A anwenden. Ergebnis für den PR festhalten. Dabei bestätigen, dass npm-Paket 1.62.0 tatsächlich Revision 1234 startet; das Inventar hat dies nur abgeleitet.
7. **`ChromiumLauncher` ohne Schalter anlegen und Fixture umstellen**
   - Voraussetzungen: Schritt 6 ohne Haltentscheidung
   - Beschreibung: Launcher mit leerer Argumentliste anlegen, damit das Verhalten zunächst dem heutigen Stand entspricht. `PlaywrightBrowserFixture` umstellen.
8. **Regressionstest schreiben und Fehlschlag nachweisen**
   - Voraussetzungen: Schritt 6 mit erfolgreicher Positivkontrolle, Schritt 7
   - Beschreibung: `ChromiumJumpListTests` anlegen. Der Test muss mit leerer Argumentliste fehlschlagen. War die Positivkontrolle nicht reproduzierbar, entfällt dieser Test, weil er ohne Aussagekraft bestünde; der reproduzierende Test ist dann der Guard-Test aus Schritt 9.
9. **Scanner und Guard-Tests schreiben und Fehlschlag nachweisen**
   - Voraussetzungen: Schritt 7; `RepositoryPaths` (vorhanden)
   - Beschreibung: `ChromiumLaunchScanner` und `ChromiumLaunchGuardTests` nach den Regeln R1 bis R5 anlegen. Erwarteter Fehlschlag: fehlender Schalter und direkter Import in `generate-screenshots.js`. Die Aufrufe über `ChromiumLauncher` dürfen nicht gemeldet werden.
10. **JavaScript-Launcher ohne Schalter anlegen und Skript umstellen**
    - Voraussetzungen: Vorher-Stand der Screenshots aus Schritt 5; Guard-Test aus Schritt 9
    - Beschreibung: `chromium-launcher.js` mit leerer Argumentliste anlegen und `generate-screenshots.js` umstellen. Die Import-Regel R3 muss nun bestehen.
11. **Nebenwirkungen bewerten, Teil B, und Schalter verankern**
    - Voraussetzungen: Schritte 5, 6 und 8 bis 10 (Schritt 8, sofern er nicht entfällt)
    - Beschreibung: Schalter in beiden Launchern nur im Arbeitsverzeichnis setzen. Browser-Suite und Screenshot-Skript ausführen, mit Schritt 5 vergleichen und Freigabe 2 anwenden. **Erst bei positivem Ergebnis** den Schalter mit Beleg in der XML-Dokumentation und im Modulkommentar einchecken. Regressionstest und Guard-Test müssen dann vollständig bestehen. Die Schritte 7 bis 11 bilden einen gemeinsamen Commit, damit kein Stand mit fehlschlagendem Guard-Test entsteht.
12. **Dokumentation ergänzen**
    - Voraussetzungen: Schritte 2, 4, 6 und 11
    - Beschreibung: Die drei genannten Dokumente aktualisieren.
13. **Reale Abnahme unter Windows**
    - Voraussetzungen: Schritt 11; veröffentlichte Anwendung (`dotnet publish Rezepte.Web -c Release`); npm-Abhängigkeiten in `scripts/screenshots`
    - Beschreibung: Nacheinander die Unit-Tests, die vollständige Browser-Suite und das Screenshot-Skript ausführen. `CustomDestinations` jeweils vor und nach Browser-Suite und Skript mit Name, Größe, Änderungszeit und Hash vergleichen. Zusätzlich je Stack einen Start mit `PWDEBUG=1` prüfen und die Browser-Suite kurz mit `PLAYWRIGHT_BROWSERS_PATH` auf einem leeren Verzeichnis starten, um das unveränderte Überspringen zu belegen. Screenshots zurücksetzen. Weicht ein Ergebnis von der Bewertung in Schritt 11 ab, gilt Freigabe 2 erneut.
14. **PR gegen `staging` vorbereiten**
    - Voraussetzungen: Schritte 1 bis 13
    - Beschreibung: PR-Text mit den Pflichtangaben aus dem folgenden Abschnitt erstellen.

### Pflichtangaben im PR

- Ergebnis der Matrix V1 bis V6 je Revision, einschließlich Positivkontrolle, und gewählter Schalter mit Begründung
- Nebenwirkungen von `--test-type` aus Teil A und B mit dem Ergebnis der Freigabe
- Ergebnis der realen Abnahme mit Anzahlen vorher und nachher
- Messgrenzen: Dateiflut mit 1.984 Dateien nicht reproduziert; Zuordnung zu diesem Repository nicht belegt; normale Starts nutzen die Headless-Shell
- Scope-Entscheidung zum Aufräumen
- Je vorbestehendem Testfehler: nachgewiesene Ursache, Behebung und Testläufe vorher und nachher
- Entscheidung zu `PluginIntegrityAppFixture` und `ImportPhotoAppFixture` (Ausschluss 7)
- Bekannte Grenzen des Guard-Tests
- **Brechende Änderung:** Die Erweiterung von `UpdateCalendarEventDto`/`ICalendarService.UpdateEventAsync` um `RecipeId` (Scope-Erweiterung 5) ändert den bestehenden Vertrag von `PUT api/calendar/{id}`: Ruft ein externer Client diesen Endpunkt auf, ohne `recipeId` mitzusenden, wird die bisherige Rezept-Zuordnung jetzt gelöscht statt unverändert gelassen (vorher wurde `RecipeId` beim Update serverseitig gar nicht angefasst). Muss in den Release Notes stehen.

## Nachträgliche Scope-Erweiterungen (siehe `requirement.md`, Abschnitt „Nachträgliche Scope-Entscheidungen")

Die ursprüngliche Planung oben (Schritte 1–14) deckt nur die Jumplist-Vermeidung selbst ab. Im Verlauf der Bearbeitung hat der Anwender den Scope mehrfach erweitert; Details und Begründungen stehen in `requirement.md`, hier nur die Kurzfassung je Erweiterung:

- **Zweite Erweiterung:** `DemoDataSeeder.SeedCalendarAsync`/das Screenshot-Skript scheiterten am Kalender-Schritt, wenn der fünfte gesäte Termin in den Folgemonat fiel. Behoben, damit das Skript unabhängig vom aktuellen Datum durchläuft.
- **Dritte Erweiterung:** Roher „:t"-Text hinter jeder Uhrzeit in der Kalenderansicht (fehlerhafter Format-String). Behoben über `ToString("t", CultureInfo.CurrentCulture)`.
- **Vierte Erweiterung:** `Calendar.razor` wandte zusätzlich `.ToLocalTime()` auf den bereits lokalen `Occurrence`-Wert an und verschob dadurch Anzeige und Monatsgrenzen um die Zeitzonendifferenz. Behoben durch Entfernen der redundanten Konvertierung.
- **Fünfte Erweiterung:** Mehrere vorbestehende, außerhalb des bisherigen Diffs liegende Fehler in `CalendarEventDialog.razor` (Rezept-Zuordnung speicherte nicht, „Wöchentlich" erzeugte keine Serie, unlokalisierte Wochentagsnamen, Tageszeit-Label nicht klickbar) sowie dasselbe `.ToLocalTime()`-Muster in `ScheduledRecipes.razor`. Die Fertigstellung dieser Erweiterung deckte zwei weitere Logikfehler auf (Serienstart doppelt in `CalendarService.GetOccurrencesAsync`, Bearbeiten eines Serientermins verschob den Serienbeginn in `Calendar.razor`) sowie zwei umgebungsabhängige Testfehler (kulturabhängige Assertion, monatsendabhängiger Test) und fehlende Validierung/Klick-Verknüpfung im Dialog. Alle in dieser Bearbeitung behoben; siehe Commit-Historie. Das Löschen eines einzelnen Serientermins bleibt ohne echte Einzelvorkommen-Unterstützung (nur Warnhinweis vor dem Löschen der gesamten Serie); die Vollfunktion ist als Issue [#291](https://github.com/martin-stromberg/Rezepte/issues/291) erfasst und nicht Teil dieses Scopes.
- **Sechste Erweiterung:** `DateTime.UtcNow` statt lokaler Zeit zur Bestimmung des „heutigen Tages" an vier Stellen (`Calendar.razor`, `ScheduledRecipes.razor`, `CalendarEventDialog.razor`, `CalendarController.cs`). Behoben durch `DateTime.Now`/`.Today`, konsistent mit der bestehenden Architektur dieser Anwendung (Server und Client teilen sich dieselbe naive lokale Wand-Uhrzeit ohne echte UTC-Semantik, siehe Kommentar in `Calendar.razor`'s `LoadMonthAsync`).

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `LaunchPersistentContextAsync_FullChromiumOnWindows_CreatesNoCustomDestinationsFile` | `ChromiumJumpListTests` | **Reproduzierender Regressionstest.** Startet den vollen Chromium mit eindeutigem Profil über `ChromiumLauncher` und prüft, dass keine neue oder geänderte Jumplist auf dieses Profil verweist. Außerhalb von Windows oder ohne Chromium wird er übersprungen. |
| Hilfsmethode für den Bestandsvergleich | `ChromiumJumpListTests` | Erfasst den Bestand und ordnet Dateien über den Profilnamen dem Lauf zu; ein fehlender Ordner zählt als leer. Räumt nur eigene Artefakte auf. |
| `RepositorySources_DirectChromiumLaunch_IsNotPresentOutsideCentralLaunchers` | `ChromiumLaunchGuardTests` | Keine ungeschützten Starts in C#- und JavaScript-/TypeScript-Dateien (R1 bis R3); beide Technologien wurden tatsächlich geprüft |
| `CentralLaunchers_LaunchArguments_ContainVerifiedSwitchInBothStacks` | `ChromiumLaunchGuardTests` | Beide Launcher enthalten den verifizierten Schalter, verwenden ihn bei jedem Start und haben gleiche Argumentlisten |
| `RepositorySources_IneffectiveJumpListSwitch_IsNotUsed` | `ChromiumLaunchGuardTests` | `--disable-custom-jumplist` wird nirgends als Startargument gesetzt |
| `FindViolations_UnprotectedLaunch_IsReported` (Theory) | `ChromiumLaunchGuardTests` | Der Scanner erkennt Beispielverstöße: beide .NET-Startmethoden auf `playwright.Chromium`, beide auf einer Variablen vom Typ `IBrowserType`, Zuweisung von `playwright.Chromium`, Aufruf mit Zeilenumbruch vor dem Methodennamen, `require`, `import` und dynamischen Import |
| `FindViolations_CentralLauncherUsage_IsNotReported` (Theory) | `ChromiumLaunchGuardTests` | Kein Fehlalarm bei `ChromiumLauncher.LaunchAsync`, `ChromiumLauncher.LaunchPersistentContextAsync` (auch mit Namespace oder Zeilenumbruch), Erwähnungen in Kommentaren und unbeteiligtem Code |
| `ApplicationDirectory_WorkspaceFixture_IsIsolatedFromSharedPublishDirectory` (vorläufig, T2) | `PluginWorkspaceBrowserTests` | Die Anwendung läuft in einem eigenen Verzeichnis ohne Test-Plugins aus dem gemeinsamen Publish-Verzeichnis. Der Test legt dort vorher selbst ein eindeutig benanntes Test-Verzeichnis ohne DLLs an und entfernt es wieder; sonst bestünde er auch bei zufällig leerem Ordner. |

Für das Verzeichnis im letzten Test muss die Kopie nach dem Anlegen entstehen. Der Test prüft deshalb die Kopierlogik der Fixture direkt und startet dafür keine zweite Anwendung.

### Betroffene bestehende Tests

Die Jumplist-Änderung erfordert keine Anpassung, da die öffentliche Schnittstelle von `PlaywrightBrowserFixture` gleich bleibt. Alle Browsertests laufen mit den neuen Startargumenten und dienen als Regressionsprüfung.

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `PluginManagerTests.InitializeAsync_ShouldDiscoverExternalPluginFromApplicationBaseDirectory` | Vorläufig (T1): verwendet ein eigenes Anwendungsverzeichnis statt des gemeinsamen Test-Outputs |
| `PluginManagerTests.InitializeAsync_ShouldIgnoreDotDirectory_InApplicationBaseDirectoryRoot` | Vorläufig (T1): wird ebenfalls auf ein eigenes Anwendungsverzeichnis umgestellt. Nicht Ursache des 503, aber Verstoß gegen die neue Testregel. Assertions bleiben unverändert. |
| `PluginManagerTests.CreateServices` (Hilfsmethode) | Vorläufig (T1): reicht das Anwendungsverzeichnis optional an `PluginManager` durch |
| Acht Testfälle in `HealthEndpointTests` und `HealthEndpointPathBaseTests` | Keine Änderung; sie sind die reproduzierenden Tests für T1 und müssen nach dem Fix bestehen |
| `PluginWorkspaceBrowserTests.CheckButton_WhenSystemTempBroken_InstallsReleaseViaPluginsWorkFallback` | Keine Änderung der Assertions; muss nach dem Fix auch in der vollständigen Suite bestehen |

### E2E-Tests (primärer Funktionsnachweis)

Die Anforderung ändert keinen Benutzerfluss der Anwendung; neue UI-Szenarien und geometrische Prüfungen entfallen. Der Funktionsnachweis braucht trotzdem einen echten Browser, weil nur dieser die Jumplist-Dateien schreibt.

| Priorität | Szenario | Testdatei / Testklasse | Abgedecktes Akzeptanzkriterium | Warum E2E nötig ist |
|-----------|----------|------------------------|-------------------------------|-------------------|
| Pflicht | Voller Chromium mit Launch-Standard erzeugt keine Jumplist | `ChromiumJumpListTests` | Keine neue Datei für das temporäre Testprofil | Die Dateien entstehen nur im Zusammenspiel von Chromium und Windows |
| Pflicht | Vollständige Browser-Suite mit Launch-Standard | Bestehende Klassen in `Rezepte.Tests.Browser` | Repräsentativer Chromium-Lauf nach der Änderung; Bewertung der Nebenwirkungen | Zeigt Nebenwirkungen des Schalters auf echte Abläufe |
| Pflicht (manuelle Abnahme) | `generate-screenshots.js` läuft vollständig durch, Bilder entsprechen dem Vorher-Stand | Kein automatisierter Test | Launch-Standard im Screenshot-Skript; Bewertung der Nebenwirkungen | Das Skript hat keine Testinfrastruktur und wird in der CI nicht ausgeführt |
| Pflicht | Plugin-Update über den `.work`-Fallback in der vollständigen Suite | `PluginWorkspaceBrowserTests` | Behebung des Testfehlers T2 | Der Fehler entsteht nur mit echten Anwendungsprozessen und Dateisperren |

Anzupassende bestehende E2E-Tests: Keine Änderung an Testmethoden; für T2 ändert sich voraussichtlich nur `PluginWorkspaceAppFixture` samt Erweiterungspunkt in `RezepteAppFixture`.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Browsertests (Happy Path) | Entwickler startet die Browser-Suite unter Windows | Chromium 1255 installiert; noch kein Testprofil; Bestand erfasst | Suite läuft über Fixture und `ChromiumLauncher`, danach Bestandsvergleich | Testergebnis wie in der neuen Ausgangsbasis (Schritt 5); keine dem Lauf zugeordnete Jumplist | Schritt 13 |
| 2 | Screenshot-Skript | Entwickler startet `node generate-screenshots.js` | Anwendung veröffentlicht; Chromium 1234 installiert; Bestand erfasst; Vorher-Bilder des unveränderten Skripts gesichert | Skript startet Chromium über `launchChromium`, danach Bestands- und Bildvergleich | Alle Screenshots entstehen ohne Layoutabweichung; keine zugeordnete Jumplist | Schritte 11 und 13 |
| 3 | Voller Browser | Regressionstest | Eindeutiges neues Profil | Start ohne Schalter erzeugt eine Jumplist, Start mit Standard nicht | Test zuerst rot, dann grün | V1, V3 und `ChromiumJumpListTests` |
| 4 | Debug-Lauf | Entwickler setzt `PWDEBUG=1` | Playwright erzwingt `chrome.exe` headed | Start über die zentralen Launcher, danach Bestandsvergleich | Browserfenster erscheint; keine dem Testprofil zugeordnete Jumplist | V5 und Schritt 13 |
| 5 | Regression durch neuen Code | Entwickler ergänzt einen direkten Chromium-Start in C# oder JavaScript | Guard-Test vorhanden | PR löst die blockierende Lane aus | Der Build schlägt mit Datei und Zeile fehl; Aufrufe über `ChromiumLauncher` bleiben unbeanstandet | `ChromiumLaunchGuardTests` |
| 6 | Fehlende Voraussetzung | Browser-Suite ohne installiertes Chromium | Binary fehlt | Launcher wirft `PlaywrightException`, Fixture setzt `UnavailableReason` | Tests werden wie bisher mit Begründung übersprungen | Lauf mit leerem `PLAYWRIGHT_BROWSERS_PATH` in Schritt 13 |
| 7 | Wiederholter Unit-Lauf | Entwickler startet die Unit-Tests zweimal unter Windows | Test-Output enthält Dateien des ersten Laufs | Beide Läufe ohne Bereinigung dazwischen | Alle Health-Tests bestehen in beiden Läufen | Schritt 2 |
| 8 | Wiederholte Browser-Suite | Entwickler startet die vollständige Suite mehrfach unter Windows | Publish-Verzeichnis enthält möglicherweise Reste früherer Läufe | Drei Läufe nacheinander | `PluginWorkspaceBrowserTests` besteht in jedem Lauf | Schritt 4 |
| 9 | Unzulässige Nebenwirkung | Bewertung Teil A oder B zeigt eine nicht akzeptable Wirkung | Schalter noch nicht eingecheckt | Schalter verwerfen, Umsetzung anhalten, Alternative durch Matrix und Bewertung führen | Kein Schalter mit unzulässiger Nebenwirkung im Repository; Anwender ist informiert | Freigabe 2 in den Schritten 6 und 11 |

Wartesituation: Chromium schreibt Jumplists verzögert. Regressionstest und Abnahme warten daher vor dem Schließen und vergleichen erst danach. Eine Wiederaufnahme nach Unterbrechung ist nicht nötig; ein abgebrochener Lauf wird mit neuem Profil wiederholt.

## Offene Punkte

| # | Offener Punkt | Empfohlener Vorschlag |
|---|---------------|----------------------|
| 1 | Laufzeitnachweis und Nebenwirkungsbewertung für `--test-type` stehen aus | Schritte 6 und 11 ausführen und beide Freigaben anwenden. Blockiert die Planung nicht, aber das Verankern des Schalters in Schritt 11. |

Scope-Ausschluss 7 wurde am 2026-12-27 vom Anwender bestätigt (siehe Tabelle „Scope-Ausschlüsse”).
