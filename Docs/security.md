# Daten und Sicherheit

## Authentifizierung und Autorisierung

- Passwörter werden serverseitig mit PBKDF2-HMAC-SHA256 gehasht gespeichert (210.000 Iterationen, Policy-Grenzen 100.000 bis 1.000.000); veraltete Hashes werden beim Login automatisch aktualisiert.
- Benutzernamen werden zentral serverseitig auf Länge, erlaubte Zeichen, reservierte Namen sowie IP-/Domain- und offiziell wirkende Muster geprüft.
- Website-Zugriffe verwenden ein HTTP-only Auth-Cookie.
- Login und Registrierung sind pro Client-IP auf 10 Anfragen pro Minute begrenzt (HTTP 429 bei Überschreitung).
- Das Passwort bei der Registrierung muss mindestens 6 Zeichen lang sein.
- API-Controller sind über JWT abgesichert; Admin-Endpunkte verlangen die Rolle `Admin`. Der Signierschlüssel wird ausschließlich über die Konfiguration (`Jwt:Key`/`Jwt__Key`) bereitgestellt — ohne gültigen Wert startet die Anwendung außerhalb der Entwicklungsumgebung nicht. Die Rotationsprozedur ist in [Docs/install.md](install.md#jwt-signierschlüssel-rotieren) beschrieben. Die Gültigkeitsdauer neu ausgestellter API-Tokens ist über `Jwt:LifetimeMinutes` konfigurierbar (Standard: 480 Minuten = 8 Stunden); `exp`-Claim des Tokens und serverseitige Token-Ablage laufen mit derselben Dauer.
- Die Registrierung ist nur offen, solange noch kein Benutzer existiert.

### Auth-Schema der API-Endpunkte und CSRF-Schutz

Das Auth-Cookie (`rezepte.auth`, `SameSite=Lax`) wird vom Browser automatisch mitgesendet. Damit fremde Seiten keine Änderungen im Kontext einer angemeldeten Sitzung auslösen können (CSRF), gilt für jede zustandsändernde API-Anfrage (`POST`, `PUT`, `PATCH`, `DELETE`):

- sie akzeptiert ausschließlich ein JWT im `Authorization: Bearer`-Header (Bearer-only), **oder**
- sie verlangt ein gültiges Antiforgery-Token.

Die Blazor-Oberfläche ruft die API serverseitig mit einem Bearer-Token auf; Browser-Uploads senden ebenfalls einen Bearer-Header: die Backup-Wiederherstellung holt das Token über `GET /api/session/token`, der Bild-Upload erhält es von der Blazor-Komponente. Ein Test (`ApiMutationCsrfGuardTests`) prüft alle registrierten API-Endpunkte und schlägt fehl, sobald eine per Cookie erreichbare Mutation ohne Antiforgery-Prüfung hinzukommt.

| Endpunkte | Auth-Schema | CSRF-Schutz |
| --- | --- | --- |
| `/api/cookbooks/**`, `/api/recipes/**` (außer Bildabruf), `/api/calendar/**`, `/api/settings/**`, `/api/users/**`, `/api/userstats/**`, `/api/jobs/**`, `/api/exports/**` (außer Download), `/api/import/**` | Bearer (JWT) | Bearer-only |
| `/api/admin/**`, `/api/updates/**` | Bearer (JWT), Rolle `Admin` | Bearer-only |
| `GET /api/recipes/{recipeId}/image/{imageId}` | Bearer oder Cookie | nur lesend |
| `GET /api/exports/{id}/download` | Bearer oder Cookie (direkter Browser-Download) | nur lesend |
| `GET /api/session/token` | Cookie | nur lesend; liefert das Bearer-Token für die aktuelle Sitzung |
| `POST /api/session/login`, `POST /api/session/logout` | anonym bzw. Cookie | Antiforgery-Token erforderlich (Formular rendert `<AntiforgeryToken />`) |
| `POST /api/auth/register` | anonym | Formular: Antiforgery-Token erforderlich; JSON: nur mit `Content-Type: application/json` (erfordert bei fremden Seiten einen CORS-Preflight); andere Content-Types werden mit HTTP 415 abgelehnt |
| `GET /api/share/{token}/image/{imageId}`, `/security.txt`, `/.well-known/security.*` | anonym | nur lesend |

## Daten und Medien

- Rezeptbilder werden nur an den Eigentümer des Rezepts ausgeliefert und mit `Cache-Control: private` gekennzeichnet.
- Rezept-, Kochbuch-, Kalender- und Einstellungsdaten sind benutzerbezogen modelliert.
- Session-basierte Importabläufe sind an den initiierenden authentifizierten Benutzer gebunden; fremde oder ungültige Session-IDs legen keine Sessiondetails offen.

## Netzwerk und Import

- Serverseitige Abrufe benutzergelieferter URLs (URL-Import) sind auf öffentliche http(s)-Adressen und die Standardports beschränkt; Loopback-, Link-Local- und private Netzbereiche werden abgelehnt.
- PATs für private GitHub-Pluginquellen verbleiben im geschützten Secret-Speicher des Backends und werden weder an das Frontend ausgegeben noch protokolliert.

## Plugin-Integrität

- Externe Import-Plugins werden nur geladen, wenn ihre Integrität verifiziert ist: entweder gegen ein SHA-256-Manifest (`plugin-manifest.json` im Plugin-Verzeichnis bzw. `<Assembly-Dateiname>.manifest.json` als Sidecar für flache DLLs) oder gegen einen vom Administrator freigegebenen Manifest-Hash (persistiert in `plugins/.install-state.json`). Artefakte ohne Manifest und ohne Freigabe, mit Hash-Abweichung oder mit ungültigem Manifest erscheinen im Modus `Enforce` (Default) mit dem Status `IntegrityFailed` und erzeugen keine Handler.
- Plugins ohne Manifest zeigen in der Pluginverwaltung den berechneten SHA-256-Fingerprint ihres Inhalts; ein Administrator kann den aktuellen Stand ausdrücklich freigeben. Der Freigabefluss ist bewusst ausschließlich Administratoren vorbehalten — er ersetzt kein Manifest, sondern dokumentiert eine geprüfte, manuelle Ablage.
- Der Paketpfad (GitHub-Pluginquellen) verifiziert vor der Installation zusätzlich den von GitHub gelieferten Asset-Digest (`sha256:`) gegen die heruntergeladene Datei und den Paketinhalt gegen mitgelieferte Manifeste; installierte Artefakte erhalten ein geschriebenes bzw. übernommenes Manifest plus persistiertem `ManifestSha256`/`AssetSha256`.
- Die mitgelieferten Plugins (`Rezepte.Import.Plugins.*`) erhalten ihr `plugin-manifest.json` automatisch beim Build und Publish — sie stammen damit aus demselben Release-Build und Commit wie das Release-ZIP. Die Provenance ist über die im Publish abgelegte `release-metadata.json` (`version`, `commitSha`, `repository`, `runtimeIdentifier`) sowie den SHA-256 je Release-ZIP im `update.json`-Release-Asset nachvollziehbar. Quelleninstallierte Plugins sind über die `PluginSourceRelease`-Einträge (Release-Tag, GitHub-Release-ID, Asset-ID, `AssetSha256`, `ManifestSha256`) zurückverfolgbar.
- **`UnexpectedFiles` erfordert Vollabdeckung:** Jede Datei eines Plugin-Verzeichnisses muss im `plugin-manifest.json` gelistet sein — nicht nur `.dll`, sondern auch resolver-relevante Dateien wie `*.deps.json`, `*.runtimeconfig.json` und native Bibliotheken, die den `AssemblyDependencyResolver` auf ungeprüfte Assemblies umlenken könnten. Für flache DLLs decken Sidecar bzw. Freigabe-Hash die DLL samt ihrer Resolver-Steuerdateien (`<name>.deps.json`, `<name>.runtimeconfig.json`) ab; eine über ein Sibling-Sidecar gedeckte DLL bindet ihre Steuerdateien manifestseitig auf dieselbe Weise. Zusätzlich beschränkt der `Enforce`-Modus den Auflösungsscope im Load-Callback: Verzeichnis-Plugins laden nur Abhängigkeiten innerhalb des verifizierten Verzeichnisses, flache DLLs nur Abhängigkeiten, die selbst manifest- oder freigabegebunden sind — aufgelöste Pfade außerhalb dieses Scopes schlagen mit `LoadFailed` fehl. Verbleibende Grenzen: eine nach der Verifikation neu in ein Verzeichnis gelegte Datei kann im Fenster zwischen Prüfung und Laden noch aufgelöst werden, und nicht über `Load` aufgelöste Artefakte (z. B. native Bibliotheken) sind von der Scope-Prüfung nicht erfasst (siehe `Docs/help/import-plugins.md`).
- **`IsKnownDependencyAssembly` ist namensbasiert:** Die Ausnahme für die Vertragsassembly `Rezepte.Import.Abstractions.dll` prüft nur den Dateinamen und ist eine Silent-Drop-Regel, keine Integritätsgrenze. Eine Datei mit diesem Namen würde — flach oder als einziger Kandidat eines Verzeichnisses — unverifiziert geladen. Die eigentliche Integritätsgrenze ist das Manifest der realen Plugin-Verzeichnisse plus die restriktiven Dateirechte auf `plugins/` (siehe `Docs/install.md`).
- Modus und Verhalten der Verifikation steuert die Konfigurationssektion `PluginIntegrity` (`Mode`: `Enforce`/`Audit`/`Disabled`, `VerifyPermissionsOnStartup`: best-effort Warnung bei zu weiten Unix-Rechten, Default aus). Details zum Manifestformat und zum Betrieb stehen in [Docs/help/import-plugins.md](help/import-plugins.md).

## Logging, Redaction und Incident-Überwachung

- Das serverseitige Dateilogging (`logs/app-.log`) ist über Größe (10 MiB je Datei mit automatischem Rollover), Anzahl (maximal 14 Dateien, Obergrenze 140 MiB) und Alter (7 Tage) begrenzt (`LoggingExtensions`).
- Eine zentrale Serilog-Redaction (`SensitiveDataRedactionEnricher`) sowie die Vorbereinigung in `RequestLoggingMiddleware` verhindern, dass Passwörter, Tokens, API-Keys, PATs, Cookies, Authorization-Header, Connection-Strings oder Share-Tokens im Klartext geloggt werden.
- Zugriffsschutz für `logs/` (Linux `750`/`640` + `UMask=0027`, Windows-NTFS-ACLs) sowie Incident-relevante Ereignisse und Alerting-Empfehlungen sind in [Docs/help/logging.md](help/logging.md) und [Docs/install.md](install.md#log-verzeichnis-absichern) dokumentiert.

## CI-Lieferkette (GitHub Actions)

- **SHA-Pinning:** Externe Actions in `.github/workflows/` und `.github/actions/` sind auf den vollständigen Commit-SHA gepinnt, mit der exakten Version als Kommentar (`actions/checkout@<sha> # v7.0.1`). Ein verschobener oder manipulierter Tag ändert damit nicht mehr, welcher Code in der CI läuft. Lokale Composite Actions (`./.github/actions/...`) sind Teil des Repositories und werden nicht gepinnt.
- **Prüfung in der CI:** `scripts/Test-ActionPinning.ps1` läuft im Job `static checks` von PR- und Staging-CI und schlägt fehl, wenn eine externe Action ohne SHA oder ohne Versionskommentar eingebunden wird. Neue Actions deshalb immer direkt gepinnt aufnehmen: Commit-SHA des Release-Tags ermitteln (`git ls-remote https://github.com/<owner>/<action> refs/tags/vX.Y.Z`) und `# vX.Y.Z` anhängen.
- **Updates:** `.github/dependabot.yml` aktualisiert SHA und Versionskommentar aller Actions in einem gruppierten PR pro Monat gegen `staging` (Commit-Präfix `ci(deps):`, löst allein kein Release aus). Der PR durchläuft die normale CI und wird nicht automatisch gemergt. NuGet ist bewusst nicht in Dependabot konfiguriert: Das wöchentliche NuGet-Review und der wöchentliche Security-Scan decken NuGet-Updates und Schwachstellen bereits ab.
- **Berechtigungen des `GITHUB_TOKEN`:** Jeder Workflow setzt `permissions:` explizit, standardmäßig `contents: read`. Schreibrechte haben nur die Stellen, die sie brauchen:

| Workflow | Rechte | Wofür |
|---|---|---|
| `pr-staging-ci.yml` | `contents: read`, `pull-requests: read` | `gh pr list` für offene Back-Merges |
| `staging-ci.yml` | `contents: read`; Jobs `version` und `prerelease`: `contents: write` | Push-Prüfung von semantic-release, RC-Tag und Pre-Release |
| `release.yml` | `contents: write` | Release, Tag und Assets |
| `pages.yml` | `contents: read`; Job `deploy`: `pages: write`, `id-token: write` | Deployment nach GitHub Pages |
| `review-*.yml` | `contents: read`, `issues: write` | Label und Review-Issue anlegen |
| `staging-to-main-promotion.yml`, `sync-staging-with-main.yml` | `contents: read`, `pull-requests: write`, `issues: write` | PR und Label anlegen |
| `security-scan.yml` | `contents: read` | Checkout, Scan, Artefakt-Upload |
| `verify-pr-source.yml` | keine | Prüft nur den Quellbranch |

## security.txt

- Die Pfade `/security.txt`, `/.well-known/security.txt`, `/.well-known/security.md` und `/.well-known/security.html` sind explizit von der Authentifizierungspflicht ausgenommen und öffentlich erreichbar; bei deaktivierter Funktion (`SecurityTxt.Enabled = false`) antworten alle vier Endpunkte mit HTTP 404.

Details zur security.txt-Konfiguration und zum Betrieb stehen in [Docs/help/security-txt/index.md](help/security-txt/index.md).
