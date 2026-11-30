# Bestandsaufnahme: Security F-01 — JWT-Secret und Fallback absichern

Bestandsaufnahme des JWT-Signierschlüssel-Handlings von `Rezepte.Web` (Schlüsselbereitstellung, Token-Erstellung, Token-Validierung, Konfiguration, Tests und Betriebsdokumentation) bezogen auf die Anforderung in [requirement.md](requirement.md) (Issue #57).

## Zusammenfassung

- `JwtSigningKeyProvider` existiert bereits (eingeführt mit Commit `8fd24c8`) und erzwingt außerhalb der Entwicklungsumgebung ein konfiguriertes `Jwt:Key`-Secret mit mindestens 32 Zeichen; der Platzhalter `JWT_KEY` und leere/kurze Werte werden abgelehnt, der Start schlägt mit `InvalidOperationException` fehl. In Development wird ein ephemeraler 32-Byte-Zufallsschlüssel pro Prozess erzeugt.
- Der früher bekannte Fallback-Wert `dev-super-secret-key-change` existiert nirgendwo mehr im Repository — Codesuche über Code, Konfiguration, Skripte, CI-Workflows und `site/` ergab ausschließlich Treffer in der Anforderungsdatei selbst. Auch `appsettings.json` enthält keinen Schlüssel (`"Key": ""`).
- `TokenService` signiert ausschließlich mit `_signingKeyProvider.Key` (SHA256-abgeleitet, `HmacSha256`); die JWT-Validierung in `AddRezepteServices` verwendet genau einen `IssuerSigningKey` — Single-Key-Validierung ohne Übergangs-/Rollover-Phase, was der geforderten Rotationswirkung entspricht.
- Tests existieren für den Fail-fast-Pfad (`JwtSigningKeyProviderTests`), für die Ablehnung falsch signierter Tokens (`TokenServiceTests.CreateToken_ShouldSignWithDerivedKeyOnly`) sowie integrativ für die Bearer-Validierung (`SettingsControllerShareLinkValidityTests`). Ein explizit als Rotationsszenario benannter Test (Token unter altem Schlüssel → Validierung mit neuem Schlüssel schlägt fehl) fehlt.
- Dokumentiert ist bereits: Secret-Erzeugung und -Bereitstellung (`Docs/install.md` Schritt 5, systemd `Jwt__Key`), Konfigurationspflicht und Mindestlänge (`Docs/configuration.md`), generische Secret-Store-Optionen (`Docs/deployment-guide.md`). Eine Rotationsprozedur ist in keiner Dokumentationsdatei vorhanden — Hauptlücke.
- Nebenbefund: `Jwt:LifetimeMinutes` (43200) ist in `appsettings.json` konfiguriert und dokumentiert, wird aber im Code nirgendwo gelesen; `TokenService` nutzt hart codierte 8 h.

Test-Ausgangszustand: Alle drei projektweiten Testsuiten wurden ausgeführt — deterministische Lane `Rezepte.Tests` (779 Tests), OsInterface-Teilmenge `Rezepte.Tests` (15 Tests) und `Rezepte.Tests.Browser` (45 Tests): **839 Tests, alle bestanden, keine Fehlschläge, keine übersprungenen Tests**. Nachweis und Details in [inventory/tests.md](inventory/tests.md).

## Details

- [Logik](inventory/logic.md) — `JwtSigningKeyProvider`, `TokenService`, `ServiceCollectionExtensions` (JWT-Abschnitt), Token-Aussteller/-Verwender, `Program.cs`
- [Interfaces](inventory/interfaces.md) — `IJwtSigningKeyProvider`, `ITokenService`
- [Konfiguration](inventory/configuration.md) — `Jwt`-Sektion in `appsettings.json`, Umgebungsvariablen, wirksame/unwirksame Schlüssel
- [Dokumentation](inventory/documentation.md) — Stand der Betriebsdoku zu Secret-Quelle und Rotation
- [Tests](inventory/tests.md) — Test-Ausgangszustand aller Suiten, bestehende JWT-Testabdeckung und Testlücken
