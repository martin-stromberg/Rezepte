# Umsetzungsplan: `Jwt:LifetimeMinutes` wird konfiguriert, aber im Code nicht gelesen

Issue: martin-stromberg/Rezepte#249 — Nebenbefund aus #57 (Security F-01).

## Übersicht

Der konfigurierte, aber wirkungslose Schlüssel `Jwt:LifetimeMinutes` wird im Code verdrahtet (Option C): `IJwtSigningKeyProvider` erhält eine `TokenLifetime`-Eigenschaft, `JwtSigningKeyProvider` löst den Wert einmalig beim Start auf, und `TokenService.CreateToken` nutzt ihn für den JWT-`exp`-Claim und die `IMemoryCache`-TTL. Der mitgelieferte Wert in `appsettings.json` wird von `43200` auf `480` (8 Stunden) korrigiert, sodass sich das bisherige effektive Verhalten nicht ändert. Dokumentation und ein Kommentar in `SessionTokenController` werden präzisiert.

## Scope-Klärung

| Feld | Festlegung |
|------|------------|
| Verarbeitungseinheit | Ein ausgestelltes API-Zugangstoken (JWT) inklusive seines `IMemoryCache`-Eintrags — erzeugt in `TokenService.CreateToken`, abrufbar u. a. über `SessionTokenController.GetToken` (`GET /api/session/token`), validiert durch die JWT-Bearer-Authentifizierung in `ServiceCollectionExtensions` (`ValidateLifetime` per Default aktiv). |
| Auslösende Ereignisse | Authentifizierter Aufruf von `SessionTokenController.GetToken` (Cookie-Auth), `SessionController.Login`, Cache-Miss in `CircuitAuthHandler.SendAsync`, `ImageCropper.razor` — sowie die Auflösung von `Jwt:LifetimeMinutes` einmalig beim Anwendungsstart in `AddRezepteServices`. |
| Erwartete Wirkung | Der in `Jwt:LifetimeMinutes` konfigurierte Wert bestimmt die Gültigkeitsdauer neu ausgestellter Tokens — sichtbar als `exp`-Claim des JWT und als Lebensdauer des gecachten Tokens (`exp` und Cache-TTL identisch). Bereits ausgestellte Tokens behalten ihre ursprüngliche Gültigkeit. Konfiguration, Dokumentation und Verhalten stimmen überein. |
| Umgang mit fehlenden Objekten | `Jwt:LifetimeMinutes` fehlt oder ist leer/Whitespace → Default 480 Minuten (verhaltenserhaltend, Installation ohne den Schlüssel läuft weiter). Schlüssel vorhanden, aber ungültig (nicht ganzzahlig oder ≤ 0) → `InvalidOperationException` beim Start (Fail-fast, siehe Designentscheidungen). |

### Scope-Ausschlüsse

| # | Einschränkung / Ausschluss | Begründung | Status |
|---|----------------------------|------------|--------|
| 1 | Cookie-`ExpireTimeSpan` (8 h) und `SlidingExpiration` in `ServiceCollectionExtensions` (Zeile 105) bleiben unverändert; ebenso `ExpiresUtc = UtcNow.AddDays(8)` für persistente Cookies in `SessionController.Login` (Zeile 53). | Anderer Mechanismus: betrifft die Weboberflächen-Session, nicht das API-JWT. | bestätigt (verbindliche Vorgabe) |
| 2 | Keine Änderung an `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` (Signaturmaterial, Aussteller, Zielgruppe). | In #57 behandelt. | bestätigt (verbindliche Vorgabe) |
| 3 | Kein Token-Refresh-, Revocation- oder mehrstufiges Lifetime-Konzept — `exp`-Claim und Cache-TTL nutzen denselben Wert. | Nicht Teil des Issues; verhindert Inkonsistenz zwischen JWT-Gültigkeit und Cache-Eintrag. | bestätigt (verbindliche Vorgabe) |
| 4 | Die effektive Ziel-Lebensdauer bleibt 8 Stunden (480 Minuten); der in `appsettings.json` mitgelieferte Wert wird entsprechend von `43200` auf `480` gesetzt. | Verdrahten auf 43200 Minuten wäre eine sicherheitsrelevante Verhaltensänderung (8 h → 30 Tage), kein Bugfix. | bestätigt (verbindliche Vorgabe, Option C) |

## Designentscheidungen

| Komponente / Bereich | Gewählter Ansatz | Begründung |
|----------------------|-----------------|------------|
| Bereitstellung der Token-Lebensdauer | Erweiterung von `IJwtSigningKeyProvider` um `TimeSpan TokenLifetime`, implementiert in `JwtSigningKeyProvider`; keine neue `JwtOptions`-Klasse. | Der Provider aggregiert bereits alle `Jwt:*`-Werte (Key/Issuer/Audience), wird einmalig beim Start instanziiert und als Singleton registriert; `TokenService` erhält ihn bereits per DI. Eine `JwtOptions`-Bindung wäre ein zweiter, paralleler Auflösungsweg für dieselbe Konfigurationssektion. (Verbindliche Vorgabe.) |
| Fehlverhalten bei fehlendem Wert | Default 480 Minuten (8 h). | Verhaltenserhaltend; Installationen ohne den Schlüssel brechen nicht. (Verbindliche Vorgabe.) |
| Fehlverhalten bei ungültigem Wert | `InvalidOperationException` beim Start (Fail-fast), Exception-Typ und Message-Stil konsistent zur bestehenden `Jwt:Key`-Validierung; die Prüfung gilt in allen Umgebungen (inkl. Development). | Ein explizit gesetzter, ungültiger Wert ist ein Konfigurationsfehler (Tippfehler) und darf nicht still auf den Default zurückfallen — anders als beim fehlenden `Jwt:Key`, für das es einen dokumentierten Development-Fallback gibt. (Verbindliche Vorgabe; Umgebungsunabhängigkeit folgt daraus, dass kein sinnvoller Fallback für einen vorhandenen, aber fehlerhaften Wert existiert.) |
| Umsetzungsoption | Option C — Verdrahten mit verhaltenserhaltendem Wert 480. | Einzige Option ohne Sicherheitsregression (30-Tage-Tokens wären eine ungeprüfte Verlängerung) und ohne Verlust der offensichtlich intendierten Konfigurierbarkeit. (Verbindliche Vorgabe.) |

## Programmabläufe

### Token-Ausstellung mit konfigurierter Lebensdauer

1. Beim Anwendungsstart instanziiert `AddRezepteServices` den `JwtSigningKeyProvider` mit `IConfiguration` und `IHostEnvironment` (bestehende Stelle, `ServiceCollectionExtensions` Zeile 71).
2. Der Konstruktor von `JwtSigningKeyProvider` liest zusätzlich `Jwt:LifetimeMinutes`: fehlt der Wert oder ist leer/Whitespace, wird `TokenLifetime` auf `TimeSpan.FromMinutes(480)` gesetzt; ein gültiger positiver Ganzzahlwert wird in `TimeSpan.FromMinutes` überführt (Validierung siehe Ablauf „Startzeit-Validierung").
3. `AddRezepteServices` registriert den Provider als `IJwtSigningKeyProvider`-Singleton (unverändert); `TokenService` erhält ihn per Konstruktorinjektion (unverändert).
4. Ein Aufrufer (`SessionTokenController.GetToken`, `SessionController.Login`, `CircuitAuthHandler.SendAsync` bei Cache-Miss, `ImageCropper.razor`) ruft `ITokenService.CreateToken` auf.
5. `TokenService.CreateToken` ermittelt einmalig `var lifetime = _signingKeyProvider.TokenLifetime` und verwendet denselben Wert für `expires: DateTime.UtcNow.Add(lifetime)` (JWT-`exp`-Claim) und `_cache.Set(TokenKey(userId), jwt, lifetime)` (Cache-TTL).
6. `GetToken` liefert das gecachte JWT, bis die Cache-TTL abläuft; die JWT-Bearer-Validierung akzeptiert das Token bis zum `exp`-Zeitpunkt (`ValidateLifetime` per Default aktiv, kein `ClockSkew`).

Beteiligte Klassen/Komponenten: `ServiceCollectionExtensions`, `JwtSigningKeyProvider`, `IJwtSigningKeyProvider`, `TokenService`, `ITokenService`, `SessionTokenController`, `SessionController`, `CircuitAuthHandler`, `ImageCropper`.

### Startzeit-Validierung von `Jwt:LifetimeMinutes`

1. Der Konstruktor von `JwtSigningKeyProvider` liest `Jwt:LifetimeMinutes` als String.
2. Fehlt der Schlüssel oder ist der Wert leer/Whitespace: `TokenLifetime = TimeSpan.FromMinutes(DefaultTokenLifetimeMinutes)` — kein Fehler.
3. Der Schlüssel ist vorhanden: der Wert wird per `int.TryParse` (invariante Kultur) geparst. Schlägt das Parsen fehl oder ist der Wert ≤ 0, wirft der Konstruktor eine `InvalidOperationException`, die den Schlüsselnamen und die Umgebungsvariable `Jwt__LifetimeMinutes` nennt — der Host startet nicht (Fail-fast, da die Instanziierung in `AddRezepteServices` vor `builder.Build()` bzw. vor dem Start liegt).
4. Gültiger Wert > 0: `TokenLifetime = TimeSpan.FromMinutes(minutes)`.

Beteiligte Klassen/Komponenten: `JwtSigningKeyProvider`, `ServiceCollectionExtensions`, `Program`.

## Neue Klassen

Keine — insbesondere wird keine `JwtOptions`-Klasse angelegt (siehe Designentscheidungen).

## Änderungen an bestehenden Klassen

### `IJwtSigningKeyProvider` (Interface, `Rezepte.Web/Security/JwtSigningKeyProvider.cs`)

- **Neue Eigenschaften:** `TokenLifetime` (`TimeSpan`, get-only) — konfigurierte Lebensdauer ausgestellter API-Tokens; steuert sowohl den `exp`-Claim als auch die `IMemoryCache`-TTL.

### `JwtSigningKeyProvider` (sealed Klasse, `Rezepte.Web/Security/JwtSigningKeyProvider.cs`)

- **Neue Konstante:** `DefaultTokenLifetimeMinutes` (`public const int = 480`) — verhaltenserhaltender Default (8 Stunden, das bisherige hart kodierte Verhalten).
- **Neue Eigenschaften:** `TokenLifetime` (`TimeSpan`, get-only) — implementiert das Interface-Member.
- **Geänderte Methoden:** Konstruktor `JwtSigningKeyProvider(IConfiguration, IHostEnvironment)` — liest und validiert `Jwt:LifetimeMinutes` (fehlend → Default; vorhanden, aber nicht ganzzahlig oder ≤ 0 → `InvalidOperationException`; gültig → `TimeSpan.FromMinutes`). Die bestehende Auflösung von `Jwt:Key`/`Jwt:Issuer`/`Jwt:Audience` bleibt unverändert.

### `TokenService` (Klasse, `Rezepte.Web/Services/TokenService.cs`)

- **Geänderte Methoden:** `CreateToken` — die beiden hart kodierten 8-Stunden-Stellen werden durch `_signingKeyProvider.TokenLifetime` ersetzt: `expires: DateTime.UtcNow.AddHours(8)` (Zeile 74) und `_cache.Set(..., TimeSpan.FromHours(8))` (Zeile 78). Beide Stellen nutzen denselben Wert. Signatur und restliches Verhalten unverändert.

### `SessionTokenController` (Klasse, `Rezepte.Web/Controllers/SessionTokenController.cs`)

- **Kommentar-Korrektur:** Der Inline-Kommentar in Zeile 26 („Liefert ein kurzlebiges JWT für clientseitige Uploads; geschützt über Cookie-Auth") wird neutral formuliert — die Lebensdauer ist konfigurierbar, „kurzlebig" ist nicht mehr zutreffend (z. B. „Liefert ein JWT für clientseitige Uploads; Lebensdauer über `Jwt:LifetimeMinutes` konfigurierbar; geschützt über Cookie-Auth"). Kein Code-Eingriff.

### `StubJwtSigningKeyProvider` (private Testklasse, `Rezepte.Tests/Services/TokenServiceTests.cs`)

- **Neue Eigenschaften:** `TokenLifetime` (`TimeSpan`) — implementiert das erweiterte Interface; wird über den Primärkonstruktor bzw. eine zusätzliche Überladung setzbar (Default: `TimeSpan.FromMinutes(480)`), damit Tests die konfigurierte Lebensdauer variieren können.

## Datenbankmigrationen

Keine.

## Validierungsregeln

| Feld / Objekt | Regel | Fehlerfall |
|---------------|-------|------------|
| `Jwt:LifetimeMinutes` | Fehlend, leer oder Whitespace → Default `TimeSpan.FromMinutes(480)`. | — |
| `Jwt:LifetimeMinutes` | Vorhandener Wert muss eine positive ganze Zahl (Minuten, > 0, invariante Kultur) sein. | Nicht ganzzahlig oder ≤ 0 → `InvalidOperationException` beim Anwendungsstart mit Hinweis auf Schlüssel und Umgebungsvariable `Jwt__LifetimeMinutes` (in allen Umgebungen). |

## Konfigurationsänderungen

| Eintrag | Typ | Standardwert | Zweck |
|---------|-----|--------------|-------|
| `Jwt:LifetimeMinutes` (`Rezepte.Web/appsettings.json` Zeile 13) | Ganzzahl (Minuten) | `480` — bisher `43200` (30 Tage), wird auf das effektive bisherige Verhalten korrigiert | Gültigkeitsdauer neu ausgestellter API-Tokens; steuert `exp`-Claim und `IMemoryCache`-TTL. Überschreibbar per Umgebungsvariable `Jwt__LifetimeMinutes`. Wirkt nur auf neu ausgestellte Tokens. |

## Seiteneffekte und Risiken

- **Effektives Verhalten:** Bleibt bei 8 Stunden unverändert — der bisher hardcodierte Wert und der neue mitgelieferte Konfigurationswert (480) sind identisch. Keine Verhaltensänderung für Bestandsinstallationen ohne eigenen `Jwt:LifetimeMinutes`-Wert.
- **Installationen mit eigenem `Jwt:LifetimeMinutes`-Wert:** Werden ab dem Update wirksam — das ist die intendierte Änderung des Issues. Ein dort ungültig konfigurierter Wert verhindert künftig den Start (Fail-fast) — gewollt, aber beim Release zu erwähnen.
- **`IJwtSigningKeyProvider`-Implementierungen:** Neben `JwtSigningKeyProvider` existiert nur `StubJwtSigningKeyProvider` in `TokenServiceTests` — beide werden angepasst. `ServiceCollectionExtensions` liest `Key`/`Issuer`/`Audience` direkt aus der Provider-Instanz und ist unverändert lauffähig.
- **Integrationstests über `SqliteFileWebApplicationFactory`:** setzen `Jwt:LifetimeMinutes` nicht → Default 480 greift → identisch zum bisherigen 8-h-Verhalten; `SettingsControllerShareLinkValidityTests` u. a. bleiben unverändert lauffähig.
- **`JwtSecretHygieneTests`:** parst die eingecheckte `appsettings.json`, prüft aber nur `Jwt:Key`; die Wertänderung von `LifetimeMinutes` ist für diesen Test neutral.
- **Browser-Tests (`Rezepte.Tests.Browser`):** keine Auswirkung — Login-/API-Flüsse ändern sich zeitlich nicht (8 h bleiben 8 h).

## Umsetzungsreihenfolge

1. **`IJwtSigningKeyProvider` um `TokenLifetime` erweitern**
   - Voraussetzungen: Keine.
   - Beschreibung: `TimeSpan TokenLifetime { get; }` zum Interface hinzufügen (XML-Doc: steuert `exp`-Claim und Cache-TTL, Einheit aus `Jwt:LifetimeMinutes`).

2. **`JwtSigningKeyProvider`: Auflösung und Validierung implementieren**
   - Voraussetzungen: Schritt 1 (Interface-Member).
   - Beschreibung: `DefaultTokenLifetimeMinutes`-Konstante (480), `TokenLifetime`-Eigenschaft, Lesen von `Jwt:LifetimeMinutes` im Konstruktor mit Default-/Fail-fast-Logik (siehe Ablauf „Startzeit-Validierung").

3. **`StubJwtSigningKeyProvider` in `TokenServiceTests` anpassen**
   - Voraussetzungen: Schritt 1 (Interface-Member — sonst kompiliert das Testprojekt nicht).
   - Beschreibung: `TokenLifetime`-Eigenschaft implementieren, per Konstruktor-Parameter setzbar (Default 480 min).

4. **`TokenService.CreateToken` auf `TokenLifetime` umstellen**
   - Voraussetzungen: Schritt 1 (Interface-Member).
   - Beschreibung: `lifetime`-Variable aus `_signingKeyProvider.TokenLifetime`; `expires` und `_cache.Set`-TTL darauf umstellen.

5. **`appsettings.json`-Wert korrigieren**
   - Voraussetzungen: Keine.
   - Beschreibung: `Jwt:LifetimeMinutes` in `Rezepte.Web/appsettings.json` von `43200` auf `480` setzen.

6. **`SessionTokenController`-Kommentar neutralisieren**
   - Voraussetzungen: Keine.
   - Beschreibung: „kurzlebiges JWT" → neutrale Formulierung mit Verweis auf `Jwt:LifetimeMinutes`.

7. **Tests ergänzen und anpassen**
   - Voraussetzungen: Schritte 1–4 (Implementierung kompilier- und testbar); vorhandene Testinfrastruktur `FixedTimeProvider` (`Rezepte.Tests/TestSupport/FixedTimeProvider.cs`) für die Cache-TTL-Prüfung via `MemoryCacheOptions.TimeProvider`.
   - Beschreibung: Neue Tests für konfigurierte Lebensdauer, Default-Verhalten und Fehlverhalten in `TokenServiceTests` und `JwtSigningKeyProviderTests` (Details siehe Abschnitt Tests).

8. **Dokumentation präzisieren**
   - Voraussetzungen: Schritte 2, 4, 5 (finale Semantik und Wert).
   - Beschreibung: `Docs/configuration.md` (Zeile 11): `Jwt:LifetimeMinutes` aus der gemeinsamen Zeile mit Issuer/Audience herauslösen bzw. den Eintrag präzisieren — Einheit Minuten, Default 480, Wirkung auf `exp`-Claim und Cache-TTL, Fehlverhalten (ungültig → Start schlägt fehl), Überschreibung per `Jwt__LifetimeMinutes`. `Docs/help/auth-windows.md` (Zeile 26): Provider-Beschreibung um `Jwt:LifetimeMinutes` ergänzen.

9. **Build und Testsuiten ausführen**
   - Voraussetzungen: Schritte 1–8.
   - Beschreibung: `dotnet build` Release; deterministische Lane `dotnet test Rezepte.Tests --filter "Category!=OsInterface"`; bei Bedarf OsInterface-Lane und `Rezepte.Tests.Browser` (Bestätigung, dass keine Seiteneffekte auftreten).

## Tests

### Neue Tests

| Test / Hilfsmethode | Testklasse | Was wird geprüft / bereitgestellt? |
|--------------------|------------|-------------------------------------|
| `TokenLifetime` setzbar machen (Konstruktor-Parameter, Default 480 min) | `StubJwtSigningKeyProvider` (privat in `TokenServiceTests`) | Stellt die konfigurierte Lebensdauer für `TokenService`-Tests bereit. |
| `CreateToken_ShouldUseConfiguredLifetime_ForExpiryAndCache` | `TokenServiceTests` | Stub mit z. B. 120 min: `ValidTo ≈ UtcNow + 120 min` (bestehender `ReadValidatedToken`-Helper); Cache-TTL-Nachweis über `MemoryCache` mit `MemoryCacheOptions.TimeProvider = FixedTimeProvider` — Eintrag lesbar vor Ablauf, weg nach `Advance` über 120 min. |
| `Constructor_UsesConfiguredLifetimeMinutes` | `JwtSigningKeyProviderTests` | `Jwt:LifetimeMinutes` (z. B. `"120"`) in In-Memory-Config → `provider.TokenLifetime == TimeSpan.FromMinutes(120)`. |
| `Constructor_UsesDefaultLifetime_WhenLifetimeMinutesMissing` | `JwtSigningKeyProviderTests` | Schlüssel nicht gesetzt → `TokenLifetime == TimeSpan.FromMinutes(480)`. |
| `Constructor_Throws_WhenLifetimeMinutesIsInvalid` (Theory) | `JwtSigningKeyProviderTests` | Ungültige Werte (z. B. `"abc"`, `"0"`, `"-5"`, `"1.5"`) → `InvalidOperationException`; Lauf in Development und Production (umgebungsunabhängiges Fail-fast). |
| Hilfsmethode `BuildConfiguration` um optionalen `lifetimeMinutes`-Parameter erweitern | `JwtSigningKeyProviderTests` | Stellt `Jwt:LifetimeMinutes` in der In-Memory-Config bereit. |
| Hilfsmethode `CreateSut` um optionalen `lifetime`-Parameter erweitern | `TokenServiceTests` | Übergibt die Lifetime an den Stub; optional `TimeProvider` für die `MemoryCache`-Instanz. |

### Betroffene bestehende Tests

| Test / Testklasse | Grund der Anpassung |
|-------------------|---------------------|
| `StubJwtSigningKeyProvider` (`TokenServiceTests`, Zeilen 162–169) | Muss das neue Interface-Member `TokenLifetime` implementieren, sonst kompiliert das Testprojekt nicht. |
| `CreateToken_ShouldIssueSignedTokenWithIdentityClaims` (`TokenServiceTests`, Zeile 63) | Assertion `ValidTo ≈ UtcNow + 8h` bleibt mit dem Default (480 min) gültig; idealerweise gegen die Stub-Lifetime bzw. `TimeSpan.FromMinutes(480)` asserten statt gegen das Literal `AddHours(8)`, damit der Test den Vertragscharakter (Default = 8 h) dokumentiert. Inhaltlich keine Verhaltensänderung. |

### E2E-Tests (primärer Funktionsnachweis)

Keine E2E-Tests erforderlich — die Anforderung berührt keinen Benutzerfluss: Es gibt keine UI-Änderung und keine neue oder geänderte Benutzerinteraktion. Die Wirkung liegt ausschließlich in serverseitigen Token-Metadaten (`exp`-Claim) und der internen Cache-TTL; beides ist über die UI nicht anders auslösbar oder sichtbar als über denselben `ITokenService.CreateToken`-Aufruf, den die Unit-Tests bereits direkt abdecken. Ein Browser-Test könnte die konfigurierte Lebensdauer nur wieder über die JWT-Payload verifizieren und böte gegenüber dem Unit-Test keinen zusätzlichen Funktionsnachweis; die Startzeit-Validierung (Fail-fast bei ungültigem Wert) existiert, bevor überhaupt eine UI erreichbar ist. Das effektive Verhalten (8 h) bleibt zudem unverändert, sodass bestehende Browser-Tests (51/51 grün) unverändert weitergelten.

## Akzeptanzszenarien

| # | Szenario | Auslöser | Ausgangszustand | Schritte | Sichtbare Wirkung | Nachweis |
|---|----------|----------|------------------|----------|-------------------|----------|
| 1 | Happy Path: konfigurierte Lebensdauer wirkt auf `exp` und Cache | Authentifizierter `GET /api/session/token` (Cookie-Auth) | Anwendung gestartet mit gültigem `Jwt:LifetimeMinutes` (z. B. 120); kein Cache-Eintrag für den Benutzer | `JwtSigningKeyProvider` löst beim Start `TokenLifetime = 120 min`; `SessionTokenController.GetToken` ruft `CreateToken`; `TokenService` setzt `expires` und Cache-TTL auf 120 min | JWT-`exp`-Claim liegt 120 min nach Ausstellung; `GetToken` liefert das Token bis zum Ablauf, danach `null` bzw. Cache-Miss | `TokenServiceTests.CreateToken_ShouldUseConfiguredLifetime_ForExpiryAndCache`; `JwtSigningKeyProviderTests.Constructor_UsesConfiguredLifetimeMinutes` |
| 2 | Fehlender Schlüssel → verhaltenserhaltender Default | Anwendungsstart ohne `Jwt:LifetimeMinutes` (z. B. Bestandsinstallation) | `Jwt:LifetimeMinutes` nicht konfiguriert | Provider-Konstruktor fällt auf `DefaultTokenLifetimeMinutes` = 480 | Tokens haben weiterhin 8 h Gültigkeit (`exp` und Cache-TTL); Start ohne Fehler | `JwtSigningKeyProviderTests.Constructor_UsesDefaultLifetime_WhenLifetimeMinutesMissing`; bestehender 8-h-Test bleibt grün |
| 3 | Ungültiger Wert → Fail-fast beim Start | Anwendungsstart mit `Jwt:LifetimeMinutes` = `"abc"`/`"0"`/`"-5"` | Konfiguration enthält ungültigen Wert | `AddRezepteServices` instanziiert `JwtSigningKeyProvider`; Konstruktor wirft `InvalidOperationException` | Anwendung startet nicht; Fehlermeldung nennt Schlüssel und `Jwt__LifetimeMinutes` | `JwtSigningKeyProviderTests.Constructor_Throws_WhenLifetimeMinutesIsInvalid` (Theory) |
| 4 | Mitgelieferte Konfiguration ist konsistent | Code-Review / `JwtSecretHygieneTests`-Lauf | Eingecheckte `appsettings.json` mit `Jwt:LifetimeMinutes: 480` | Wert wird beim Start gelesen und wirkt | Konfigurierter Wert (480) entspricht dem bisherigen effektiven Verhalten; Doku beschreibt Einheit, Default und Wirkung korrekt | Grüne Testsuite; Diff-Prüfung `appsettings.json` und `Docs/configuration.md` |

## Offene Punkte

Keine — alle in der Anforderung offenen Fragen (Ziel-Lebensdauer, Einbindungsweg, Fehlverhalten, Optionswahl) wurden durch die verbindlichen Vorgaben entschieden und sind oben als Designentscheidungen dokumentiert.
