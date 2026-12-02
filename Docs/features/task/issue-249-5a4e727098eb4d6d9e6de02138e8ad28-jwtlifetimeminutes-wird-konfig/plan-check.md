# Plan-Gegenprüfung

## Ergebnis

**Status:** Plan vollständig

## Abgleich Akzeptanzkriterien

| Akzeptanzkriterium | Umsetzung im Plan | Testnachweis im Plan | Status |
|--------------------|-------------------|----------------------|--------|
| Konfiguration, Dokumentation und tatsächliches Verhalten sind konsistent: `Jwt:LifetimeMinutes` wirkt auf ausgestellte Tokens (Option C verbindlich) | Umsetzungsreihenfolge Schritte 1–5: `IJwtSigningKeyProvider.TokenLifetime`, `JwtSigningKeyProvider`-Auflösung/Validierung, `TokenService.CreateToken` auf konfigurierten Wert umgestellt, `appsettings.json` `43200`→`480`; Schritt 8: Doku-Präzisierung (`Docs/configuration.md`, `Docs/help/auth-windows.md`) | `JwtSigningKeyProviderTests.Constructor_UsesConfiguredLifetimeMinutes`; `TokenServiceTests.CreateToken_ShouldUseConfiguredLifetime_ForExpiryAndCache` | Abgedeckt |
| JWT-`exp` und Memory-Cache-TTL nutzen denselben konfigurierten Wert | Programmablauf „Token-Ausstellung" Schritt 5: eine `lifetime`-Variable aus `_signingKeyProvider.TokenLifetime` für `expires` (Zeile 74) und `_cache.Set`-TTL (Zeile 78); Scope-Ausschluss 3 fixiert die Gleichheit | `CreateToken_ShouldUseConfiguredLifetime_ForExpiryAndCache`: `ValidTo`-Assertion plus Cache-TTL-Nachweis über `MemoryCache` mit `MemoryCacheOptions.TimeProvider = FixedTimeProvider` (vorhanden unter `Rezepte.Tests/TestSupport/FixedTimeProvider.cs`) | Abgedeckt |
| Tests belegen die konfigurierte Lebensdauer | Abschnitt „Tests → Neue Tests": Stub-Erweiterung, konfigurierte Lifetime, Default 480, Fail-fast-Theory (Dev + Prod) | Siehe Zeilen oben; zusätzlich `Constructor_UsesDefaultLifetime_WhenLifetimeMinutesMissing`, `Constructor_Throws_WhenLifetimeMinutesIsInvalid` | Abgedeckt |
| `Docs/configuration.md` beschreibt Einheit und Wirkung korrekt | Umsetzungsreihenfolge Schritt 8: Eintrag aus gemeinsamer Zeile mit Issuer/Audience herausgelöst; Einheit Minuten, Default 480, Wirkung auf `exp` + Cache-TTL, Fehlverhalten, `Jwt__LifetimeMinutes` | Akzeptanzszenario 4 (Diff-Prüfung `appsettings.json`/`configuration.md`, grüne Testsuite) | Abgedeckt |
| Fehlender/ungültiger `Jwt:LifetimeMinutes`-Wert führt nicht stillschweigend zu undokumentierter Lebensdauer (Fachlicher Scope → Umgang mit fehlenden Objekten) | Scope-Klärung + Ablauf „Startzeit-Validierung" + Validierungsregeln: fehlend/leer/Whitespace → Default 480; vorhanden, aber nicht ganzzahlig oder ≤ 0 → `InvalidOperationException` beim Start (umgebungsunabhängig) | `Constructor_UsesDefaultLifetime_WhenLifetimeMinutesMissing`; `Constructor_Throws_WhenLifetimeMinutesIsInvalid` (Theory: `"abc"`, `"0"`, `"-5"`, `"1.5"`, in Development und Production) | Abgedeckt |

## Fehlende oder unvollständige Testanforderungen

— (Status `Plan vollständig`)

## E2E-Abdeckung

| Benutzerfluss / Akzeptanzkriterium | Geplanter E2E-Test | Status |
|------------------------------------|--------------------|--------|
| Token-Ausstellung über `GET /api/session/token` bzw. übrige `CreateToken`-Aufrufer; Wirkung nur in JWT-`exp`-Claim und `IMemoryCache`-TTL | Keine | Nicht erforderlich — nachvollziehbare Begründung im Plan (Abschnitt „E2E-Tests"): kein Benutzerfluss, keine UI-Änderung; die Wirkung ist ausschließlich über `ITokenService.CreateToken` prüfbar und wird dort durch Unit-Tests direkt abgedeckt; Startzeit-Validierung greift vor UI-Erreichbarkeit; effektives Verhalten (8 h) unverändert, bestehende Browser-Tests bleiben gültig |

## Fehlende oder unvollständige Planbestandteile

— (Status `Plan vollständig`)

## Hinweise

- `Constructor_UsesDefaultLifetime_WhenLifetimeMinutesMissing` deckt benannt nur den fehlenden Schlüssel ab; die spezifizierte Regel „leer/Whitespace → Default 480" ließe sich nahtlos als Theory-Fälle (`null`, `""`, `"   "`) desselben Tests mit abdecken — beim Implementieren mit aufnehmen.
- Der mitgelieferte Wert `480` in `appsettings.json` wird in Akzeptanzszenario 4 nur per Diff-Prüfung verifiziert. Optional wäre eine Assertion im Stil der `JwtSecretHygieneTests` (eingecheckte Datei parsen, `LifetimeMinutes == 480`) denkbar — nicht erforderlich, da Default- und Parsing-Verhalten bereits testseitig belegt sind.
- Der Plan verweist zutreffend darauf, dass das Fail-fast-Verhalten für Installationen mit ungültigem eigenem `Jwt:LifetimeMinutes`-Wert beim Release erwähnt werden sollte — beim späteren Release-/Merge-Schritt nicht vergessen.
