# Bestandsaufnahme: Inkonsistente E-Mail-Semantik und unlokalisierte Erfolgsmeldungen in den Profileinstellungen

Analysiert wurden Registrierung, Profilbearbeitung und Passwortwechsel (Client, DTOs, ViewModels, Services, Ressourcen und Tests), bezogen auf die Anforderung in [requirement.md](requirement.md). Es handelt sich um eine reine Tatsachensammlung ohne Bewertung und ohne Lösungsvorschläge. Stand: Commit `9cc7651`, Branch `task/issue-295-bd99e46167404ea09acc660f8af76a71-inkonsistente-e-mail-pflicht-u`.

## Zusammenfassung

**E-Mail-Validierung (Profil vs. Registrierung vs. API)**
- Profil-Client: `UserProfileViewModel.ProfileModel.Email` hat `[EmailAddress]` (Zeile 230) und Default `string.Empty` (Zeile 232). Verifiziert: `EmailAddressAttribute` akzeptiert `null`, lehnt aber `""` und Whitespace ab. Das Profilformular (`UserProfile.razor`, `DataAnnotationsValidator`) blockiert damit das Speichern bei leerem Feld.
- Profil-Client-Logik: `SaveProfileAsync` sendet bei leerem/Whitespace-Feld `null` (Zeile 120–121). Die Validierung greift also nur über das Formular, nicht über den ViewModel-Aufruf.
- API-DTO `UpdateProfileRequest.Email` ist `string?` mit `[EmailAddress]` (`Dtos/UserDtos.cs`, Zeile 26). `null` ist damit serverseitig gültig.
- Service `UserService.UpdateProfileAsync` (Zeile 212–241): E-Mail-Prüfung nur bei nicht leerer Eingabe (`Contains('@')`, Länge ≤ 256, Zeile 222–226); leere Werte werden als `string.Empty` gespeichert (Zeile 236). Fehlermeldung `"The email address is invalid."` hart codiert.
- Registrierung: `RegisterRequest.Email` ist `string?` mit `[EmailAddress]` (`Dtos/AuthDtos.cs`, Zeile 14). Die Seite `Register.razor` trägt das Label `@Localizer["EmailOptional"]` = „E-Mail (optional)“, ihr Modell hat **keine** Validierungsattribute für `Email`. Die E-Mail wird **nicht** an `IUserService.RegisterAsync` übergeben (Signatur ohne E-Mail-Parameter; `AuthController.cs` Zeile 95).
- Die Anforderung gibt an, dass die Abnahme „leer wird abgelehnt“ beobachtet hat. Dies ist im Code durch einen Test nicht reproduziert (kein Test deckt das Formularverhalten ab).

**Hart codierte Erfolgsmeldungen**
- `UserProfileViewModel.cs`: `Ok("Profile saved.")` (Zeile 135) und `Ok("Password changed.")` (Zeile 177). Beide sind nicht lokalisiert.
- Im Ressourcen-Set `Rezepte.Web/Resources/UiStrings.resx` (354 Einträge, einzige Datei) existieren keine Schlüssel für diese Meldungen und keine für die E-Mail-Validierung.
- `UserProfileViewModel` injiziert keinen `IStringLocalizer<UiStrings>`; der Konstruktor nimmt `ApiClient` und `ILogger`.
- Vorhandene Lokalisierung: `IStringLocalizer<UiStrings>` wird in 38 Razor-Dateien verwendet (Suche per `@inject IStringLocalizer<UiStrings>`), u. a. in `UserProfile.razor` (Labels Passwortwechsel) und als Erfolgsmeldung im Vorbild `ShareLinkSettings.razor` (Zeile 91, `successMessage = Localizer["ShareLinkValiditySaved"]`).
- Weitere hart codierte Texte im ViewModel (Fehlermeldungen, Labels in `UserProfile.razor` wie „Profil“, „Benutzername“, „E-Mail“, „Speichern“) sind vorhanden; Details in [UI](inventory/ui.md) und [Logik](inventory/logic.md).

**Tests**
- Ausgangslauf `Rezepte.Tests`: 1200 Tests, 1198 bestanden, 2 übersprungen (Windows-spezifisch), 0 fehlgeschlagen, Exit 0.
- Ausgangslauf `Rezepte.Tests.Browser`: 60 Tests, alle bestanden, Exit 0.
- Zwei Tests erwarten derzeit die englischen Erfolgsmeldungen: `UserProfileViewModelTests.SaveProfileAsync_ShouldTrimInputAndApplyServerResponse` (Zeile 140) und `ChangePasswordAsync_ShouldClearFieldsOnSuccess` (Zeile 210).
- Keine Tests für: leere E-Mail über DataAnnotations-Validierung, ungültige nicht leere E-Mail im Profil, `UsersController.UpdateMe`, Registrierungs-E-Mail, Lokalisierungsressourcen.
- Keine bestehenden Testfehler nachgewiesen; die Ausgangssituation ist vollständig dokumentiert.

**Dokumentierte Ausnahmen (aus `AGENTS.md`), die dieses Thema berühren**
- A17 (Zeile 56): hart codierte Anwendertexte in `UserProfileViewModel` und Services sind bekannt und ausgenommen (Stand `890af6b`).
- A3: `IUserService` liegt in `Services/UserService.cs`.

**Nicht zutreffend / nicht erzeugt**
- Querschnittsanalyse: Die Anforderung ändert keine projektweite Konvention (URL-Aufbau, Auth-Schema, Serialisierung o. ä.). `inventory/querschnitt.md` wurde daher nicht angelegt.
- Enums: keine relevanten Enums im Bereich. `inventory/enums.md` wurde nicht angelegt.

## Details

- [Datenmodell](inventory/models.md) – `ProfileModel`, `UpdateProfileRequest`, `UserProfileDto`, `RegisterRequest`, `RegisterModel` (Register-Seite), Entity `User`, Admin-Nachbarbereich.
- [Logik](inventory/logic.md) – `UserProfileViewModel`, `UserService` (`RegisterAsync`, `UpdateProfileAsync`, `ChangePasswordAsync`), Aufrufer in `UsersController` und `AuthController`/`AdminUsersController`.
- [Interfaces](inventory/interfaces.md) – `IUserService`, `IStringLocalizer<UiStrings>`-Verwendung.
- [UI, Ressourcen und Lokalisierung](inventory/ui.md) – `UserProfile.razor`, `Register.razor`, `UiStrings.resx`, Schlüsselübersicht.
- [Tests](inventory/tests.md) – Test-Ausgangszustand, Testläufe, Testlücken, betroffene Tests, Testklassen.
  - Rohnachweise: [baseline-rezepte-tests.log](inventory/test-results/baseline-rezepte-tests.log), [baseline-rezepte-tests.trx](inventory/test-results/baseline-rezepte-tests.trx), [baseline-browser-tests.log](inventory/test-results/baseline-browser-tests.log), [dotnet-info.txt](inventory/test-results/dotnet-info.txt).

Nicht angelegt (kein Inhalt): `enums.md`, `querschnitt.md`.
