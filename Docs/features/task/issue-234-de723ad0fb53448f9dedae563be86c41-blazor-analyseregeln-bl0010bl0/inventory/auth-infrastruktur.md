# Auth-Infrastruktur und Cascading Authentication State

Relevant für die BL0013-Bereinigung (Umstellung der 9 Komponenten-Fundstellen auf
`[CascadingParameter] Task<AuthenticationState>` bzw. `<AuthorizeView>`).

## Cascading-Wrapper — existiert

- `Rezepte.Web/Components/App.razor` **Zeilen 34–36**:
  `<CascadingAuthenticationState>` umschließt `<Routes />`. Damit ist
  `Task<AuthenticationState>` als `[CascadingParameter]` für alle gerouteten
  Komponenten und deren Nachfahren (inkl. der Dialog-Komponenten
  `CalendarEventDialog`, `AddRecipeToShoppingListDialog`, `ImageCropper`,
  `CreateRecipeDialog`, die innerhalb von Pages gerendert werden) verfügbar.
- `Rezepte.Web/Components/Routes.razor`: `<Router>` mit
  `<AuthorizeRouteView>` (Zeilen 6–10), `NotAuthorized` → `<RedirectToLogin />`.
- `Rezepte.Web/Components/Pages/Settings.razor` Zeilen 12–51 und
  `Components/Settings/UserProfile.razor` Zeilen 8–99: lokale, zusätzlich
  verschachtelte `<CascadingAuthenticationState>`-Wrapper um `<AuthorizeView>`
  (redundant zur App-Hülle, aber vorhandenes Muster).
- `<AuthorizeView>`-Verwendungen: `Layout/MainLayout.razor` Zeilen 45–84
  (zeigt `context.User.Identity?.Name`), `Pages/Settings.razor`,
  `Settings/UserProfile.razor` (`Context="authState"`).

## AuthenticationStateProvider-Registrierung

- **Kein** expliziter `AddCascadingAuthenticationState()`-Aufruf und **kein**
  eigener `AuthenticationStateProvider` im Repo (Verifizierung per grep über
  `Rezepte.Web`).
- `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` Zeilen 50–57:
  `services.AddRazorComponents().AddInteractiveServerComponents(...)` — liefert
  den Framework-Default (`ServerAuthenticationStateProvider` für interaktive
  Circuits). Zeile 142: `services.AddAuthorization()`.
- `Rezepte.Web/Program.cs`: `app.UseAuthentication()` / `app.UseAuthorization()`
  (Zeilen 127–128), `app.MapRazorComponents<App>().AddInteractiveServerRenderMode()`
  (Zeilen 143–144). Cookie-Auth (`rezepte.auth`, LoginPath `/login`,
  8 h Sliding Expiration) + JWT-Bearer für `/api` (ServiceCollectionExtensions
  Zeilen 93–140).
- Alle betroffenen Komponenten laufen mit `@rendermode InteractiveServer`
  (verifiziert in den betroffenen Dateien). Prerendering ist damit im
  Default-Pfad aktiv — `<CascadingAuthenticationState>` in `App.razor`
  beliefert `[CascadingParameter] Task<AuthenticationState>` auch während des
  Prerender (Bestandteile `AuthorizeRouteView`/`AuthorizeView` funktionieren
  heute bereits auf diesem Weg).

## Verbraucher des AuthenticationStateProvider

| Verbraucher | Art | Zugriff |
|-------------|-----|---------|
| 9 Razor-Komponenten (siehe warnungen.md) | `@inject AuthenticationStateProvider AuthStateProvider` + `GetAuthenticationStateAsync()` | userId-/isAdmin-Ableitung je Aufruf |
| `Services/CircuitAuthHandler.cs` (Zeilen 11–64) | Scoped `DelegatingHandler` für `ApiClient` | Primär `IHttpContextAccessor.HttpContext.User`; Fallback (Zeile 41) `GetAuthenticationStateAsync()`, wenn HttpContext.User nicht authentifiziert. Erzeugt/cacht JWT via `ITokenService`. |
| `ViewModels/SettingsViewModel.cs` (Zeilen 52–76) | Scoped ViewModel | `InitializeAsync` (Zeile 74) setzt `IsAdmin`; einziger Aufrufer: `Settings.razor` `OnInitializedAsync` Zeile 59 |

`CircuitAuthHandler`-Registrierung: `ServiceCollectionExtensions.cs` Zeile 151
(scoped) und Verdrahtung in die `ApiClient`-Pipeline Zeilen 158–170.
Bestandstests dazu: `Rezepte.Tests/Services/CircuitAuthHandlerTests.cs`
(4 Facts, inkl. Fallback-Pfad).

## bUnit-Auth-Muster (für Komponententests)

`Rezepte.Tests/Components/RecipeSearchComponentTests.cs` nutzt
`_context.AddAuthorization()` (bUnit `TestAuthorizationContext`) mit
`auth.SetAuthorized("testuser")` / `SetNotAuthorized()` (Zeilen 87, 297–300).
Das stellt den `AuthenticationStateProvider` und den Cascading-Wert in Tests
bereit — bei Umstellung auf `[CascadingParameter]` weiterhin kompatibel.
