# Autorisierung im interaktiven Server-Modus

## Hintergrund

Die Blazor-Server-Anwendung läuft im interaktiven Server-Modus. Jede Seite wird beim ersten Laden zweimal initialisiert:

1. Während des Server-Prerenderings existiert ein `HttpContext`, und der `IHttpContextAccessor` enthält den authentifizierten Benutzer.
2. Nach Abschluss des Prerenderings wird ein Blazor-Circuit aufgebaut. Ab diesem Zeitpunkt steht kein `HttpContext` mehr zur Verfügung; der Benutzer ist aber über `AuthenticationStateProvider` erreichbar.

## Lösung

Das Setzen des `Authorization`-Headers für interne API-Aufrufe erfolgt zentral im `CircuitAuthHandler`. Der Handler setzt den JWT-Token aus dem `HttpContext` (Prerendering) oder, falls dieser nicht vorhanden ist, aus dem `AuthenticationStateProvider` (Circuit).

## Authentifizierungszustand in Komponenten

Komponenten beziehen den `AuthenticationState` über `[CascadingParameter] Task<AuthenticationState>` statt über direkte Aufrufe von `AuthenticationStateProvider.GetAuthenticationStateAsync()`. Die Belieferung erfolgt zweistufig:

- `<CascadingAuthenticationState>` in `Rezepte.Web/Components/App.razor` deckt den statischen SSR-Baum ab.
- `services.AddCascadingAuthenticationState()` in `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` stellt `Task<AuthenticationState>` zusätzlich als DI-Cascading-Value bereit, damit interaktive Server-Circuits ihn über die Render-Mode-Grenze hinweg empfangen.

Zwei Aufrufer ohne Cascading-Zugriff nutzen `GetAuthenticationStateAsync()` weiterhin direkt — mit punktuell begründeter `#pragma`-Unterdrückung der Analyseregel BL0013: `CircuitAuthHandler` (`DelegatingHandler` außerhalb der Komponentenhierarchie; der Provider-Aufruf ist der gewollte Circuit-Fallback) und `SettingsViewModel` (ViewModels können keinen `[CascadingParameter]` empfangen).

## Relevante Dateien

- `Rezepte.Web/Services/CircuitAuthHandler.cs` — `DelegatingHandler`, der `Authorization: Bearer <token>` an jede API-Anfrage anhängt
- `Rezepte.Web/Security/JwtSigningKeyProvider.cs` — löst `Jwt:Key`/`Jwt:Issuer`/`Jwt:Audience`/`Jwt:LifetimeMinutes` auf und leitet den Signaturschlüssel für die API-Tokens ab; `Jwt:LifetimeMinutes` bestimmt die Lebensdauer ausgestellter Tokens (`exp`-Claim und Cache-TTL, Standard: 480 Minuten)
- `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs` — Registrierung des scoped `ApiClient` mit `CircuitAuthHandler` sowie `AddCascadingAuthenticationState()`
- `Rezepte.Web/Components/App.razor` — `<CascadingAuthenticationState>`-Wrapper um den Routing-Baum
- `Rezepte.Web/Services/ApiClient.cs` — typed `HttpClient`, der den Handler nutzt

## Hinweise für Betrieb

- Der `ApiClient` ist ein scoped Service und folgt dem Circuit-/Request-Lebenszyklus.
- `Rezepte.Web/Services/ApiAuthHandler.cs` ist nicht mehr in Verwendung; stattdessen wird `CircuitAuthHandler` eingesetzt.
- Der JWT-Signierschlüssel wird ausschließlich über die Konfiguration (`Jwt:Key` bzw. Umgebungsvariable `Jwt__Key`) bereitgestellt; es gibt keinen im Code hinterlegten Ersatzschlüssel, und außerhalb der Entwicklungsumgebung startet die Anwendung ohne gültigen Wert nicht. Erzeugung und Rotation (Austausch des Werts + Neustart, sofortige Invalidierung aller Alt-Tokens) sind in `Docs/install.md` im Abschnitt „JWT-Signierschlüssel rotieren" beschrieben.
