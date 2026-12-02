# Import-Plugins

Die Anwendung verwendet für Rezeptimporte ein Plugin-Framework. Der Import auf der Startseite läuft nicht mehr über eine feste Handlerliste, sondern fragt den `PluginManager` nach den aktivierten Import-Plugins in der gespeicherten Reihenfolge.

## Administration

Administratoren finden die Pluginverwaltung in den Einstellungen unter `Plugins`.

Die Liste zeigt jedes bekannte Plugin mit Name, Plugin-ID, Status, Assembly und Handler-Typ. Plugins können dort aktiviert oder deaktiviert werden. Die Reihenfolge wird über die Pfeile nach oben und unten geändert und dauerhaft gespeichert. Plugins mit dem Status `Missing` — bei der Erkennung nicht mehr gefundene Plugins — können zusätzlich über den Entfernen-Symbolbutton aus der Verwaltung gelöscht werden. Dabei wird nur der Verwaltungseintrag entfernt, keine Datei im `plugins`-Verzeichnis. Wird das Plugin bei einer späteren Erkennung wieder gefunden, erscheint es als neuer Eintrag am Ende der Liste.

### GitHub-Pluginquellen

Administratoren können unter `Plugins` globale GitHub-Repositorys als Pluginquellen verwalten. Beim Hinzufügen werden die Repository-URL, die Sichtbarkeit (`Öffentlich` oder `Privat`), die Aktivierung und eine ausdrückliche Vertrauensbestätigung erfasst. Die Vertrauensbestätigung ist beim Hinzufügen erforderlich. Bestehende Quellen können bearbeitet, aktiviert, deaktiviert oder gelöscht werden.

Für private Repositorys kann ein Personal Access Token (PAT) hinterlegt oder über das Feld `PAT aktualisieren` erneuert werden. Der Token wird serverseitig geschuetzt verwaltet und weder in der Pluginliste angezeigt noch an den Browser übertragen. Bei öffentlichen Quellen ist kein Token erforderlich.

Die Prüfung auf neue Plugin-Versionen erfolgt auf zwei Wegen: Beim Start der Anwendung prüft ein Hintergrunddienst einmalig automatisch alle aktivierten und als vertrauenswürdig bestätigten Quellen. Zusätzlich kann ein Administrator jede Quelle einzeln über den Symbolbutton `Auf Updates prüfen` in ihrer Aktionsleiste prüfen. Der Button ist nur verfügbar, wenn die Quelle aktiviert und bestätigt ist; für private Quellen muss ein PAT hinterlegt sein. Es gibt keinen regelmäßigen Hintergrundlauf — zwischen den Startprüfungen werden neue Release-Versionen nur über die manuelle Prüfung übernommen.

Das Ergebnis einer manuellen Prüfung wird direkt als Meldung angezeigt: kein Update gefunden, die installierte Version oder der aufgetretene Fehler. Ein gefundenes Update wird installiert und ohne Anwendungsneustart wirksam. In der Statusspalte der Quelle bleiben der letzte erfolgreiche Release-Tag, der letzte Fehler mit Zeitpunkt und der Zeitpunkt der letzten Prüfung sichtbar.

Aus dem neuesten veröffentlichten GitHub-Release wird ein ZIP-Asset geladen. Der Assetname kann variieren, sofern es sich um ein geeignetes ZIP-Asset handelt. GitHub-Rate-Limits werden erkannt und als eigener Status gespeichert; ein `Retry-After`-Hinweis wird kontrolliert berücksichtigt.

Das Paket wird vor der Installation in einem temporaeren Verzeichnis geprüft. Nur erkannte Plugin-Unterverzeichnisse und zulässige Inhalte werden übernommen. Austausch und produktiver Reload laufen koordiniert: neue Imports werden währenddessen gesperrt, laufende Handler werden nicht parallel zum Dateiaustausch unterbrochen, und nachfolgende Imports sehen erst den neu initialisierten Pluginbestand. Bei Kopier-, Installations- oder Reloadfehlern wird der bisherige Pluginbestand wiederhergestellt. Der Status der Quelle zeigt den letzten erfolgreichen Release, den letzten Fehler und den Zeitpunkt der letzten Prüfung; Reloadstatus, Reloadzeitpunkt und Reloadfehler bleiben in der Releasehistorie nachvollziehbar.

### Arbeitsverzeichnisse der Plugin-Aktualisierung

Download, Paketprüfung und die Sicherung des bisherigen Plugin-Verzeichnisses laufen in temporären Arbeitsverzeichnissen, die je Prüflauf frisch unter einem beschreibbaren Basisverzeichnis angelegt werden. Eine bereits vorhandene Verzeichnisstruktur wird dabei nicht vorausgesetzt; fehlende Zwischenebenen werden automatisch erzeugt.

Das Basisverzeichnis wird in einer festen Reihenfolge gewählt: zuerst ein optional konfiguriertes Verzeichnis (`PluginUpdates:WorkDirectory`), danach das Temp-Verzeichnis des Systems und zuletzt `plugins/.work` unter dem Anwendungsverzeichnis, das die Anwendung ohnehin verwaltet und beschreibt. Verwendet wird der erste Kandidat, in dem sich das Arbeitsverzeichnis anlegen lässt.

Kann in keinem dieser Verzeichnisse geschrieben werden, schlägt die Update-Prüfung mit der Meldung `Das Arbeitsverzeichnis für die Plugin-Aktualisierung konnte nicht angelegt werden.` fehl; der technische Grund steht im Anwendungslog.

Verwaiste Arbeitsverzeichnisse unter `plugins/.work` — etwa Reste eines abgebrochenen Laufs — räumt die Anwendung best-effort auf, sobald sie nachweislich älter als einen Tag sind und nicht von einer laufenden Prüfung verwendet werden. `plugins/.work` wird bei der Plugin-Erkennung nicht als Plugin-Verzeichnis ausgewertet.

### Versionsverzeichnisse quelleninstallierter Plugins

Installationen aus GitHub-Pluginquellen ersetzen den bisherigen Plugin-Ordner nicht mehr an Ort und Stelle. Jede installierte Release-Version liegt in einem eigenen Verzeichnis unter `plugins`, dessen Name aus dem Plugin-Verzeichnisnamen und dem Release-Tag gebildet wird: `plugins/<Name>@<ReleaseTag>/`. Pro Plugin lädt die Erkennung nur die jeweils wirksame Version; Verzeichnisse älterer Versionen werden beim koordinierten Austausch entfernt.

Kann ein Altverzeichnis nicht gelöscht werden (z. B. weil eine Assembly noch geladen ist), wird es in der Zustandsdatei `plugins/.install-state.json` als zu löschen vermerkt und von der Erkennung ausgeschlossen. Der Löschversuch wird beim nächsten Anwendungsstart und beim nächsten Austausch wiederholt. Im neuen Release nicht mehr enthaltene Plugins verlieren damit ihre wirksame Version und erscheinen in der Verwaltung mit dem Status `Missing`.

Ausgenommen sind die mit der Anwendung veröffentlichten Plugins unter `plugins/<Projektname>/` sowie direkt unter `plugins` abgelegte DLL-Dateien — sie werden weder versioniert noch gelöscht. Verzeichnisse ohne Versionsmuster werden ebenfalls nie entfernt; existiert zu ihrem Namen ein Versionsverzeichnis, bleiben sie allerdings unwirksam.

Beim Import werden nur aktivierte Plugins mit Status `Loaded` berücksichtigt. Deaktivierte, fehlende oder fehlerhafte Plugins werden nicht angesprochen.

## Nutzbarkeit und Konfigurationsvalidierung

Die Verwaltungsoberflaeche prüft die Nutzbarkeit von Plugins zur Laufzeit, wenn die Pluginliste geladen wird. Dies ermoeglicht es Administratoren, sofort zu sehen, wenn ein Plugin nicht einsatzfaehig ist, und konkrete Fehlerursachen sowie Loesungsvorschlaege zu erhalten.

Für jedes geladene Plugin wird eine Nutzbarkeitsprüfung durchgefuehrt. Plugins ohne Konfigurations-Voraussetzungen (wie das Backup-Plugin) gelten per Default als nutzbar. KI-Plugins (AIUrl und AIFoto) prüfen ihre globalen Voraussetzungen:

### AIUrl-Prüfung

Das Plugin `AIUrl` prüft folgende Bedingungen:

- Globale KI ist aktiviert
- Gemini-Authentifizierung ist vorhanden (API-Key oder Service Account)
- Globales Gemini ist aktiviert

Ist eine Bedingung nicht erfuellt, zeigt das Plugin eine Fehlermeldung mit einem Loesungshinweis an, zum Beispiel: `Enable the global Gemini switch in the AI settings.`

### AIFoto-Prüfung

Das Plugin `AIFoto` prüft zusätzlich zu den AIUrl-Bedingungen noch folgende Punkte:

- Vision-Service-Account-Datei existiert und ist lesbar
- Globales Google Vision ist aktiviert

### Fehleranzeige in der Admin-UI

In der Pluginliste wird ein nicht nutzbares Plugin mit einem `nicht nutzbar`-Badge gekennzeichnet. Darunter werden die Fehlerursachen aufgelistet:

```
[Plugin-Name]
[Status-Badge] [nicht nutzbar]
Global AI is disabled.
Enable the global AI switch in the AI settings.
Gemini authentication is missing.
Configure a Gemini API key or a Google service account.
```

Jede Fehlerursache besteht aus einer Meldung (in rot) und einem optionalen Loesungshinweis (in Grau). Der Administrator kann diese Hinweise nutzen, um die Konfiguration zu korrigieren.

### Technische Details

Die Nutzbarkeitsprüfung läuft ohne Netzwerk-Zugriffe ab — sie validiert nur die lokale Konfiguration (Datenbank-Einstellungen, Credentials-Dateien, In-Memory-Schlüssel). Dies vermeidet Blockierungen der Admin-UI durch langsame externe Services. Jedes Mal, wenn die Pluginliste geladen wird, werden die Prüfungen neu durchgefuehrt, um stets aktuelle Ergebnisse zu liefern.

## Erkennung und Reihenfolge

Beim Programmstart sucht die Anwendung im Programmverzeichnis unter `plugins` nach Plugin-DLLs. Unterstuetzt werden DLLs direkt im Ordner `plugins` sowie DLLs in direkten Unterordnern von `plugins`. Als zu löschen markierte und nicht wirksame Versionsverzeichnisse (siehe „Versionsverzeichnisse quelleninstallierter Plugins") werden dabei übersprungen.

Beim Build und Publish der Web-Anwendung werden die drei produktiven Plugins des Hauptrepositorys automatisch gebaut und nach `plugins/<Projektname>/` in das Ausgabe- bzw. Publish-Verzeichnis kopiert.

Neu erkannte Plugins werden automatisch in der Datenbank gespeichert. Bei der allerersten Erfassung bestimmt die Standard-Prioritaet der Plugins die Startreihenfolge; die KI-Plugins haben dabei eine niedrigere Prioritaet als Plugins mit fester Quellenstruktur. Sobald eine Reihenfolge existiert, werden spaeter erkannte Plugins hinten angehängt. Bereits konfigurierte Plugins behalten ihre Reihenfolge. Wenn ein zuvor bekanntes Plugin beim Start nicht mehr gefunden wird, bleibt es in der Verwaltung sichtbar und erhält den Status `Missing`.

Fehlerhafte oder inkompatible Plugin-DLLs werden nicht für Imports genutzt. Sie werden mit Fehlerstatus und Fehlermeldung in der Pluginliste angezeigt.

## Integritätsprüfung

Vor dem Laden verifiziert die Anwendung die Integrität externer Plugin-Artefakte per SHA-256. Nur Artefakte mit erfolgreicher Verifikation erhalten den Status `Loaded` und erzeugen Import-Handler. Abweichende oder nicht verifizierbare Artefakte erscheinen in der Pluginverwaltung mit dem Badge `IntegrityFailed` (Anzeigetext „Integritätsprüfung fehlgeschlagen") samt Grundtext und bleiben beim Import unberücksichtigt.

### Manifestformat

Die Referenz ist ein kanonisches JSON-Manifest `plugin-manifest.json` direkt im Plugin-Verzeichnis (UTF-8 ohne BOM, Zeilenumbrüche `LF`, Einträge ordinal sortiert):

```json
{
  "formatVersion": 1,
  "files": [
    { "path": "MeinPlugin.dll", "sha256": "<64-stelliger-kleinbuchstabiger-hex-hash>" }
  ]
}
```

Jeder Eintrag benennt einen Pfad relativ zum Plugin-Verzeichnis (Trenner `/`) und den SHA-256 der Datei. Die Verifikation prüft, dass jede gelistete Datei existiert und ihr Hash stimmt; zusätzlich wird jede Datei im Verzeichnis abgewiesen, die nicht im Manifest steht (`UnexpectedFiles`). Die Abdeckung ist vollständig: Eine nachträglich abgelegte Datei — etwa `Foo.deps.json`, `Foo.runtimeconfig.json` oder eine native Bibliothek, die den Assembly-Dependency-Resolver umlenken könnte — löst einen Integritätsfehler aus. Damit sind auch alle Dateien verifiziert, die der Resolver beim Laden eines Verzeichnis-Plugins nachzieht.

Für flache DLLs direkt unter `plugins/` gilt eine Sidecar-Namenskonvention: Zu `plugins/Foo.dll` gehört die Sidecar-Datei `plugins/Foo.dll.manifest.json` — der volle Dateiname einschließlich `.dll`-Erweiterung ist der Namensstamm. Der Inhalt entspricht dem Manifestformat oben und muss mindestens die DLL selbst auflisten; die Resolver-Steuerdateien `Foo.deps.json` und `Foo.runtimeconfig.json` müssen — sofern vorhanden — ebenfalls gelistet sein. Der Freigabe-Fingerprint einer flachen DLL deckt diese Steuerdateien ebenfalls ab. Listet das Sidecar eines flachen Artefakts eine weitere DLL desselben Verzeichnisses (z. B. eine Dependency), gilt diese Datei als über dieses Manifest verifiziert — sie erzeugt keinen eigenen Fehleintrag; für eine so gedeckte DLL gilt die Steuerdatei-Bindung entsprechend: Vorhandene `Foo.deps.json`/`Foo.runtimeconfig.json` müssen dann ebenfalls in einem Sibling-Manifest mit passendem Hash gelistet sein.

Im `Enforce`-Modus prüft der Load-Callback des Plugin-Kontexts jede vom `AssemblyDependencyResolver` aufgelöste Dependency erneut: Bei Verzeichnis-Plugins muss der aufgelöste Pfad innerhalb des verifizierten Verzeichnisses liegen (dessen Manifest deckt alle Dateien darunter ab); bei flachen DLLs muss die aufgelöste Datei selbst manifest- oder freigabegebunden sein — eine in `deps.json` referenzierte, nicht gelistete `Dep.dll` wird deshalb nicht geladen, sondern führt zu `LoadFailed`. Verbleibende Grenzen: eine nach erfolgter Verifikation neu in ein Plugin-Verzeichnis gelegte Datei kann im Fenster zwischen Prüfung und Laden noch aufgelöst werden, und Artefakte, die nicht über den `Load`-Callback aufgelöst werden (z. B. native Bibliotheken über `LoadUnmanagedDll`), sind von der Scope-Prüfung nicht erfasst.

Die mit der Anwendung gebauten Plugins (`Rezepte.Import.Plugins.*`) erhalten ihr Manifest automatisch beim Build und Publish. Beim Koordinieren externer Ablagen kann ein Manifest mit den Hash-Werten des jeweiligen Dateiinhalts selbst erzeugt werden (z. B. `sha256sum <datei>` bzw. PowerShell `Get-FileHash -Algorithm SHA256`), sofern das Format exakt eingehalten wird.

### Admin-Freigabe für manuelle Ablagen

Ein Plugin-Verzeichnis oder eine flache DLL ohne Manifest/Sidecar schlägt die Verifikation mit dem Grund `MissingManifest` fehl. In der Pluginverwaltung zeigt der Eintrag dann unter dem Namen den berechneten SHA-256-Fingerprint des gesamten Artefakts und die Schaltfläche `Freigeben` an. Klickt ein Administrator darauf, öffnet sich der Bestätigungsdialog `Plugin-Integrität freigeben` mit Plugin-Name, dem vollständigen Fingerprint und einem Warnhinweis; `Endgültig freigeben` bestätigt, `Abbrechen` verwirft. Beim Bestätigen wird der angezeigte Fingerprint erneut gegen das Artefakt geprüft — hat sich der Inhalt zwischen Anzeige und Klick geändert, schlägt die Freigabe fehl und der Dialog zeigt den Fehler.

Die bestätigte Freigabe wird als Eintrag (Plugin-Root, Name, Manifest-Hash, Zeitpunkt, Freigebender) in `plugins/.install-state.json` hinterlegt und gilt für genau diesen Inhalt: Das Plugin lädt anschließend unter seiner echten Plugin-ID als `Loaded`, während der bisherige `integrityfailed:`-Verwaltungseintrag den Status `Missing` erhält und über die Entfernen-Aktion gelöscht werden kann. Jede spätere Änderung am Artefakt führt zu einem anderen Hash und erneut zu `IntegrityFailed` mit neuem Fingerprint; verwaiste Freigabe-Einträge für nicht mehr vorhandene Namen sind unschädlich. Wird ein freigegebenes Artefakt erneut mit identischem Inhalt abgelegt, greift die gespeicherte Freigabe ohne erneuten Klick — sie gilt dem Inhalt, nicht der Zeile in der Verwaltung.

Freigebbar ist nur der Grund `MissingManifest`: Bei `HashMismatch`, `UnexpectedFiles` oder `InvalidManifest` — vorhandene, widersprochene Referenzen gelten als Manipulationshinweis — zeigt die Zeile nur Grundtext und Neuinstallationshinweis, keine Freigabe-Aktion. Der Freigabefluss ist ausschließlich Administratoren vorbehalten und ersetzt kein Manifest: Er dokumentiert eine geprüfte, bewusst vorgenommene manuelle Ablage. Artefakte aus dem verwalteten Paketpfad benötigen keine Freigabe — sie erhalten bei der Installation ein Manifest.

### Provenance

Die Herkunft der geladenen Plugins ist je Installationsweg nachvollziehbar dokumentiert.

Die mit der Anwendung ausgelieferten Plugins (`Rezepte.Import.Plugins.*`) stammen aus demselben Release-Build und Commit wie das Release-ZIP der Anwendung: Der Release-Workflow erzeugt ihre `plugin-manifest.json`-Dateien beim Publish und legt im Publish-Verzeichnis eine `release-metadata.json` mit `version`, `commitSha`, `repository` und `runtimeIdentifier` ab; den SHA-256 je Release-ZIP veröffentlicht das separate Release-Asset `update.json`. Darüber ist der exakte Inhalt der mitgelieferten Plugin-Verzeichnisse einem Release-Commit zuzuordnen.

Installationen aus GitHub-Pluginquellen verifizieren vor der Übernahme mehrere Provenance-Anker:

- der von GitHub pro Asset gelieferte Digest (`sha256:`) wird — sofern vorhanden — gegen die heruntergeladene ZIP-Datei geprüft; bei Abweichung schlägt die Installation mit `DigestMismatch` fehl,
- im Paket mitgelieferte `plugin-manifest.json`-Dateien werden vor der Installation strikt geprüft (Format, Vollständigkeit, `UnexpectedFiles`-Regel für alle Dateien des Plugin-Verzeichnisses); fehlt ein Manifest, erzeugt der Installer es kanonisch im installierten Zielverzeichnis,
- installierte Artefakte persistieren ihre Herkunft in der Releasehistorie (`PluginSourceRelease` in der Datenbank): Release-Tag, GitHub-Release-ID, Asset-ID und Asset-Name sowie `AssetSha256` (SHA-256 des heruntergeladenen ZIP) und `ManifestSha256` (Hash des installierten Manifests; bei Paketen mit mehreren Plugin-Verzeichnissen der SHA-256 des kanonisch kombinierten Paket-Manifests — ordinal sortierte `<Verzeichnisname>:<ManifestSha256>`-Zeilen). Zusätzlich trägt jeder `PluginInstallEntry` in `plugins/.install-state.json` den `ManifestSha256` seines Verzeichnisses,
- vom Administrator erteilte Freigaben stehen als Liste `IntegrityApprovals` in `plugins/.install-state.json` und überdauern Paketaktualisierungen nicht — eine neue Version erhält ein eigenes, vom Installer geschriebenes Manifest.

### Punkt-Verzeichnisse unter `plugins`

Verzeichnisse mit führendem Punkt (`plugins/.<name>/`) sind interne Verwaltungsorte (`plugins/.work`, Zustandsdatei `.install-state.json`), keine Plugin-Ablageorte. Sie werden bei der Erkennung nicht enumeriert — eine Verhaltensänderung gegenüber früheren Ständen, in denen ein Punkt-Verzeichnis als Plugin-Verzeichnis auftauchen konnte. Pakete, die ein punkt-benanntes Plugin-Verzeichnis enthalten, werden bereits bei der Paketvalidierung abgelehnt.

### Modi der Verifikation

Die Sektion `PluginIntegrity` steuert das Verhalten: `Mode` = `Enforce` (Default; fehlgeschlagene Verifikation blockiert das Laden), `Audit` (Verifikation läuft und wird protokolliert, blockiert aber nicht — der dokumentierte Migrationspfad für Bestände ohne Manifeste) oder `Disabled` (keine Verifikation). Unbekannte `Mode`-Werte fallen auf `Enforce` zurück.

Im `Audit`-Modus lädt ein nicht verifiziertes Plugin regulär: Es erscheint mit Status `Loaded`, zeigt aber den Grundtext der fehlgeschlagenen Verifikation als Warnung und das Badge `Nicht verifiziert`; der Fehlschlag wird zusätzlich im Anwendungslog protokolliert. Damit lässt sich vor dem Wechsel auf `Enforce` sichtbar machen, welche Bestände eine Freigabe oder ein Manifest benötigen.

`VerifyPermissionsOnStartup` aktiviert einen best-effort Unix-Rechte-Check mit Log-Warnung (siehe `Docs/install.md`).

## Importablauf

Für jeden Import werden frische Handlerinstanzen aus den aktivierten Plugins erzeugt. Die Anwendung prüft die Plugins der Reihe nach:

1. Das Plugin erhält die Importdatei oder URL und prüft, ob es die Quelle verarbeiten kann.
2. Das erste passende Plugin verarbeitet den Import.
3. Weitere Plugins werden danach nicht mehr probiert.
4. Wenn kein aktiviertes Plugin passt, endet der Import mit der Meldung `No suitable import plugin found for this file or URL.`

Alle Import-Einstiege laufen über denselben Ausführungspfad: Egal ob der Import aus dem Rezept-Anlegen-Dialog, von der Kochbuch-Seite (Datei- oder URL-Import) oder über die synchronen API-Endpunkte `POST api/cookbooks/{id}/import` bzw. `POST api/cookbooks/{id}/import-url` (sowie die Varianten ohne Kochbuch) angestossen wird — die Ausführung erfolgt immer über den Import-Orchestrator. Die synchronen Endpunkte starten dabei intern eine Import-Session und warten auf deren Ergebnis; ihr Antwortverhalten bleibt dabei unverändert.

Bei URL-Importen wird die Quell-URI auf dem importierten Rezept als `SourceUri` gespeichert. Ein erneuter Import derselben URL wird dadurch als Duplikat erkannt und aktualisiert das bestehende Rezept, statt ein zweites anzulegen.

Benötigt ein Import eine Benutzerinteraktion — etwa die Auswahl einzelner Rezepte aus einer Sammlung oder eine Bestätigung durch ein interaktives Plugin — kann er über die synchronen Endpunkte nicht ausgeführt werden. Die Anfrage wird dann mit einer Fehlermeldung abgelehnt, die auf die interaktiven `import-session/*`-Endpunkte verweist; solche Importe sind über den bestehenden Importdialog zu starten.

Session-basierte Importabläufe sind an den authentifizierten Benutzer gebunden, der den Import gestartet hat. Status, Bestätigung, Abbruch und Zwischenauswahl können nur für eigene Sessions abgerufen oder gesteuert werden; fremde oder ungültige Session-IDs liefern keine Sessiondetails.

## Aktueller Umsetzungsstand

Der erreichte Stand ist ein Plugin-Framework mit gemeinsamer Vertragsschicht `Rezepte.Import.Abstractions`, dem isoliert baubaren SDK-Projekt `Rezepte.Import.PluginSdk`, persistierter Plugin-Konfiguration, Start-Erkennung externer Plugin-DLLs, Admin-UI sowie Plugin-basierter Auswahl im Datei- und URL-Import.

Backup bleibt als produktives Pluginprojekt im Hauptrepository:

- `Rezepte.Import.Plugins.Backup`
- `Rezepte.Import.Plugins.AIFoto`
- `Rezepte.Import.Plugins.AIUrl`

Externe Import-Plugins referenzieren die gemeinsame Vertragsschicht und liefern neutrale Rezeptdaten zurück. Gemeinsame Parser- und URL-Hilfen für solche Plugins werden im Hauptrepository im SDK-Projekt `Rezepte.Import.PluginSdk` gefuehrt und als Teil des Contract-Exports bereitgestellt. Der Host persistiert aus den neutralen Importdaten Rezepte, Zutaten, Schritte, Bilder und Kochbuchzuordnungen.

## Contract-Export für externe Plugin-Repositories

Der Import-Plugin-Vertrag wird mit `scripts/Export-ImportContract.ps1` als reproduzierbares ZIP erzeugt. Der Export enthält ausschliesslich:

- `contract-export.json`
- `Directory.Build.props`
- alle freigegebenen Quellen aus `Rezepte.Import.Abstractions/`
- alle freigegebenen Quellen aus `Rezepte.Import.PluginSdk/`
- ApiCompat-Baselines unter `baselines/<contractVersion>/`

`bin/`, `obj/`, Host-Projektdateien, KI-/Backup-Pluginimplementierungen und Secret-Konfigurationen gehoeren nicht zum Export. Alle ZIP-Pfade sind repositoryrelativ, verwenden `/` als Trenner und dürfen keine absoluten Pfade oder `..`-Segmente enthalten.

Das Manifest `contract-export.json` beschreibt den Export mit `exportFormat`, `contractVersion`, `sourceCommit`, Baseline-Zuordnung und einer vollständigen Liste aller exportierten Dateien ausser dem Manifest selbst. Jeder Dateieintrag enthält den repositoryrelativen Pfad und den SHA-256-Hash der Datei. Der SHA-256 des vollständigen ZIPs steht ausserhalb des ZIPs in `contract-export.metadata.json` und wird vom Skript ausgegeben. Die lokale Metadatei enthält keinen absoluten Runner- oder Checkout-Pfad; sie nennt den Artefaktnamen, den ZIP-SHA-256, `contractVersion`, `sourceCommit` und die Dateihashes.

Lokaler Export:

```powershell
dotnet tool install Microsoft.DotNet.ApiCompat.Tool --tool-path ./.tools
./scripts/Export-ImportContract.ps1 -OutputDirectory artifacts/contract-export
```

Sobald gespeicherte Referenzen unter `contract-baselines/import-contract/` vorhanden sind, fuehrt der lokale Export einen harten ApiCompat-Vergleich aus. Dafür muss `apicompat` installiert sein oder mit `-ApiCompatToolPath <pfad-zum-tool>` explizit übergeben werden. Die GitHub-Workflows installieren das Tool automatisch, wenn gespeicherte Baselines vorhanden sind.

Für Release-Läufe wird das Contract-ZIP als separates Artefakt neben dem Web-`release.zip` erzeugt. Wenn der Workflow einen GitHub Release erstellt, enthalten die Release-Notizen und die dort veröffentlichte `contract-export.metadata.json` eine konkrete credential-frei abrufbare URL im Format `https://github.com/<owner>/<repo>/releases/download/<tag>/rezepte-import-contract-<contractVersion>.zip`. Der ZIP-SHA-256 identifiziert den konkreten Exportstand unveränderlich; gleiche `contractVersion` mit anderem ZIP-SHA-256 ist ein anderer Exportstand und darf nicht stillschweigend ersetzt werden. Actions-Artefakte aus nicht taggenden CI-Läufen sind davon getrennte CI-Artefakte und nicht der dokumentierte öffentliche Plugin-Importpfad.

Das externe Plugin-Repository aktualisiert den Vertrag manuell über eine konkrete Artefakt-URL und den erwarteten ZIP-SHA-256:

```powershell
./scripts/Update-ContractExport.ps1 `
  -ArtifactUrl <öffentliche-export-zip-url> `
  -ArtifactSha256 <64-stelliger-zip-sha256>
```

Ein normaler Plugin-Build laedt keinen neuen Vertragsstand herunter. Nach einem manuellen Update prüft das Plugin-Repository ZIP-SHA-256, Manifestfelder, Dateiliste, Datei-SHA-256 und den isolierten Build des importierten Workspaces. Die Baseline-DLLs `Rezepte.Import.Abstractions.dll` und `Rezepte.Import.PluginSdk.dll` sind demselben `contractVersion`-/`sourceCommit`-Stand zugeordnet und dienen als Referenz für `Microsoft.DotNet.ApiCompat.Tool`.

Historische ApiCompat-Vergleiche werden hart, sobald passende gespeicherte Referenzen im Hauptrepository abgelegt sind. Erwartet wird die Struktur `contract-baselines/import-contract/<semver>/Rezepte.Import.Abstractions.dll` und `contract-baselines/import-contract/<semver>/Rezepte.Import.PluginSdk.dll`. Das Exportskript kann mit `-ApiCompatBaselineVersion <semver>` auf eine konkrete gespeicherte Baseline festgelegt werden. Ohne diesen Parameter wählt es automatisch die neueste gespeicherte SemVer-Baseline, deren Version nicht über der aktuellen Contract-Version liegt. Ohne passende gespeicherte Baseline wird der Vergleich im Skript sowie in den Workflows explizit als übersprungen protokolliert.

### Framework-Linie der Anwendung (.NET 10 / .NET 11)

Die Anwendung läuft ab Release `v2.0.0` auf .NET 11. Für .NET 10 gebaute Import-Plugins werden von der .NET-11-Anwendung **nicht** geladen — sie erscheinen in der Pluginverwaltung mit Fehlerstatus. Externe Plugin-Betreiber müssen ihre Plugins daher für .NET 11 neu bauen und neu veröffentlichen; das Plugin-Repository `martin-stromberg/Rezepte.Plugins` richtet für diesen Schritt eine eigene .NET-10-Maintenance-Linie ein (analog zum `1.x`-Branch des Hauptrepositorys, siehe Abschnitt „Branch-Modell" in [GitHub Actions](github-actions.md); die Anlage ist über das Folge-Issue [martin-stromberg/Rezepte.Plugins#23](https://github.com/martin-stromberg/Rezepte.Plugins/issues/23) festgelegt). Installationen, die selbst auf der .NET-10-Linie der Anwendung bleiben (Maintenance-Releases `v1.x`), verwenden weiterhin die für .NET 10 gebauten Plugin-Releases.

### Öffentliche API im Plugin-Vertrag ändern (Breaking-Change-Workflow)

`Rezepte.Import.Abstractions` und `Rezepte.Import.PluginSdk` sind der eingefrorene Vertrag für externe Plugin-Repositories. Jede sichtbare Änderung an diesen beiden Projekten — neuer Typ, neues Interface-Member, geänderte Signatur, auch wenn sie binaerkompatibel ist (z. B. eine Default Interface Method) — ändert die öffentliche API-Flaeche. Sobald unter `contract-baselines/import-contract/<semver>/` eine Baseline mit derselben `ImportContractVersion` liegt, vergleicht der PR-Workflow im `--strict-mode` die aktuelle Assembly gegen genau diese eingefrorene Baseline. `--strict-mode` meldet dabei nicht nur entfernte oder geänderte, sondern auch rein additive Änderungen (`CP0001`/`CP0002`) als Abweichung. Ohne Versions-Bump schlaegt der PR-Check deshalb bei jeder API-Erweiterung fehl — das ist beabsichtigt und kein CI-Fehler.

Vorgehen bei einer beabsichtigten, additiven und binaerkompatiblen Änderung (z. B. neue Default Interface Method, neuer Typ):

1. **Version anheben:** `ImportContractVersion` in `Directory.Build.props` erhoehen (Minor-Bump für additive/binaerkompatible Änderungen, Major-Bump für entfernte oder inkompatibel geänderte Typen/Member). Diese Version ist unabhängig von den Git-Tag-basierten Anwendungs-Releases (siehe Abschnitt „Versionierung" in [GitHub Actions](github-actions.md)).
2. **Baseline lokal ohne historischen Vergleich erzeugen**, damit der Export nicht sofort gegen die alte Baseline scheitert:

   ```powershell
   ./scripts/Export-ImportContract.ps1 `
     -OutputDirectory artifacts/contract-export `
     -ApiCompatBaselineDirectory contract-baselines/does-not-exist
   ```

   Das Skript meldet „ApiCompat baseline directory not found; skipping historical API comparison" und baut die beiden Assemblies unter `artifacts/contract-export/_staging/export/baselines/<neue-version>/`.
3. **Neue Baseline committen:** Die beiden gebauten DLLs aus Schritt 2 nach `contract-baselines/import-contract/<neue-version>/` kopieren und zusammen mit der `Directory.Build.props`-Änderung committen. Die ältere Baseline bleibt unverändert erhalten; sie dokumentiert weiterhin den zuvor gültigen Vertragsstand.
4. **Lokal verifizieren, bevor der PR erstellt/aktualisiert wird:**

   ```powershell
   dotnet tool install Microsoft.DotNet.ApiCompat.Tool --tool-path ./.tools
   ./scripts/Export-ImportContract.ps1 `
     -OutputDirectory artifacts/contract-export `
     -ApiCompatBaselineDirectory contract-baselines/import-contract `
     -ApiCompatToolPath ./.tools/apicompat.exe
   ```

   Das Skript muss „APICompat wurde erfolgreich ausgefuehrt, ohne Breaking Changes zu finden." für beide Assemblies ausgeben. Wird stattdessen wieder die alte Baseline-Version verwendet, wurde `ImportContractVersion` nicht hoch genug angehoben oder die neue Baseline fehlt/liegt am falschen Pfad.
5. **`Rezepte.Tests/ContractExport/ContractExportScriptTests.cs` nachziehen.** Diese Tests laufen direkt gegen die echte `Directory.Build.props` der Repository-Wurzel und halten die zuvor gültige Vertragsversion an mehreren Stellen woertlich fest. Nach einem Versions-Bump müssen angepasst werden:
   - die Konstante `ContractVersion` am Kopf der Klasse,
   - alle `"baselines/<alte-version>/..."`-Pfade und `"rezepte-import-contract-<alte-version>.zip"`-Dateinamen,
   - `new Version(<major>, <minor>, <patch>, 0)` in `ExportedBaselineAssembliesUseContractVersion`,
   - die erwartete Fehlermeldung „...ImportContractVersion (<alte-version>): ..." in `ExportFailsFastWhenParameterVersionDiffersFromDirectoryBuildProps`.

   Der Test `ExportUsesLatestStoredApiCompatBaselineBelowCurrentVersion` verwendet bewusst eigene, in sich geschlossene Baseline-Versionen (`0.1.0`, `0.2.0` als Beispiel für „ältere, gespeicherte Baselines") in einem isolierten temporaeren Verzeichnis und ist von der echten `ImportContractVersion` unabhängig — dieser Test muss bei einem Versions-Bump **nicht** angepasst werden.
6. **`dotnet test Rezepte.sln`** vor dem Push einmal vollständig laufen lassen, nicht nur die ContractExport-Tests.

Wenn eine automatisierte PR-Fehleranalyse bei diesem Fehlerbild einen `--generate-suppression-file`- oder `GenerateSuppressionFile`-Parameter für `scripts/Export-ImportContract.ps1` oder den Workflow vorschlaegt: Dieser Parameter existiert im Skript nicht und darf nicht ergaenzt werden. Es gibt keinen Suppression-Mechanismus für diesen Vertrag — jede akzeptierte API-Änderung muss über einen Versions-Bump und eine neue, eingefrorene Baseline nachvollziehbar sein.

KI-Foto und KI-URL werden als eigene Plugins im Hauptrepository ausgeliefert. Ihre Handler verwenden weiterhin die vom Host bereitgestellten Services für AI-Konfiguration, Usage-Limits, Google Vision, Gemini, Cache und interaktive Bestätigung. Die Plugins liefern ihre Ergebnisse als neutrale Import-DTOs und nutzen denselben zentralen Persistenzpfad wie externe Plugins.

## KI-Importe

Die KI-Plugins sind nur aktiv, wenn das jeweilige Plugin geladen und aktiviert ist, die globalen KI-Schalter aktiv sind und der angemeldete Benutzer KI verwenden darf. Zusätzlich gelten dienstspezifische Voraussetzungen:

- `Rezepte.Import.Plugins.AIUrl` verarbeitet HTML-Quellen und benötigt Gemini. Gemini kann entweder über `GOOGLE_GEMINI_API_KEY` oder über einen vorhandenen Google-Service-Account authentifiziert werden.
- `Rezepte.Import.Plugins.AIFoto` verarbeitet Bilddateien und benötigt Google Vision sowie Gemini. Dafür muss eine lesbare Service-Account-Datei über `GOOGLE_APPLICATION_CREDENTIALS` oder den Konfigurationsfallback `GoogleCredentials:ServiceAccountFilePath` verfügbar sein. Für Gemini reicht zusätzlich ein API-Key oder derselbe Service Account.

Wenn `GOOGLE_GEMINI_API_KEY` gesetzt ist, verwendet Gemini diesen API-Key bevorzugt. Der frühere Konfigurationswert `GoogleCredentials:GeminiApiKey` bleibt als Fallback erhalten, ist aber nicht für produktive Secrets gedacht.

Wenn ein KI-Plugin nicht angeboten wird oder eine Quelle nicht verarbeitet, prüfen Sie diese Punkte in der Reihenfolge:

1. Das Plugin ist in der Pluginverwaltung aktiviert und hat den Status `Loaded`.
2. Die globalen KI-, Gemini- und bei Fotoimporten Google-Vision-Schalter sind aktiv.
3. Der angemeldete Benutzer darf KI, Gemini und bei Fotoimporten Google Vision verwenden.
4. Für URL-Importe ist Gemini über API-Key oder Service Account authentifiziert.
5. Für Fotoimporte existiert die Service-Account-Datei und ist für den Prozess lesbar.

Die Anwendung loggt Konfigurations- und Aktivierungsgruende mit Handlername und Benutzer-ID. Fehlende Gemini-Authentifizierung, deaktivierte KI-/Gemini-/Vision-Schalter und fehlende Vision-Credentials fuehren zu nachvollziehbaren Logeintraegen. Secret-Werte werden dabei nicht ausgegeben; der Gemini-API-Key wird nur als vorhanden oder nicht vorhanden und mit seiner Quelle protokolliert.

## Qualitaetssicherung

Die produktiven Pluginparser sind mit dedizierten Fixture-Tests abgedeckt. Im Hauptrepository werden Backup-, KI-Foto- und KI-URL-Plugins gebaut und entdeckt.
