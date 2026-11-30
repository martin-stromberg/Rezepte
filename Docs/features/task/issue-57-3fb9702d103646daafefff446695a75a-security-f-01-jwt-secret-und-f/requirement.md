# Anforderungsübersetzung

## Metadaten

- Aufgaben-ID: `3fb9702d-1036-46da-afef-ff446695a75a`
- Branch: `task/issue-57-3fb9702d103646daafefff446695a75a-security-f-01-jwt-secret-und-f`
- Verknüpftes Issue: `martin-stromberg/Rezepte` #57 — „Security F-01: JWT-Secret und Fallback absichern" (entstanden aus #54)
- Kundenanforderung: Der JWT-Signierschlüssel und der ehemals bekannte Fallback-Schlüssel sind abzusichern: Produktivstart nur mit explizit gesetztem starkem Secret, kein bekannter Fallback für produktive Tokens, dokumentierte Rotation und Secret-Quelle sowie Token-Tests für falsche/alte Schlüssel.

## Fachliche Zusammenfassung

Das Signierschlüssel-Handling der JWT-API-Authentifizierung wird gegen Produktivbetrieb ohne explizites Secret sowie gegen bekannte Fallback-Schlüssel abgesichert und betrieblich dokumentiert. Der Befund aus dem Issue (konfigurierter Schlüssel `JWT_KEY`, bekannter Fallback `dev-super-secret-key-change` in Token-Erstellung und JWT-Validierung) ist im aktuellen Stand bereits weitgehend behoben: `JwtSigningKeyProvider` erzwingt außerhalb der Entwicklungsumgebung ein konfiguriertes Secret mit Mindestlänge und lässt den Start sonst fehlschlagen; der bekannte Fallback existiert im Code nicht mehr (verifiziert per Suche). Verbleibende Lücken gegenüber den Akzeptanzkriterien sind die fehlende Dokumentation der Schlüsselrotation und die Prüfung bzw. Ergänzung der Token-Tests um den Fall „alter Schlüssel nach Rotation".

## Fachlicher Scope

- **Verarbeitungseinheit:** Das JWT-Signierschlüssel-Material von `Rezepte.Web` über seinen Lebenszyklus: Bereitstellung über Konfiguration (`Jwt:Key`), Verwendung bei Token-Erstellung (`TokenService`) und Token-Validierung (`AddJwtBearer`/`TokenValidationParameters`) sowie betriebliche Rotation durch den Administrator. Einzelnes beobachtetes Ereignis ist jeweils die Auflösung bzw. Verwendung des Schlüssels.
- **Auslösende Ereignisse:**
  - Anwendungsstart (Service-Registrierung `AddRezepteServices` in `Program.cs`, Zeile 75): Fail-fast-Prüfung des konfigurierten Secrets.
  - Token-Ausstellung: `ITokenService.CreateToken` über `SessionTokenController` (`GET /api/session/token`, Cookie-autorisiert) bzw. `SessionController` (Login).
  - Token-Validierung: eingehende API-Aufrufe mit `Authorization: Bearer`-Header an den per `JwtBearerDefaults.AuthenticationScheme` geschützten Controllern.
  - Betriebshandlung: Administrator setzt/rotiert `Jwt:Key` (z. B. `Jwt__Key`-Umgebungsvariable) und startet die Anwendung neu.
- **Erwartete Wirkung:**
  - In Produktion (`!IsDevelopment()`) schlägt der Start ohne konfiguriertes, ausreichend starkes Secret mit `InvalidOperationException` fehl — sichtbar über Prozessabbruch und Log.
  - Es existiert kein bekannter, im Code oder in Artefakten hinterlegter Schlüssel, mit dem produktive Tokens signiert oder validiert werden können.
  - Administratoren finden in der Projektdokumentation die Secret-Quelle (Konfigurationspfad `Jwt:Key`, Umgebungsvariable `Jwt__Key`, Secret-Store-Optionen) und eine beschriebene Rotationsprozedur inklusive der Wirkung auf ausgestellte Tokens.
  - Tests weisen nach, dass Tokens, die mit einem falschen oder einem früheren (rotierten) Schlüssel signiert wurden, bei der Validierung abgelehnt werden.
- **Umgang mit fehlenden Objekten:**
  - `Jwt:Key` nicht konfiguriert/ungültig in Produktion: **verwerfen** — Start abbrechen, kein Ersatzschlüssel (bestehendes Verhalten, beizubehalten).
  - `Jwt:Key` nicht konfiguriert in Development: **erzeugen** — ephemeraler Zufallsschlüssel pro Prozess (bestehendes Verhalten, beizubehalten; kein bekannter Wert, daher kein Fallback im Sinne des Befundes).
  - Rotierte Schlüssel: **verwerfen** — der alte Schlüssel wird durch Austausch des konfigurierten Werts und Neustart unwirksam; mit dem alten Schlüssel signierte Tokens werden ab dann abgelehnt (Single-Key-Validierung, keine Übergangs-Dual-Key-Phase).
- **Scope-Ausschlüsse:**
  1. Keine Schlüsselverwaltungs-UI und kein Admin-Feature zum Erzeugen/Rotieren des Secrets — die Rotation bleibt eine dokumentierte Betriebshandlung über Konfiguration und Neustart.
  2. Keine Übergangsvalidierung mit altem und neuem Schlüssel (`IssuerSigningKeyResolver`/Key-Rollover-Phase) — Rotation invalidiert bestehende Tokens sofort; die Dokumentation benennt diese Wirkung.
  3. Keine Änderung des Schlüsselableitungs- und Signaturverfahrens (`SHA256`-Hash des Secrets, `HmacSha256`) und keine Umstellung auf asymmetrische Schlüssel.
  4. Keine Änderung am Cookie-Authentifizierungspfad der Weboberfläche.
  5. Keine Neuimplementierung des Fail-fast-Mechanismus — `JwtSigningKeyProvider` ist bereits eingeführt (Commit `8fd24c8`); die Aufgabe verifiziert und vervollständigt, statt neu zu bauen.

## Betroffene Klassen und Komponenten

### Produktivcode (verifizieren, ggf. nachschärfen)

- `Rezepte.Web/Security/JwtSigningKeyProvider.cs` — `IJwtSigningKeyProvider`/`JwtSigningKeyProvider`: löst `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` auf; `IsUsableSecret` lehnt leere/Whitespace-Werte, den Platzhalter `JWT_KEY` (`PlaceholderKey`, Zeile 28) und Werte unter `MinimumKeyLength` (32, Zeile 31) ab; wirft außerhalb von Development `InvalidOperationException` (Zeilen 54–58), erzeugt in Development einen ephemeralen 32-Byte-Schlüssel (Zeile 60) und leitet den Signaturschlüssel per `SHA256` ab (Zeile 63).
- `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` — Konstruktion des Providers bei der Service-Registrierung (Zeile 70, dadurch Fail-fast beim Start) und JWT-Validierung in `AddJwtBearer` mit einzelnem `IssuerSigningKey` (Zeilen 129–140); Single-Key-Validierung ist die technische Basis der Rotationswirkung.
- `Rezepte.Web/Services/TokenService.cs` — `TokenService.CreateToken` signiert ausschließlich über `_signingKeyProvider.Key` (Zeile 59), Token-Lebensdauer 8 h (Zeile 74), pro Benutzer im `IMemoryCache` abgelegt (Zeile 78); `GetToken` (Zeilen 87–90).
- `Rezepte.Web/appsettings.json` — `Jwt`-Sektion (Zeilen 9–14): `Key` ist leer; `Issuer`/`Audience`-Defaults; `LifetimeMinutes` (43200) ist konfiguriert und in `Docs/configuration.md` dokumentiert, wird aber im Code nicht gelesen (TokenService nutzt hart codierte 8 h) — Nebenbefund, siehe Offene Fragen.
- `Rezepte.Web/Controllers/SessionTokenController.cs`, `Rezepte.Web/Controllers/SessionController.cs`, `Rezepte.Web/Services/ApiAuthHandler.cs`, `Rezepte.Web/Services/CircuitAuthHandler.cs` — Aussteller- und Verwender-Seite des Tokens (kein Schlüsselzugriff, nur Kontext).
- `Rezepte.Web/Program.cs` — `AddRezepteServices` wird in Zeile 75 vor `app.Run()` aufgerufen; die Exception aus dem Provider bricht den Start ab.

### Tests (Lücke prüfen/schließen)

- `Rezepte.Tests/Security/JwtSigningKeyProviderTests.cs` — deckt Fail-fast außerhalb Development (`null`, `""`, `JWT_KEY`, `<32` Zeichen; Zeilen 18–31), ephemerale Dev-Schlüssel (Zeilen 36–47) und Issuer/Audience (Zeilen 52–69) ab.
- `Rezepte.Tests/Services/TokenServiceTests.cs` — `CreateToken_ShouldSignWithDerivedKeyOnly` (Zeilen 131–140) beweist, dass ein mit Schlüssel A signiertes Token unter Schlüssel B abgelehnt wird (`SecurityTokenException`); `StubJwtSigningKeyProvider` (Zeilen 142–149). Der Fall „alter Schlüssel nach Rotation" ist technisch dieselbe Prüfrichtung, aber nicht explizit als Rotationsszenario benannt/abgedeckt — Lücke zu Kriterium „falsche/alte Schlüssel" bewerten und ggf. mit einem dedizierten Rotationstest (Token unter altem Schlüssel gegen `TokenValidationParameters` mit neuem Schlüssel) schließen.
- `Rezepte.Tests/TestSupport/SqliteFileWebApplicationFactory.cs` (Zeile 38) und `Rezepte.Tests.Browser/Infrastructure/RezepteAppFixture.cs` (Zeile 229) — Test-Schlüssel per `UseSetting` bzw. `Jwt__Key`-Umgebungsvariable im Production-Kindprozess; belegen, dass Testinfrastruktur bereits ein explizites Secret setzt.

### Dokumentation (Hauptlücke)

- `Docs/install.md` — Schritt „5. JWT-Signierschlüssel erzeugen" (Zeilen 101–111) dokumentiert Erzeugung (`openssl rand -base64 48`), Mindestlänge und `Jwt__Key`-Einbindung in die systemd-Units (Zeilen 134, 224) inkl. Dateischutz (Zeilen 157–162, 238); Rotationsprozedur fehlt.
- `Docs/configuration.md` — `Jwt:Key`-Zeile (Zeile 10) dokumentiert Pflicht außerhalb Development, Mindestlänge und Dev-Zufallsschlüssel; `Jwt:Issuer`/`Audience`/`LifetimeMinutes` in Zeile 11.
- `Docs/deployment-guide.md` — generische Secret-Store-Optionen (Zeilen 9–14) und `EnvironmentFile`-Variante (Zeilen 50–55); kein JWT-spezifischer Rotationshinweis.
- `Docs/security.md` — Authentifizierungsabschnitt (Zeile 10) erwähnt JWT-Absicherung ohne Details zur Schlüsselverwaltung.
- Möglicher Zielort für die Rotationsdokumentation: Ergänzung in `Docs/install.md` (Betreiberkontext) plus Kurzverweis in `Docs/configuration.md`/`Docs/security.md`; Alternativ eigene `Docs/help/`-Seite — im Plan festzulegen.

## Implementierungsansatz

- **Verifikation zuerst:** Bestätigen, dass kein bekannter Fallback-Wert (insbesondere `dev-super-secret-key-change`) mehr in Code, Konfiguration, Build-/Release-Artefakten oder CI-Workflows existiert (Codesuche bereits negativ; Artefakt-/Pipeline-Prüfung im Plan ergänzen) und dass der Fail-fast-Pfad in Produktion tatsächlich den Start abbricht (Unit-Test vorhanden; ggf. Integrationsnachweis über den Production-Kindprozess der Browser-Fixture als Referenz).
- **Kein Umbau der Schlüsselauflösung:** `JwtSigningKeyProvider` bleibt die zentrale Komponente; nur falls die Verifikation Reste findet, werden diese entfernt.
- **Rotation als Betriebsdoku:** Rotationsprozedur dokumentieren — neuen Wert für `Jwt:Key`/`Jwt__Key` erzeugen (≥ 32 Zeichen), bereitstellen (systemd-Unit/`EnvironmentFile`/Secret-Store), Dienst neu starten; Wirkung: alle zuvor ausgestellten Tokens werden sofort ungültig (Single-`IssuerSigningKey`, kein Rollover), im `IMemoryCache` gehaltene Token-Kopien enden mit dem Prozess ohnehin; Nutzer/Circuits erhalten neue Tokens über den bestehenden `SessionTokenController`-Pfad.
- **Tests:** Bestehende Abdeckung bewerten und den „alten Schlüssel" explizit absichern, z. B. Test, der ein unter altem Secret erstelltes Token gegen `TokenValidationParameters` mit neuem Secret validiert und die Ablehnung erwartet (mechanisch wie `CreateToken_ShouldSignWithDerivedKeyOnly`, aber als Rotationsszenario benannt); Fail-fast-Fälle sind bereits abgedeckt und nur zu erhalten.
- **Abhängigkeiten:** Keine neuen Pakete, keine Änderung am Plugin-Vertrag; Dokumentation muss mit `Docs/install.md`, `Docs/configuration.md`, `Docs/security.md` konsistent bleiben.

## Konfiguration

Das Verhalten ist bereits konfigurierbar und bleibt auf Anwendungsebene konfiguriert: `Jwt:Key` (Pflicht in Produktion, ≥ 32 Zeichen, `JWT_KEY`-Platzhalter abgelehnt), `Jwt:Issuer`/`Jwt:Audience` (Defaults `rezepte`/`rezepte.api`). Bereitstellung des Secrets über ASP.NET-Core-Konfigurationsquellen — empfohlen Umgebungsvariable `Jwt__Key` oder `EnvironmentFile` der systemd-Unit; generische Secret-Store-Optionen sind in `Docs/deployment-guide.md` benannt. Keine zusätzlichen Konfigurationsschlüssel erforderlich; insbesondere ist keine Konfiguration einer Übergangs-/Grace-Period-Validierung vorgesehen (Scope-Ausschluss).

## Akzeptanzkriterien

1. Die Anwendung startet außerhalb der Entwicklungsumgebung nicht ohne explizit gesetztes, ausreichend starkes `Jwt:Key`-Secret (unverändertes Fail-fast-Verhalten von `JwtSigningKeyProvider`, durch Tests abgesichert).
2. Es existiert kein bekannter Fallback-Schlüssel für produktive Tokens — weder im Code noch in ausgelieferten Artefakten; insbesondere ist `dev-super-secret-key-change` vollständig entfernt und `JWT_KEY` wird als Platzhalter abgelehnt.
3. Secret-Quelle und Rotationsprozedur (Erzeugung, Bereitstellung, Neustart, sofortige Invalidierung alter Tokens ohne Übergangsphase) sind in der Projektdokumentation beschrieben.
4. Token-Tests decken falsche und alte (rotierte) Schlüssel ab: Validierung eines unter fremdem bzw. vorherigem Schlüssel signierten Tokens schlägt fehl.

## Explizite Nicht-Ziele

- Keine Einführung von Schlüsselverwaltung, Key-Vault-Anbindung oder automatischer Rotation in der Anwendung.
- Keine Dual-Key-/Rollover-Validierungsphase für Alt-Tokens.
- Keine Änderung von Signaturalgorithmus (`HmacSha256`), Schlüsselableitung (`SHA256`) oder Token-Lebensdauer.
- Keine Änderung an der Cookie-Authentifizierung oder an nicht-JWT-geschützten Endpunkten.

## Offene Fragen

1. **„Alte Schlüssel" im Test:** Reicht die bestehende Ablehnungsprüfung (`CreateToken_ShouldSignWithDerivedKeyOnly`) als Nachweis, oder ist ein explizit als Rotationsszenario benannter Test gefordert (Token unter altem Schlüssel → Validierung mit neuem Schlüssel schlägt fehl)? Empfehlung: dedizierten Rotationstest ergänzen, damit das Kriterium unmissverständlich erfüllt ist.
2. **Artefakt-Prüfung:** Soll neben der Codesuche ein konkreter Prüfschritt für ausgelieferte Artefakte (Publish-Ordner, Release-Pakete, CI-Workflow-Definitionen) Teil der Umsetzung sein? Annahme: ja, als dokumentierter Verifikationsschritt ohne Werkzeugumbau.
3. **`Jwt:LifetimeMinutes`-Inkonsistenz:** Der konfigurierte Wert (43200) wird nicht gelesen; `TokenService` nutzt hart codierte 8 h. Klären, ob die Verdrahtung in dieser Aufgabe berichtigt werden soll oder als separater Folgebefund dokumentiert wird — die Anforderung verlangt das nicht.
4. **Zielort der Rotationsdoku:** Ergänzung in `Docs/install.md` (mit Verweisen aus `Docs/configuration.md`/`Docs/security.md`) gegenüber eigener `Docs/help/`-Seite — im Umsetzungsplan entscheiden.
