# UI, Ressourcen und Lokalisierung – Bestandsaufnahme

Stand: Commit `9cc7651`, siehe [Test-Ausgangszustand](tests.md).

## Profilkomponente `UserProfile.razor`
Datei: `Rezepte.Web/Components/Settings/UserProfile.razor` (eingebunden über `@inject UserProfileViewModel Vm`, Zeile 4)

- Meldungsanzeige: `@Vm.Message` in `alert-danger`/`alert-success` (Zeile 16–19). Die Komponente gibt die Texte des ViewModels unverändert aus.
- Profil-Formular: `EditForm Model="@Vm.Profile" OnValidSubmit="SaveProfileAsync" FormName="profile"` (Zeile 28), `DataAnnotationsValidator` (Zeile 29), `ValidationSummary` (Zeile 30).
- E-Mail-Feld: `InputText id="Email"` gebunden an `Vm.Profile.Email` (Zeile 43–44), `ValidationMessage For="Vm.Profile.Email"` (Zeile 45). Label `E-Mail` hart codiert (Zeile 42).
- Speichern-Button: `Speichern` hart codiert (Zeile 49). Hinweistext hart codiert (Zeile 52).
- Passwort-Formular: `EditForm Model="@Vm.Password" OnValidSubmit="ChangePasswordAsync" FormName="changePassword"` (Zeile 65). Labels und Buttons über `Localizer` (Zeile 62, 70, 75, 80, 86).
- Überschrift `Profil` hart codiert (Zeile 25); Label `Benutzername` hart codiert (Zeile 35).
- Lokalisierte Schlüssel in der Komponente: `LoadingProfile` (Zeile 12), `ChangePassword` (62, 86), `CurrentPassword` (70), `NewPassword` (75), `ConfirmNewPassword` (80), `LoginToManageProfile` (96).

Die clientseitige Validierung (`DataAnnotationsValidator`) verhindert `OnValidSubmit`, wenn `[EmailAddress]` bei `""` anschlägt. Die Meldung `The Email field is not a valid e-mail address.` stammt aus dem Framework-Attribut `[EmailAddress]`; eine Suche nach dem Literal in `*.cs`, `*.razor`, `*.resx` und `*.json` (ohne `bin/`, `obj/`) ergab keinen Treffer im Projekt.

## Registrierungsseite `Register.razor`
Datei: `Rezepte.Web/Components/Pages/Register.razor`
- Label E-Mail: `@Localizer["EmailOptional"]` (Zeile 22) → Ressourcenschlüssel `EmailOptional` = „E-Mail (optional)“.
- Input `#register-email` (Zeile 23), `name="Email"`, `autocomplete="email"`.
- `DataAnnotationsValidator` vorhanden (Zeile 14), Modell `RegisterModel` ohne Attribute für `Email` (siehe [Datenmodell](models.md)).
- Der Formular-Action ist `api/auth/register` (Zeile 13).

## Settings-Vorbild für lokalisierte Erfolgsmeldung
Datei: `Rezepte.Web/Components/Settings/ShareLinkSettings.razor` (Zeile 91): `successMessage = Localizer["ShareLinkValiditySaved"];` – die Komponente setzt die lokalisierte Erfolgsmeldung selbst, nicht über ein ViewModel.

## Ressourcen
- `Rezepte.Web/Resources/UiStrings.cs`: leere Marker-Klasse `public class UiStrings { }` (Zeile 6–8).
- `Rezepte.Web/Resources/UiStrings.resx`: 354 `<data>`-Einträge; einzige Ressourcendatei (keine culture-spezifischen Varianten wie `.de.resx` gefunden). Werte sind deutsch.

Relevante vorhandene Schlüssel:

| Schlüssel | Zeile | Wert |
|-----------|-------|------|
| `Profile` | 101 | `Profil` |
| `EmailOptional` | 113 | `E-Mail (optional)` |
| `LoadingProfile` | 257 | `Lade Profil…` |
| `ChangePassword` | 258 | `Passwort ändern` |
| `CurrentPassword` | 259 | `Aktuelles Passwort` |
| `NewPassword` | 260 | `Neues Passwort` |
| `ConfirmNewPassword` | 261 | `Neues Passwort bestätigen` |
| `LoginToManageProfile` | 262 | `Bitte anmelden, um das Profil zu verwalten.` |

Nicht vorhanden in `UiStrings.resx` (Suche per `grep`): `Profile saved`, `Profil gespeichert`, `Password changed`, `Passwort geändert`, sowie Schlüssel für eine E-Mail-Validierungsmeldung.

## Hart codierte Texte im Profilbereich (Übersicht, Quelle: `UserProfileViewModel.cs`)
- Erfolg: `"Profile saved."` (Zeile 135), `"Password changed."` (Zeile 177).
- Fehler: `"Not signed in."` (73), `"Profile could not be loaded."` (78, 101), `"User not found."` (86), `"Profile could not be saved."` (125, 141), `"The new passwords do not match."` (158), `"Password could not be changed."` (169, 183).
- Server-Fehlertext (nicht lokalisiert): `"The email address is invalid."` in `Rezepte.Web/Services/UserService.cs` (Zeile 225).

## Querschnitt-Hinweis
`AGENTS.md` (Ausnahme A17, Zeile 56) nennt `UserProfileViewModel` ausdrücklich als Fundort fest eingetragener Anwendertexte (Stand Commit `890af6b`).

Zurück zur [Hauptübersicht](../inventory.md).
