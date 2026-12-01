# Anforderungsübersetzung

## Metadaten

- Aufgaben-ID: `3e7ba63b-096a-4ac5-8187-9c8c021c3f62`
- Branch: `task/issue-59-3e7ba63b096a4ac581879c8c021c3f62-security-f-03-integritaet-gela`
- Verknüpftes Issue: `martin-stromberg/Rezepte` #59 — „Security F-03: Integritaet geladener Import-Plugins sicherstellen" (entstanden aus Security-Review #54)
- Kundenanforderung: Sicherstellen, dass nur freigegebene Import-Plugins in den Webprozess geladen werden; Plugin-Artefakte müssen per Signatur oder Hash prüfbar sein, Plugin-Verzeichnisse restriktive Dateirechte besitzen und die CI-/Release-Provenance der Plugins dokumentiert werden.

## Fachliche Zusammenfassung

Der `PluginManager` lädt derzeit jede `*.dll`, die unter den Plugin-Roots (`{ContentRootPath}/plugins`, `{BaseDirectory}/plugins`) entdeckt wird, ohne Integritätsnachweis: `DiscoverExternalPlugins` enumeriert die Kandidaten und `DiscoverFromAssembly` lädt sie über `PluginLoadContext.LoadFromAssemblyPath` und instanziiert `IImportPlugin`-/`IImportHandler`-Typen — eine Signatur-, Hash- oder sonstige Integritätsprüfung existiert im gesamten Lade-, Validierungs- und Installationspfad nicht (verifiziert). Es wird ein Freigabe-/Integritätsmechanismus eingeführt, der jedes Plugin-Artefakt anhand eines hinterlegten, manipulationssicher referenzierbaren Soll-Zustands (Hash-Manifest pro Plugin-Verzeichnis bzw. pro Installation) vor dem Laden prüft; nicht verifizierbare oder abweichende Artefakte werden nicht geladen und erhalten einen eigenen Fehlerstatus. Ergänzend werden die Dateirechte der Plugin-Verzeichnisse deploymentseitig restriktiv festgelegt und dokumentiert sowie die CI-/Release-Provenance der mitgelieferten und quelleninstallierten Plugins dokumentiert.

## Fachlicher Scope

- **Verarbeitungseinheit:** Ein einzelnes Import-Plugin-Artefakt — konkret eine Plugin-Assembly (`*.dll`) inklusive des sie tragenden Plugin-Verzeichnisses unterhalb eines Plugin-Roots — im Lebenszyklus „ausgeliefert/installiert → erkannt → verifiziert → geladen bzw. abgelehnt". Die beobachtete Einheit für die Verifikation ist das Plugin-Verzeichnis (flach `plugins/<Name>/`, versioniert `plugins/<Name>@<ReleaseTag>/`) bzw. die direkt unter `plugins` liegende DLL.
- **Auslösende Ereignisse:**
  - Plugin-Erkennung beim Anwendungsstart bzw. Reload (`PluginManager.InitializeAsync`/`ReloadAsync`/`CoordinateReloadAsync` → `InitializeCoreAsync` → `DiscoverPlugins`).
  - Installation bzw. Update eines Plugin-Pakets aus einer GitHub-Pluginquelle (`PluginUpdateService.DownloadValidateInstallAsync` → `PluginPackageValidator.ValidateAsync` → `PluginPackageInstaller.InstallWithReloadTrackingAsync`).
  - Build/Publish der Anwendung (MSBuild-Targets `BuildImportPlugins`, `CopyImportPluginsToOutput`, `CopyImportPluginsToPublish` in `Rezepte.Web.csproj`), die die drei Repo-Plugins nach `plugins/<PluginName>/` kopieren.
  - Manuelles Ablegen von Plugin-Dateien im `plugins`-Verzeichnis durch einen Betreiber.
- **Erwartete Wirkung:**
  - Es werden ausschließlich Plugin-Artefakte geladen, deren Integrität gegen einen hinterlegten Soll-Wert (SHA-256-Manifest oder gleichwertige Signatur) verifiziert wurde; Artefakte ohne verifizierbare Provenance oder mit abweichendem Hash werden nicht geladen und erscheinen in der Pluginverwaltung mit einem erkennbaren Fehlerstatus.
  - Der Paketprüfpfad (`PluginPackageValidator`/`PluginUpdateService`) verifiziert die Integrität des heruntergeladenen Release-Assets bzw. seines Inhalts, bevor Dateien in den produktiven `plugins`-Bestand übernommen werden.
  - Die Plugin-Verzeichnisse sind betriebsseitig so berechtigt, dass nur das Service-Konto der Anwendung schreiben kann; die Berechtigungsvorgaben sind in der Installations-/Deployment-Dokumentation festgehalten.
  - Die Provenance der Plugins ist dokumentiert: mitgelieferte Plugins stammen aus demselben Release-Build/Commit wie das Release-ZIP (SHA-256 der Release-Artefakte ist bereits im Release-Workflow vorhanden), quelleninstallierte Plugins sind über `PluginSourceRelease`-Einträge (Release-Tag, GitHub-Release-ID, Asset-ID) zurückverfolgbar.
- **Umgang mit fehlenden Objekten:**
  - Hash-Manifest/Integritätsreferenz pro Plugin-Verzeichnis: erzeugen — existiert derzeit nicht. Für mitgelieferte Plugins im Build-/Publish- bzw. Packaging-Schritt erzeugen; für quelleninstallierte Plugins beim Installationspfad aus dem Paketinhalt ableiten und persistieren (Kandidaten: Manifest-Datei im Plugin-Verzeichnis und/oder Erweiterung von `PluginInstallEntry` in `plugins/.install-state.json` sowie `PluginSourceRelease` um Hash-Felder).
  - Fehlerstatus für Integritätsverletzung: erzeugen — `PluginStatus` kennt nur `Loaded`, `Missing`, `Incompatible`, `LoadFailed`, `RuntimeFailed`; ein eigener Status (z. B. `IntegrityFailed`) oder eine bewusste Wiederverwendung ist zu entscheiden.
  - Manuell abgelegte, nicht quelleninstallierte Plugin-Dateien (flache `plugins/*.dll`, unmanaged Verzeichnisse): keine Provenance vorhanden — Verhalten zu entscheiden (strikte Ablehnung vs. Admin-Freigabefluss vs. Warn-Modus), siehe Offene Fragen.
  - GitHub-Release-Asset-Digest: `GitHubReleaseAsset` erfasst derzeit nur `Id`, `Name`, `DownloadUrl` — das von der GitHub-API bereitgestellte `digest`-Feld (SHA-256) wird nicht ausgewertet; kann als optionale ZIP-Ebene-Verifikation ergänzt werden.
- **Scope-Ausschlüsse:**
  1. Keine Sandbox oder Prozess-Isolation des Plugin-Codes — Integrität bedeutet hier Herkunfts-/Unversehrtheitsnachweis, kein Ausführungscontainment; verifizierte Plugins laufen weiterhin im Webprozess.
  2. Keine Verpflichtung auf Authenticode- oder Strong-Name-Signierung — das Akzeptanzkriterium verlangt „Signatur **oder** Hash"; die primäre Deployment-Plattform ist linux-x64, wo Authenticode-Verifikation ohnehin nicht runtime-nativ ist. Signatur-Mechanismen bleiben eine Option, sind aber nicht erforderlich.
  3. Keine Änderung des Plugin-Vertrags (`Rezepte.Import.Abstractions`, `Rezepte.Import.PluginSdk`) und keiner Plugin-Implementierung (`Rezepte.Import.Plugins.*`) — die Integritätsprüfung ist hostseitig.
  4. Keine Laufzeit-Malware-Prüfung oder Verhaltensanalyse der Plugin-Inhalte.
  5. Keine Änderung am bestehenden Trust-Gate der Pluginquellen (`PluginSource.Enabled`, `PluginSource.TrustConfirmed`) — die Quellenfreigabe bleibt Admin-Entscheidung; die Artefakt-Integrität ist eine zusätzliche, davon unabhängige Ebene.

## Betroffene Klassen und Komponenten

### Lade- und Erkennungspfad

- `Rezepte.Web/Services/Import/Plugins/PluginManager.cs` — `DiscoverPlugins` (Zeile 252), `DiscoverExternalPlugins` (Zeile 260), `GetPluginAssemblyCandidates` (Zeile 303), `DiscoverFromAssembly` (Zeile 314): hier erfolgt das ungeprüfte `LoadFromAssemblyPath`; Verifikations-Hook vor dem Laden.
- `Rezepte.Web/Services/Import/Plugins/PluginStatus.cs` — neue oder erweiterte Statuswerte für Integritätsablehnung.
- `Rezepte.Web/Services/Import/Plugins/ImportPluginDescriptor.cs` — ggf. Erweiterung um Integritäts-/Provenance-Angaben für die Admin-Anzeige.
- `Rezepte.Web/Services/Import/Plugins/IPluginManager.cs` — Interface ggf. um Verifikations-API erweitern.

### Installations- und Validierungspfad

- `Rezepte.Web/Services/Import/Plugins/PluginPackageValidator.cs` / `IPluginPackageValidator` — Paketprüfung um Integritätsverifikation des ZIP-Inhalts (Manifestabgleich) erweitern.
- `Rezepte.Web/Services/Import/Plugins/PluginUpdateService.cs` — `DownloadValidateInstallAsync`: optionale Asset-Digest-Prüfung des Downloads (`GitHubReleaseClient.DownloadAssetAsync`), Persistierung der verifizierten Hashes im Release-Record.
- `Rezepte.Web/Services/Import/Plugins/GitHubReleaseClient.cs` / `GitHubReleaseModels.cs` — `GitHubReleaseAsset` ggf. um `digest`-Feld der GitHub-API erweitern.
- `Rezepte.Web/Services/Import/Plugins/PluginPackageInstaller.cs` — Manifest/Hashes in die versionierten Zielverzeichnisse übernehmen bzw. beim Kopieren erzeugen.
- `Rezepte.Web/Services/Import/Plugins/PluginDirectoryRegistry.cs` / `PluginInstallState.cs` — `PluginInstallEntry` ggf. um Integritätsdaten (Manifest-Hash, Dateihashes) erweitern; `.install-state.json` liegt im verwalteten Root.
- `Rezepte.Web/Entities/PluginSourceRelease.cs` — ggf. neue Felder (Asset-SHA-256, Manifest-Hash) für die Provenance der Quelleninstallationen.

### Neu zu schaffende Komponenten (Vorschlag, keine erfundenen Details)

- Ein Integritätsdienst/-verifier (z. B. `IPluginIntegrityVerifier`/`PluginIntegrityVerifier`) zur Berechnung und zum Abgleich von SHA-256-Manifesten pro Plugin-Verzeichnis — analog zur SHA-256-Praxis des Contract-Exports (`scripts/Export-ImportContract.ps1`, `contract-export.json`).
- Ein Manifestformat (z. B. `plugin-manifest.json` je Plugin-Verzeichnis mit Dateiliste + SHA-256 je Datei) sowie die Erzeugung im Build/Publish für mitgelieferte Plugins (Erweiterung der Targets in `Rezepte.Web/Rezepte.Web.csproj` oder des Packaging-Schritts in `.github/actions/build-and-package/action.yml`).

### Konfiguration und Deployment

- `Rezepte.Web/Configuration/` — ggf. neue Options-Klasse (z. B. `PluginIntegrityOptions`) für Enforcement-Modus; `PluginUpdateOptions` als mögliche Erweiterungsstelle.
- `docs/install.md` (systemd-Unit, Dateirechte-Kapitel) und `docs/deployment-guide.md` — restriktive Rechte für `/var/www/rezepte/plugins` (z. B. Besitz `rezepte:rezepte`, `chmod 750`/`640`; Windows-ACL-Variante dokumentieren). Hinweis: die Anwendung muss `plugins/` selbst schreiben können (Update-Mechanismus, `.install-state.json`, `plugins/.work`), `ReadWritePaths=/var/www/rezepte` bleibt erforderlich — „restriktiv" heißt hier: kein Schreibzugriff für Fremdkonten.
- `docs/help/import-plugins.md`, `docs/security.md` — Dokumentation der Integritätsprüfung, der Verzeichnisrechte und der CI-/Release-Provenance (Repo-Plugins aus demselben Release-Commit; `release-metadata.json` mit `commitSha`; SHA-256 der Release-ZIPs als Release-Metadaten; Quelleninstallationen über `PluginSourceRelease`).

### Tests

- `Rezepte.Tests/Services/Import/` — neue Testdateien nach bestehender Konvention (`Plugin*Tests.cs`, ggf. gesplittet wie `PluginDirectoryRegistryTests_<Area>.cs`): Verifikations-Erfolg/Ablehnung im Discovery-Pfad, Manifestabweichung, fehlendes Manifest, quelleninstallierte vs. unmanaged Verzeichnisse, Rechte-/Modusverhalten; Tests nutzen bereits `File.SetUnixFileMode` für Berechtigungsszenarien.

## Implementierungsansatz

- **Prüf-punkt beim Laden:** Integritätsverifikation im Discovery-Pfad vor `PluginLoadContext.LoadFromAssemblyPath` — idealerweise für das gesamte Plugin-Verzeichnis (Entry-Assembly plus Dependency-DLLs, die der `AssemblyDependencyResolver` laden kann), nicht nur für die Einzeldll, damit der TOCTOU-Spalt zwischen Installation und Laden geschlossen wird.
- **Soll-Referenz:** SHA-256-Manifest pro Plugin-Verzeichnis. Erzeugungspfad je Herkunft: mitgelieferte Plugins beim Build/Release-Packaging (derselbe Commit wie `release.zip`, Provenance über `release-metadata.json` + ZIP-SHA-256 dokumentierbar); quelleninstallierte Plugins beim `PluginPackageValidator`/`PluginPackageInstaller` aus dem verifizierten Paketinhalt; Persistierung der Referenz im verwalteten State (`PluginInstallEntry`/`PluginSourceRelease`) oder als Manifest-Datei im Zielverzeichnis.
- **Ablehnungsverhalten:** Verifikationsfehler → Deskriptor mit Fehlerstatus statt `Loaded`; `SynchronizeSettingsAsync` übernimmt den Status in `PluginSettings`, die Admin-UI zeigt ihn wie bestehende Fehlerstatus an; `CreateActiveHandlersAsync` erzeugt ohnehin nur Handler für `Loaded`-Plugins.
- **Dateirechte:** Dokumentationspflicht in `docs/install.md`/`docs/deployment-guide.md` (Linux: Owner/Mode für `plugins/` und Unterverzeichnisse; Windows: ACL-Empfehlung). Optionaler Start-Check (Unix-Modus via `File.GetUnixFileMode`) mit Warnung oder Fehlerstatus — als Entscheidungsoffene geführt.
- **Provenance-Dokumentation:** Abschnitt in `docs/help/import-plugins.md` (Plugin-Lebenszyklus, Verifikationskette) und `docs/security.md` (Sicherheitsmaßnahmen-Liste); Verweis auf Release-Workflow-Mechanismen (`build-and-package`, `release-metadata.json`, ZIP-SHA-256-Assets).
- **Annahmen (explizit):** (1) Als Primärmechanismus wird ein Hash-Manifest angenommen, da „Signatur oder Hash" gefordert ist und die Linux-Zielplattform Authenticode nicht runtime-nativ unterstützt; ein Schlüssel-basiertes Signaturmodell ist möglich, aber aufwendiger. (2) Die Anwendung darf `plugins/` weiterhin selbst schreiben (Update-Mechanismus ist Bestandsschutz); „restriktive Dateirechte" adressiert Fremdzugriff. (3) Plugins aus dem Hauptrepository gelten durch die Build-Provenance als freigegeben — ein separater Admin-Freigabeschritt pro Repo-Plugin ist nicht naheliegend, aber zu bestätigen.

## Konfiguration

Vorschlag: eigene Options-Sektion (z. B. `PluginIntegrity`) mit Enforcement-Modus (strikt ablehnen / nur warnen / deaktiviert) sowie ggf. Schalter für den Start-Rechte-Check; die konkrete Ebene (globale `appsettings.json`-Sektion vs. Erweiterung von `PluginUpdateOptions`/`PluginUpdates:WorkDirectory`-Nachbarschaft) und die Default-Einstellung sind im Plan festzulegen. Die Freigabelogik selbst soll nicht benutzerspezifisch konfigurierbar sein — sie ist eine Deployment-/Anwendungseigenschaft.

## Akzeptanzkriterien

1. Es werden ausschließlich Plugin-Artefakte geladen, deren Integrität gegen eine hinterlegte SHA-256-Referenz (oder gleichwertige Signatur) verifiziert wurde; abweichende oder nicht verifizierbare Artefakte werden nicht geladen und sind in der Pluginverwaltung mit Fehlerstatus sichtbar.
2. Der Installationspfad aus GitHub-Pluginquellen verifiziert die Integrität des Pakets bzw. der Artefakte vor der Übernahme in das produktive `plugins`-Verzeichnis.
3. Die Plugin-Verzeichnisse besitzen dokumentierte, restriktive Dateirechte (nur das Service-Konto schreibt); die Vorgaben sind für die unterstützten Plattformen in der Installations-/Deployment-Dokumentation festgehalten.
4. Die CI-/Release-Provenance der Plugins ist dokumentiert: Herkunft der mitgelieferten Plugins aus dem Release-Build, Verifikationsmöglichkeiten der Artefakte und Nachvollziehbarkeit quelleninstallierter Releases.
5. Die Solution baut erfolgreich und die Testsuite deckt die neuen Verifikationspfade ab (Erfolg, Abweichung, fehlende Referenz).

## Explizite Nicht-Ziele

- Kein Ausführungs-Sandboxing oder Rechte-Entzug geladener Plugins.
- Keine Pflicht-Signaturinfrastruktur (CA, Zertifikatsverwaltung, Authenticode) — Hash-basierte Integrität genügt den Akzeptanzkriterien.
- Keine Änderung des öffentlichen Plugin-Vertrags und des Contract-Exports (der dortige SHA-256-Mechanismus dient nur als Referenzimplementierung).
- Kein Eingriff in den Update-Ablauf (Download → Validierung → koordinierter Austausch → Reload) über die Integritätserweiterung hinaus.

## Offene Fragen

1. **Umgang mit nicht quelleninstallierten Plugins:** Manuelle Ablage im `plugins`-Verzeichnis (flache DLLs, unmanaged Verzeichnisse) ist heute ein dokumentierter Weg. Sollen solche Artefakte strikt abgelehnt werden, über einen Admin-Freigabefluss (z. B. Hash-Bestätigung beim ersten Erkennen) laufen oder nur unter einem konfigurierbaren Warn-Modus? „Nur freigegebene Plugins werden geladen" legt einen Freigabemechanismus nahe — die konkrete UX (z. B. Hash-Anzeige + Bestätigung in der Pluginverwaltung vs. Manifest-Datei durch den Betreiber) ist zu klären.
2. **Manifest-Umfang:** Soll das Manifest alle Dateien des Plugin-Verzeichnisses (inkl. Dependency-DLLs, die der Resolver laden kann) oder nur die Entry-Assembly abdecken? Vollabdeckung schließt den Resolver-Pfad mit ein und ist die sicherere Variante — Kosten: Manifestpflege.
3. **Referenzort der Hashes:** Manifest-Datei im Plugin-Verzeichnis (einfach, aber selbst im manipulierbaren Verzeichnis — nur wirksam in Kombination mit restriktiven Rechten) vs. Hash-Referenz im verwalteten State/DB (`PluginInstallEntry`, `PluginSourceRelease`, `PluginSetting`) außerhalb oder zusätzlich zur Datei — Festlegung des Vertrauensankers.
4. **Enforcement-Default:** Strikt ablehnen ab Einführung (potenziell breaking für bestehende manuelle Plugin-Ablagen) oder gestufter Rollout (Warn-Modus-Default, strikt konfigurierbar)?
5. **Asset-Digest der GitHub-Quellen:** Soll zusätzlich zum Inhalts-Manifest das `digest`-Feld des Release-Assets zur ZIP-Verifikation herangezogen und in `PluginSourceRelease` persistiert werden?
6. **Rechte-Check zur Laufzeit:** Nur Dokumentation der Rechte-Vorgaben oder zusätzlich ein Start-Check (Unix-Modus prüfen, bei Verletzung warnen bzw. Ladevorgang einschränken)? Windows-ACL-Prüfung ist deutlich aufwendiger — Umfang festlegen.
