using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Rezepte.Tests.TestHelpers;
using Rezepte.Web.Controllers;
using Rezepte.Web.Services;
using Rezepte.Web.Services.Validation;
using Xunit;

namespace Rezepte.Tests.Controllers;

/// <summary>
/// Class representing the auth controller tests.
/// </summary>
public class AuthControllerTests
{
    /// <summary>
    /// Register should redirect form post with a localized error when the username is rejected as reserved.
    /// </summary>
    [Fact]
    public async Task Register_ShouldRedirectWithLocalizedError_WhenUsernameIsReserved()
    {
        var users = new Mock<IUserService>();
        users.Setup(service => service.RegisterAsync("admin", "password123", It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, UsernameValidator.ReservedMessage, null));

        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateFormContext("Username=admin&Password=password123")
            }
        };

        var result = await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        result.Should().BeOfType<LocalRedirectResult>()
            .Which.Url.Should().Be($"/register?error={Uri.EscapeDataString("Dieser Benutzername ist reserviert.")}");
    }

    /// <summary>
    /// Register should redirect form post with a localized error for every known username validation failure,
    /// and with the generic registration-failed error for an unknown one.
    /// </summary>
    /// <param name="serviceError">The English error message returned by the user service.</param>
    /// <param name="expectedLocalizedError">The expected localized (German) error message shown on the form.</param>
    [Theory]
    [InlineData("The username must be between 3 and 20 characters long.", "Der Benutzername muss 3 bis 20 Zeichen lang sein.")]
    [InlineData("The username may only contain letters, numbers, underscores, and hyphens.", "Der Benutzername darf nur die Buchstaben A–Z (keine Umlaute, kein ß), Zahlen, Unterstriche und Bindestriche enthalten.")]
    [InlineData("This username cannot be used. Please choose another name.", "Dieser Benutzername kann nicht verwendet werden. Bitte einen anderen wählen.")]
    [InlineData("The username must not be an IP address or domain.", "Der Benutzername darf keine IP-Adresse oder Domain sein.")]
    [InlineData("The username is already taken.", "Der Benutzername ist bereits vergeben.")]
    [InlineData("Some unexpected service failure.", "Die Registrierung ist fehlgeschlagen.")]
    public async Task Register_ShouldRedirectWithLocalizedError_ForKnownAndUnknownServiceMessages(string serviceError, string expectedLocalizedError)
    {
        var users = new Mock<IUserService>();
        users.Setup(service => service.RegisterAsync("someone", "password123", It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, serviceError, null));

        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateFormContext("Username=someone&Password=password123")
            }
        };

        var result = await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        result.Should().BeOfType<LocalRedirectResult>()
            .Which.Url.Should().Be($"/register?error={Uri.EscapeDataString(expectedLocalizedError)}");
    }

    /// <summary>
    /// Register should redirect a form post with a localized error when the password is empty,
    /// without ever calling the user service (the check happens before registration is attempted).
    /// </summary>
    [Fact]
    public async Task Register_ShouldRedirectWithLocalizedError_WhenPasswordIsEmpty()
    {
        var users = new Mock<IUserService>();
        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateFormContext("Username=someone&Password=")
            }
        };

        var result = await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        result.Should().BeOfType<LocalRedirectResult>()
            .Which.Url.Should().Be($"/register?error={Uri.EscapeDataString("Bitte Benutzername und Passwort eingeben.")}");
        users.Verify(service => service.RegisterAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Register should redirect a form post with a localized error, including the rendered minimum
    /// length, when the password is shorter than 6 characters, without calling the user service.
    /// </summary>
    [Fact]
    public async Task Register_ShouldRedirectWithLocalizedError_WhenPasswordIsTooShort()
    {
        var users = new Mock<IUserService>();
        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateFormContext("Username=someone&Password=abcde")
            }
        };

        var result = await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        result.Should().BeOfType<LocalRedirectResult>()
            .Which.Url.Should().Be($"/register?error={Uri.EscapeDataString("Das Passwort muss mindestens 6 Zeichen lang sein.")}");
        users.Verify(service => service.RegisterAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Register should return the English error message unchanged for JSON requests.
    /// </summary>
    [Fact]
    public async Task Register_ShouldReturnEnglishError_WhenJson()
    {
        var users = new Mock<IUserService>();
        users.Setup(service => service.RegisterAsync("admin", "password123", It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, UsernameValidator.ReservedMessage, null));

        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateJsonContext("{ \"username\": \"admin\", \"password\": \"password123\" }")
            }
        };

        var result = await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().BeEquivalentTo(new { message = UsernameValidator.ReservedMessage });
    }

    /// <summary>
    /// Register should ignore a legacy "Email" field still sent by older clients.
    /// </summary>
    [Fact]
    public async Task Register_ShouldIgnoreEmail_WhenProvided()
    {
        var users = new Mock<IUserService>();
        users.Setup(service => service.RegisterAsync("legacyclient", "password123", It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null, new Rezepte.Web.Services.User("4", "legacyclient", string.Empty, false, DateTime.UtcNow)));

        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateFormContext("Username=legacyclient&Password=password123&Email=legacy@example.invalid")
            }
        };

        var result = await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        result.Should().BeOfType<LocalRedirectResult>().Which.Url.Should().Be("/login");
        users.Verify(service => service.RegisterAsync("legacyclient", "password123", It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Register should call user service with create demo data true when form checkbox checked.
    /// </summary>
    [Fact]
    public async Task Register_ShouldCallUserServiceWithCreateDemoDataTrue_WhenFormCheckboxChecked()
    {
        var users = new Mock<IUserService>();
        users.Setup(service => service.RegisterAsync("alice", "password123", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null, new Rezepte.Web.Services.User("1", "alice", string.Empty, false, DateTime.UtcNow)));

        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateFormContext("Username=alice&Password=password123&createDemoData=true")
            }
        };

        await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        users.Verify(service => service.RegisterAsync("alice", "password123", true, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Register should call user service with create demo data false when form checkbox unchecked.
    /// </summary>
    [Fact]
    public async Task Register_ShouldCallUserServiceWithCreateDemoDataFalse_WhenFormCheckboxUnchecked()
    {
        var users = new Mock<IUserService>();
        users.Setup(service => service.RegisterAsync("bob", "password123", false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null, new Rezepte.Web.Services.User("2", "bob", string.Empty, false, DateTime.UtcNow)));

        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateFormContext("Username=bob&Password=password123")
            }
        };

        await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        users.Verify(service => service.RegisterAsync("bob", "password123", false, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Register should call user service with create demo data from json when provided.
    /// </summary>
    [Fact]
    public async Task Register_ShouldCallUserServiceWithCreateDemoDataFromJson_WhenProvided()
    {
        var users = new Mock<IUserService>();
        users.Setup(service => service.RegisterAsync("carol", "password123", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null, new Rezepte.Web.Services.User("3", "carol", string.Empty, false, DateTime.UtcNow)));

        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateJsonContext("{ \"username\": \"carol\", \"password\": \"password123\", \"createDemoData\": true }")
            }
        };

        await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        users.Verify(service => service.RegisterAsync("carol", "password123", true, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Register should reject a form post with a missing or invalid antiforgery token.
    /// </summary>
    [Fact]
    public async Task Register_ShouldRejectFormPost_WhenAntiforgeryTokenIsInvalid()
    {
        var users = new Mock<IUserService>();
        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = CreateFormContext("Username=mallory&Password=password123")
            }
        };

        var result = await controller.Register(CreateAntiforgery(isValid: false), CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
        users.Verify(service => service.RegisterAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Register should reject content types that are neither form nor JSON.
    /// </summary>
    [Fact]
    public async Task Register_ShouldReturnUnsupportedMediaType_ForPlainTextContent()
    {
        var users = new Mock<IUserService>();
        var context = CreateJsonContext("{ \"username\": \"mallory\", \"password\": \"password123\" }");
        context.Request.ContentType = "text/plain";
        var controller = new AuthController(users.Object, LocalizerTestFactory.Create())
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };

        var result = await controller.Register(CreateAntiforgery(isValid: true), CancellationToken.None);

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status415UnsupportedMediaType);
        users.Verify(service => service.RegisterAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static IAntiforgery CreateAntiforgery(bool isValid)
    {
        var antiforgery = new Mock<IAntiforgery>();
        antiforgery.Setup(a => a.IsRequestValidAsync(It.IsAny<HttpContext>())).ReturnsAsync(isValid);
        return antiforgery.Object;
    }

    private static DefaultHttpContext CreateFormContext(string formBody)
    {
        return new DefaultHttpContext
        {
            Request =
            {
                ContentType = "application/x-www-form-urlencoded",
                Body = new MemoryStream(Encoding.UTF8.GetBytes(formBody))
            }
        };
    }

    private static DefaultHttpContext CreateJsonContext(string jsonBody)
    {
        return new DefaultHttpContext
        {
            Request =
            {
                ContentType = "application/json",
                Body = new MemoryStream(Encoding.UTF8.GetBytes(jsonBody))
            }
        };
    }
}
