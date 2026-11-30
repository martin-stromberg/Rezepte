# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| 1. Produktivstart schlägt ohne explizit gesetztes, ausreichend starkes `Jwt:Key`-Secret fehl (unverändertes Fail-fast-Verhalten, durch Tests abgesichert) | Kein Umbau nötig — Verhalten ist implementiert (`JwtSigningKeyProvider`, Commit `8fd24c8`); Programmablauf „Anwendungsstart mit Secret-Prüfung" dokumentiert den Bestandspfad als „verifizieren, nicht ändern" (plan.md Zeilen 38–46); Scope-Ausschluss 5 verbietet Neuimplementierung | Bestand `JwtSigningKeyProviderTests.Constructor_ThrowsOutsideDevelopment_WhenSecretIsMissingOrWeak` (Theory: `null`, `""`, `JWT_KEY`, `<32` Zeichen → `InvalidOperationException`); integrativ `RezepteAppFixture` (Production-Kindprozess mit gesetztem `Jwt__Key`); Testlauf-Schritt 6 verifiziert Grün | Abgedeckt |
| 2. Kein bekannter Fallback-Schlüssel für produktive Tokens — weder im Code noch in ausgelieferten Artefakten; `dev-super-secret-key-change` entfernt, `JWT_KEY` als Platzhalter abgelehnt | Umsetzungsschritt 1: Repository-weite Suche über Produktivcode, Konfiguration, Skripte, `.github/workflows`, `.github/actions`, `site/` plus frisches `dotnet publish` und Durchsuchung des Publish-Outputs (plan.md Zeilen 103–105) | Neuer Hygiene-Test `ShippedAppSettings_ShouldNotContainAUsableJwtKey` in `JwtSecretHygieneTests`: eingecheckte `Rezepte.Web/appsettings.json` enthält kein verwendbares Secret (leer oder `PlaceholderKey`) und keinen Fallback-String — dauerhafter Artefakt-Nachweis in CI (plan.md Zeilen 76, 119–121, 134) | Abgedeckt |
| 3. Secret-Quelle und Rotationsprozedur (Erzeugung, Bereitstellung, Neustart, sofortige Invalidierung alter Tokens ohne Übergangsphase) in der Projektdokumentation beschrieben | Umsetzungsschritt 2: neuer Abschnitt „JWT-Signierschlüssel rotieren" in `Docs/install.md` mit Erzeugung (`openssl rand -base64 48`, ≥ 32 Zeichen), Austausch in `Environment=Jwt__Key=`/`EnvironmentFile=`/Secret Store, `daemon-reload` + `systemctl restart`, Wirkung (sofortige Invalidierung, kein Rollover, Neubezug über `GET /api/session/token`), Anlass, Verweis auf `Docs/deployment-guide.md` (plan.md Zeilen 107–109); Umsetzungsschritt 3: Kurzverweise aus `Docs/configuration.md` und `Docs/security.md` (Zeilen 111–113); Programmablauf „Betriebshandlung: Schlüsselrotation" (Zeilen 62–70) | „Reale Abnahme der Doku" in Akzeptanzszenario 3 benannt; `DeploymentDocumentationTests` als betroffener Test im Risikoabschnitt verifiziert (Zeilen 96, 138) | Abgedeckt |
| 4. Token-Tests decken falsche und alte (rotierte) Schlüssel ab: Validierung eines unter fremdem bzw. vorherigem Schlüssel signierten Tokens schlägt fehl | Umsetzungsschritt 4: neue Testmethode `CreateToken_TokenSignedWithRotatedOutKey_ShouldBeRejected` in `TokenServiceTests` — Token unter altem Secret (`ConfiguredKey`) erzeugt, gegen `TokenValidationParameters` mit neuem Secret validiert, `SecurityTokenException` erwartet (plan.md Zeilen 115–117, 133); Designentscheidung benennt explizit, dass der bestehende Test das Rotationsszenario nicht benennt (Zeile 33) | Falscher Schlüssel: Bestand `CreateToken_ShouldSignWithDerivedKeyOnly`. Alter/rotierter Schlüssel: neuer dedizierter Rotationstest — beide Richtungen des Kriteriums benannt abgedeckt | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

Nicht ausgefüllt — Status `Plan vollständig`.

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Kein über UI oder Nutzeraktion erreichbarer Ablauf betroffen (Aufgabe = Betreiberdokumentation + Tests; einzige „sichtbare" Wirkung ist ein Betriebsszenario: 401 für Alt-Tokens nach Rotation) | Keine E2E-Tests geplant | Nicht erforderlich mit Begründung — plan.md Zeilen 140–144: kein Benutzerfluss berührt; Rotationswirkung durch benannten Unit-Test und bestehende integrative Bearer-Abdeckung (`SettingsControllerShareLinkValidityTests`, `SqliteFileWebApplicationFactory` in Production-Umgebung) nachgewiesen; `RezepteAppFixture` durchläuft den realen Produktiv-Startpfad inkl. Fail-fast bereits mit gesetztem Secret; ein E2E-Rotationsszenario per Kindprozess-Neustart wurde geprüft und als unverhältnismäßig begründet verworfen |
| Bestehende E2E-Tests betroffen | Keine | Nicht erforderlich mit Begründung — keine UI-/Laufzeitänderung geplant |

## Fehlende oder unvollständige Planbestandteile

Nicht ausgefüllt — Status `Plan vollständig`.

## Hinweise

- **Scope-Klärung:** Vollständig gefüllt — Verarbeitungseinheit, auslösende Ereignisse, erwartete Wirkung und Umgang mit fehlenden Objekten (verwerfen/erzeugen/verwerfen) übernommen aus `requirement.md` (plan.md Zeilen 11–16).
- **Scope-Ausschlüsse:** Alle fünf Ausschlüsse tragen Begründung und Status `bestätigt` (plan.md Zeilen 20–26); sie decken die expliziten Nicht-Ziele der Anforderung vollständig ab.
- **Akzeptanzszenarien:** Vier Szenarien vorhanden; Szenario 1 bildet den vollständigen Happy Path vom externen Auslöser (Administrator startet Dienst) bis zur sichtbaren Wirkung (Dienst läuft, Token-Ausstellung funktioniert); Szenario 2 benennt den Ausgangszustand „fehlendes/ungültiges Secret"; Szenarien 3 und 4 decken Rotation und Angriff mit bekanntem/altem Schlüssel ab (plan.md Zeilen 148–153).
- **Offene Fragen der Anforderung:** Alle vier geklärt — (1) dedizierter Rotationstest entschieden (Designentscheidung Zeile 33), (2) Artefakt-Prüfung als Umsetzungsschritt 1 eingebaut, (3) `Jwt:LifetimeMinutes`-Inkonsistenz als Folgebefund entschieden (Offene Punkte Zeile 159, konsistent mit Nicht-Ziel „keine Änderung der Token-Lebensdauer"), (4) Doku-Zielort `Docs/install.md` entschieden (Designentscheidung Zeile 32).
- **Voraussetzungen verifiziert:** `RepositoryPaths.ReadRepositoryFile` existiert (`Rezepte.Tests/TestHelpers/RepositoryPaths.cs` Zeile 34); `JwtSigningKeyProvider.PlaceholderKey` und `MinimumKeyLength` sind `public const` (`Rezepte.Web/Security/JwtSigningKeyProvider.cs` Zeilen 28, 31).
- **Kleinigkeit (kein Blocker):** Umsetzungsschritt 6 nennt nur die deterministische Lane (`Category!=OsInterface`); ein optionaler Re-Run der OsInterface-Teilmenge schadet nicht, ist aber für die Anforderung nicht erforderlich, da keine OS-/Pfadabhängigkeit eingeführt wird.
- **Testdaten:** Die geplanten Secrets (`ConfiguredKey`, `another-secret`, neue Rotations-Secrets) folgen der bestehenden Domain-Konvention (≥ 32 Zeichen); keine externen Schnittstellen-Validierungen geplant — Domain-Vertrag unberührt.
