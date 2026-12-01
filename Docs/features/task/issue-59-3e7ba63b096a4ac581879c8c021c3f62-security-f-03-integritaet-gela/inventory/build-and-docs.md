# Build, Release-Provenance und Dokumentation

Bestandsaufnahme der Build-/Publish-Kopierpfade, des Release-Packagings und des Dokumentationsstands für Plugin-Integrität, Dateirechte und Provenance.

## MSBuild-Targets für Plugin-Artefakte
Datei: `Rezepte.Web/Rezepte.Web.csproj` Z. 62–99

- `ImportPluginProject`-Items: `Rezepte.Import.Plugins.Backup`, `.AIFoto`, `.AIUrl` mit Metadatum `PluginName`.
- `BuildImportPlugins` (Z. 73–75, `BeforeTargets="CopyImportPluginsToOutput;CopyImportPluginsToPublish"`, nur bei Einzelprojekt-Build): baut die Pluginprojekte via `MSBuild`-Task mit `RezepteWebReferencePath=$(TargetDir)Rezepte.Web.dll`.
- `CopyImportPluginsToOutput` (Z. 77–87, `AfterTargets="Build"`): löscht `$(OutputPath)plugins` und kopiert den Build-Output der drei Pluginprojekte flach nach `plugins/<PluginName>/`; zusätzlich `$(ExternalImportPluginsPath)` (`external/rezepte-import-plugins-private/artifacts/plugins`, falls vorhanden).
- `CopyImportPluginsToPublish` (Z. 89–99, `AfterTargets="Publish"`): analog für `$(PublishDir)plugins`.
- **Es wird kein Hash-Manifest oder sonstiger Integritätsnachweis erzeugt** — die Kopie enthält nur die Dateien.

Hinweis Build-Reihenfolge: Die Pluginprojekte referenzieren `Rezepte.Web.dll` über `HintPath ..\Rezepte.Web\bin\$(Configuration)\$(TargetFramework)\Rezepte.Web.dll` (Fallback ohne `RezepteWebReferencePath`, z. B. `Rezepte.Import.Plugins.AIUrl.csproj`). Ein direkter Build von `Rezepte.Tests` schlägt daher fehl, solange `Rezepte.Web` noch nicht gebaut ist (im Test-Ausgangslauf dokumentiert, siehe [tests.md](tests.md)). Die CI baut `Rezepte.Web` immer zuerst.

## Release-Packaging (CI)
Datei: `.github/actions/build-and-package/action.yml`

- Self-contained Publish für `linux-x64` und `win-x64` (`dotnet publish ... --self-contained true`), ZIPs `release-linux-x64.zip`/`release-win-x64.zip`.
- `release-metadata.json` pro Publish (Z. 70–101): `version`, `publishedAt`, `commitSha`, `repository`, `runtimeIdentifier` — Provenance-Anker der mitgelieferten Plugins (gleicher Commit wie das Release).
- `update.json` (Z. 115–166): `sha256` und `sizeBytes` je Release-ZIP — SHA-256 der Gesamtartefakte existiert bereits als Release-Metadatum.
- **Kein Plugin-spezifisches Manifest und keine Datei-Hashes der Plugin-DLLs.**

## Referenzimplementierung SHA-256 (Contract-Export)
Datei: `scripts/Export-ImportContract.ps1`

- `Get-Sha256` (Z. 89–91): SHA-256-Dateihash als lowercase Hex.
- `contract-export.json`: Manifest mit `exportFormat`, `contractVersion`, `sourceCommit` und Dateiliste mit SHA-256 je Datei (Z. 608); ZIP-Gesamthash in `contract-export.metadata.json` — dokumentiert in `Docs/help/import-plugins.md` Z. 138–159.
- Existiert als wiederverwendbares Muster für ein Plugin-Manifestformat.

## Dokumentationsstand

### `Docs/install.md`
- Schritt 4 (Z. 90–99): dedizierter Account `rezepte`, `sudo chown -R rezepte:rezepte /var/www/rezepte`; `plugins/` wird als eines der schreibbaren Unterverzeichnisse genannt.
- systemd-Unit (Z. 117–143, 208–233): `ProtectSystem=strict`, `ReadWritePaths=/var/www/rezepte`, `PrivateTmp=true`.
- **Kein eigenes Kapitel für Dateirechte der Plugin-Verzeichnisse; keine `chmod`-Vorgaben für `plugins/` und keine Windows-ACL-Empfehlung.**

### `Docs/deployment-guide.md`
- Behandelt ausschließlich Google-Credentials — kein Plugin-Deployment, keine Rechte.

### `Docs/security.md`
- 28 Zeilen; Security-Maßnahmenliste ohne Plugin-Integritätsthema. Einzige Plugin-Nähe: „PATs für private GitHub-Pluginquellen verbleiben im geschützten Secret-Speicher" (Z. 22).

### `Docs/help/import-plugins.md`
- Dokumentiert Discovery (DLLs direkt unter `plugins` und in direkten Unterordnern, Z. 89), Build-/Publish-Kopie der drei Repo-Plugins (Z. 91), Versionsverzeichnisse `plugins/<Name>@<ReleaseTag>/` und `.install-state.json` (Z. 35–43), Quellen-Trust-Gate und Arbeitsverzeichnisse.
- Dokumentiert die manuelle Ablage von Plugin-DLLs als gültigen Weg — relevant für die offene Frage „unmanaged Plugins".
- **Kein Abschnitt zu Integrität, Hashes, Signaturen, Dateirechten oder Release-Provenance der geladenen Plugins.**

## Konfiguration
- `appsettings.json` Z. 20–24: Sektion `PluginUpdates` (`GitHubApiBaseUrl`, `TimeoutSeconds`, `UserAgent`; `WorkDirectory` optional im Modell). Keine Integritäts-/Enforcement-Sektion vorhanden.
