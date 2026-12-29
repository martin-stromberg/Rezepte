# Logik – Bestandsaufnahme

Stand: Commit `9cc7651`, siehe [Test-Ausgangszustand](tests.md).

## `UserProfileViewModel`
Datei: `Rezepte.Web/ViewModels/UserProfileViewModel.cs`
Konstruktor (Zeile 54): `UserProfileViewModel(ApiClient apiClient, ILogger<UserProfileViewModel> logger)` – **kein** `IStringLocalizer<UiStrings>` injiziert. Registrierung als Scoped-Service in `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` (Zeile 330).

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `LoadAsync(CancellationToken)` | public | `GET api/users/me`; setzt `Profile.Id`, `Username`, `Email` (`me.Email ?? string.Empty`, Zeile 93). Fehlertexte hart codiert (Zeilen 73, 78, 86, 101). |
| `SaveProfileAsync(CancellationToken)` | public | Trimmt `Username`; leert `Email` bei Whitespace zu `null` (Zeile 120); `PUT api/users/me`; bei Erfolg `Ok("Profile saved.")` (Zeile 135, hart codiert). Fehlertexte `"Profile could not be saved."` (Zeile 125, 141). Der Aufruf erfolgt ohne DataAnnotations-Prüfung (diese greift nur über `EditForm`). |
| `ChangePasswordAsync(CancellationToken)` | public | Prüft Bestätigung (Zeile 156–160, `"The new passwords do not match."`); `POST api/users/me/change-password`; bei Erfolg `Ok("Password changed.")` (Zeile 177, hart codiert). Fehlertexte Zeilen 169, 183. |
| `ReadErrorAsync(HttpResponseMessage)` | private | Liest `message` aus JSON-Fehlerantwort (Zeile 191–204). |
| `Ok(string?)`, `Fail(string)`, `ResetMessage()`, `Notify()` | private | Setzen `IsError`/`Message` und lösen `OnChange` aus (Zeile 206–209). |

Eigenschaften: `IsLoading`, `IsBusy`, `IsError`, `Message` (Zeile 24–36), `Profile` (`ProfileModel`, Zeile 42), `Password` (`PasswordModel`, Zeile 47).

Abonnierte Events: keine.
Publizierte Events: `OnChange` (Zeile 19), ausgelöst über `Notify()`; abonniert in `UserProfile.razor` (`Vm.OnChange += StateHasChanged`, siehe [UI](ui.md)).

## `UserService`
Datei: `Rezepte.Web/Services/UserService.cs` (Klasse ab Zeile 127; Primär-Konstruktor mit `RezepteDbContext`, `IUsernameValidator`, `IBackgroundJobQueue`, `IUserSessionValidator`)

| Methode | Sichtbarkeit | Kurzbeschreibung |
|---------|-------------|------------------|
| `RegisterAsync(string username, string password, bool createDemoData, CancellationToken ct)` | public | Legt Benutzer an (Zeile 136–165). **Kein E-Mail-Parameter.** Entity-Feld `Email` wird nicht gesetzt (Default `string.Empty`). Ggf. Demo-Daten-Job in die Warteschlange. |
| `LoginAsync(...)` | public | Anmeldung, Rehash bei Bedarf (Zeile 170–189). Keine E-Mail-Relevanz. |
| `FindByUsernameAsync(...)`, `HasAnyUsersAsync(...)`, `GetByIdAsync(...)` | public | Lesezugriffe (Zeile 192–209). Geben `User` mit `Email` zurück. |
| `UpdateProfileAsync(string id, string? username, string? email, CancellationToken ct)` | public | Zeile 212–241. Ablauf: Benutzer laden (Zeile 214–215, `"User not found."`); Benutzername normalisieren und über `IUsernameValidator` prüfen (Zeile 217–220); **E-Mail-Prüfung nur bei nicht leerer Eingabe** `if (!string.IsNullOrWhiteSpace(email))` → `!email.Contains('@') || email.Length > 256` → `(false, "The email address is invalid.", null)` (Zeile 222–226, hart codiert, nicht lokalisiert); Benutzernamen-Eindeutigkeit (Zeile 228–233); `entity.Email = email ?? string.Empty;` (Zeile 236); `SaveChangesAsync`. |
| `ChangePasswordAsync(string id, string currentPassword, string newPassword, CancellationToken ct)` | public | Zeile 244–260. Fehlertexte Englisch, hart codiert (Zeile 247, 250, 253). Erhöht `SecurityVersion`, ruft `_sessions.Invalidate(id)`. |

Enthaltene Hilfslogik: `UserService` nutzt `MatchUser(entity)` (Mapping Entity → `User`-Record).

Aufrufer von `UpdateProfileAsync`:
- `Rezepte.Web/Controllers/UsersController.cs` (Zeile 62): `_users.UpdateProfileAsync(userId, dto.Username, dto.Email, ct)`. Vorher `ModelState.IsValid`-Prüfung (Zeile 59–60, Antwort `"Ungültige Eingaben."`); Fehlerfall Zeile 63–64 mit `error ?? "Profil konnte nicht aktualisiert werden."`.

Aufrufer von `RegisterAsync`:
- `Rezepte.Web/Controllers/AuthController.cs` (Zeile 95): `_userService.RegisterAsync(username, password, createDemoData, ct)` – übergibt `dto.Email` **nicht**.
- `Rezepte.Web/Controllers/AdminUsersController.cs` (Zeile 53): `_users.RegisterAsync(dto.Username, dto.Password, createDemoData: false, ct)` – übergibt ebenfalls keine E-Mail.

Weitere E-Mail-Stellen in `UserService`: Zeile 294 schreibt `entity.Email = email ?? string.Empty;` in einer weiteren Methode (Admin-Pfad, nicht im Detail geprüft).

## `UserAdminViewModel` (Nachbarbereich)
Datei: `Rezepte.Web/ViewModels/UserAdminViewModel.cs`. Normalisiert E-Mail bei der Anlage (Zeile 109–110: `string.IsNullOrWhiteSpace(emailRaw) ? null : emailRaw.Trim()`) und sendet `{ username, email, password, isAdmin }` (Zeile 117). Das Modell `NewUserModel` trägt `[EmailAddress]` (Zeile 248). Nicht Teil der Anforderung.

## Registrierungsseite (Client)
Datei: `Rezepte.Web/Components/Pages/Register.razor`. Browser-Form-Post an `api/auth/register` (`EditForm Action="api/auth/register"`, Zeile 13). Keine C#-Logik für E-Mail außer Binding.

Zurück zur [Hauptübersicht](../inventory.md).
