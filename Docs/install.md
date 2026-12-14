# Installationsanweisungen

Diese Anleitung beschreibt das manuelle Deployment der Anwendung auf einem Linux-Server mit systemd. Sie führt von einem leeren Server bis zur laufenden Anwendung und deckt zwei alternative Betriebsarten ab:

- **Pfad A — Eigenständiger Betrieb (ohne Reverse-Proxy):** Die Anwendung lauscht per HTTP auf einem eigenen Port und ist direkt erreichbar.
- **Pfad B — Betrieb hinter einem Reverse-Proxy (Caddy):** Ein Reverse-Proxy terminiert TLS und leitet Anfragen unter dem Pfad-Präfix `/rezepte` an die Anwendung weiter.

Die beiden Pfade sind Alternativen — wähle genau einen. Alle Schritte, die beide Betriebsarten gemeinsam haben, stehen in den [Gemeinsamen Schritten](#gemeinsame-schritte); danach folgst du entweder [Pfad A](#pfad-a-eigenständiger-betrieb-ohne-reverse-proxy) oder [Pfad B](#pfad-b-betrieb-hinter-einem-reverse-proxy-caddy).

Die Anleitung verwendet **Ubuntu Server 24.04 LTS auf x86_64** als Referenzplattform; die Anwendung zielt auf `net11.0` und wird typischerweise für `linux-x64` veröffentlicht. Debian 12 und neuer funktionieren mit angepassten Paketbefehlen: Dort ist für .NET 11 ggf. eine geeignete Paketquelle einzurichten (siehe den offiziellen Installationsweg in Schritt 1), die Paketquelle für Caddy wird analog der Caddy-Dokumentation hinterlegt, und die Firewall-Beispiele (`ufw`) sind ggf. durch das dort verwendete Werkzeug zu ersetzen.

In dieser Anleitung werden folgende Vorgabewerte verwendet; passe sie bei Bedarf einheitlich an:

| Vorgabe | Wert |
|---|---|
| Deployment-Verzeichnis | `/var/www/rezepte` |
| Service-Account (Benutzer/Gruppe) | `rezepte` |
| Port der Anwendung | `5000` |
| Pfad-Präfix (nur Pfad B) | `/rezepte` |
| Domain (nur Pfad B, Platzhalter) | `rezepte.example.com` |
| systemd-Unit | `rezepte.service` |

## Gemeinsame Schritte

### 1. Runtime auf dem Server prüfen

Bei einem framework-abhängigen Publish (`--self-contained false`) müssen die passenden .NET-11-Shared-Frameworks auf dem Zielserver installiert sein. Der dokumentierte Referenzweg ist das **self-contained Publish** (siehe Schritt 2) — es erfordert keine Runtime auf dem Server und ist unabhängig davon, ob die Distribution bereits .NET-11-Pakete bereitstellt.

Soll framework-abhängig deployed werden, gilt der offizielle .NET-Installationsweg von Microsoft:

- **Installationsdokumentation/Distro-Feed:** Folge der Microsoft-Anleitung „Install .NET on Linux" für deine Distribution (`learn.microsoft.com/dotnet/core/install/linux`). Stellt der Paketfeed deiner Distribution die Runtime bereit, installiere die ASP.NET-Core-Runtime über den Paketmanager — unter Debian/Ubuntu-Derivaten heißt das Paket in der Regel `aspnetcore-runtime-11.0` (nur falls im Distro-Feed verfügbar; die Verfügbarkeit einzelner .NET-Versionen unterscheidet sich je nach Distribution und Release).
- **`dotnet-install`-Skript:** Alternativ installiert das offizielle Skript (`dot.net/v1/dotnet-install.sh`) die Runtime ohne Paketmanager, z. B. `dotnet-install.sh --channel 11.0 --runtime aspnetcore`.

Auf einem Server genügt die ASP.NET-Core-Runtime; das volle SDK wird nur benötigt, wenn auf dem Server selbst gebaut werden soll.

Prüfe die installierte Runtime vor dem Ausrollen:

```bash
dotnet --info
```

In der Ausgabe müssen beide Shared Frameworks in einer passenden .NET-11-Version vorhanden sein:

- `Microsoft.NETCore.App`
- `Microsoft.AspNetCore.App`

**Runtime-Patches bei framework-abhängigem Deployment:** Die Shared Frameworks `Microsoft.NETCore.App` und `Microsoft.AspNetCore.App` auf dem Server müssen regelmäßig auf den neuesten .NET-11-Patchstand aktualisiert werden (Paketmanager bzw. erneuter Lauf von `dotnet-install.sh`). Microsoft veröffentlicht Sicherheitskorrekturen als Patch-Releases der Runtime (z. B. `11.0.1`); den aktuellen Stand nennt `latest-runtime` in den offiziellen Release-Metadaten (`https://builds.dotnet.microsoft.com/dotnet/release-metadata/11.0/releases.json`). Ein Update der Anwendung aktualisiert diese Server-Runtimes **nicht** — sie liegen allein in der Verantwortung des Server-Betriebs. Die self-contained Release-Artefakte (`release-linux-x64.zip`, `release-win-x64.zip`) bringen dagegen ihre eigene Runtime mit; die Release-Pipeline prüft vor dem Paketieren, dass diese Runtime dem neuesten .NET-11-Sicherheitsstand entspricht, und ein Anwendungsupdate liefert damit auch die Runtime-Patches aus.

Framework-Assemblies wie `System.Runtime.Serialization.Primitives.dll` müssen bei einem framework-abhängigen Publish nicht im Publish-Verzeichnis liegen. Sie werden aus dem installierten .NET-Shared-Framework des Servers geladen. Fehlt dort eine passende .NET-11-Runtime, kann die Anwendung beim Rendern von Blazor-Komponenten mit `System.IO.FileNotFoundException` abbrechen.

Bei einem self-contained Publish (`--self-contained true`) ist keine .NET-Runtime auf dem Server erforderlich — Schritt 1 kann dann übersprungen werden.

### 2. Publish erzeugen

Erzeuge das Publish auf einer Maschine mit .NET-11-SDK (z. B. deinem Entwicklungsrechner oder der Build-Umgebung).

Verwende framework-abhängiges Deployment, wenn der Server die passenden .NET-11-Shared-Frameworks verlässlich bereitstellt:

```powershell
dotnet publish Rezepte.Web -c Release -f net11.0 -r linux-x64 --self-contained false
```

Wenn die Server-Runtime nicht kontrollierbar, nicht aktualisierbar oder unklar ist, verwende stattdessen ein self-contained Publish (Referenzweg):

```powershell
dotnet publish Rezepte.Web -c Release -f net11.0 -r linux-x64 --self-contained true
```

### 3. Dateien auf den Server übertragen

Der Inhalt des Publish-Verzeichnisses muss nach `/var/www/rezepte` auf den Server. Da `/var/www/rezepte` root gehört, kopierst du das Publish zuerst ins Home-Verzeichnis deines SSH-Benutzers und überträgst es dann mit `sudo` an den Zielort.

Auf der Publish-Maschine:

```bash
scp -r <publish-ordner>/. <user>@<server>:~/publish
```

Das `/.` am Ende des Quellpfads kopiert den **Inhalt** des Publish-Ordners nach `~/publish` — wichtig, falls `~/publish` bereits existiert (z. B. von einem früheren Deployment): Ohne `/.` würde `scp -r` ein verschachteltes Unterverzeichnis `~/publish/<publish-ordner>` anlegen. Räume das Verzeichnis bei Bedarf vorher auf dem Server auf (`rm -rf ~/publish`), damit keine Dateien eines älteren Stands mitkopiert werden.

Alternativ mit rsync: `rsync -a <publish-ordner>/ <user>@<server>:~/publish`.

Dann auf dem Server:

```bash
sudo mkdir -p /var/www/rezepte
sudo cp -r ~/publish/. /var/www/rezepte/
```

Ein direktes `scp`/`rsync` nach `/var/www/rezepte` scheitert an fehlenden Schreibrechten. Alternativ kannst du `rsync --rsync-path="sudo rsync"` direkt ins Zielverzeichnis verwenden oder das noch leere Zielverzeichnis vorübergehend deinem SSH-Benutzer übereignen (`sudo chown`).

### 4. Dedizierten Service-Account anlegen und Rechte setzen

Die Anwendung läuft unter einem dedizierten System-Account `rezepte` — nicht als root und nicht unter einem generischen Webserver-Account. Lege den Account an und übereigne ihm das Deployment-Verzeichnis:

```bash
sudo useradd --system --home /var/www/rezepte --shell /usr/sbin/nologin rezepte
sudo chown -R rezepte:rezepte /var/www/rezepte
```

Der Account braucht Schreibrechte auf das Deployment-Verzeichnis: Die SQLite-Datenbank `rezepte.db`, das Log-Verzeichnis `logs/` sowie die Verzeichnisse `update-backups/`, `exports/` und `plugins/` liegen unterhalb von `/var/www/rezepte` (Daten und Logs relativ zum `WorkingDirectory`, Logs am Assembly-Verzeichnis — beides ist bei dieser Struktur identisch). Rezeptbilder werden in der SQLite-Datenbank abgelegt; es gibt kein separates Upload-Verzeichnis.

#### Plugin-Verzeichnis absichern

Unter `plugins/` liegen ausführbare Plugin-Assemblies. Die Anwendung verifiziert deren Integrität zwar per SHA-256-Manifest (siehe `Docs/security.md`), die wichtigste Schutzgrenze bleiben aber restriktive Dateirechte: Wer `plugins/` beschreiben kann, kann Artefakte platzieren oder austauschen. Beschränke den Zugriff daher auf den Service-Account:

```bash
sudo chown -R rezepte:rezepte /var/www/rezepte/plugins
sudo find /var/www/rezepte/plugins -type d -exec chmod 750 {} +
sudo find /var/www/rezepte/plugins -type f -exec chmod 640 {} +
```

Der Service-Account bleibt damit alleiniger Schreiber (die Anwendung verwaltet `plugins/` selbst: Zustandsdatei `.install-state.json`, Versionsverzeichnisse quelleninstallierter Plugins, Arbeitsverzeichnis `.work`), Gruppe und andere erhalten keine Schreibrechte. `ReadWritePaths=/var/www/rezepte` in der systemd-Unit bleibt unverändert — die Restriktion greift über die Dateirechte, nicht über die Unit.

Unter Windows gilt entsprechend: Dem Dienstkonto Vollzugriff auf `plugins\` gewähren und allen anderen Konten — insbesondere interaktiven Benutzern und dem Web-/Proxy-Konto, sofern abweichend — Schreibrechte entziehen (ACL auf dem Verzeichnis, vererbt auf Unterverzeichnisse und Dateien).

Zusätzlich kann die Anwendung beim ersten Verifikationslauf einen best-effort Unix-Modus-Check auf die Plugin-Roots ausführen und gruppen-/fremd-beschreibbare Verzeichnisse als Warnung ins Log schreiben. Der Check ist standardmäßig aus und wird über `PluginIntegrity:VerifyPermissionsOnStartup = true` aktiviert; er ist rein warnend, unter Windows wirkungslos und verändert den Ladevorgang nicht.

Das ausgerollte Publish enthält in jedem Plugin-Verzeichnis bereits ein `plugin-manifest.json` (SHA-256-Manifest — Format und Verifikation siehe `Docs/security.md` und `Docs/help/import-plugins.md`). Diese Manifeste sind Teil des verifizierten Stands: Weder sie noch andere Dateien unter `plugins/` dürfen nach dem Auspacken verändert oder gelöscht werden — Abweichungen führen beim nächsten Start zum Status `IntegrityFailed`, und das betroffene Plugin wird nicht geladen. Manuell abgelegte Plugins ohne Manifest lassen sich in der Pluginverwaltung durch einen Administrator freigeben (siehe `Docs/help/import-plugins.md`).

#### Log-Verzeichnis absichern

Die Anwendung schreibt rotierende Logdateien nach `logs/app-*.log` (maximal 10 MiB je Datei, höchstens 14 Dateien, maximal 7 Tage; zentrale Redaction sensitiver Daten aktiv). Beschränke den Dateisystemzugriff auf `logs/` so, dass andere lokale Benutzer die Logs nicht lesen können:

```bash
sudo mkdir -p /var/www/rezepte/logs
sudo chown -R rezepte:rezepte /var/www/rezepte/logs
sudo chmod 750 /var/www/rezepte/logs
sudo find /var/www/rezepte/logs -type f -exec chmod 640 {} +
```

Ergänze in der systemd-Unit `UMask=0027`, damit auch neu gerollte Logdateien automatisch ohne Welt-Leserechte (`0640`) angelegt werden. Unter Windows sollten die NTFS-ACLs auf `logs\` entsprechend auf das Dienstkonto und Administratoren beschränkt werden. Details zu Retention, Redaction und Incident-Alerting stehen in [Docs/help/logging.md](help/logging.md).

#### Data-Protection-Schlüsselring absichern

ASP.NET Core Data Protection schützt Anmelde-Cookies, Antiforgery-Token und die gespeicherten PATs privater Pluginquellen. Der Schlüsselring liegt standardmäßig in `data-protection-keys/` unter dem Content Root, bei dieser Struktur also in `/var/www/rezepte/data-protection-keys` (`DataProtection:KeyRingPath`, siehe [Docs/configuration.md](configuration.md)). Die Anwendung legt das Verzeichnis beim ersten Start mit Modus `700` an und startet nicht, wenn es sich nicht anlegen oder beschreiben lässt, eine Schlüsseldatei nicht lesbar ist oder der Pfad unter `wwwroot/` liegt.

Die Schlüsseldateien (`key-*.xml`) enthalten das Schlüsselmaterial im Klartext; ein Schutz at rest (DPAPI, Zertifikat) ist nicht eingebaut. Wer Schlüsselring und Datenbank zusammen erhält, kann die gespeicherten PATs entschlüsseln. Der Schutz erfolgt über die Dateirechte — nur der Service-Account darf lesen und schreiben:

```bash
sudo chown -R rezepte:rezepte /var/www/rezepte/data-protection-keys
sudo chmod 700 /var/www/rezepte/data-protection-keys
sudo find /var/www/rezepte/data-protection-keys -type f -exec chmod 600 {} +
```

Die Anwendung warnt beim Start im Log, wenn Gruppe oder andere Zugriff auf das Verzeichnis haben. Legst du den Schlüsselring außerhalb von `/var/www/rezepte` ab (z. B. `/var/lib/rezepte/keys`), setze `Environment=DataProtection__KeyRingPath=/var/lib/rezepte/keys` und ergänze das Verzeichnis in der systemd-Unit unter `ReadWritePaths=`. Programmupdates ersetzen nur die Anwendungsdateien; `data-protection-keys/` bleibt erhalten.

**Windows/IIS:** Der Content Root ist das physische Verzeichnis der Site. Die Identität des App-Pools bzw. das Dienstkonto braucht Änderungsrechte auf `data-protection-keys`; beschränke die ACL auf dieses Konto und die Administratoren, z. B. `icacls C:\inetpub\rezepte\data-protection-keys /inheritance:r /grant:r "IIS AppPool\Rezepte:(OI)(CI)M" "Administrators:(OI)(CI)F"`.

### 5. JWT-Signierschlüssel erzeugen

Die Anwendung benötigt in Production einen JWT-Signierschlüssel; ohne ihn schlägt der Start mit einer `InvalidOperationException` fehl. Erzeuge einen zufälligen Schlüssel auf dem Server:

```bash
openssl rand -base64 48
```

Trage den erzeugten Wert als `Environment=Jwt__Key=<Wert>` in die systemd-Unit ein (siehe die Unit-Dateien in Pfad A bzw. Pfad B). Der Schlüssel muss mindestens 32 Zeichen lang sein — die Ausgabe von `openssl rand -base64 48` erfüllt das.

Alternativ können Secrets aus einer separaten, nicht eingecheckten Datei bezogen werden (`EnvironmentFile=` in der Unit, siehe auch `Docs/deployment-guide.md`).

Optional lässt sich die Gültigkeitsdauer ausgestellter API-Tokens über `Jwt:LifetimeMinutes` anpassen — z. B. `Environment=Jwt__LifetimeMinutes=<Minuten>` in der Unit. Der Standard ist 480 Minuten (8 Stunden); der Wert muss eine positive ganze Zahl sein, ein ungültiger Wert verhindert den Anwendungsstart. Die Einstellung wirkt nur auf neu ausgestellte Tokens.

## Pfad A: Eigenständiger Betrieb (ohne Reverse-Proxy)

### A.1 systemd-Service einrichten

Erstelle `/etc/systemd/system/rezepte.service` für ein framework-abhängiges Deployment:

```ini
[Unit]
Description=Rezepte Web Service
After=network.target

[Service]
WorkingDirectory=/var/www/rezepte
ExecStart=/usr/bin/dotnet /var/www/rezepte/Rezepte.Web.dll
Restart=always
RestartSec=10
SyslogIdentifier=rezepte
User=rezepte
Group=rezepte
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://0.0.0.0:5000
Environment=Jwt__Key=<zufälliger Schlüssel aus Schritt 5>
NoNewPrivileges=true
PrivateTmp=true
ProtectSystem=strict
ProtectHome=true
ReadWritePaths=/var/www/rezepte

[Install]
WantedBy=multi-user.target
```

`ASPNETCORE_URLS=http://0.0.0.0:5000` bindet die Anwendung an Port 5000 auf allen IPv4-Schnittstellen (IPv6-Clients erreichen sie damit nicht; bei Bedarf stattdessen `http://[::]:5000` für IPv6/Dual-Stack verwenden). `WorkingDirectory=/var/www/rezepte` muss erhalten bleiben, damit relative Pfade für Datenbank, Logs und statische Dateien zum Deployment-Verzeichnis passen; `ReadWritePaths=/var/www/rezepte` gewährt dem gehärteten Dienst Schreibzugriff genau dort.

Bei einem self-contained Publish kann alternativ der native Host gestartet werden:

```bash
sudo chmod +x /var/www/rezepte/Rezepte.Web
```

```ini
ExecStart=/var/www/rezepte/Rezepte.Web
```

Die Unit-Datei enthält mit `Jwt__Key` ein Secret und sollte nur für root und den Service-Account lesbar sein:

```bash
sudo chown root:rezepte /etc/systemd/system/rezepte.service
sudo chmod 640 /etc/systemd/system/rezepte.service
```

### A.2 Firewall freigeben

```bash
sudo ufw allow 5000/tcp
```

**Hinweis:** Auf einem frischen Ubuntu-Server ist ufw typischerweise inaktiv — `sudo ufw allow` legt dann nur Regeln an, ohne sie zu aktivieren. Prüfe den Zustand mit `sudo ufw status`. Soll die Firewall aktiviert werden, gib vorher SSH frei (`sudo ufw allow OpenSSH` bzw. `sudo ufw allow 22/tcp`), sonst sperrst du dich bei `sudo ufw enable` aus.

**Einschränkung:** In dieser Betriebsart läuft die Anwendung ausschließlich über HTTP — sie bringt kein eigenes TLS-Setup mit. Zugangsdaten und Inhalte werden unverschlüsselt übertragen. Betreibe diese Variante nur in vertrauenswürdigen Netzen (z. B. LAN/VPN) oder nutze Pfad B mit einem Reverse-Proxy für TLS.

### A.3 Dienst starten und verifizieren

```bash
sudo systemctl daemon-reload
sudo systemctl enable rezepte.service
sudo systemctl start rezepte.service
sudo systemctl status rezepte.service
```

Erwartetes Ergebnis: `active (running)`.

Das Console-Logging der Anwendung ist auf Fehler beschränkt. Zur Fehlersuche:

```bash
sudo journalctl -u rezepte.service
sudo tail /var/www/rezepte/logs/app-*.log
```

Funktionsprüfung:

```bash
curl -I http://localhost:5000
```

Erwartet wird eine Antwort mit HTTP 200 oder 302. Im Browser sollte `http://<server>:5000` die Registrierungs-/Login-Seite der Anwendung zeigen.

Health-Checks (siehe [Health-Checks und Monitoring](#health-checks-und-monitoring)):

```bash
curl -i http://localhost:5000/health/live
curl -i http://localhost:5000/health/ready
```

Erwartet wird jeweils HTTP 200 mit dem Text `Healthy`, auch bevor der erste Benutzer registriert ist.

## Pfad B: Betrieb hinter einem Reverse-Proxy (Caddy)

In dieser Betriebsart terminiert ein Reverse-Proxy das TLS (automatisch per Let's Encrypt) und leitet Anfragen an die Anwendung weiter. Als Referenz dient Caddy: `reverse_proxy` setzt `X-Forwarded-Proto` und `X-Forwarded-For` automatisch, reicht den `Host`-Header durch und lässt WebSocket-Upgrades für die Blazor-Verbindung ohne Zusatzkonfiguration zu.

### B.1 systemd-Service einrichten

Erstelle `/etc/systemd/system/rezepte.service` — gegenüber Pfad A ändern sich nur die Bind-Adresse (Loopback statt aller Schnittstellen) und das Pfad-Präfix:

```ini
[Unit]
Description=Rezepte Web Service
After=network.target

[Service]
WorkingDirectory=/var/www/rezepte
ExecStart=/usr/bin/dotnet /var/www/rezepte/Rezepte.Web.dll
Restart=always
RestartSec=10
SyslogIdentifier=rezepte
User=rezepte
Group=rezepte
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5000
Environment=PathBase=/rezepte
Environment=Jwt__Key=<zufälliger Schlüssel aus Schritt 5>
NoNewPrivileges=true
PrivateTmp=true
ProtectSystem=strict
ProtectHome=true
ReadWritePaths=/var/www/rezepte

[Install]
WantedBy=multi-user.target
```

- `ASPNETCORE_URLS=http://127.0.0.1:5000` bindet die Anwendung nur an Loopback — sie ist ausschließlich über den Reverse-Proxy erreichbar. Port 5000 wird daher **nicht** in der Firewall freigegeben.
- `PathBase=/rezepte` lässt die Anwendung unter dem Pfad-Präfix `/rezepte` laufen; die App erwartet dabei den vollen Pfad vom Proxy und entfernt das Präfix selbst — der Proxy darf also **kein** Pfad-Stripping machen.

Bei einem self-contained Publish gilt wie in Pfad A: `chmod +x /var/www/rezepte/Rezepte.Web` und `ExecStart=/var/www/rezepte/Rezepte.Web`. Die Hinweise zum Schutz der Unit-Datei (Secret `Jwt__Key`: `sudo chown root:rezepte` + `sudo chmod 640`) gelten ebenso.

### B.2 Voraussetzungen

- Ein DNS-Record (A bzw. AAAA) für `rezepte.example.com` zeigt auf die öffentliche IP des Servers — sonst kann Caddy kein TLS-Zertifikat ausstellen.
- Der Reverse-Proxy läuft **auf demselben Host** wie die Anwendung: Die App akzeptiert `X-Forwarded-*`-Header nur von Loopback-Adressen (`KnownProxies` = IPv4- und IPv6-Loopback). Läuft der Proxy auf einem anderen Host, werden die Header ignoriert.

### B.3 Caddy installieren

Installiere Caddy über das offizielle apt-Repository:

```bash
sudo apt install -y debian-keyring debian-archive-keyring apt-transport-https curl
curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/gpg.key' | sudo gpg --dearmor -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt' | sudo tee /etc/apt/sources.list.d/caddy-stable.list
sudo apt update
sudo apt install caddy
```

### B.4 Caddy konfigurieren

Lege `/etc/caddy/Caddyfile` mit folgendem Inhalt an:

```text
rezepte.example.com {
    @rezepte path /rezepte /rezepte/*
    handle @rezepte {
        reverse_proxy 127.0.0.1:5000
    }
    handle {
        respond 404
    }
}
```

Erläuterung:

- Der benannte Matcher `@rezepte path /rezepte /rezepte/*` deckt den exakten Pfad `/rezepte` **und** alle Pfade darunter ab. `/rezepte/*` allein würde den exakten Pfad `/rezepte` nicht matchen (er fiele in den 404-Fallback), und `/rezepte*` würde zusätzlich fremde Pfade wie `/rezeptefoo` matchen — beides ist unerwünscht.
- Es wird **kein** Pfad-Stripping konfiguriert (kein `handle_path`): Die Anwendung erwartet den vollen Pfad und entfernt das Präfix selbst über `PathBase=/rezepte`.
- Caddy setzt bei `reverse_proxy` die Header `X-Forwarded-Proto` und `X-Forwarded-For` automatisch und reicht den ursprünglichen `Host`-Header durch — Letzteres ist nötig, weil die Anwendung `X-Forwarded-Host` nicht auswertet und für Redirects den `Host`-Header verwendet.
- `X-Forwarded-For` muss wirken: Ohne die echte Client-IP würde das integrierte Rate-Limiting (Login/Registrierung) alle Clients über die Loopback-Adresse des Proxys gemeinsam behandeln.
- WebSocket-Upgrades (für die interaktive Blazor-Verbindung) erlaubt Caddy ohne Zusatzkonfiguration.
- TLS-Zertifikate stellt Caddy automatisch via Let's Encrypt aus, sobald der DNS-Record stimmt.

Caddy neu laden und die Proxy-Ports in der Firewall freigeben:

```bash
sudo systemctl reload caddy
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
```

Der Hinweis zu inaktivem ufw auf frischen Servern aus [Abschnitt A.2](#a2-firewall-freigeben) gilt hier ebenso.

Port 5000 bleibt geschlossen — die Anwendung ist nur über Loopback erreichbar.

### B.5 Alternative: Root-Pfad auf eigener Subdomain

Wenn die Anwendung statt eines Pfad-Präfixes die komplette (Sub-)Domain belegen soll, genügt:

```text
rezepte.example.com {
    reverse_proxy 127.0.0.1:5000
}
```

In diesem Fall entfällt das Pfad-Präfix: Die Zeile `Environment=PathBase=/rezepte` wird in der systemd-Unit weggelassen.

### B.6 Hinweis für andere Reverse-Proxys

Mit nginx, Apache, Traefik o. ä. funktioniert dieselbe Betriebsart, sofern der Proxy dieselben Regeln abbildet:

- das Pfad-Präfix `/rezepte` **unverändert** an die Anwendung weiterleiten (kein Stripping — die App entfernt es selbst),
- den originalen `Host`-Header durchreichen (`X-Forwarded-Host` wird von der Anwendung nicht ausgewertet),
- `X-Forwarded-Proto` und `X-Forwarded-For` setzen,
- WebSocket-Upgrades für Blazor/SignalR erlauben,
- auf demselben Host laufen wie die Anwendung (`KnownProxies` = Loopback).

### B.7 Dienst starten und verifizieren

```bash
sudo systemctl daemon-reload
sudo systemctl enable rezepte.service
sudo systemctl start rezepte.service
sudo systemctl status rezepte.service
sudo systemctl status caddy
```

Erwartetes Ergebnis: beide Dienste `active (running)`.

Funktionsprüfung:

```bash
curl -I http://127.0.0.1:5000/rezepte
curl -I https://rezepte.example.com/rezepte
curl -i http://127.0.0.1:5000/rezepte/health/ready
```

Erwartet wird auf Loopback HTTP 200 oder 302 sowie über die Domain eine Antwort mit gültigem TLS (von Caddy automatisch ausgestellt) und HTTP 200 oder 302; bei einem Redirect ist der `Location`-Header relativ (`/rezepte/...`) und löst sich auf `https://rezepte.example.com/rezepte/...` auf. Im Browser sollte `https://rezepte.example.com/rezepte` die Registrierungs-/Login-Seite laden und die Anmeldung funktionieren (die interaktive Blazor-Verbindung per WebSocket steht). Zur Fehlersuche gelten `sudo journalctl -u rezepte.service` und `sudo tail /var/www/rezepte/logs/app-*.log` wie in Pfad A.

### B.8 Verifikation des Foto-Imports hinter dem Reverse-Proxy

Der dateibasierte Rezept-Import (Foto-Upload über den Dialog „Neues Rezept anlegen") läuft bewusst **nicht** über einen HTTP-Selbstaufruf durch den öffentlichen Proxy-Pfad, sondern in-process über den Import-Session-Service — große mehrteilige Uploads scheitern sonst transportseitig am Proxy-Rückweg (Issue #254). Die folgende Checkliste verifiziert die Funktion manuell hinter einem echten Reverse-Proxy. Sie beschreibt ausdrücklich eine **nichtproduktive Verifikationsinstallation**, weil CI-Tests keinen echten Caddy abbilden und keine externen KI-Credentials vorausgesetzt werden.

Vorbereitung der Verifikationsinstallation:

- [ ] Test-only-Plugin `Rezepte.Tests.PhotoImportPlugin` (aus dem gleichnamigen Testprojekt des Repositories gebaut, **nicht** Teil des Produktiv-Publishes) samt `Rezepte.Import.Abstractions.dll` in das Plugin-Verzeichnis `plugins/Rezepte.Tests.PhotoImportPlugin/` der Verifikationsinstallation legen.
- [ ] `Environment=PluginIntegrity__Mode=Disabled` in der systemd-Unit der Verifikationsinstallation setzen (das Test-only-Plugin trägt kein signiertes Manifest) und den Dienst neu starten.

Durchführung (je einmal für Pfad A ohne Pfad-Präfix und für Pfad B mit `PathBase=/rezepte`):

- [ ] Über die öffentliche URL (bei Pfad B: `https://<domain>/rezepte`) anmelden und auf der Startseite „Neues Rezept anlegen" öffnen.
- [ ] Eine reale PNG-/JPEG-Fotodatei von mehreren MB (oder die Testdatei `photo-import-test.png`, 1280×960, ca. 3–4 MiB, erzeugbar über `ImportPhotoTestFiles.CreatePhotoPng()` im Browser-Testprojekt) über „Rezept aus Datei importieren" hochladen.
- [ ] Die Bestätigungsabfrage des Plugins erscheint („Import recipe from photo?") — sie beweist, dass die Upload-Bytes das Plugin erreicht haben; mit „Bestätigen" bestätigen.
- [ ] Der Dialog schließt sich und das Rezept „E2E photo import recipe" erscheint in der Übersicht; beim Öffnen ist das Foto am Rezept sichtbar.
- [ ] Denselben Ablauf einmal aus dem Kontext eines Kochbuchs wiederholen und prüfen, dass das Rezept im Zielkochbuch landet.
- [ ] Ergebnis mit Dateiname/Dateigröße, Setup, Commit-Stand und einem Ausschnitt der Diagnose-Logs dokumentieren. Die Request-Logs enthalten seit Issue #254 je Request Host, Scheme, `PathBase`, Content-Type und Content-Length (`sudo tail /var/www/rezepte/logs/app-*.log`); der Import-Start ist an der Log-Zeile des Endpunkts `start-file` bzw. — beim Dialog-Import — an der In-process-Meldung des `ImportSessionService` erkennbar.

Nach der Verifikation das Test-only-Plugin und die `PluginIntegrity__Mode`-Einstellung wieder entfernen.

## Health-Checks und Monitoring

Die Anwendung stellt zwei anonyme GET-Endpunkte bereit. Sie leiten weder zur Anmeldung noch zur Registrierung um und funktionieren auch bei der Erstinstallation ohne Benutzer.

| Endpunkt | Prüft | Antwort |
|----------|-------|---------|
| `/health/live` | Nur, dass der Prozess läuft und HTTP beantwortet; keine Abhängigkeiten | Immer `200 Healthy`, solange der Prozess antwortet |
| `/health/ready` | SQLite-Datenbank (Lesezugriff auf `AppSettings`) und Status der Import-Plugins | `200 Healthy`, `200 Degraded` oder `503 Unhealthy` |

Plugin-Semantik von `/health/ready`:

- **`503 Unhealthy`:** Die Datenbank ist nicht erreichbar oder nicht lesbar, oder ein Plugin hat den Status `IntegrityFailed` – auch wenn es deaktiviert ist, weil das auf ein manipuliertes Plugin-Artefakt hindeuten kann. Erst eine Admin-Freigabe oder das Entfernen des Plugins hebt den Zustand auf.
- **`200 Degraded`:** Ein **aktiviertes** Plugin hat den Status `Missing`, `Incompatible`, `LoadFailed` oder `RuntimeFailed`. Die Anwendung ist nutzbar, nur der betroffene Import fehlt. Deaktivierte Plugins in diesen Zuständen zählen nicht.
- Alle Plugins sind gleich gewichtet; es gibt keine Liste kritischer Plugins.

Weitere Eigenschaften:

- **Minimale Antworten:** Der Body enthält nur `Healthy`, `Degraded` oder `Unhealthy` (`text/plain`), ohne Fehlertexte, Pfade, Plugin-Namen oder Konfiguration. Ursachen stehen im Anwendungslog. Die Antworten werden mit `Cache-Control: no-store, no-cache` ausgeliefert.
- **Zeitlimit:** Jede Prüfung von `/health/ready` ist auf 5 Sekunden begrenzt; eine längere Prüfung gilt als `Unhealthy`.
- **Last:** `/health/ready` führt je Aufruf zwei kleine Leseabfragen auf der lokalen SQLite-Datenbank aus; Plugins werden dabei nicht geladen. Ein Abfrageintervall von 15 bis 60 Sekunden ist unkritisch.
- **Logging:** Jeder Aufruf erscheint wie jeder andere Request im Request-Log (`Information`). Abfragen der Endpunkte werden nicht als Traces exportiert (siehe OpenTelemetry unten).
- **Reverse-Proxy:** Hinter dem Proxy aus Pfad B lauten die Pfade `/rezepte/health/live` und `/rezepte/health/ready`.

**Empfehlung zur Erreichbarkeit:** Die Endpunkte geben keine vertraulichen Daten preis, sind aber für die Öffentlichkeit nicht nötig. Am Reverse-Proxy sollten sie auf interne Monitoring-Clients beschränkt werden. Beispiel für Caddy (innerhalb von `handle @rezepte`, vor `reverse_proxy`):

```text
    @health_external {
        path /rezepte/health/*
        not remote_ip private_ranges
    }
    respond @health_external 404
```

Läuft das Monitoring auf dem Server selbst, genügt der direkte Aufruf über Loopback (`http://127.0.0.1:5000/rezepte/health/ready`).

### OpenTelemetry (optional)

> **Experimentell:** Die OpenTelemetry-Anbindung ist experimentell. Getestet ist sie bisher nur mit einem lokalen OTLP-Testempfänger, nicht mit einem echten Backend (z. B. Jaeger, Grafana oder einem OpenTelemetry Collector im Dauerbetrieb). Konfigurationsschlüssel, erfasste Signale und Attribute können sich in späteren Versionen ohne Übergangsfrist ändern.

Standardmäßig ist OpenTelemetry aus. Wird ein OTLP-Endpoint gesetzt, exportiert die Anwendung Traces und Metriken an einen eigenen Collector; Konfiguration, erfasste Signale und Datenschutz stehen in [Docs/help/logging.md](help/logging.md#opentelemetry-optional). Beispiel für die systemd-Unit:

```ini
Environment=OpenTelemetry__Otlp__Endpoint=http://127.0.0.1:4317
# optional, z. B. für einen Collector mit Authentifizierung:
# Environment=OpenTelemetry__Otlp__Protocol=http/protobuf
# Environment=OpenTelemetry__Otlp__Headers=api-key=<secret>
```

Alternativ wird die Standard-Variable `OTEL_EXPORTER_OTLP_ENDPOINT` ausgewertet. Header können Secrets enthalten; die Unit-Datei ist deshalb wie in Schritt A.1 beschrieben nur für root und den Service-Account lesbar zu halten.

## Update und Backup

Bei einem Update der Anwendung sicherst du zuerst die Datenbank bei gestopptem Dienst, spielst dann das neue Publish ein und startest neu:

```bash
sudo systemctl stop rezepte.service
cp /var/www/rezepte/rezepte.db ~/rezepte.db-backup-$(date +%F)
```

Danach das neue Publish wie in Schritt 3 übertragen (`~/publish` vorher auf dem Server bereinigen — dort existiert es in der Regel schon vom letzten Deployment —, dann `sudo cp -r ~/publish/. /var/www/rezepte/`), den Eigentümer korrigieren und den Dienst starten:

```bash
sudo chown -R rezepte:rezepte /var/www/rezepte
sudo systemctl start rezepte.service
```

Datenbank-Migrationen laufen beim Start automatisch. Verifiziere den Erfolg wie in Schritt A.3 bzw. B.7 (`systemctl status`, `curl`).

### Schlüsselring sichern und wiederherstellen

Datenbank und Data-Protection-Schlüsselring gehören zusammen: Die PATs privater Pluginquellen in `rezepte.db` lassen sich nur mit dem Schlüsselring entschlüsseln, mit dem sie geschützt wurden. Sichere beide bei gestopptem Dienst zum selben Zeitpunkt, lege die Schlüsselring-Sicherung aber getrennt und mit eigenen Rechten ab — nicht zusammen mit allgemein zugänglichen Exporten oder Backups:

```bash
(umask 077 && sudo tar -C /var/www/rezepte -czf - data-protection-keys > ~/rezepte-keys-$(date +%F).tar.gz)
```

Das Archiv schreibt deine eigene Shell mit `umask 077`; es gehört dir und ist nur für dich lesbar (`600`). Die Systemexporte und Update-Backups der Anwendung (`exports/`, `update-backups/`) enthalten den Schlüsselring nicht. Spielst du einen Systemexport aus einer Version vor dem expliziten Schlüsselring zurück, starte den Dienst danach neu: Die darin enthaltenen PATs werden erst beim Start mit dem neuen Schlüsselring neu geschützt.

**Wiederherstellen:** Bei gestopptem Dienst `rezepte.db` und das passende `data-protection-keys/` zurückspielen, Rechte wie in Schritt 4 setzen und den Dienst starten. Fehlt der Schlüsselring oder passt er nicht zur Datenbank, startet die Anwendung trotzdem: Benutzer müssen sich neu anmelden, und gespeicherte PATs sind nicht mehr lesbar. Das Log nennt die betroffenen Pluginquellen; trage deren PAT in der Pluginverwaltung neu ein.

**Umstellung bestehender Installationen:** Versionen vor diesem Schlüsselring haben den Standardort von ASP.NET Core verwendet (unter Linux `$HOME/.aspnet/DataProtection-Keys`, bei dieser Struktur `/var/www/rezepte/.aspnet/DataProtection-Keys`; unter Windows das Benutzerprofil oder die Registry) und den Anwendungsnamen aus dem Installationspfad abgeleitet. Beim ersten Start nach dem Update werden gespeicherte PATs automatisch mit dem neuen Schlüsselring neu geschützt; lag der alte Schlüsselring woanders, gib ihn über `DataProtection:LegacyKeyRingPath` an. Anmelde-Cookies und Antiforgery-Token werden bei der Umstellung einmalig ungültig — Benutzer melden sich einmal neu an. Den alten Schlüsselring kannst du entfernen, sobald das Log keine nicht lesbaren PATs mehr meldet.

## JWT-Signierschlüssel rotieren

Der JWT-Signierschlüssel (`Jwt:Key`, bereitgestellt über die Umgebungsvariable `Jwt__Key`) sollte regelmäßig und bei jedem Verdacht auf Kompromittierung rotiert werden. Die Rotation ist eine reine Betriebshandlung: neues Secret erzeugen, in der Konfiguration austauschen, Dienst neu starten.

Erzeuge ein neues Secret auf dem Server:

```bash
openssl rand -base64 48
```

Ersetze den bisherigen Wert in der systemd-Unit (`Environment=Jwt__Key=<neuer Schlüssel>`) bzw. in der referenzierten `EnvironmentFile=`-Datei oder dem verwendeten Secret Store (Optionen siehe `Docs/deployment-guide.md`). Der Schlüssel muss mindestens 32 Zeichen lang sein. Achte weiterhin auf den Dateischutz: Enthält die Unit-Datei das Secret direkt, gilt `sudo chown root:rezepte` + `sudo chmod 640` wie in Schritt A.1.

Aktiviere die Änderung und starte den Dienst neu:

```bash
sudo systemctl daemon-reload
sudo systemctl restart rezepte.service
```

**Wirkung:** Alle zuvor ausgestellten JWTs werden sofort ungültig — die Validierung kennt nur den aktuell konfigurierten Schlüssel, es gibt keine Übergangsphase mit dem alten Schlüssel. Laufende API-Aufrufe mit Alt-Tokens schlagen mit HTTP 401 fehl; Browser-Clients und Blazor-Circuits beziehen neue Tokens automatisch über den bestehenden `GET /api/session/token`-Pfad. Da der Prozess neu startet, enden ohnehin auch alle im Arbeitsspeicher gehaltenen Token-Kopien.

## Nicht abgedeckt

- **Gleichzeitiger Betrieb beider Pfade** auf einem Server — die Betriebsarten sind Alternativen.
- **TLS direkt in der Anwendung** — die Anwendung bringt kein eigenes TLS-Setup mit; TLS ist ausschließlich Thema des Reverse-Proxys (Pfad B).
- **Automatisiertes Setup** (Skripte, Ansible o. ä.) — diese Anleitung beschreibt das manuelle Deployment.
- **Vollständige Anleitungen für andere Reverse-Proxys** als Caddy — für diese gelten nur die Regeln in Abschnitt B.6.
