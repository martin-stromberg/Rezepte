# Interfaces – Bestandsaufnahme

Stand: Commit `9cc7651`, siehe [Test-Ausgangszustand](tests.md).

## `IUserService`
Datei: `Rezepte.Web/Services/UserService.cs` (Interface ab Zeile 27; Implementierung `UserService` in derselben Datei, siehe Ausnahme A3 in `AGENTS.md`)

| Methode | Parameter | Rückgabewert | Zweck |
|---------|-----------|--------------|-------|
| `RegisterAsync` | `string username, string password, bool createDemoData, CancellationToken ct` (Zeile 37) | `Task<(bool ok, string? error, User? user)>` | Registrierung; **kein E-Mail-Parameter**. |
| `UpdateProfileAsync` | `string id, string? username, string? email, CancellationToken ct` (Zeile 79) | `Task<(bool ok, string? error, User? user)>` | Profil aktualisieren; `email` ist `string?`. |
| `ChangePasswordAsync` | `string id, string currentPassword, string newPassword, CancellationToken ct` | `Task<(bool ok, string? error)>` | Passwortwechsel mit Session-Invalidierung. |
| `LoginAsync` | `string username, string password, CancellationToken ct` | `Task<User?>` | Anmeldung. |
| `FindByUsernameAsync` | `string username, CancellationToken ct` | `Task<User?>` | Lesezugriff. |
| `HasAnyUsersAsync` | `CancellationToken ct` | `Task<bool>` | Lesezugriff. |
| `GetByIdAsync` | `string id, CancellationToken ct` | `Task<User?>` | Lesezugriff. |

Die Signatur von `RegisterAsync` enthält keinen E-Mail-Parameter (Fakt, bestätigt in `Rezepte.Tests/Controllers/AuthControllerTests.cs`, dort mit Mock-Aufrufen `RegisterAsync("alice", "password123", true, ...)` – ohne E-Mail).

## `IUsernameValidator` (Abhängigkeit von `UserService`)
Datei: nicht im Detail geprüft; wird in `UpdateProfileAsync` (Zeile 218) und `RegisterAsync` (Zeile 139) als `Validate(string)` mit Ergebnis `IsValid` / `ErrorMessage` verwendet. Keine Änderung vorgesehen (laut Anforderung).

## `IStringLocalizer<UiStrings>` (Framework-Interface, Verwendung im Projekt)
Kein eigenes Projekt-Interface. Verwendung:
- In Razor-Komponenten per `@inject IStringLocalizer<UiStrings> Localizer` (u. a. `Components/Settings/UserProfile.razor` Zeile 5, `Components/Pages/Register.razor` Zeile 3, `Components/Settings/ShareLinkSettings.razor`).
- Eine Verwendung in einer ViewModel-Klasse existiert im Projekt nicht (Suche: `IStringLocalizer` nur in `.razor`-Dateien; die Klasse `UserProfileViewModel` injiziert es nicht).
- Registrierung: `builder.Services.AddLocalization();` in `Rezepte.Web/Program.cs` (Zeile 72). Keine Culture-Konfiguration (`UseRequestLocalization`, `DefaultThreadCurrentCulture`) im Projekt gefunden.

Zurück zur [Hauptübersicht](../inventory.md).
