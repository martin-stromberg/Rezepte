using System.Net;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Components.Settings;
using Rezepte.Web.ViewModels;
using Xunit;

namespace Rezepte.Tests.Components.Settings;

/// <summary>
/// bUnit tests for <see cref="UserAdmin"/>: the admin user management table and the new-user
/// form must not contain an e-mail field.
/// </summary>
public sealed class UserAdminTests : IDisposable
{
    private const string UsersJson = "[{\"id\":\"user-1\",\"username\":\"alice\",\"isAdmin\":true}]";

    private readonly BunitContext _context = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="UserAdminTests"/> class.
    /// </summary>
    public UserAdminTests()
    {
        _context.Services.AddLogging();
        _context.Services.AddLocalization();
        _context.Services.AddScoped<UserAdminViewModel>();
        _context.AddAuthorization().SetAuthorized("admin").SetRoles("Admin");
    }

    /// <summary>
    /// Neither the new-user form nor the users table contains an e-mail input, column, or the word "E-Mail".
    /// </summary>
    [Fact]
    public void Render_ShouldNotContainEmailField()
    {
        var factory = new ApiClientTestFactory(_ => ApiClientTestFactory.Json(HttpStatusCode.OK, UsersJson));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserAdmin>();
        cut.WaitForAssertion(() => cut.Find("table"));

        cut.FindAll("input[type='email']").Should().BeEmpty();
        cut.Markup.Should().NotContain("E-Mail");
    }

    /// <summary>
    /// After saving a row, the status message keeps a sticky position at the top of the viewport
    /// (<c>position-sticky top-0</c>) rather than only appearing once at the top of the page, so it
    /// stays visible while scrolling a long user list instead of being scrolled out of view
    /// (regression test for the finding that saving a row far down a long list left the message
    /// above the visible area).
    /// </summary>
    [Fact]
    public void Save_ShouldShowStickyMessage()
    {
        var factory = new ApiClientTestFactory(request => request.Method == HttpMethod.Put
            ? new HttpResponseMessage(HttpStatusCode.NoContent)
            : ApiClientTestFactory.Json(HttpStatusCode.OK, UsersJson));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserAdmin>();
        cut.WaitForAssertion(() => cut.Find("table"));

        cut.Find("button.btn-primary").Click();

        cut.WaitForAssertion(() => cut.Find(".alert-success"));
        var message = cut.Find(".alert-success");
        message.TextContent.Should().Be("Benutzer gespeichert.");
        message.ClassList.Should().Contain("position-sticky");
        message.ClassList.Should().Contain("top-0");
    }

    /// <summary>
    /// Saving a row reports the same not-signed-in message as the view model's <c>LoadAsync</c>
    /// when the server already invalidated the session, instead of the generic save-failed message.
    /// </summary>
    [Fact]
    public void Save_ShouldShowNotSignedInMessage_WhenSessionIsInvalidated()
    {
        var factory = new ApiClientTestFactory(request => request.Method == HttpMethod.Put
            ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
            : ApiClientTestFactory.Json(HttpStatusCode.OK, UsersJson));
        _context.Services.AddSingleton(factory.Create());

        var cut = _context.Render<UserAdmin>();
        cut.WaitForAssertion(() => cut.Find("table"));

        cut.Find("button.btn-primary").Click();

        cut.WaitForAssertion(() => cut.Find(".alert-danger"));
        cut.Find(".alert-danger").TextContent.Should().Be("Nicht angemeldet.");
    }

    /// <summary>
    /// Disposes the bUnit test context.
    /// </summary>
    public void Dispose()
    {
        _context.Dispose();
    }
}
