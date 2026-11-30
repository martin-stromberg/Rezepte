# Dokumentation — Stand der JWT-Secret-Doku

## Vorhandene Dokumentation

| Datei | Relevanter Inhalt | Zeilen |
|-------|-------------------|--------|
| `Docs/install.md` | Schritt „5. JWT-Signierschlüssel erzeugen": Pflicht in Production, `openssl rand -base64 48`, Mindestlänge 32 Zeichen, Einbindung als `Environment=Jwt__Key=<Wert>` in die systemd-Unit, Verweis auf `EnvironmentFile=`-Alternative | 101–111 |
| `Docs/install.md` | `Jwt__Key`-Platzhalter in den systemd-Unit-Beispielen (Pfad A und Pfad B) | 134, 224 |
| `Docs/install.md` | Dateischutz der Unit-Datei wegen des enthaltenen Secrets (`chown root:rezepte`, `chmod 640`), gilt für beide Pfade | 157–162, 238 |
| `Docs/configuration.md` | `Jwt:Key`-Zeile: Pflicht außerhalb Development, Mindestlänge 32, Startabbruch ohne gültigen Wert, Dev-Zufallsschlüssel | 10 |
| `Docs/configuration.md` | `Jwt:Issuer`/`Jwt:Audience`/`Jwt:LifetimeMinutes` — Basiskonfiguration mit Defaults `rezepte`/`rezepte.api` | 11 |
| `Docs/deployment-guide.md` | Generische Secret-Store-Optionen (Kubernetes Secrets, HashiCorp Vault, Cloud-Provider-Manager, systemd-Umgebungsvariablen) — im Kontext Google-Credentials beschrieben, aber generisch | 9–14 |
| `Docs/deployment-guide.md` | `EnvironmentFile=`-Variante für nicht eingecheckte Secrets in systemd-Units | 50–64 |
| `Docs/security.md` | „API-Controller sind über JWT abgesichert; Admin-Endpunkte verlangen die Rolle `Admin`" — keine Schlüsselverwaltungs-Details | 10 |
| `Docs/Anforderungskatalog.md` | FR-004 (JWT-Bearer-Auth), NFR-002 (Schlüsselstärke via SHA-256), AUTH-004, INF-001 — Anforderungssicht | 8, 10, 25, 29, 59 |
| `Docs/features.md` | „JWT-Authentifizierung für API-Aufrufe" | 9 |
| `Docs/help/auth-windows.md` | `CircuitAuthHandler` setzt Bearer-Token für interne API-Aufrufe (Circuit-Kontext) | 12 |
| `Docs/help/security-txt/api.md` | JWT-Authentifizierung mit `Admin`-Rolle für security.txt-Admin-Endpunkte | 10, 20 |
| `README.md` | verweist auf `Docs/install.md` (abgesichert durch `DeploymentDocumentationTests`) | — |

## Fehlende Dokumentation (Lücke gegenüber Akzeptanzkriterium 3)

- **Keine Rotationsprozedur**: Suche nach `rotation|rotier|rollover` über `Docs/**/*.md` ergab nur Treffer in der Anforderungsdatei selbst. Es existiert keine beschriebene Vorgehensweise zum Austausch von `Jwt:Key` (Erzeugung → Bereitstellung → Neustart) und keine Aussage zur Wirkung auf ausgestellte Tokens.
- **Keine explizite Wirkungsdokumentation der Single-Key-Validierung**: Dass ein Schlüsselwechsel alle zuvor ausgestellten Tokens sofort invalidiert (kein Rollover), ist nirgendwo beschrieben.
- **Keine eigene `Docs/help/`-Seite** zur JWT-Schlüsselverwaltung — `Docs/help/index.md` listet keinen JWT-/Secret-Verwaltungseintrag.

## Nebenbefund

- `Jwt:LifetimeMinutes` ist in `Docs/configuration.md` Zeile 11 dokumentiert und in `appsettings.json` gesetzt, wird aber im Code nicht gelesen (`TokenService` Zeile 74: hart codierte 8 h). Doku und Verhalten sind damit inkonsistent — für diese Anforderung nicht erforderlich, aber als Befund festgehalten.
