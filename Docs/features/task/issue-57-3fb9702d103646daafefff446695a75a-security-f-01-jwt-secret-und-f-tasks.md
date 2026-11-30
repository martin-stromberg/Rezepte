# Tasks: Security F-01 — JWT-Secret und Fallback absichern (Issue #57)

| # | Bereich | Aufgabe | Status | Testnachweis |
|---|---------|---------|--------|--------------|
| 1 | Verifikation | Repository-weite Suche nach `dev-super-secret-key-change` in Code, Konfiguration, Skripten, `.github/workflows`, `.github/actions`, `site/` wiederholen | Offen | — |
| 2 | Verifikation | Frisches `dotnet publish Rezepte.Web -c Release` erzeugen, Publish-Output nach `dev-super-secret-key-change` durchsuchen und `"Key": ""` in der mitgelieferten `appsettings.json` prüfen; Ergebnis dokumentieren | Offen | — |
| 3 | Dokumentation | Neuen Abschnitt „JWT-Signierschlüssel rotieren" in `Docs/install.md` nach „Update und Backup" einfügen (Erzeugung, Austausch, `daemon-reload` + Restart, Wirkung: sofortige Invalidierung aller Alt-Tokens ohne Übergangsphase, Neubezug über `GET /api/session/token`) | Offen | — |
| 4 | Dokumentation | `Docs/configuration.md` Zeile `Jwt:Key` um Rotationshinweis und Link auf den neuen `install.md`-Abschnitt erweitern | Offen | — |
| 5 | Dokumentation | `Docs/security.md` JWT-Punkt um Satz zur Schlüsselverwaltung über Konfiguration mit Verweis auf die Rotationsdoku ergänzen | Offen | — |
| 6 | Tests | Rotationstest `CreateToken_TokenSignedWithRotatedOutKey_ShouldBeRejected` in `Rezepte.Tests/Services/TokenServiceTests.cs` ergänzen (Token unter altem Secret → Validierung mit neuem Secret → `SecurityTokenException`) | Offen | — |
| 7 | Tests | Testklasse `JwtSecretHygieneTests` in `Rezepte.Tests/Security/` anlegen: `ShippedAppSettings_ShouldNotContainAUsableJwtKey` prüft `Jwt:Key` leer/`PlaceholderKey` und Abwesenheit von `dev-super-secret-key-change` in `Rezepte.Web/appsettings.json` | Offen | — |
| 8 | Tests | `Rezepte.Web` vor `Rezepte.Tests` bauen (Build-Order-Falle beachten), deterministische Lane `dotnet test Rezepte.Tests --filter "Category!=OsInterface"` ausführen; neue Tests sowie `JwtSigningKeyProviderTests`, `TokenServiceTests`, `DeploymentDocumentationTests` müssen grün sein | Offen | — |
