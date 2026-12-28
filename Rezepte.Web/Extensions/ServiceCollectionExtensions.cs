using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Rezepte.Web.Configuration;
using Rezepte.Web.Data;
using Rezepte.Web.Security;
using Rezepte.Web.Services;
using Rezepte.Web.Services.BackgroundJobs;
using Rezepte.Web.Services.BackgroundJobs.Handlers;
using Rezepte.Web.Services.DemoData;
using Rezepte.Web.Services.Export;
using Rezepte.Web.Services.Http;
using Rezepte.Web.Services.Import;
using Rezepte.Web.Services.Import.Plugins;
using Rezepte.Web.Services.SecurityTxt;
using Rezepte.Web.Services.Updates;
using Rezepte.Web.Services.Validation;
using Rezepte.Web.ViewModels;
using System.Net;
using System.Threading.RateLimiting;

namespace Rezepte.Web.Extensions;

/// <summary>
/// Represents the service collection extensions class.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the rezepte services.
    /// </summary>
    /// <param name="services">The services parameter.</param>
    /// <param name="configuration">The configuration parameter.</param>
    /// <param name="env">The env parameter.</param>
    /// <returns>The result.</returns>
    public static IServiceCollection AddRezepteServices(this IServiceCollection services, IConfiguration configuration, IHostEnvironment env)
    {
        // Bind configuration sections used by the app
        services.Configure<ImageOptions>(configuration.GetSection("Images"));
        services.Configure<RemoteContentOptions>(configuration.GetSection("RemoteContent"));
        services.Configure<AIOptions>(configuration.GetSection("AI"));
        services.Configure<PluginUpdateOptions>(configuration.GetSection("PluginUpdates"));
        services.Configure<PluginIntegrityOptions>(configuration.GetSection("PluginIntegrity"));
        services.Configure<UpdateBackupOptions>(configuration.GetSection("UpdateBackups"));
        services.Configure<ApplicationUpdateOptions>(configuration.GetSection("ApplicationUpdates"));
        services.Configure<GoogleCredentialsOptions>(configuration.GetSection("GoogleCredentials"));
        services.Configure<LoadingBarOptions>(configuration.GetSection("LoadingBar"));
        services.AddRezepteHealthChecks();
        services.AddRezepteTelemetry(configuration);
        // Razor Components
        services.AddRazorComponents()
            .AddInteractiveServerComponents(options =>
            {
                if (env.IsDevelopment())
                {
                    options.DetailedErrors = true;
                }
            });

        // Cookie-authenticated API mutations opt in via [ValidateAntiForgeryToken]; its filter services are
        // registered by the view features, which AddControllers() alone does not include.
        services.AddMvcCore().AddViews();
        services.AddAntiforgery(options =>
        {
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });

        // Controllers: antiforgery is disabled for APIs globally unless an action opts in (see above)
        services.AddControllers(options =>
        {
            options.Filters.Add(new IgnoreAntiforgeryTokenAttribute());
        })
        .ConfigureApiBehaviorOptions(options =>
        {
            // The automatic [ApiController] 400 response for an invalid model state otherwise
            // happens without any visible trace. Log the rejection details while keeping the
            // standard ValidationProblemDetails response unchanged.
            options.InvalidModelStateResponseFactory = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Rezepte.Web.ModelStateValidation");
                var errors = context.ModelState
                    .Where(entry => entry.Value?.Errors.Count > 0)
                    .SelectMany(entry => entry.Value!.Errors.Select(error => $"{entry.Key}: {error.ErrorMessage}"))
                    .ToList();
                logger.LogWarning(
                    "Automatic model state rejection for {Method} {Path}: {ModelStateErrors}",
                    context.HttpContext.Request.Method,
                    context.HttpContext.Request.Path,
                    string.Join("; ", errors));
                // Build the response exactly the way the ASP.NET Core default factory does:
                // via the registered ProblemDetailsFactory (which contributes status, type and
                // traceId) and with the problem details content types.
                var problemDetailsFactory = context.HttpContext.RequestServices
                    .GetRequiredService<ProblemDetailsFactory>();
                var problemDetails = problemDetailsFactory.CreateValidationProblemDetails(
                    context.HttpContext, context.ModelState);
                var result = new BadRequestObjectResult(problemDetails);
                result.ContentTypes.Add("application/problem+json");
                result.ContentTypes.Add("application/problem+xml");
                return result;
            };
        });

        // EF Core Sqlite
        var connectionString = configuration.GetConnectionString("Default") ?? "Data Source=rezepte.db";
        services.AddDbContext<RezepteDbContext>(options => options.UseSqlite(connectionString));

        // JWT signing material (fails fast outside development when no secret is configured)
        var jwtSigningKeyProvider = new JwtSigningKeyProvider(configuration, env);
        services.AddSingleton<IJwtSigningKeyProvider>(jwtSigningKeyProvider);

        // Rate limiting for authentication endpoints
        var authenticationPermitLimit =
            configuration.GetValue<int?>("RateLimiting:Authentication:PermitLimit") ?? 10;
        var authenticationWindowSeconds =
            configuration.GetValue<int?>("RateLimiting:Authentication:WindowSeconds") ?? 60;

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicies.Authentication, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = authenticationPermitLimit,
                    Window = TimeSpan.FromSeconds(authenticationWindowSeconds),
                    QueueLimit = 0
                }));
        });

        // Authentication (Cookie + JWT)
        var authCookieSection = configuration.GetSection(AuthCookieOptions.SectionName);
        services.Configure<AuthCookieOptions>(authCookieSection);
        var authCookieOptions = authCookieSection.Get<AuthCookieOptions>() ?? new AuthCookieOptions();
        if (!authCookieOptions.IsValid())
        {
            throw new InvalidOperationException("AuthCookie:Lifetime and AuthCookie:ValidationInterval must be positive.");
        }
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/login";
                options.LogoutPath = "/logout";
                options.AccessDeniedPath = "/login";
                options.Cookie.Name = "rezepte.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = authCookieOptions.Lifetime;
                options.Events = new CookieAuthenticationEvents
                {
                    OnValidatePrincipal = async ctx =>
                    {
                        if (ctx.Principal is null)
                        {
                            return;
                        }

                        var validator = ctx.HttpContext.RequestServices.GetRequiredService<IUserSessionValidator>();
                        if (!await validator.ValidateAsync(ctx.Principal, ctx.HttpContext.RequestAborted))
                        {
                            ctx.RejectPrincipal();
                            await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    },
                    OnRedirectToLogin = ctx =>
                    {
                        if (ctx.Request.Path.StartsWithSegments("/api"))
                        {
                            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return Task.CompletedTask;
                        }
                        ctx.Response.Redirect(ctx.RedirectUri);
                        return Task.CompletedTask;
                    },
                    OnRedirectToAccessDenied = ctx =>
                    {
                        if (ctx.Request.Path.StartsWithSegments("/api"))
                        {
                            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return Task.CompletedTask;
                        }
                        ctx.Response.Redirect(ctx.RedirectUri);
                        return Task.CompletedTask;
                    }
                };
            })
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSigningKeyProvider.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSigningKeyProvider.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(jwtSigningKeyProvider.Key)
                };
            });

        services.AddAuthorization();
        // Supply Task<AuthenticationState> as a DI cascading value so interactive
        // Server circuits receive it across the render-mode boundary; the
        // <CascadingAuthenticationState> wrapper in App.razor only covers the
        // static SSR tree.
        services.AddCascadingAuthenticationState();
        services.AddScoped<AuthenticationStateProvider, UserSessionRevalidatingAuthenticationStateProvider>();

        // Infrastructure
        services.AddMemoryCache();
        services.Configure<DataProtectionKeyRingOptions>(configuration.GetSection(DataProtectionKeyRingOptions.SectionName));
        // The generic host registers IHostEnvironment without the web root; prefer the web environment.
        services.AddSingleton(sp => new DataProtectionKeyRing(
            sp.GetRequiredService<IOptions<DataProtectionKeyRingOptions>>(),
            sp.GetService<IWebHostEnvironment>() ?? sp.GetRequiredService<IHostEnvironment>()));
        services.AddDataProtection().SetApplicationName(DataProtectionKeyRingOptions.ApplicationName);
        services.AddOptions<KeyManagementOptions>()
            .Configure<DataProtectionKeyRing, ILoggerFactory>((options, keyRing, loggerFactory) =>
                options.XmlRepository = new FileSystemXmlRepository(new DirectoryInfo(keyRing.DirectoryPath), loggerFactory));
        services.AddScoped<PluginSecretKeyRingMigration>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IUserSessionValidator, UserSessionValidator>();
        services.AddSingleton<IGoogleCredentialsProvider, GoogleCredentialsProvider>();
        services.AddHttpContextAccessor();
        services.AddTransient<AntiForgeryHandler>();
        services.AddScoped<CircuitAuthHandler>();

        // Named client for the pooled base handler pipeline (AntiForgery only)
        services.AddHttpClient("ApiClient")
            .AddHttpMessageHandler<AntiForgeryHandler>();

        // Scoped ApiClient with a per-circuit/request auth handler
        services.AddScoped<ApiClient>(sp =>
        {
            var nav = sp.GetRequiredService<NavigationManager>();
            var handlerFactory = sp.GetRequiredService<IHttpMessageHandlerFactory>();
            var inner = handlerFactory.CreateHandler("ApiClient");
            var authHandler = sp.GetRequiredService<CircuitAuthHandler>();
            authHandler.InnerHandler = inner;
            var http = new HttpClient(authHandler, disposeHandler: true)
            {
                BaseAddress = new Uri(nav.BaseUri)
            };
            return new ApiClient(http, nav);
        });

        // Default HttpClient (no auth header) for static/public calls
        services.AddScoped(sp =>
        {
            var nav = sp.GetRequiredService<NavigationManager>();
            return new HttpClient(new HttpClientHandler()
            {
                UseCookies = true,
                CookieContainer = new CookieContainer()
            })
            { BaseAddress = new Uri(nav.BaseUri) };
        });

        // Application services
        services.AddSingleton<IUsernameValidator, UsernameValidator>();
        services.AddSingleton<ILoadingBarService, LoadingBarService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICookbookService, CookbookService>();
        services.AddScoped<IRecipeService, RecipeService>();
        services.AddScoped<IRecipeShareService, RecipeShareService>();
        services.AddScoped<IExportService, ExportService>();
        services.AddScoped<IUpdateBackupService, UpdateBackupService>();
        services.AddScoped<IApplicationUpdateSettingsService, ApplicationUpdateSettingsService>();
        services.AddScoped<ExportJobFileStore>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IExportCleanupService, ExportCleanupService>();
        services.AddHostedService<ExportCleanupHostedService>();
        services.AddScoped<IDemoDataSeeder, DemoDataSeeder>();
        services.AddScoped<IBackgroundJobHandler, ExportUserJobHandler>();
        services.AddScoped<IBackgroundJobHandler, ExportAllJobHandler>();
        services.AddScoped<IBackgroundJobHandler, DemoDataSeedingJobHandler>();
        services.AddScoped<IPdfGenerator, PdfGenerator>();
        services.AddHttpClient(RemoteContentHttpClient.Name)
            .ConfigurePrimaryHttpMessageHandler(() => RemoteContentHttpClient.CreateHandler());
        services.AddScoped<IRemoteContentFetcher, RemoteContentFetcher>();
        services.AddScoped<IImportedRecipePersister, ImportedRecipePersister>();
        services.AddSingleton<IPluginManager, PluginManager>();
        services.AddSingleton<IPluginDirectoryRegistry, PluginDirectoryRegistry>();
        services.AddSingleton<IPluginIntegrityVerifier, PluginIntegrityVerifier>();
        services.AddSingleton<IPluginWorkspaceProvider, PluginWorkspaceProvider>();
        services.AddHostedService<PluginStartupService>();
        services.AddHostedService<PluginUpdateHostedService>();
        services.AddSingleton<IApplicationUpdatePreInstallHandler, ApplicationUpdatePreInstallHandler>();
        services.AddHostedService<ApplicationUpdateHostedService>();
        services.AddHttpClient<IGitHubReleaseClient, GitHubReleaseClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<PluginUpdateOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds));
        });
        services.AddScoped<ISystemSecretStore, DataProtectionSystemSecretStore>();
        services.AddScoped<IPluginPackageValidator, PluginPackageValidator>();
        services.AddScoped<IPluginPackageInstaller, PluginPackageInstaller>();
        services.AddScoped<IPluginUpdateService, PluginUpdateService>();
        services.AddScoped<IPluginSettingsService, PluginSettingsService>();
        services.AddScoped<IAiUsageService, AiUsageService>();
        services.AddScoped<ISecurityTxtSettingsService, SecurityTxtSettingsService>();
        services.AddScoped<ISettingsService, SettingsService>();
        services.AddScoped<ISecurityTxtRenderer, SecurityTxtRenderer>();
        services.AddScoped<ICalendarService, CalendarService>();
        services.AddScoped<IShoppingListService, ShoppingListService>();
        services.AddScoped<IGeminiClient, GeminiClient>();
        services.AddScoped<ITestRecipeImportService, TestRecipeImportService>();
        services.AddScoped<IImportSessionService, ImportSessionService>();

        // ImportOrchestrator: singleton that creates scopes for handlers (handlers stay scoped)
        services.AddSingleton<ImportOrchestrator>();

        // ViewModels
        services.AddScoped<SettingsViewModel>();
        services.AddScoped<UserProfileViewModel>();
        services.AddScoped<UserAdminViewModel>();

        services.AddBackgroundJobQueue();

        return services;
    }
}
