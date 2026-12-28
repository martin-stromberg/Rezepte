using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Bunit;
using Bunit.TestDoubles;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web;
using Rezepte.Web.Components.Shared;
using Rezepte.Web.Services.Import;
using Xunit;

namespace Rezepte.Tests.Components;

/// <summary>
/// Dialog-level tests for the in-process file import start and the shared import session
/// monitoring of <see cref="CreateRecipeDialog"/> introduced for issue #254.
/// </summary>
public sealed class CreateRecipeDialogTests : IDisposable
{
    private readonly BunitContext _context = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateRecipeDialogTests"/> class.
    /// </summary>
    public CreateRecipeDialogTests()
    {
        _context.Services.AddLocalization();
        _context.Services.AddSingleton<ILogger<CreateRecipeDialog>>(NullLogger<CreateRecipeDialog>.Instance);
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>
    /// Verifies that a file selection is blocked with a clear login/session message when the
    /// authenticated user carries no <see cref="ClaimTypes.NameIdentifier"/> claim, and that
    /// the import session service is never invoked in that state.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task OnFileChange_ShouldShowLoginError_WhenUserIdMissing()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, "[]"));
        var importSessions = new Mock<IImportSessionService>(MockBehavior.Strict);
        var cut = RenderDialog(factory, importSessions, CreateUser(includeId: false));

        await cut.InvokeAsync(() => cut.Instance.Show());
        cut.WaitForAssertion(() => cut.Find("#fileInput").Should().NotBeNull());

        var input = cut.FindComponent<InputFile>();
        input.UploadFiles(InputFileContent.CreateFromBinary(new byte[] { 1, 2, 3 }, "photo.png"));

        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("Anmeldung fehlt oder abgelaufen ist"),
            timeout: TimeSpan.FromSeconds(5));

        importSessions.VerifyNoOtherCalls();
    }

    /// <summary>
    /// Verifies that the URL import uses the centralized session monitoring loop with a
    /// status request, an interactive confirmation POST and the success close behavior.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task ImportFromUrl_ShouldUseCentralSessionMonitoring_WhenConfirmationAccepted()
    {
        var api = new ControlledImportApi(testUrls: []);
        var factory = new ApiClientTestFactory(api.HandleAsync);
        var importSessions = new Mock<IImportSessionService>(MockBehavior.Strict);
        var cut = RenderDialog(factory, importSessions, CreateUser(includeId: true));

        await cut.InvokeAsync(() => cut.Instance.Show());
        cut.FindAll("button").Single(button => button.TextContent.Contains("Rezept von URL laden")).Click();
        cut.Find("input.form-control").Change("https://example.test/recipe");
        cut.FindAll("button").Single(button => button.TextContent.Contains("Importieren")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("confirm-overlay"),
            timeout: TimeSpan.FromSeconds(8));
        cut.FindAll(".confirm-overlay button").Single(button => button.TextContent.Contains("Bestätigen")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().NotContain("create-overlay"),
            timeout: TimeSpan.FromSeconds(8));

        api.ConfirmBodies.Should().ContainSingle().Which.Should().Contain("true");
        api.StatusRequestCount.Should().BeGreaterThanOrEqualTo(2);
        api.Operations.Should().ContainInOrder(
            "POST api/cookbooks/import-session/start",
            "GET api/cookbooks/import-session/session-1/status",
            "POST api/cookbooks/import-session/session-1/confirm");
    }

    /// <summary>
    /// Verifies that the test run uses the same centralized session monitoring loop after
    /// deleting the existing test recipe and starting the URL import.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task RunTestlauf_ShouldUseCentralSessionMonitoring_WhenConfirmationAccepted()
    {
        const string testUrl = "https://example.test/test-recipe";
        var api = new ControlledImportApi(testUrls: [testUrl]);
        var factory = new ApiClientTestFactory(api.HandleAsync);
        var importSessions = new Mock<IImportSessionService>(MockBehavior.Strict);
        var cut = RenderDialog(factory, importSessions, CreateUser(includeId: true));

        await cut.InvokeAsync(() => cut.Instance.Show());
        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("Testlauf"),
            timeout: TimeSpan.FromSeconds(5));
        cut.FindAll("button").Single(button => button.TextContent.Contains("Testlauf")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("confirm-overlay"),
            timeout: TimeSpan.FromSeconds(8));
        cut.FindAll(".confirm-overlay button").Single(button => button.TextContent.Contains("Bestätigen")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().NotContain("create-overlay"),
            timeout: TimeSpan.FromSeconds(8));

        api.ConfirmBodies.Should().ContainSingle().Which.Should().Contain("true");
        api.StatusRequestCount.Should().BeGreaterThanOrEqualTo(2);
        api.Operations.Should().ContainInOrder(
            "POST api/import/test-delete",
            "POST api/cookbooks/import-session/start",
            "GET api/cookbooks/import-session/session-1/status",
            "POST api/cookbooks/import-session/session-1/confirm");
    }

    /// <summary>
    /// Verifies that a test-run start response without a session id is counted as a failure
    /// and therefore does not close the dialog as successful.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task RunTestlauf_ShouldRemainOpen_WhenImportStartReturnsNoSessionId()
    {
        const string testUrl = "https://example.test/test-recipe";
        var api = new ControlledImportApi(testUrls: [testUrl], startReturnsSession: false);
        var factory = new ApiClientTestFactory(api.HandleAsync);
        var importSessions = new Mock<IImportSessionService>(MockBehavior.Strict);
        var cut = RenderDialog(factory, importSessions, CreateUser(includeId: true));

        await cut.InvokeAsync(() => cut.Instance.Show());
        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("Testlauf"),
            timeout: TimeSpan.FromSeconds(5));
        cut.FindAll("button").Single(button => button.TextContent.Contains("Testlauf")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("Keine Import-Session vom Server erhalten"),
            timeout: TimeSpan.FromSeconds(8));
        cut.Markup.Should().Contain("create-overlay");
        api.Operations.Should().Contain("POST api/cookbooks/import-session/start");
        api.Operations.Should().NotContain("GET api/cookbooks/import-session/session-1/status");
        api.ConfirmBodies.Should().BeEmpty();
    }

    /// <summary>
    /// Verifies that a failed URL import session is mapped to the localized unsupported-input
    /// message and keeps the dialog open for user correction.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task ImportFromUrl_ShouldShowLocalizedFailure_WhenSessionFailsAfterConfirmation()
    {
        var api = new ControlledImportApi(testUrls: [], importSucceeds: false);
        var factory = new ApiClientTestFactory(api.HandleAsync);
        var importSessions = new Mock<IImportSessionService>(MockBehavior.Strict);
        var cut = RenderDialog(factory, importSessions, CreateUser(includeId: true));

        await cut.InvokeAsync(() => cut.Instance.Show());
        cut.FindAll("button").Single(button => button.TextContent.Contains("Rezept von URL laden")).Click();
        cut.Find("input.form-control").Change("https://example.test/recipe");
        cut.FindAll("button").Single(button => button.TextContent.Contains("Importieren")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("confirm-overlay"),
            timeout: TimeSpan.FromSeconds(8));
        cut.FindAll(".confirm-overlay button").Single(button => button.TextContent.Contains("Bestätigen")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("Diese Datei oder URL kann nicht importiert werden"),
            timeout: TimeSpan.FromSeconds(8));
        cut.Markup.Should().Contain("create-overlay");
        api.ConfirmBodies.Should().ContainSingle().Which.Should().Contain("true");
    }

    /// <summary>
    /// Verifies that a failed test-run import is aggregated as a failure, mapped to the
    /// localized unsupported-input message and does not close the dialog as successful.
    /// </summary>
    /// <returns>A task that represents the asynchronous test operation.</returns>
    [Fact]
    public async Task RunTestlauf_ShouldShowLocalizedFailure_WhenSessionFailsAfterConfirmation()
    {
        const string testUrl = "https://example.test/test-recipe";
        var api = new ControlledImportApi(testUrls: [testUrl], importSucceeds: false);
        var factory = new ApiClientTestFactory(api.HandleAsync);
        var importSessions = new Mock<IImportSessionService>(MockBehavior.Strict);
        var cut = RenderDialog(factory, importSessions, CreateUser(includeId: true));

        await cut.InvokeAsync(() => cut.Instance.Show());
        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("Testlauf"),
            timeout: TimeSpan.FromSeconds(5));
        cut.FindAll("button").Single(button => button.TextContent.Contains("Testlauf")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("confirm-overlay"),
            timeout: TimeSpan.FromSeconds(8));
        cut.FindAll(".confirm-overlay button").Single(button => button.TextContent.Contains("Bestätigen")).Click();

        cut.WaitForAssertion(
            () => cut.Markup.Should().Contain("Diese Datei oder URL kann nicht importiert werden"),
            timeout: TimeSpan.FromSeconds(8));
        cut.Markup.Should().Contain("create-overlay");
        api.ConfirmBodies.Should().ContainSingle().Which.Should().Contain("true");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _context.Dispose();
    }

    private IRenderedComponent<CreateRecipeDialog> RenderDialog(
        ApiClientTestFactory factory,
        Mock<IImportSessionService> importSessions,
        ClaimsPrincipal user)
    {
        _context.Services.AddSingleton<ApiClient>(factory.Create());
        _context.Services.AddSingleton(importSessions.Object);
        _context.Services.AddSingleton<AuthenticationStateProvider>(new StaticAuthenticationStateProvider(user));
        return _context.Render<CreateRecipeDialog>();
    }

    private static ClaimsPrincipal CreateUser(bool includeId)
    {
        var claims = includeId
            ? new[] { new Claim(ClaimTypes.Name, "someone"), new Claim(ClaimTypes.NameIdentifier, "user-1") }
            : new[] { new Claim(ClaimTypes.Name, "someone") };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "test"));
    }

    private sealed class StaticAuthenticationStateProvider(ClaimsPrincipal user) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            return Task.FromResult(new AuthenticationState(user));
        }
    }

    private sealed class ControlledImportApi
    {
        private readonly object _sync = new();
        private readonly string[] _testUrls;
        private readonly bool _importSucceeds;
        private readonly bool _startReturnsSession;
        private bool _confirmed;

        public ControlledImportApi(string[] testUrls, bool importSucceeds = true, bool startReturnsSession = true)
        {
            _testUrls = testUrls;
            _importSucceeds = importSucceeds;
            _startReturnsSession = startReturnsSession;
        }

        public List<string> Operations { get; } = [];
        public List<string> ConfirmBodies { get; } = [];
        public int StatusRequestCount { get; private set; }

        public async Task<HttpResponseMessage> HandleAsync(HttpRequestMessage request)
        {
            var path = request.RequestUri!.AbsolutePath.TrimStart('/');
            lock (_sync)
            {
                Operations.Add($"{request.Method.Method} {path}");
            }

            if (request.Method == HttpMethod.Get && path == "api/import/test-urls")
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, JsonSerializer.Serialize(_testUrls));
            }

            if (request.Method == HttpMethod.Get && path == "api/cookbooks")
            {
                return ApiClientTestFactory.Json(HttpStatusCode.OK, "[]");
            }

            if (request.Method == HttpMethod.Post && path == "api/import/test-delete")
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            if (request.Method == HttpMethod.Post && path == "api/cookbooks/import-session/start")
            {
                var startJson = _startReturnsSession ? "{\"sessionId\":\"session-1\"}" : "{}";
                return ApiClientTestFactory.Json(HttpStatusCode.OK, startJson);
            }

            if (request.Method == HttpMethod.Post && path == "api/cookbooks/import-session/session-1/confirm")
            {
                var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync();
                lock (_sync)
                {
                    ConfirmBodies.Add(body);
                    _confirmed = true;
                }
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            if (request.Method == HttpMethod.Get && path == "api/cookbooks/import-session/session-1/status")
            {
                bool confirmed;
                lock (_sync)
                {
                    StatusRequestCount++;
                    confirmed = _confirmed;
                }

                var completedJson = _importSucceeds ? CompletedSuccessStatusJson : CompletedFailureStatusJson;
                return ApiClientTestFactory.Json(HttpStatusCode.OK, confirmed ? completedJson : WaitingStatusJson);
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private const string WaitingStatusJson = "{\"status\":\"Waiting\",\"waitingForConfirmation\":true,\"confirmationPrompt\":\"Proceed?\",\"result\":null}";
        private const string CompletedSuccessStatusJson = "{\"status\":\"Completed\",\"waitingForConfirmation\":false,\"confirmationPrompt\":null,\"result\":{\"success\":true,\"error\":null,\"created\":[]}}";
        private static readonly string CompletedFailureStatusJson = "{\"status\":\"Failed\",\"waitingForConfirmation\":false,\"confirmationPrompt\":null,\"result\":{\"success\":false,\"error\":" + JsonSerializer.Serialize(ImportOrchestrator.NoSuitableImportPluginError) + ",\"created\":[]}}";
    }

}
