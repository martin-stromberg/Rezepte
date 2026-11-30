# Umsetzungsplan: Security F-01 — JWT-Secret und Fallback absichern (Issue #57)

## Übersicht

Das JWT-Signierschlüssel-Handling ist produktiv bereits gehärtet (`JwtSigningKeyProvider` mit Fail-fast, kein bekannter Fallback-Wert mehr im Repository). Diese Aufgabe vervollständigt die verbleibenden Lücken: eine dokumentierte Rotationsprozedur in der Betreiberdokumentation sowie ein explizit benannter Rotationstest. Ergänzend wird die Fallback-Freiheit in ausgelieferten Artefakten einmalig verifiziert und durch einen kleinen Hygiene-Test an der ausgelieferten `appsettings.json` dauerhaft abgesichert. Es sind **keine Produktivcode-Änderungen** geplant — nur Dokumentation und Tests.

## Scope-Klärung

Verbindliche fachliche Abgrenzung vor der Umsetzung — übernommen aus dem Abschnitt `Fachlicher Scope` der `requirement.md`:

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Das JWT-Signierschlüssel-Material von `Rezepte.Web` über seinen Lebenszyklus: Bereitstellung über Konfiguration (`Jwt:Key`), Verwendung bei Token-Erstellung (`TokenService`) und Token-Validierung (`AddJwtBearer`/`TokenValidationParameters`) sowie betriebliche Rotation durch den Administrator. |
| Auslösende Ereignisse | Anwendungsstart (Service-Registrierung `AddRezepteServices` in `Program.cs` Zeile 75: Fail-fast-Prüfung); Token-Ausstellung über `ITokenService.CreateToken` via `SessionTokenController` (`GET /api/session/token`) und `SessionController` (Login); Token-Validierung eingehender `Bearer`-Aufrufe an JWT-geschützten Controllern; Betriebshandlung: Administrator setzt/rotiert `Jwt:Key` bzw. `Jwt__Key` und startet neu. |
| Erwartete Wirkung | Produktivstart schlägt ohne konfiguriertes, ausreichend starkes Secret mit `InvalidOperationException` fehl; kein bekannter, im Code oder in Artefakten hinterlegter Schlüssel kann produktive Tokens signieren/validieren; die Dokumentation beschreibt Secret-Quelle und Rotationsprozedur inkl. sofortiger Invalidierung alter Tokens; Tests weisen die Ablehnung von Tokens unter falschem oder früherem (rotiertem) Schlüssel nach. |
| Umgang mit fehlenden Objekten | `Jwt:Key` fehlt/ungültig in Production: **verwerfen** — Startabbruch, kein Ersatzschlüssel (bestehendes Verhalten, beizubehalten). `Jwt:Key` fehlt in Development: **erzeugen** — ephemeraler Zufallsschlüssel pro Prozess (bestehendes Verhalten, kein bekannter Wert, daher kein Fallback im Sinne des Befundes). Rotierte Schlüssel: **verwerfen** — der alte Wert wird durch Austausch der Konfiguration und Neustart unwirksam; Single-Key-Validierung ohne Übergangsphase. |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Keine Schlüsselverwaltungs-UI und kein Admin-Feature zum Erzeugen/Rotieren des Secrets | Rotation bleibt eine dokumentierte Betriebshandlung über Konfiguration und Neustart | bestätigt (Issue-Vorgabe/Nicht-Ziel, 2026-11-30) |
| 2 | Keine Übergangsvalidierung mit altem und neuem Schlüssel (`IssuerSigningKeyResolver`/Key-Rollover-Phase) | Rotation invalidiert bestehende Tokens sofort; die Dokumentation benennt diese Wirkung | bestätigt (Issue-Vorgabe/Nicht-Ziel, 2026-11-30) |
| 3 | Keine Änderung des Schlüsselableitungs- und Signaturverfahrens (`SHA256`-Hash des Secrets, `HmacSha256`), keine Umstellung auf asymmetrische Schlüssel | Bestehendes Verfahren erfüllt die Anforderung | bestätigt (Issue-Vorgabe/Nicht-Ziel, 2026-11-30) |
| 4 | Keine Änderung am Cookie-Authentifizierungspfad der Weboberfläche | Nicht Gegenstand des Befundes | bestätigt (Issue-Vorgabe/Nicht-Ziel, 2026-11-30) |
| 5 | Keine Neuimplementierung des Fail-fast-Mechanismus | `JwtSigningKeyProvider` ist bereits eingeführt (Commit `8fd24c8`); die Aufgabe verifiziert und vervollständigt | bestätigt (Issue-Vorgabe/Nicht-Ziel, 2026-11-30) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Zielort der Rotationsdokumentation | Neuer Abschnitt „JWT-Signierschlüssel rotieren" in `Docs/install.md` (nach dem Abschnitt „Update und Backup", im betrieblichen Lebenszyklus-Kontext), ergänzt um Kurzverweise aus `Docs/configuration.md` (Zeile `Jwt:Key`) und `Docs/security.md` (JWT-Punkt) | `Docs/install.md` ist der Ort, an dem Betreiber das Secret erzeugen und einbinden (Schritt 5); eine eigene `Docs/help/`-Seite würde app-interne Feature-Doku mit Betreiber-Betriebshandlungen vermischen und einen zusätzlichen Index-Eintrag erfordern. |
| Nachweis „alter Schlüssel" (Akzeptanzkriterium 4) | Dedizierter, als Rotationsszenario benannter Test in `TokenServiceTests` (Token unter altem Secret → Validierung mit `TokenValidationParameters` des neuen Secrets → `SecurityTokenException`), zusätzlich zum bestehenden `CreateToken_ShouldSignWithDerivedKeyOnly` | Die bestehende Prüfung deckt „falscher Schlüssel" mechanisch ab, benennt das Rotationsszenario aber nicht; ein explizit benannter Test erfüllt das Kriterium unmissverständlich. |
| Artefakt-Verifikation (Akzeptanzkriterium 2) | Einmaliger dokumentierter Verifikationsschritt während der Umsetzung (frisches `dotnet publish`, Suche nach `dev-super-secret-key-change` und jedem verwendbaren `Jwt:Key`-Wert im Publish-Output) **plus** dauerhafter Hygiene-Test auf die eingecheckte `Rezepte.Web/appsettings.json` (`Jwt:Key` leer oder `PlaceholderKey`, kein bekannter Fallback-String) | Release-Zips werden in `release.yml` aus den Quellen gebaut — die eingecheckte `appsettings.json` ist das einzige shipping-nahe Konfigurationsartefakt; der Test verankert die Prüfung dauerhaft in CI statt nur einmalig. |

## Programmabläufe

### Anwendungsstart mit Secret-Prüfung (Bestand — verifizieren, nicht ändern)

1. `Program.cs` Zeile 75 ruft `builder.Services.AddRezepteServices(builder.Configuration, builder.Environment)` vor `builder.Build()` und `app.Run()` auf.
2. `ServiceCollectionExtensions.AddRezepteServices` konstruiert `JwtSigningKeyProvider` (Zeile 70).
3. `JwtSigningKeyProvider` liest `Jwt:Key` (Zeile 51): `IsUsableSecret` lehnt `null`/leer/Whitespace, `PlaceholderKey` (`"JWT_KEY"`, OrdinalIgnoreCase) und Werte `< MinimumKeyLength` (32) ab.
4. Ungültiges Secret + `!IsDevelopment()` → `InvalidOperationException` (Zeilen 54–58), Startabbruch. Ungültiges Secret + Development → ephemeraler 32-Byte-Schlüssel via `RandomNumberGenerator` (Zeile 60).
5. Gültiges Secret → `Key = SHA256.HashData(UTF8(secret))` (Zeile 63); `Issuer`/`Audience` mit Defaults `rezepte`/`rezepte.api`.

Beteiligte Klassen/Komponenten: `JwtSigningKeyProvider`, `ServiceCollectionExtensions`, `Program`

### Token-Ausstellung (Bestand — verifizieren, nicht ändern)

1. `SessionController.Login` bzw. `SessionTokenController.GetToken` rufen `ITokenService.CreateToken` auf; `CircuitAuthHandler` erzeugt Tokens für Blazor-Circuits.
2. `TokenService.CreateToken` signiert ausschließlich mit `SymmetricSecurityKey(_signingKeyProvider.Key)` und `HmacSha256` (Zeile 59), Lebensdauer hart codiert 8 h (Zeile 74), Ablage pro Benutzer im `IMemoryCache` unter `token:{userId}` (Zeile 78).

Beteiligte Klassen/Komponenten: `TokenService`, `IJwtSigningKeyProvider`, `SessionController`, `SessionTokenController`, `CircuitAuthHandler`, `ApiAuthHandler`

### Token-Validierung eingehender API-Aufrufe (Bestand — verifizieren, nicht ändern)

1. `AddJwtBearer` konfiguriert `TokenValidationParameters` mit `ValidateIssuer`/`ValidateAudience`/`ValidateIssuerSigningKey = true` und genau einem `IssuerSigningKey = new SymmetricSecurityKey(provider.Key)` (Zeilen 129–140).
2. Single-Key-Validierung ohne `IssuerSigningKeyResolver` und ohne Dual-Key-Phase — ein Token, das nicht unter dem aktuell konfigurierten Schlüssel signiert wurde, wird abgelehnt (401).

Beteiligte Klassen/Komponenten: `ServiceCollectionExtensions`, `JwtSigningKeyProvider`, JWT-geschützte Controller

### Betriebshandlung: Schlüsselrotation (neu — zu dokumentieren)

1. Administrator erzeugt ein neues Secret (`openssl rand -base64 48`; ≥ 32 Zeichen).
2. Der Wert wird in der systemd-Unit (`Environment=Jwt__Key=…`) bzw. im referenzierten `EnvironmentFile` oder dem verwendeten Secret Store ersetzt.
3. Bei Änderung der Unit-Datei `sudo systemctl daemon-reload`, dann `sudo systemctl restart rezepte.service`.
4. Wirkung (zu dokumentieren): Alle zuvor ausgestellten JWTs werden sofort ungültig — die Validierung kennt nur den aktuellen `IssuerSigningKey`; es gibt keine Übergangsphase. Im `IMemoryCache` gehaltene Token-Kopien enden mit dem Prozessneustart ohnehin. Browser-Clients und Circuits beziehen neue Tokens über den bestehenden `GET /api/session/token`- bzw. `CircuitAuthHandler`-Pfad; parallel laufende API-Aufrufe mit Alt-Token schlagen mit 401 fehl.
5. Hinweis auf die generischen Secret-Store-Optionen in `Docs/deployment-guide.md` und den Dateischutz der Unit-Datei (`chmod 640`, `root:rezepte`).

Beteiligte Dokumente: `Docs/install.md` (neuer Abschnitt), `Docs/configuration.md`, `Docs/security.md` (Verweise)

## Neue Klassen

| Klasse | Typ | Zweck |
|--------|-----|-------|
| `JwtSecretHygieneTests` | Testklasse (`Rezepte.Tests/Security/`) | Prüft die eingecheckte `Rezepte.Web/appsettings.json`: `Jwt:Key` ist leer oder der `JwtSigningKeyProvider.PlaceholderKey`, und der frühere Fallback-Wert `dev-super-secret-key-change` kommt nicht vor — dauerhafter Artefakt-Nachweis für Akzeptanzkriterium 2. |

## Änderungen an bestehenden Klassen

Keine Änderungen an Produktivcode. Testseitig wird `Rezepte.Tests/Services/TokenServiceTests.cs` um eine Testmethode erweitert (siehe Abschnitt „Tests") — Signaturen und Verhalten der bestehenden Hilfsmethoden (`CreateSut`, `ReadValidatedToken`, `StubJwtSigningKeyProvider`) bleiben unverändert.

## Datenbankmigrationen

Keine.

## Validierungsregeln

Keine — die Gültigkeitsregeln des Secrets (`Jwt:Key` Pflicht außerhalb Development, Mindestlänge 32, Platzhalter-Ablehnung) sind im `JwtSigningKeyProvider` bereits implementiert und bleiben unverändert.

## Konfigurationsänderungen

Keine — keine neuen oder geänderten Konfigurationsschlüssel; insbesondere keine Übergangs-/Grace-Period-Validierungsoption (Scope-Ausschluss 2).

## Seiteneffekte und Risiken

- **`DeploymentDocumentationTests`:** Der Test `InstallDocumentation_ShouldDescribeRuntimeRequirementsAndCorrectEntrypoint` (`Rezepte.Tests/Deployment/DeploymentDocumentationTests.cs` Zeilen 20–35) prüft Pflichtinhalte von `Docs/install.md` (Contain-/NotContain-Assertions auf bestehende Strings). Die geplante Ergänzung um einen neuen Abschnitt ändert keine der geprüften Inhalte — kein Testbruch zu erwarten; nach der Doku-Änderung ist der Testlauf dennoch zu verifizieren.
- **Test-Secrets im Repository:** Bekannte, nicht-produktive Testwerte (`integration-test-signing-key-0123456789`, `browser-test-signing-key-0123456789`, `screenshots-signing-key-0123456789`, `unit-test-signing-secret-0123456789` u. a.) bleiben bestehen — sie sind bewusste Testinfrastruktur, kein produktiver Fallback, und dürfen im Verifikationsschritt nicht als Befund gewertet werden.
- **Nebenbefund `Jwt:LifetimeMinutes`:** Konfiguriert (43200) und dokumentiert, aber im Code ungelesen (`TokenService` Zeile 74 nutzt hart codierte 8 h). Bleibt in dieser Aufgabe unverändert — siehe „Offene Punkte".
- **Doku-Konsistenz:** Die Rotationsdoku muss mit `Docs/install.md` Schritt 5 (Erzeugung, Mindestlänge, `EnvironmentFile`), `Docs/configuration.md` (Pflichtregeln) und `Docs/deployment-guide.md` (Secret-Store-Optionen) widerspruchsfrei bleiben.

## Umsetzungsreihenfolge

1. **Fallback- und Artefakt-Verifikation**
   - Voraussetzungen: Keine.
   - Beschreibung: Repository-weite Suche nach `dev-super-secret-key-change` über Produktivcode, Konfiguration, Skripte, `.github/workflows`, `.github/actions` und `site/` — erwartete Treffer nur in den Feature-Dokumenten dieser Aufgabe (Codesuche wurde in der Bestandsaufnahme bereits negativ durchgeführt, wird zur Absicherung wiederholt). Anschließend frisches `dotnet publish Rezepte.Web -c Release` erzeugen und den Publish-Output nach `dev-super-secret-key-change` durchsuchen sowie prüfen, dass die mitgelieferte `appsettings.json` `"Key": ""` enthält. Ergebnis wird als Nachweis dokumentiert (Commit-/Testergebnis-Protokoll). Funde würden entfernt — kein Fund wird erwartet.

2. **Rotationsdokumentation in `Docs/install.md` ergänzen**
   - Voraussetzungen: Keine.
   - Beschreibung: Neuen Abschnitt „JWT-Signierschlüssel rotieren" nach dem Abschnitt „Update und Backup" einfügen. Inhalt gemäß Programmablauf „Betriebshandlung: Schlüsselrotation": Erzeugung (`openssl rand -base64 48`, ≥ 32 Zeichen), Austausch in `Environment=Jwt__Key=`/`EnvironmentFile=`/Secret Store, `daemon-reload` + `systemctl restart`, Wirkung (sofortige Invalidierung aller Alt-Tokens, keine Übergangsphase, Neubezug über `GET /api/session/token`), Anlass (regelmäßig/bei Kompromittierungsverdacht), Verweis auf `Docs/deployment-guide.md`.

3. **Kurzverweise in `Docs/configuration.md` und `Docs/security.md` ergänzen**
   - Voraussetzungen: Schritt 2 (Zielanker existiert).
   - Beschreibung: `Docs/configuration.md` Zeile `Jwt:Key` um einen Satz zur Rotation inkl. Link auf den neuen `install.md`-Abschnitt erweitern (Wirkung: sofortige Invalidierung alter Tokens). `Docs/security.md` JWT-Punkt um einen knappen Satz zur Schlüsselverwaltung über Konfiguration mit Verweis auf die Rotationsdoku ergänzen.

4. **Rotationstest in `TokenServiceTests` ergänzen**
   - Voraussetzungen: Bestehende Hilfen `CreateSut`, `ReadValidatedToken`, `StubJwtSigningKeyProvider` in `Rezepte.Tests/Services/TokenServiceTests.cs` — vorhanden.
   - Beschreibung: Neue Testmethode `CreateToken_TokenSignedWithRotatedOutKey_ShouldBeRejected`: Token wird unter dem alten Secret (`ConfiguredKey`) erzeugt und anschließend gegen `TokenValidationParameters` mit einem neuen Secret validiert; erwartet wird `SecurityTokenException`. Spiegelt das dokumentierte Rotationsverhalten (Single-Key, kein Rollover) explizit als benanntes Szenario.

5. **Hygiene-Test `JwtSecretHygieneTests` anlegen**
   - Voraussetzungen: `Rezepte.Tests/TestHelpers/RepositoryPaths.cs` (`ReadRepositoryFile`) — vorhanden; `JwtSigningKeyProvider.PlaceholderKey`/`MinimumKeyLength` sind `public const` — vorhanden.
   - Beschreibung: Neue Testklasse `Rezepte.Tests/Security/JwtSecretHygieneTests.cs`. Test liest `Rezepte.Web/appsettings.json` über `RepositoryPaths.ReadRepositoryFile`, parst die `Jwt`-Sektion und prüft: `Jwt:Key` ist nicht gesetzt/leer oder gleich `JwtSigningKeyProvider.PlaceholderKey`; zusätzlich enthält die Datei den String `dev-super-secret-key-change` nicht.

6. **Testlauf und Verifikation**
   - Voraussetzungen: Schritte 1–5; Build-Reihenfolge beachten (`Rezepte.Web` vor `Rezepte.Tests` bauen — bekannte Build-Order-Falle der AI-Plugin-`HintPath`-Referenz, dokumentiert in `inventory/tests.md`).
   - Beschreibung: Deterministische Lane `dotnet test Rezepte.Tests --filter "Category!=OsInterface"` ausführen; die neuen Tests sowie `JwtSigningKeyProviderTests`, `TokenServiceTests` und `DeploymentDocumentationTests` müssen grün bleiben. Die Browser-Suite ist nicht betroffen (keine UI-/Laufzeitänderung), ihr Production-Kindprozess mit gesetztem `Jwt__Key` (`RezepteAppFixture` Zeile 229) dient weiterhin als integrativer Beleg des Fail-fast-Pfads.

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `CreateToken_TokenSignedWithRotatedOutKey_ShouldBeRejected` | `TokenServiceTests` (`Rezepte.Tests/Services/TokenServiceTests.cs`) | Ein unter dem bisherigen Secret ausgestelltes Token wird bei Validierung mit dem neuen (rotierten) Secret abgelehnt (`SecurityTokenException`) — expliziter Nachweis des Rotationsszenarios für Akzeptanzkriterium 4. |
| `ShippedAppSettings_ShouldNotContainAUsableJwtKey` | `JwtSecretHygieneTests` (`Rezepte.Tests/Security/JwtSecretHygieneTests.cs`, neu) | Die ausgelieferte `Rezepte.Web/appsettings.json` enthält kein verwendbares Secret: `Jwt:Key` ist leer oder der `PlaceholderKey`; der frühere Fallback `dev-super-secret-key-change` kommt nicht vor — dauerhafter Nachweis für Akzeptanzkriterium 2. |

### Betroffene bestehende Tests

Keine — keine Signatur- oder Verhaltensänderungen an Produktivcode; `DeploymentDocumentationTests` prüft nur unveränderte Pflichtinhalte von `Docs/install.md` (Verifikation im Testlauf, keine Anpassung).

### E2E-Tests (primärer Funktionsnachweis)

Keine E2E-Tests erforderlich. Begründung: Die Aufgabe berührt keinen über die UI oder eine Nutzeraktion erreichbaren Ablauf — sie besteht aus Betreiberdokumentation und einem Unit-Test. Die einzig „sichtbare" Wirkung (401 für Alt-Tokens nach Rotation) ist ein Betriebsszenario ohne UI-Interaktion und wird durch den benannten Unit-Test sowie die bereits bestehende integrative Bearer-Abdeckung (`SettingsControllerShareLinkValidityTests`, `SqliteFileWebApplicationFactory` in Production-Umgebung) nachgewiesen. Ein E2E-Rotationsszenario per Kindprozess-Neustart mit anderem `Jwt__Key` wäre über `ConfiguredRezepteAppFixture` technisch möglich, verhältnismäßig aber übergroß: Die Browser-Fixture startet den Produktivpfad bereits mit gesetztem Secret und belegt so den realen Start inkl. Fail-fast-Prüfung.

Bestehende E2E-Tests betroffen: Keine.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Produktivstart mit gültigem Secret (Happy Path) | Administrator startet `rezepte.service` | `Jwt__Key` ist in der systemd-Unit/`EnvironmentFile` mit einem Wert ≥ 32 Zeichen gesetzt; `ASPNETCORE_ENVIRONMENT=Production` | Dienststart → `AddRezepteServices` konstruiert `JwtSigningKeyProvider` → Secret gültig → JWT-Validierung wird mit abgeleitetem Schlüssel eingerichtet → App läuft | `active (running)`; Token-Ausstellung über `GET /api/session/token` funktioniert; API-Aufrufe mit Bearer-Token werden validiert | Browser-Suite (`RezepteAppFixture` startet den Production-Kindprozess mit `Jwt__Key`); Integrations-Tests via `SqliteFileWebApplicationFactory` |
| 2 | Produktivstart ohne/ungültigem Secret | Dienststart ohne konfiguriertes `Jwt:Key` (oder mit `JWT_KEY`/kurzem Wert) | Kein oder ungültiges Secret konfiguriert; Production-Umgebung | Dienststart → `IsUsableSecret` lehnt ab → `InvalidOperationException` in `AddRezepteServices` | Prozess bricht beim Start ab; Fehlermeldung nennt `Jwt:Key`/`Jwt__Key`; kein Ersatzschlüssel | `JwtSigningKeyProviderTests.Constructor_ThrowsOutsideDevelopment_WhenSecretIsMissingOrWeak` (Bestand) |
| 3 | Schlüsselrotation durch den Betreiber | Administrator rotiert `Jwt__Key` und startet neu | Laufende Produktivinstanz hat Tokens unter altem Secret ausgestellt | Neues Secret erzeugen → Unit/`EnvironmentFile` austauschen → `daemon-reload` + Restart → neuer `IssuerSigningKey` aktiv | Alle Alt-Tokens werden mit 401 abgelehnt (keine Übergangsphase); Clients beziehen neue Tokens über `GET /api/session/token` | Neuer Test `CreateToken_TokenSignedWithRotatedOutKey_ShouldBeRejected`; dokumentierte Prozedur in `Docs/install.md` (reale Abnahme der Doku) |
| 4 | Angriff mit bekanntem/früherem Schlüssel | API-Aufruf mit `Bearer`-Token, signiert unter altem oder fremdem Secret | Produktivinstanz mit konfiguriertem `Jwt:Key`; es existiert kein im Code/Artefakt hinterlegter Schlüssel | Aufruf erreicht `AddJwtBearer`-Validierung → Signaturprüfung gegen den einzelnen `IssuerSigningKey` schlägt fehl | HTTP 401; das Token wird nicht akzeptiert | Bestand `CreateToken_ShouldSignWithDerivedKeyOnly` + neuer Rotationstest; neuer `JwtSecretHygieneTests`-Test (kein Fallback im Artefakt) |

## Offene Punkte

| # | Offener Punkt | Empfohlener Vorschlag | Entscheidung |
|---|---------------|----------------------|--------------|
| 1 | **`Jwt:LifetimeMinutes`-Inkonsistenz:** Der in `appsettings.json` konfigurierte Wert (43200) wird im Code nicht gelesen; `TokenService` Zeile 74 nutzt hart codierte 8 h. Soll die Verdrahtung in dieser Aufgabe berichtigt werden? | Nicht in dieser Aufgabe beheben — die Anforderung verlangt es nicht und die expliziten Nicht-Ziele schließen eine Änderung der Token-Lebensdauer aus. Als Folgebefund dokumentieren (separates Issue), damit entweder der konfigurierte Wert gelesen oder die Konfiguration/Doku bereinigt wird. | entschieden (Issue-Nicht-Ziel „Keine Änderung von … Token-Lebensdauer", 2026-11-30): bleibt unverändert; Folgebefund wird als separates Issue gemeldet. |
