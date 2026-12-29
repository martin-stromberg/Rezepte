# Datenmodell – Bestandsaufnahme

Stand: Commit `9cc7651`, siehe [Test-Ausgangszustand](tests.md).

## `UserProfileViewModel.ProfileModel`
Datei: `Rezepte.Web/ViewModels/UserProfileViewModel.cs` (verschachtelt, Zeilen 214–233)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `string` | Benutzer-ID, Default `string.Empty`; wird in `LoadAsync` gesetzt (Zeile 91). |
| `Username` | `string?` | Mit `[Required]` (Zeile 224–225). |
| `Email` | `string?` | Default `string.Empty` (Zeile 232). Attribute `[EmailAddress]` (Zeile 230) und `[DataType(DataType.EmailAddress)]` (Zeile 231). Gebunden an `InputText` in `UserProfile.razor` (Zeile 43–44). |

Beobachtung (Fakt, verifiziert mit Wegwerfprojekt unter dem Scratchpad): `EmailAddressAttribute.IsValid` liefert für `null` → `true`, für `""` → `false`, für `"   "` → `false`, für `"a@b.de"` → `true`, für `"kein-at"` → `false`. Das Modell hält leere Werte als `""`, daher schlägt die Blazor-DataAnnotations-Validierung bei leerem Feld an.

## `UpdateProfileRequest` (Record)
Datei: `Rezepte.Web/Dtos/UserDtos.cs` (Zeilen 24–27)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Username` | `string` | Mit `[Required]` (Parameter-Attribut). |
| `Email` | `string?` | Nullable; Parameter-Attribut `[EmailAddress]` (Zeile 26). Wird von `UsersController.UpdateMe` über `ModelState` geprüft. |

Der Client sendet bei leerem oder Whitespace-Feld `null` (siehe `UserProfileViewModel.SaveProfileAsync`, Zeile 120–121), der Server wird also praktisch nie mit `""` aufgerufen.

## `UserProfileDto` (Record) – Antwort von `GET/PUT api/users/me`
Datei: `Rezepte.Web/Dtos/UserDtos.cs` (Zeilen 12–16)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Id` | `string` | Benutzer-ID. |
| `Username` | `string` | Benutzername. |
| `Email` | `string?` | E-Mail; kann `null` sein. Der Client setzt bei `null` `string.Empty` (Zeile 93 und 133). |

## `RegisterRequest` (Record) – Registrierung
Datei: `Rezepte.Web/Dtos/AuthDtos.cs` (Zeilen 13–18)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Email` | `string?` | Parameter-Attribut `[EmailAddress]` (Zeile 14). Wird im Registrierungsablauf nicht an den Service übergeben (siehe [Logik](logic.md), `AuthController`). |
| `Username` | `string` | `[Required]`. |
| `Password` | `string` | `[Required, MinLength(6)]`. |
| `CreateDemoData` | `bool` | Default `false`. |

## `AuthResponse` (Record)
Datei: `Rezepte.Web/Dtos/AuthDtos.cs` (Zeilen 27–31) – `Email` als `string?`, nur Referenz.

## `RegisterModel` (private Klasse der Seite)
Datei: `Rezepte.Web/Components/Pages/Register.razor` (Zeilen 54–59)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Username` | `string` | Ohne Attribute. |
| `Email` | `string?` | **Ohne Attribute** (kein `[EmailAddress]`, kein `[Required]`). Gebunden an `#register-email` (Zeile 23). |
| `Password` | `string` | Ohne Attribute. |
| `CreateDemoData` | `bool` | Ohne Attribute. |

Die Seite nutzt `DataAnnotationsValidator` (Zeile 14), aber das Modell enthält keine Validierungsattribute für `Email`.

## `User` (Entity)
Datei: `Rezepte.Web/Entities/User.cs` (Zeile 20)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Email` | `string` | Default `string.Empty`, nicht nullable. Nur Schreibzugriff aus `UserService.UpdateProfileAsync` (Zeile 236) und einer weiteren Methode (Zeile 294). |

## `User` (Record, Service-Ergebnis)
Datei: `Rezepte.Web/Services/UserService.cs` (Zeile 22) – `Email` als `string` (nicht nullable); Dokumentation „E-mail address (optional)“ (Zeile 17).

## `UserAdminViewModel.NewUserModel` (Nachbarbereich, nicht Teil der Anforderung)
Datei: `Rezepte.Web/ViewModels/UserAdminViewModel.cs` (Klasse ab Zeile 238)

| Eigenschaft | Typ | Beschreibung / Zweck |
|-------------|-----|----------------------|
| `Username` | `string` | `[Required]` (Zeile 247). |
| `Email` | `string?` | `[EmailAddress]` (Zeile 248), Default nicht gesetzt (`null`). |

Zur Admin-Anlage wird `NewUser.Email` in `CreateUserAsync` (Zeile 109–110) zu `null` normalisiert, wenn leer oder Whitespace.

## `UserAdminViewModel.UserRow` (Nachbarbereich)
Datei: `Rezepte.Web/ViewModels/UserAdminViewModel.cs` (Zeile 215 ff.) – `Email` als `string?` ohne Attribut (Zeile 228).

## `ChangePasswordRequest` (Record) und `PasswordModel`
- `ChangePasswordRequest`: `Rezepte.Web/Dtos/UserDtos.cs` (Zeilen 35–38), `CurrentPassword` `[Required]`, `NewPassword` `[Required, MinLength(6)]`.
- `PasswordModel`: `Rezepte.Web/ViewModels/UserProfileViewModel.cs` (Zeilen 238–257), gleiche Attribute, Felder initialisiert mit `string.Empty`. Nicht Teil der E-Mail-Thematik.

Zurück zur [Hauptübersicht](../inventory.md).
