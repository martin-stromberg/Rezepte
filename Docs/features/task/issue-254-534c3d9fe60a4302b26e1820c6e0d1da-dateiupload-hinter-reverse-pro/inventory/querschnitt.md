# Querschnitt: URL-/Pfadaufbau, `PathBase` und HTTP-Self-Calls

Diese Datei erfasst den projektweiten Ist-Zustand der Konvention, über die server- und browserseitige URLs erzeugt und aufgelöst werden. Sie entstand durch Volltextsuche nach `PathBase`, `BaseUri`, root-absoluten Pfaden, `HttpClient`-Erzeugung, `fetch`/XHR, `NavigateTo` und `ApiClient`-Aufrufen. Die unbearbeiteten Suchprotokolle liegen in [url-pathbase-search.txt](url-pathbase-search.txt), [browser-navigation-url-search.txt](browser-navigation-url-search.txt), [http-client-additional-search.txt](http-client-additional-search.txt), [self-call-search.txt](self-call-search.txt) und [self-call-usages-exhaustive.txt](self-call-usages-exhaustive.txt).

## Zentrale Konvention im Ist-Zustand

1. `Program.cs:84-94` aktiviert optional `UsePathBase(pathBase)` aus dem Konfigurationsschlüssel `PathBase`. Diese Middleware ist vor Forwarded Headers, Logging, Static Files, Authentication, Routing/Endpoints und der Redirect-Middleware registriert. Die Anwendung erwartet damit den vollen externen Pfad und entfernt das Präfix selbst.
2. `Docs/install.md:253-255` sowie `Docs/install.md:291-299` dokumentieren denselben Betrieb: Caddy darf nicht strippen (`handle`, kein `handle_path`), `PathBase=/rezepte` wird als Umgebungsvariable gesetzt, `Host` bleibt erhalten und `X-Forwarded-Proto`/`X-Forwarded-For` werden verwendet.
3. Als gemeldete Produktivumgebung ist in `requirement.md:72-86` festgehalten: Caddy `v2.11.9`, exakte Weiterleitung `/rezepte` → `/rezepte/` per 308, `handle /rezepte* { reverse_proxy localhost:5004 }`, kein proxy-seitiges Stripping und keine Request-Size-/Timeout-Directives. Das ist eine Melderangabe aus dem Issue, keine in diesem Repository verifizierbare Infrastrukturdatei.
4. `Program.cs:101-107` verarbeitet nur `X-Forwarded-Proto` und `X-Forwarded-For` von Loopback-Proxys; `X-Forwarded-Host` ist nicht Teil der Konfiguration.
5. `Rezepte.Web/Components/App.razor:9` rendert `<base href>` aus `HttpContext.Request.PathBase` plus `/`. Relative Browser-URLs und relative `fetch`-URLs werden dadurch unterhalb des Pfadpräfix aufgelöst.
6. `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:160-176` erzeugt den serverseitigen scoped `ApiClient` mit `BaseAddress = new Uri(nav.BaseUri)`. Alle relativ übergebenen `api/...`-Pfade des Blazor-Servers werden daher nicht in-process ausgeführt, sondern als HTTP-Self-Call gegen die vom `NavigationManager` gelieferte Basis-URI gesendet. Es erfolgt keine interne Umschreibung auf die Loopback-Kestrel-Adresse; im dokumentierten Setup ist das grundsätzlich erneut der öffentliche Proxy-Hostname inklusive Pfadpräfix.
7. Dieselbe Datei erzeugt in Zeilen 178-188 zusätzlich einen scoped Default-`HttpClient` mit eigenem Cookie-Container und ebenfalls `nav.BaseUri`.
8. Die API-Routen selbst sind ohne Pfadpräfix deklariert (z. B. `CookbooksController.cs:21` `api/[controller]`). Durch die frühe `UsePathBase`-Registrierung sehen Routing, `StartsWithSegments("/api")`-Prüfungen und Controller den bereits verkürzten `Request.Path`.
9. Es existiert keine produktive Kestrel-/FormOptions-Konfiguration in `appsettings.json` oder `Program.cs`. Upload-Limits sind nur endpoint-lokal per `[RequestSizeLimit]` und `[RequestFormLimits]` vorhanden (`CookbooksController.cs:228-229`, `:510-511`, `:550-551`; `AdminExportsController.cs:91-92`).

Auflösungsbeispiel der serverseitigen Konvention: Bei `NavigationManager.BaseUri = https://example.com/rezepte/` wird der relative Pfad `api/cookbooks/import-session/start-file` zu `https://example.com/rezepte/api/cookbooks/import-session/start-file`; ein root-absoluter Pfad `/api/...` würde dagegen das Präfix verlieren. Genau dieser Unterschied ist der Grund für die projektweite Konvention relativer API-Pfade.

## Direkte `PathBase`-Verwendungen

| Fundstelle | Aktuelle Umsetzung | Zugehörige Funktion |
|-----------|--------------------|---------------------|
| `Rezepte.Tests/Components/RecipeSearchComponentTests.cs:23` | `private readonly PathBaseNavigationManager _navigationManager;` | `Klassenfeld der Testklasse` |
| `Rezepte.Tests/Components/RecipeSearchComponentTests.cs:30` | `_navigationManager = new PathBaseNavigationManager("http://localhost/sub/", _context);` | `RecipeSearchComponentTests()` |
| `Rezepte.Tests/Components/RecipeSearchComponentTests.cs:324` | `private sealed class PathBaseNavigationManager : NavigationManager` | `Typdeklaration PathBaseNavigationManager` |
| `Rezepte.Tests/Components/RecipeSearchComponentTests.cs:328` | `public PathBaseNavigationManager(string baseUri, BunitContext testContext)` | `PathBaseNavigationManager()` |
| `Rezepte.Web/Components/App.razor:9` | `<base href="@((HttpContext?.Request.PathBase.Value ?? string.Empty) + "/")" />` | `Razor-Markup/top-level` |
| `Rezepte.Web/Components/Pages/RecipeSearch.razor:23` | `PathBase intact.` | `Razor-Markup/top-level` |
| `Rezepte.Web/Controllers/AuthController.cs:108` | `return LocalRedirect($"{Request.PathBase}/register?error={Uri.EscapeDataString(message)}");` | `RedirectToRegisterError()` |
| `Rezepte.Web/Controllers/AuthController.cs:92` | `return LocalRedirect(Request.PathBase + "/login");` | `Register()` |
| `Rezepte.Web/Controllers/SecurityTxtController.cs:66` | `: $"{Request.Scheme}://{Request.Host}{Request.PathBase}{canonicalPath}";` | `GetSecurityHtml()` |
| `Rezepte.Web/Controllers/SessionController.cs:35` | `return LocalRedirect(Request.PathBase + "/login?error=1");` | `Login()` |
| `Rezepte.Web/Controllers/SessionController.cs:59` | `return LocalRedirect(Request.PathBase + (string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl));` | `Login()` |
| `Rezepte.Web/Controllers/SessionController.cs:73` | `return LocalRedirect(Request.PathBase + (string.IsNullOrWhiteSpace(returnUrl) ? "/login" : returnUrl));` | `Logout()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:54` | `context.Response.Redirect(context.Request.PathBase + "/register");` | `RedirectToRegistration()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:71` | `context.Response.Redirect(context.Request.PathBase + "/login");` | `RedirectToLogin()` |
| `Rezepte.Web/Program.cs:84` | `// Optional PathBase support for deployments that put this application behind a reverse` | `top-level startup/Pipeline-Registrierung` |
| `Rezepte.Web/Program.cs:86` | `// domain/subdomain root. Configured via the "PathBase" configuration key; defaults to` | `top-level startup/Pipeline-Registrierung` |
| `Rezepte.Web/Program.cs:90` | `var pathBase = app.Configuration["PathBase"];` | `top-level startup/Pipeline-Registrierung` |
| `Rezepte.Web/Program.cs:93` | `app.UsePathBase(pathBase);` | `top-level startup/Pipeline-Registrierung` |

## `NavigationManager.BaseUri` / absolute URI-Erzeugung

| Fundstelle | Aktuelle Umsetzung | Zugehörige Funktion |
|-----------|--------------------|---------------------|
| `Rezepte.Web/Components/Shared/ShareRecipeDialog.razor:98` | `shareUrl = Nav.ToAbsoluteUri($"share/{result.Token}").ToString();` | `CreateLinkAsync()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:173` | `BaseAddress = new Uri(nav.BaseUri)` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:187` | `{ BaseAddress = new Uri(nav.BaseUri) };` | `AddRezepteServices()` |
| `Rezepte.Web/Services/ApiClient.cs:29` | `Http.BaseAddress = new Uri(nav.BaseUri);` | `ApiClient()` |

## Root-absolute Pfade und pfadbezogene Prüfungen

Die folgenden Fundstellen enthalten root-absolute Pfadliterale oder feste `/api`-/Routenprüfungen. Nicht jede Zeile ist eine ausgehende URL: `@page`-Attribute und `[HttpGet]`-Routen sind serverseitige Routentemplates bzw. Pfadprüfungen nach bereits angewendeter `UsePathBase`-Middleware.

| Fundstelle | Aktuelle Umsetzung | Zugehörige Funktion |
|-----------|--------------------|---------------------|
| `Rezepte.Web/Components/Pages/Error.razor:1` | `@page "/Error"` | `Razor-Markup/top-level` |
| `Rezepte.Web/Components/Pages/Login.razor:1` | `@page "/login"` | `Razor-Markup/top-level` |
| `Rezepte.Web/Components/Pages/Register.razor:1` | `@page "/register"` | `Razor-Markup/top-level` |
| `Rezepte.Web/Components/Pages/SharedRecipePage.razor:1` | `@page "/share/{Token}"` | `Razor-Markup/top-level` |
| `Rezepte.Web/Components/Pages/SharedRecipePage.razor:2` | `@page "/share/{Token}/sidedish/{RecipeId}"` | `Razor-Markup/top-level` |
| `Rezepte.Web/Controllers/AuthController.cs:92` | `return LocalRedirect(Request.PathBase + "/login");` | `Register()` |
| `Rezepte.Web/Controllers/SecurityTxtController.cs:32` | `[HttpGet("/security.txt")]` | `GetSecurityTxt()` |
| `Rezepte.Web/Controllers/SecurityTxtController.cs:35` | `RenderIfEnabledAsync(ct, _renderer.RenderPlainText, "text/plain; charset=utf-8", "/security.txt");` | `GetSecurityTxt()` |
| `Rezepte.Web/Controllers/SessionController.cs:35` | `return LocalRedirect(Request.PathBase + "/login?error=1");` | `Login()` |
| `Rezepte.Web/Controllers/SessionController.cs:73` | `return LocalRedirect(Request.PathBase + (string.IsNullOrWhiteSpace(returnUrl) ? "/login" : returnUrl));` | `Logout()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:110` | `if (ctx.Request.Path.StartsWithSegments("/api"))` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:120` | `if (ctx.Request.Path.StartsWithSegments("/api"))` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:97` | `options.LoginPath = "/login";` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:98` | `options.LogoutPath = "/logout";` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:99` | `options.AccessDeniedPath = "/login";` | `AddRezepteServices()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:52` | `if (!path.Equals("/register", StringComparison.OrdinalIgnoreCase))` | `RedirectToRegistration()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:54` | `context.Response.Redirect(context.Request.PathBase + "/register");` | `RedirectToRegistration()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:68` | `if (!isAuthenticated && !path.Equals("/login", StringComparison.OrdinalIgnoreCase))` | `RedirectToLogin()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:71` | `context.Response.Redirect(context.Request.PathBase + "/login");` | `RedirectToLogin()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:82` | `if (path.Equals("/login", StringComparison.OrdinalIgnoreCase))` | `IsExcluded()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:86` | `if (path.Equals("/security.txt", StringComparison.OrdinalIgnoreCase) \|\|` | `IsExcluded()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:94` | `path.StartsWith("/share/", StringComparison.OrdinalIgnoreCase))` | `IsExcluded()` |
| `Rezepte.Web/Middleware/RedirectToRegisterMiddleware.cs:98` | `if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase) \|\|` | `IsExcluded()` |
| `Rezepte.Web/Program.cs:116` | `app.UseExceptionHandler("/Error", createScopeForErrors: true);` | `top-level startup/Pipeline-Registrierung` |
| `Rezepte.Web/Program.cs:134` | `app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/api"), branch =>` | `top-level startup/Pipeline-Registrierung` |

## `HttpClient`-Erzeugung

| Fundstelle | Aktuelle Umsetzung | Zugehörige Funktion |
|-----------|--------------------|---------------------|
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:160` | `services.AddHttpClient("ApiClient")` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:168` | `var inner = handlerFactory.CreateHandler("ApiClient");` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:171` | `var http = new HttpClient(authHandler, disposeHandler: true)` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:182` | `return new HttpClient(new HttpClientHandler()` | `AddRezepteServices()` |
| `Rezepte.Web/Extensions/ServiceCollectionExtensions.cs:219` | `services.AddHttpClient<IGitHubReleaseClient, GitHubReleaseClient>((sp, client) =>` | `AddRezepteServices()` |
| `Rezepte.Web/Services/Import/GeminiClient.cs:308` | `using var httpClient = new HttpClient();` | `ParseRecipe()` |
| `Rezepte.Web/Services/Import/GoogleQuotaClient.cs:25` | `_httpClient = new HttpClient();` | `GoogleQuotaClient()` |

## Browserseitige `fetch`/XHR-Aufrufe

| Fundstelle | Aktuelle Umsetzung | Zugehörige Funktion |
|-----------|--------------------|---------------------|
| `Rezepte.Web/wwwroot/js/auth.js:3` | `const res = await fetch('/api/session/login', {` | `window.auth.login()` |
| `Rezepte.Web/wwwroot/js/backupRestore.js:11` | `const tokenResp = await fetch('/api/session/token', { credentials: 'same-origin' });` | `window.backupRestore.uploadFileToApi()` |
| `Rezepte.Web/wwwroot/js/backupRestore.js:35` | `const resp = await fetch(resolvedUrl, {` | `window.backupRestore.uploadFileToApi()` |
| `Rezepte.Web/wwwroot/js/imageCropper.js:157` | `const resp = await fetch(uploadUrl, {` | `uploadCroppedBlob()` |

Zusatzbefunde zu diesen Fundstellen:

- `wwwroot/js/auth.js:3` nutzt root-absolut `'/api/session/login'`; ein solcher Pfad wird nicht durch `<base href>` unter `/rezepte` verschoben. Die Datei wird in `App.razor:46` geladen, aber ein statischer Aufruf von `auth.login` wurde bei der Suche nicht gefunden; das Login-Formular verwendet stattdessen relativ `Action="api/session/login?returnUrl=/"` in `Login.razor:12`.
- `wwwroot/js/backupRestore.js:11` nutzt root-absolut `'/api/session/token'`; Zeilen 23-27 erzeugen für nicht absolute `uploadUrl`-Werte dagegen `location.origin + "/" + uploadUrl`, was ein Pfadpräfix nicht enthält. Die Datei wird in `App.razor:23` geladen, aber ein statischer Aufruf von `backupRestore.uploadFileToApi` wurde bei der Suche nicht gefunden. Die produktiv sichtbare Restore-Schaltfläche verwendet aktuell den serverseitigen Self-Call in `BackupRestore.razor:319-323`.
- `wwwroot/js/imageCropper.js:157` verwendet die vom Razor-Parameter übergebene `uploadUrl` unverändert. `RecipePage.razor:222` übergibt relativ `api/recipes/{Id}/image`; die Auflösung erfolgt browserseitig im Dokumentkontext mit `<base href>`.

## Browserseitige Formularaktionen

Diese Fundstellen ergänzen die `fetch`-Suche; sie wurden durch eine eigene Suche nach `action`/`Action` in Razor-Dateien erfasst.

| Fundstelle | Aktuelle Umsetzung | Zugehörige Funktion |
|-----------|--------------------|---------------------|
| `Rezepte.Web/Components/Layout/MainLayout.razor:39` | `<form ... action="recipes/search" method="get">` | Native GET-Fallback-Suche im Layout |
| `Rezepte.Web/Components/Layout/MainLayout.razor:73` | `<form action="api/session/logout?returnUrl=/login" method="post" formname="logout">` | Browser-Logout; Action relativ, `returnUrl` root-absolut als Query-Parameter |
| `Rezepte.Web/Components/Pages/Login.razor:12` | `<EditForm ... Action="api/session/login?returnUrl=/" Method="post" FormName="login">` | Browser-Login; Action relativ, `returnUrl` root-absolut als Query-Parameter |
| `Rezepte.Web/Components/Pages/Register.razor:13` | `<EditForm ... Action="api/auth/register" Method="post" FormName="register">` | Browser-Registrierung; Action relativ |
| `Rezepte.Web/Components/Pages/RecipeSearch.razor:34` | `<form ... method="get" role="search">` ohne `action` | Native GET-Fallback-Suche auf derselben Seite; Kommentar in Zeilen 18-33 nennt ausdrücklich PathBase-Erhalt |

Die root-absoluten `returnUrl`-Werte in Query-Parametern werden nicht als Browser-URL gegen die Domain-Wurzel abgeschickt, sondern serverseitig ausgewertet. `SessionController.cs:59` und `:73` stellen ihnen bei Redirects `Request.PathBase` voran.

## Serverseitige API-Self-Calls aus Blazor-Komponenten/ViewModels

Alle folgenden Aufrufe verwenden relative `api/...`-Pfade und laufen über den scoped `ApiClient` bzw. dessen `HttpClient`. Damit ist die zentrale Auflösung in allen Fällen dieselbe: `NavigationManager.BaseUri` plus relativer Pfad. Die Liste ist aus [self-call-usages-exhaustive.txt](self-call-usages-exhaustive.txt) übernommen.

| Fundstelle | Aktuelle Umsetzung | Zugehörige Funktion |
|-----------|--------------------|---------------------|
| `Rezepte.Web/Components/Pages/Calendar.razor:198` | `var resp = await Client.Http.GetFromJsonAsync<ApiCalendarResponse>($"api/calendar?from={fromUtc:o}&to={toUtc:o}");` | `LoadMonthAsync()` |
| `Rezepte.Web/Components/Pages/Calendar.razor:228` | `var dto = await Client.Http.GetFromJsonAsync<RecipePreviewDto>($"api/recipes/{rid}");` | `LoadMonthAsync()` |
| `Rezepte.Web/Components/Pages/Calendar.razor:299` | `await Client.Http.DeleteAsync($"api/calendar/{eventId}");` | `Delete()` |
| `Rezepte.Web/Components/Pages/CookbookDetails.razor:63` | `book = await Api.Http.GetFromJsonAsync<CookbookDto>($"api/cookbooks/{Id}");` | `OnParametersSetAsync()` |
| `Rezepte.Web/Components/Pages/CookbookDetails.razor:80` | `var res = await Api.Http.PutAsJsonAsync($"api/cookbooks/{book.Id}", payload);` | `SaveAsync()` |
| `Rezepte.Web/Components/Pages/CookbookDetails.razor:94` | `var res = await Api.Http.DeleteAsync($"api/cookbooks/{book.Id}");` | `DeleteAsync()` |
| `Rezepte.Web/Components/Pages/CookbookPage.razor:200` | `book = await Api.Http.GetFromJsonAsync<CookbookDto>($"api/cookbooks/{Id}");` | `LoadCookbookAsync()` |
| `Rezepte.Web/Components/Pages/CookbookPage.razor:213` | `recipes = await Api.Http.GetFromJsonAsync<List<RecipeListItemDto>>($"api/recipes/by-cookbook/{Id}") ?? new();` | `LoadRecipesAsync()` |
| `Rezepte.Web/Components/Pages/CookbookPage.razor:255` | `var res = await Api.Http.PostAsJsonAsync($"api/recipes/add-existing/{Id}", new { recipeIds = ids });` | `OnAddExistingConfirm()` |
| `Rezepte.Web/Components/Pages/CookbookPage.razor:287` | `var res = await Api.Http.PostAsJsonAsync($"api/cookbooks/{Id}/import-url", payload);` | `ImportFromUrlAsync()` |
| `Rezepte.Web/Components/Pages/Cookbooks.razor:118` | `var data = await Api.Http.GetFromJsonAsync<List<CookbookDto>>("api/cookbooks");` | `LoadAsync()` |
| `Rezepte.Web/Components/Pages/Cookbooks.razor:129` | `var latest = await Api.Http.GetFromJsonAsync<List<RecipeListItemDto>>($"api/recipes/latest?cookbookId={b.Id}&count=1");` | `LoadAsync()` |
| `Rezepte.Web/Components/Pages/Cookbooks.razor:166` | `var res = await Api.Http.PostAsJsonAsync("api/cookbooks", payload);` | `CreateAsync()` |
| `Rezepte.Web/Components/Pages/Cookbooks.razor:311` | `var res = await Api.Http.PostAsJsonAsync("api/cookbooks/reorder", orderedIds);` | `PersistOrderAsync()` |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor:235` | `var dto = await Api.Http.GetFromJsonAsync<RecipeDto>($"api/recipes/{Id}");` | `OnParametersSetAsync()` |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor:306` | `var res = await Api.Http.PostAsJsonAsync("api/recipes", createPayload);` | `SaveAsync()` |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor:354` | `var res = await Api.Http.PutAsJsonAsync($"api/recipes/{Id}", updatePayload);` | `SaveAsync()` |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor:400` | `var res = await Api.Http.DeleteAsync($"api/recipes/{Id}");` | `DeleteAsync()` |
| `Rezepte.Web/Components/Pages/RecipePage.razor:307` | `recipe = await Api.Http.GetFromJsonAsync<RecipeDto>($"api/recipes/{Id}");` | `OnCalendarSaved()` |
| `Rezepte.Web/Components/Pages/RecipePage.razor:368` | `recipe = await Api.Http.GetFromJsonAsync<RecipeDto>($"api/recipes/{Id}");` | `OnCroppedUploaded()` |
| `Rezepte.Web/Components/Pages/RecipePage.razor:400` | `images = await Api.Http.GetFromJsonAsync<List<RecipeImageDto>>($"api/recipes/{Id}/images");` | `ShowAllImages()` |
| `Rezepte.Web/Components/Pages/RecipePage.razor:424` | `recipe = await Api.Http.GetFromJsonAsync<RecipeDto>($"api/recipes/{Id}");` | `OnParametersSetAsync()` |
| `Rezepte.Web/Components/Pages/RecipePage.razor:499` | `recipe = await Api.Http.GetFromJsonAsync<RecipeDto>($"api/recipes/{Id}");` | `OnCookbookAssignmentsSaved()` |
| `Rezepte.Web/Components/Pages/RecipePage.razor:512` | `var list = await Api.Http.GetFromJsonAsync<List<string>>($"api/recipes/{Id}/cookbooks");` | `CheckIfInAnyCookbook()` |
| `Rezepte.Web/Components/Pages/ScheduledRecipes.razor:103` | `var res = await Api.Http.GetAsync(url);` | `LoadAsync()` |
| `Rezepte.Web/Components/Pages/ScheduledRecipes.razor:154` | `var rRes = await Api.Http.GetAsync($"api/recipes/{Uri.EscapeDataString(id)}");` | `LoadAsync()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:250` | `var resp = await Client.Http.GetAsync("api/settings/me");` | `LoadAsync()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:373` | `var ok = await Client.PutAsJsonAsync("api/settings/me/ai", userAiEnabled);` | `OnUserToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:376` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "ToggleUserAi", Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnUserToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:398` | `var ok = await Client.PutAsJsonAsync("api/settings/me/ai/googlevision", userGoogleVisionEnabled);` | `OnUserGoogleToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:401` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "ToggleUserGoogleVision", Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnUserGoogleToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:423` | `var ok = await Client.PutAsJsonAsync("api/settings/me/ai/gemini", userGeminiEnabled);` | `OnUserGeminiToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:426` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "ToggleUserGemini", Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnUserGeminiToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:449` | `var ok = await Client.PutAsJsonAsync("api/settings/me/ai/confirm", requireAiConfirmation);` | `OnUserRequireConfirm()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:452` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "ToggleRequireAiConfirmation", Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnUserRequireConfirm()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:468` | `var ok = await Client.PutAsJsonAsync("api/settings/global/ai", globalAiEnabled);` | `OnGlobalToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:481` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "ToggleGlobalAi", Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnGlobalToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:497` | `var ok = await Client.PutAsJsonAsync("api/settings/global/ai/googlevision", globalGoogleVisionEnabled);` | `OnGlobalGoogleToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:508` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "ToggleGlobalGoogleVision", Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnGlobalGoogleToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:524` | `var ok = await Client.PutAsJsonAsync("api/settings/global/ai/gemini", globalGeminiEnabled);` | `OnGlobalGeminiToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:535` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "ToggleGlobalGemini", Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnGlobalGeminiToggle()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:553` | `var ok = await Client.PutAsJsonAsync("api/settings/global/ai/maxrequestsperhour", globalMaxRequestsPerHour);` | `OnGlobalMaxPerHourChanged()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:556` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "SetGlobalMaxPerHour", Value = globalMaxRequestsPerHour, Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnGlobalMaxPerHourChanged()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:573` | `var ok = await Client.PutAsJsonAsync("api/settings/global/ai/maxrequestsperday", globalMaxRequestsPerDay);` | `OnGlobalMaxPerDayChanged()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:576` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "SetGlobalMaxPerDay", Value = globalMaxRequestsPerDay, Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnGlobalMaxPerDayChanged()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:592` | `var ok = await Client.PutAsJsonAsync("api/settings/global/ai/disableonlimit", globalDisableOnLimitReached);` | `OnGlobalDisableOnLimitChanged()` |
| `Rezepte.Web/Components/Settings/AiSettings.razor:595` | `await Client.Http.PostAsJsonAsync("api/logs", new { Action = "SetGlobalDisableOnLimit", Value = globalDisableOnLimitReached, Success = ok.IsSuccessStatusCode, Time = DateTime.UtcNow });` | `OnGlobalDisableOnLimitChanged()` |
| `Rezepte.Web/Components/Settings/BackupRestore.razor:110` | `var settings = await Api.Http.GetFromJsonAsync<CleanupSettingsResponse>("api/admin/exports/cleanup");` | `LoadCleanupSettingsAsync()` |
| `Rezepte.Web/Components/Settings/BackupRestore.razor:130` | `var response = await Api.Http.PutAsJsonAsync("api/admin/exports/cleanup", new { cleanupTime = cleanupTime.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) });` | `SaveCleanupSettingsAsync()` |
| `Rezepte.Web/Components/Settings/BackupRestore.razor:161` | `var response = await Api.Http.PostAsync("api/admin/exports/cleanup/run", null);` | `RunCleanupNowAsync()` |
| `Rezepte.Web/Components/Settings/BackupRestore.razor:196` | `var response = await Api.Http.PostAsJsonAsync("api/jobs/exports/all", new` | `ExportAllAsync()` |
| `Rezepte.Web/Components/Settings/BackupRestore.razor:238` | `var status = await Api.Http.GetFromJsonAsync<JobStatusResponse>($"api/jobs/{jobId}");` | `PollAsync()` |
| `Rezepte.Web/Components/Settings/BackupRestore.razor:323` | `var response = await Api.Http.PostAsync("api/admin/exports/restore", content);` | `RestoreAsync()` |
| `Rezepte.Web/Components/Settings/ExportData.razor:119` | `var status = await Api.Http.GetFromJsonAsync<JobStatusResponse>($"api/jobs/{jobId}");` | `PollAsync()` |
| `Rezepte.Web/Components/Settings/ExportData.razor:71` | `var response = await Api.Http.PostAsJsonAsync("api/jobs/exports/me", new` | `ExportAsync()` |
| `Rezepte.Web/Components/Settings/ExportFilesList.razor:120` | `var response = await Api.Http.DeleteAsync($"api/exports/{f.Id}").ConfigureAwait(false);` | `DeleteAsync()` |
| `Rezepte.Web/Components/Settings/ExportFilesList.razor:73` | `var result = await Api.Http.GetFromJsonAsync<List<ExportFileItem>>("api/exports").ConfigureAwait(false);` | `LoadFilesAsync()` |
| `Rezepte.Web/Components/Settings/SecurityTxtSettings.razor:156` | `var settings = await Client.GetAsync<Rezepte.Web.Dtos.SecurityTxtSettings>("api/settings/global/securitytxt");` | `LoadAsync()` |
| `Rezepte.Web/Components/Settings/SecurityTxtSettings.razor:188` | `var response = await Client.PutAsJsonAsync("api/settings/global/securitytxt", form);` | `SaveAsync()` |
| `Rezepte.Web/Components/Settings/ShareLinkSettings.razor:60` | `validityDays = await Client.GetAsync<int>("api/settings/global/sharelinkvalidity");` | `LoadAsync()` |
| `Rezepte.Web/Components/Settings/ShareLinkSettings.razor:88` | `var response = await Client.PutAsJsonAsync("api/settings/global/sharelinkvalidity", validityDays);` | `SaveAsync()` |
| `Rezepte.Web/Components/Settings/UsageStats.razor:8` | `stats = await Client.GetAsync<UserStatsDto>("api/userstats/me");` | `OnInitializedAsync()` |
| `Rezepte.Web/Components/Shared/AssignToCookbooksOverlay.razor:115` | `var resp = await Api.Http.PostAsync($"api/cookbooks/{cbId}/recipes", body);` | `SaveAsync()` |
| `Rezepte.Web/Components/Shared/AssignToCookbooksOverlay.razor:125` | `var resp = await Api.Http.DeleteAsync($"api/cookbooks/{cbId}/recipes/{RecipeId}");` | `SaveAsync()` |
| `Rezepte.Web/Components/Shared/AssignToCookbooksOverlay.razor:80` | `cookbooks = await Api.Http.GetFromJsonAsync<List<CookbookDto>>("api/cookbooks");` | `OnParametersSetAsync()` |
| `Rezepte.Web/Components/Shared/AssignToCookbooksOverlay.razor:81` | `var assigned = await Api.Http.GetFromJsonAsync<List<string>>($"api/recipes/{RecipeId}/cookbooks");` | `OnParametersSetAsync()` |
| `Rezepte.Web/Components/Shared/CalendarEventDialog.razor:332` | `var dto = await Client.Http.GetFromJsonAsync<RecipePreviewDto>($"api/recipes/{form.RecipeId}");` | `OnParametersSetAsync()` |
| `Rezepte.Web/Components/Shared/CalendarEventDialog.razor:388` | `var resp = await Client.Http.PostAsJsonAsync("api/calendar", dto);` | `SubmitForm()` |
| `Rezepte.Web/Components/Shared/CalendarEventDialog.razor:396` | `var sideDishResp = await Client.Http.PostAsJsonAsync("api/calendar", sideDishDto);` | `SubmitForm()` |
| `Rezepte.Web/Components/Shared/CalendarEventDialog.razor:404` | `var resp = await Client.Http.PutAsJsonAsync($"api/calendar/{EditingId}", dto);` | `SubmitForm()` |
| `Rezepte.Web/Components/Shared/CalendarEventDialog.razor:577` | `sideDishSuggestions = await Client.Http.GetFromJsonAsync<List<RecipeSideDishDto>>($"api/recipes/{recipeId}/side-dishes") ?? new List<RecipeSideDishDto>();` | `LoadSideDishSuggestionsAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:307` | `var startRes = await Api.Http.PostAsync(endpoint, content);` | `OnFileChange()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:337` | `var statusRes = await Api.Http.GetAsync(statusEndpoint);` | `OnFileChange()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:358` | `var confirmRes = await Api.Http.PostAsJsonAsync(confirmEndpoint, new { Accepted = accepted });` | `OnFileChange()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:432` | `var startRes = await Api.Http.PostAsJsonAsync(endpoint, payload);` | `ImportFromUrlAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:464` | `var statusRes = await Api.Http.GetAsync(statusEndpoint);` | `ImportFromUrlAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:488` | `var confirmRes = await Api.Http.PostAsJsonAsync(confirmEndpoint, new { Accepted = accepted });` | `ImportFromUrlAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:600` | `var res = await Api.Http.GetAsync("api/import/test-urls");` | `LoadTestUrlsFlagAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:621` | `availableCookbooks = await Api.Http.GetFromJsonAsync<List<CookbookDto>>("api/cookbooks") ?? [];` | `LoadCookbooksAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:737` | `var res = await Api.Http.PostAsJsonAsync(endpoint, new CollectionSelectionDto(selected));` | `SubmitCollectionSelectionAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:770` | `var urlsRes = await Api.Http.GetAsync("api/import/test-urls");` | `RunTestlaufAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:790` | `var delRes = await Api.Http.PostAsJsonAsync("api/import/test-delete", new { Url = url });` | `RunTestlaufAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:807` | `var startRes = await Api.Http.PostAsJsonAsync(endpoint, new { Url = url });` | `RunTestlaufAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:839` | `var statusRes = await Api.Http.GetAsync(statusEndpoint);` | `RunTestlaufAsync()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:860` | `var confirmRes = await Api.Http.PostAsJsonAsync(confirmEndpoint, new { Accepted = accepted });` | `RunTestlaufAsync()` |
| `Rezepte.Web/Components/Shared/LatestRecipes.razor:133` | `recipes = await Api.Http.GetFromJsonAsync<List<RecipeListItemDto>>($"api/recipes/latest?count={count}");` | `LoadAsync()` |
| `Rezepte.Web/Components/Shared/MultiAssignToCookbooksOverlay.razor:144` | `var resp = await Api.Http.PostAsync($"api/cookbooks/{cbId}/recipes", body);` | `SaveAsync()` |
| `Rezepte.Web/Components/Shared/MultiAssignToCookbooksOverlay.razor:156` | `var resp = await Api.Http.DeleteAsync($"api/cookbooks/{cbId}/recipes/{rid}");` | `SaveAsync()` |
| `Rezepte.Web/Components/Shared/MultiAssignToCookbooksOverlay.razor:77` | `cookbooks = await Api.Http.GetFromJsonAsync<List<CookbookDto>>("api/cookbooks") ?? new();` | `OnParametersSetAsync()` |
| `Rezepte.Web/Components/Shared/MultiAssignToCookbooksOverlay.razor:92` | `var assigned = await Api.Http.GetFromJsonAsync<List<string>>($"api/recipes/{rid}/cookbooks");` | `OnParametersSetAsync()` |
| `Rezepte.Web/Components/Shared/PhotoOverlay.razor:85` | `images = await Client.Http.GetFromJsonAsync<List<RecipeImageDto>>($"api/recipes/{RezeptId}/images");` | `LoadImagesAsync()` |
| `Rezepte.Web/Components/Shared/PhotoOverlay.razor:92` | `var response = await Client.Http.DeleteAsync($"api/recipes/{RezeptId}/image/{imageId}");` | `DeleteImageAsync()` |
| `Rezepte.Web/Components/Shared/RandomFromCookbooks.razor:156` | `var cookbooks = await Api.Http.GetFromJsonAsync<List<CookbookDto>>("api/cookbooks");` | `LoadAsync()` |
| `Rezepte.Web/Components/Shared/RandomFromCookbooks.razor:169` | `var list = await Api.Http.GetFromJsonAsync<List<RecipeListItemDto>>($"api/recipes/by-cookbook/{cb.Id}");` | `LoadAsync()` |
| `Rezepte.Web/Components/Shared/RecipeSelectDialog.razor:100` | `var result = await Api.Http.GetFromJsonAsync<List<RecipeListItem>>(url) ?? new();` | `LoadAsync()` |
| `Rezepte.Web/Components/Shared/ShareRecipeDialog.razor:91` | `var response = await Api.Http.PostAsJsonAsync($"api/recipes/{RecipeId}/share", new { includeSideDishes });` | `CreateLinkAsync()` |
| `Rezepte.Web/ViewModels/UserAdminViewModel.cs:118` | `var res = await _api.Http.PostAsJsonAsync("api/admin/users", payload, ct);` | `CreateAsync()` |
| `Rezepte.Web/ViewModels/UserAdminViewModel.cs:155` | `var res = await _api.Http.PutAsJsonAsync($"api/admin/users/{user.Id}", user, ct);` | `SaveAsync()` |
| `Rezepte.Web/ViewModels/UserAdminViewModel.cs:178` | `var res = await _api.Http.DeleteAsync($"api/admin/users/{user.Id}", ct);` | `DeleteAsync()` |
| `Rezepte.Web/ViewModels/UserAdminViewModel.cs:80` | `var items = await _api.Http.GetFromJsonAsync<List<UserRow>>("api/admin/users", ct) ?? [];` | `LoadAsync()` |
| `Rezepte.Web/ViewModels/UserProfileViewModel.cs:122` | `var res = await _http.PutAsJsonAsync("api/users/me", payload, ct);` | `SaveProfileAsync()` |
| `Rezepte.Web/ViewModels/UserProfileViewModel.cs:166` | `var res = await _http.PostAsJsonAsync("api/users/me/change-password", payload, ct);` | `ChangePasswordAsync()` |
| `Rezepte.Web/ViewModels/UserProfileViewModel.cs:70` | `var res = await _http.GetAsync("api/users/me", ct);` | `LoadAsync()` |

## Navigationsaufrufe in Blazor

Alle gefundenen `NavigateTo`-Aufrufe verwenden relative Ziele bzw. den leeren relativen Pfad. Sie profitieren damit vom `NavigationManager`/`<base href>`-Mechanismus und enthalten keine root-absoluten `"/..."`-Ziele.

| Fundstelle | Aktuelle Umsetzung | Zugehörige Funktion |
|-----------|--------------------|---------------------|
| `Rezepte.Web/Components/Layout/MainLayout.razor:116` | `Nav.NavigateTo($"recipes/search?q={q}");` | `OnSubmitSearch()` |
| `Rezepte.Web/Components/Pages/CookbookDetails.razor:96` | `Nav.NavigateTo("cookbooks");` | `DeleteAsync()` |
| `Rezepte.Web/Components/Pages/CookbookPage.razor:238` | `Nav.NavigateTo($"recipes/new?cookbookId={Id}");` | `CreateRecipe()` |
| `Rezepte.Web/Components/Pages/CookbookPage.razor:368` | `Nav.NavigateTo($"recipes/{recipeId}");` | `OnCardClick()` |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor:313` | `Nav.NavigateTo($"recipes/{id}", forceLoad: true);` | `SaveAsync()` |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor:358` | `Nav.NavigateTo($"recipes/{Id}", forceLoad: true);` | `SaveAsync()` |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor:377` | `Nav.NavigateTo("");` | `DeleteAsync()` |
| `Rezepte.Web/Components/Pages/RecipeEdit.razor:407` | `Nav.NavigateTo("");` | `DeleteAsync()` |
| `Rezepte.Web/Components/Pages/RecipeSearch.razor:232` | `Nav.NavigateTo($"recipes/search?q={Uri.EscapeDataString(q ?? string.Empty)}&page={newPage}&pageSize={CurrentPageSize}");` | `ChangePage()` |
| `Rezepte.Web/Components/RedirectToLogin.razor:6` | `Navigation.NavigateTo("login", forceLoad: false);` | `OnInitialized()` |
| `Rezepte.Web/Components/Shared/CreateRecipeDialog.razor:264` | `Navigation.NavigateTo(target);` | `CreateEmptyAsync()` |

## Root-absolute HTML-`href`/`src`/`action`-Literale

Die Suche nach `href="/..."`, `src="/..."` und `action="/..."` in Razor-/HTML-Dateien ergab keine Treffer. Das unbearbeitete Protokoll ist [browser-navigation-url-search.txt](browser-navigation-url-search.txt).

## Nicht selbstaufrufende externe HTTP-Clients

- `Rezepte.Web/Services/Import/GeminiClient.cs` und `GoogleQuotaClient.cs` erzeugen/verwenden HTTP-Clients für externe Google-Endpunkte, nicht für Self-Calls.
- `Rezepte.Web/Services/Import/Plugins/GitHubReleaseClient.cs` wird über `AddHttpClient<IGitHubReleaseClient>` für externe GitHub-Release-Aufrufe registriert (`ServiceCollectionExtensions.cs:219-223`).
- Diese Clients sind für die interne `PathBase`-Konvention nicht maßgeblich, wurden aber bei der `HttpClient`-Bestandsaufnahme mit erfasst.

## Bereits abgeschlossene Reverse-Proxy-/PathBase-Änderungen im Git-Verlauf

Diese historischen Feststellungen erklären, warum die oben beschriebene Konvention bereits existiert. Sie sind keine neue Anforderung und keine Ursachenentscheidung für Issue #254.

- Commit `39a2896` / PR #199 (`Closes #198`): führte den Konfigurationsschlüssel `PathBase` und `app.UsePathBase(...)` als erste Middleware ein. Der damalige Testplan enthielt einen Build, aber kein nachgewiesenes automatisiertes Reverse-Proxy-/PathBase-Testergebnis; der manuelle Proxy-Test war im Committext noch offen.
- Commit `0087c37` / PR #207 (`Closes #206`): ergänzte `ForwardedHeaders` für Proto/For und beschränkte Vertrauen bewusst auf Loopback. `X-Forwarded-Host` wurde nicht aufgenommen.
- Commit `c43c60e` / PR #210 (`Closes #209`): ersetzte root-absolute `href`/`src`- und `NavigateTo`-Ziele durch relative Pfade und ergänzte `Request.PathBase` in serverseitigen Redirects. Der Committext verweist auf damals 764 grüne Tests.
- Commit `0d3b5ae` / PR #213: machte Rezeptbild-URLs sowie drei `Client.Http`-Pfade in `Calendar.razor` und die browserseitig verwendete `ImageCropper`-Upload-URL relativ. Der Committext nennt ausdrücklich dieselbe Fehlerklasse root-absoluter Pfade unter PathBase.
- Commit `508b22b` / PR #218: entfernte weitere führende Slashes bei Rezept-/Kochbuchlinks und Dialog-/Suchpfaden.
- Commit `94957e9` / PR #223 (`Closes #214`): überarbeitete die Server-Installationsdoku mit den beiden Betriebsarten Standalone und Caddy-Reverse-Proxy inklusive `PathBase=/rezepte`.

Damit ist die heutige relative URL-Konvention das Ergebnis mehrerer abgeschlossener Korrekturen. Issue #254 betrifft nach der aktuellen Bestandsaufnahme nicht erneut die Browser-Navigation oder statische Assets, sondern den serverseitigen HTTP-Self-Call mit Multipart-Body.

## Lücken/Nichtbefunde der Konvention

- Keine vorhandene Integrationstest-Factory setzt `PathBase`; `SqliteFileWebApplicationFactory` besitzt keinen entsprechenden Parameter oder Setting-Hook.
- Keine Browser-Fixture konfiguriert aktuell `PathBase`, obwohl `ConfiguredRezepteAppFixture` technisch Environment-Overrides zulässt.
- Es gibt keinen nachgewiesenen Test oder Codepfad, der den produktiven Self-Call durch einen echten Reverse-Proxy zurück in dieselbe Anwendung reproduziert.
- Die Konfigurationsübersicht `Docs/configuration.md` listet `PathBase` nicht in der Tabelle; dokumentiert ist die Einstellung nur im Reverse-Proxy-Abschnitt `Docs/install.md`.
- Es existieren root-absolute fetch-Literale in den geladenen Legacy-/Hilfsskripten `auth.js` und `backupRestore.js`. Für beide wurde kein statischer Aufrufer gefunden; sie sind dennoch vorhandene projektweite URL-Fundstellen.
