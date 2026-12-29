# Tests – Bestandsaufnahme und Test-Ausgangszustand

## Test-Ausgangszustand vor der Umsetzung

- Zeitpunkt (mit Zeitzone): Lauf `Rezepte.Tests` gestartet am 2026-12-28 um ca. 16:40 (+01:00, lokale Systemzeit; Start laut TRX-Report `16:40:19.14+01:00`). Browser-Lauf danach, Zeitpunkt nicht separat erfasst.
- Branch und Commit-ID: `task/issue-295-bd99e46167404ea09acc660f8af76a71-inkonsistente-e-mail-pflicht-u`, HEAD `9cc765114ac4d0b3f640f2c4f27695abaef833be` (Commit „Bootstrap: Preskriptive Strukturkonvention erstellen und Bestand konsolidieren (#296)“).
- Uncommittete Änderungen im getesteten Stand:
  - Zu Beginn der Sitzung: nur `?? Docs/features/task/issue-295-…/` (untracked, enthält `requirement.md` und `todo.md`).
  - Während der Bestandsaufnahme zusätzlich sichtbar: `?? .claude/` (untracked; wurde nicht von dieser Bestandsaufnahme angelegt, Inhalt nicht geprüft; enthält `.locks/`).
  - Keine Änderungen an Produktivcode, Tests oder Testkonfiguration durch diese Bestandsaufnahme.
  - Ignorierte Build-/Testausgaben: `Rezepte.Tests/TestResults` (durch `.gitignore`, Zeile 44, Muster `[Tt]est[Rr]esult*/`), `bin/`, `obj/`.
- Testumgebung und Runtime-/SDK-Versionen:
  - .NET SDK `11.0.101` (`global.json`, `rollForward: latestFeature`); Details in [dotnet-info.txt](test-results/dotnet-info.txt).
  - Betriebssystem: Windows 11 Pro 10.0.26300; Shell Git Bash.
  - Ausführender Rechner laut TRX: `DEV-MACHINE`.
- Ermittelte Testsuiten und Quellen der Testbefehle:
  - `Docs/testing.md` (Abschnitt „Tests ausführen“): `dotnet test` ohne Filter führt lokal alle Tests aus („Lokale `dotnet test`-Aufrufe ohne Filter führen unverändert alles aus“).
  - Suite 1: `Rezepte.Tests/Rezepte.Tests.csproj` (xUnit, inkl. Kategorie `OsInterface`).
  - Suite 2: `Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj` (Browser-/E2E-Tests, in der CI „best-effort“ laut `Docs/testing.md`).
  - CI-Workflows vorhanden unter `.github/workflows/` (u. a. `staging-ci.yml`, `pr-staging-ci.yml`); nicht im Detail ausgewertet.

### Testläufe

| Lauf | Befehl inkl. Filter | Arbeitsverzeichnis | Exit-Code | Erfolgreich | Fehlgeschlagen | Übersprungen | Nachweis |
|------|--------------------|--------------------|-----------|-------------|----------------|--------------|----------|
| T1 Rezepte.Tests (vollständig) | `dotnet test Rezepte.Tests/Rezepte.Tests.csproj --logger "trx;LogFileName=baseline-rezepte-tests.trx" --logger "console;verbosity=normal"` (kein Filter) | Repository-Wurzel | 0 | 1198 | 0 | 2 (Gesamt 1200) | [Log](test-results/baseline-rezepte-tests.log), [TRX](test-results/baseline-rezepte-tests.trx) |
| T2 Rezepte.Tests.Browser | `dotnet test Rezepte.Tests.Browser/Rezepte.Tests.Browser.csproj -c Release` (kein Filter) | Repository-Wurzel | 0 | 60 | 0 | 0 (Gesamt 60) | [Log](test-results/baseline-browser-tests.log) |

Ergänzend: Der Browser-Lauf hat `Rezepte.Web` in `bin/Release` und `publish` gebaut (nur Build-Ausgaben, kein Quelltext geändert). Ob Playwright-Chromium auf dieser Maschine vorab installiert war, wurde nicht geprüft (unverifiziert); der Lauf endete mit Exit 0 und 60 bestandenen Tests.

Hinweis: Die Suite `Rezepte.Tests` enthält die `OsInterface`-Teilmenge; ein separater Lauf mit `--filter "Category=OsInterface"` wurde nicht zusätzlich durchgeführt, da der vollständige Lauf sie einschließt.

### Nachgewiesene bestehende Testfehler

Keine. In T1 gibt es 0 Tests mit Outcome `Failed` (geprüft im TRX-Report), in T2 0 Fehlschläge.

### Testlücken und Ausführungsprobleme

**Übersprungene Tests (T1, 2 Tests, Grund dokumentiert):**
- `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldWarn_WhenGroupOrOthersWritable` – Grund laut Quelle: `Assert.SkipUnless(!OperatingSystem.IsWindows(), "Unix file modes are not supported on Windows.")` (`Rezepte.Tests/Services/Import/PluginIntegrityVerifierTests.cs`, Zeile 610 bzw. 633).
- `Rezepte.Tests.Services.Import.PluginIntegrityVerifierTests.VerifyPermissionsOnStartup_ShouldNotWarn_WhenPluginRootRestrictive` – gleicher Grund (Zeile 633).

**Nicht-fehlschlagende Warnung (T1):** Während des Laufs meldete der Test-Cleanup `TempDirectoryCleanup: '%TEMP%\rezepte-plugin-tests\0f44b90ecec44e87afb2e3c70d6a4371' could not be deleted after 5 attempts: Access to the path 'Rezepte.Import.Abstractions.dll' is denied.` Der Lauf endete trotzdem mit Exit 0. Ursache laut `Docs/testing.md` ist eine unter Windows gesperrte Plugin-DLL.

**Testlücken für die Anforderung (Fakten, keine Bewertung):**
- Keine Tests für das Verhalten des `[EmailAddress]`-Attributs im `ProfileModel` bei leerem Feld über die DataAnnotations-Validierung (`UserProfileViewModelTests` ruft `SaveProfileAsync` direkt auf und umgeht die Formularvalidierung).
- Kein Test für die ungültige, nicht leere E-Mail im Profil (weder Client noch Server über `UpdateProfileAsync`).
- `UserServiceTests.UpdateProfileAsync_*` (2 Tests, Zeile 109 und 144) verwenden nur gültige E-Mail `ed@example.com` bzw. `null`; keine Tests für leere/Whitespace-E-Mail oder für `"The email address is invalid."`.
- Kein direkter Test für `UsersController.UpdateMe` (`PUT api/users/me`). Vorkommen nur in `Rezepte.Tests/Controllers/CookieApiCsrfProtectionTests.cs` (Zeile 53, CSRF-Prüfung) und `CircuitAuthHandlerTests.cs` (GET `api/users/me`).
- Kein Test für die Registrierungs-E-Mail (`RegisterRequest.Email` wird nicht persistiert; `AuthControllerTests` mocken `RegisterAsync` ohne E-Mail).
- Browser-Tests: `Rezepte.Tests.Browser/RegisterTests.cs` nutzt `RegisterPage.cs` mit `EmailSelector = "#register-email"` (Zeile 11). Keine Browser-Tests für die Profilseite gefunden.
- Keine Tests, die `IStringLocalizer<UiStrings>` oder `UiStrings.resx` referenzieren (Suche in `Rezepte.Tests` und `Rezepte.Tests.Browser`).

**Tests, die englische Meldungen aus dem Profil-ViewModel erwarten (betroffen bei einer Lokalisierung):**

| Test | Datei / Zeile | Erwarteter Text |
|------|---------------|-----------------|
| `SaveProfileAsync_ShouldTrimInputAndApplyServerResponse` | `Rezepte.Tests/ViewModels/UserProfileViewModelTests.cs`, Zeile 140 | `"Profile saved."` |
| `ChangePasswordAsync_ShouldClearFieldsOnSuccess` | `UserProfileViewModelTests.cs`, Zeile 210 | `"Password changed."` |

Weitere englische Meldungen im selben Test-File (betroffen nur, falls der Lokalisierungsumfang über die zwei Erfolgsmeldungen hinausgeht): `"Not signed in."` (Zeile 63), `"Profile could not be loaded."` (78, 92, 120), `"User not found."` (106), `"Profile could not be saved."` (159, 173), `"The new passwords do not match."` (191), `"Password could not be changed."` (232, 247).

**Konstruktor-Nutzung:** Der Test-Helfer `CreateSut` (`UserProfileViewModelTests.cs`, Zeile 21–29) instanziiert `new UserProfileViewModel(factory.Create(), NullLogger<UserProfileViewModel>.Instance)`. Eine Änderung der Konstruktorparameter würde diesen Helfer betreffen.

## Testklassen

### `Rezepte.Tests.ViewModels.UserProfileViewModelTests` (`Rezepte.Tests/ViewModels/UserProfileViewModelTests.cs`, 13 Tests, alle bestanden in T1)
- `LoadAsync_ShouldPopulateProfile` – Profil aus `api/users/me` übernommen, Instanz bleibt erhalten.
- `LoadAsync_ShouldReportUnauthorized` – 401 → `"Not signed in."`.
- `LoadAsync_ShouldFallBackToGenericMessageForServerProblemDetails` – 400 mit Problem-Body → generische Meldung.
- `LoadAsync_ShouldFallBackToGenericMessageWithoutServerMessage` – 500 ohne Body → generische Meldung.
- `LoadAsync_ShouldReportMissingUserForEmptyPayload` – Payload `null` → `"User not found."`.
- `LoadAsync_ShouldHandleTransportFailures` – `HttpRequestException` → Fehlermeldung.
- `SaveProfileAsync_ShouldTrimInputAndApplyServerResponse` – Username getrimmt; Whitespace-E-Mail wird als `null` gesendet; Antwort `email: null` → `Profile.Email` leer; Erfolgsmeldung `"Profile saved."`; PUT auf `/api/users/me`.
- `SaveProfileAsync_ShouldReportServerError` – 409 → `"Profile could not be saved."`.
- `SaveProfileAsync_ShouldHandleTransportFailures` – Transportfehler → Fehlermeldung, `IsBusy` zurückgesetzt.
- `ChangePasswordAsync_ShouldRejectMismatchedConfirmationWithoutRequest` – ungleiche Bestätigung → keine HTTP-Anfrage.
- `ChangePasswordAsync_ShouldClearFieldsOnSuccess` – Felder geleert; `"Password changed."`; POST auf `/api/users/me/change-password`.
- `ChangePasswordAsync_ShouldKeepFieldsOnServerError` – Felder bleiben bei Fehler.
- `ChangePasswordAsync_ShouldHandleTransportFailures` – Transportfehler → Fehlermeldung.

### `Rezepte.Tests.Services.UserServiceTests` (`Rezepte.Tests/Services/UserServiceTests.cs`) – relevante Tests
- `UpdateProfileAsync_ShouldUpdateUsernameAndEmail_WhenValid` (Zeile 109) – gültige E-Mail `ed@example.com` wird gespeichert.
- `UpdateProfileAsync_ShouldFail_WhenUsernameIsInvalid` (Zeile 144) – ungültiger Benutzername bei `email: null`.
- `RegisterAsync_*` (mehrere, z. B. Zeile 44, 61, 386, 409) – Registrierung ohne E-Mail-Parameter.

### Weitere Tests mit Bezug
- `Rezepte.Tests.Controllers.AuthControllerTests` – mockt `RegisterAsync(username, password, createDemoData, ct)` ohne E-Mail.
- `Rezepte.Tests.ViewModels.UserAdminViewModelTests` – u. a. `sut.NewUser.Email = "  aaron@example.com "` (Zeile 157) und Leerwert-Erwartung `BeEmpty()` (Zeile 167); Admin-Pfad, nicht Teil der Anforderung.
- `Rezepte.Tests.Browser/RegisterTests.cs` über `RegisterPage.cs` (Zeile 11, `#register-email`).

## Hilfsmethoden

### `ApiClientTestFactory` (`Rezepte.Tests/TestHelpers/`, verwendet in `UserProfileViewModelTests`)
- `Create()` – erzeugt `ApiClient` mit Fake-Handler für Anfragen.
- `Json(HttpStatusCode, string)` – erzeugt JSON-Antwort.
- `Error(HttpStatusCode, string)` – erzeugt Fehlerantwort mit `message`.
- `Requests` – Liste der gesendeten `HttpRequestMessage` (vom Test ausgewertet).
(Signaturen aus den Aufrufen in `UserProfileViewModelTests.cs` abgeleitet; Datei selbst nicht im Detail gelesen.)

### `CreateDb()` / `CreateSut(db)` (in `UserServiceTests`)
- Liefern eine Datenbank-Instanz und einen `UserService` für Tests. Details nicht im Detail geprüft.

Zurück zur [Hauptübersicht](../inventory.md).
