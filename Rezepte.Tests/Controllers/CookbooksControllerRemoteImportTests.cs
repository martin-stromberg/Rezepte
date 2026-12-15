using System.Net;
using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Rezepte.Web.Controllers;
using Rezepte.Web.Services;
using Rezepte.Web.Services.Http;
using Xunit;

namespace Rezepte.Tests.Controllers;

/// <summary>
/// Tests that URL import endpoints do not expose remote response bodies or exception details.
/// </summary>
public class CookbooksControllerRemoteImportTests
{
    private const string PublicUrl = "https://93.184.216.34/recipe";

    /// <summary>
    /// Download failures are mapped to fixed messages without a detail property.
    /// </summary>
    /// <param name="failure">Failure reported by the fetcher.</param>
    /// <param name="expectedMessage">Expected client message.</param>
    [Theory]
    [InlineData(RemoteContentFailure.HttpError, "Remote request failed: Forbidden")]
    [InlineData(RemoteContentFailure.AddressNotAllowed, "URLs pointing to internal network addresses are not allowed.")]
    [InlineData(RemoteContentFailure.TooManyRedirects, "The remote server returned too many redirects.")]
    [InlineData(RemoteContentFailure.ResponseTooLarge, "The remote content exceeds the maximum allowed size.")]
    [InlineData(RemoteContentFailure.RequestFailed, "The remote server could not be reached.")]
    public async Task StartImportSession_ShouldMapFailureWithoutDetail(RemoteContentFailure failure, string expectedMessage)
    {
        var fetcher = new Mock<IRemoteContentFetcher>();
        fetcher.Setup(f => f.FetchAsync(It.IsAny<Uri>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RemoteContentResult.Failed(failure, HttpStatusCode.Forbidden));
        var controller = CreateController(fetcher.Object);

        var result = await controller.StartImportSessionNoCookbook(new CookbooksController.ImportUrlRequest(PublicUrl), null!, CancellationToken.None);

        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(badRequest.Value));
        json.RootElement.GetProperty("message").GetString().Should().Be(expectedMessage);
        json.RootElement.TryGetProperty("detail", out _).Should().BeFalse();
    }

    /// <summary>
    /// Unexpected download exceptions are not passed to the client.
    /// </summary>
    [Fact]
    public async Task StartImportSession_ShouldNotExposeExceptionMessage()
    {
        var fetcher = new Mock<IRemoteContentFetcher>();
        fetcher.Setup(f => f.FetchAsync(It.IsAny<Uri>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("secret internal detail"));
        var controller = CreateController(fetcher.Object);

        var result = await controller.StartImportSessionNoCookbook(new CookbooksController.ImportUrlRequest(PublicUrl), null!, CancellationToken.None);

        var problem = result.Should().BeOfType<ObjectResult>().Subject;
        problem.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        JsonSerializer.Serialize(problem.Value).Should().NotContain("secret internal detail");
    }

    /// <summary>
    /// URLs targeting internal addresses are rejected before any download.
    /// </summary>
    [Fact]
    public async Task ImportFromUrl_ShouldRejectInternalUrlWithoutFetching()
    {
        var fetcher = new Mock<IRemoteContentFetcher>(MockBehavior.Strict);
        var controller = CreateController(fetcher.Object);

        var result = await controller.ImportFromUrl(new CookbooksController.ImportUrlRequest("http://169.254.169.254/latest/meta-data"), null!, CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
        fetcher.VerifyNoOtherCalls();
    }

    private static CookbooksController CreateController(IRemoteContentFetcher fetcher)
    {
        var controller = new CookbooksController(
            Mock.Of<ICookbookService>(),
            Mock.Of<IRecipeService>(),
            fetcher,
            NullLogger<CookbooksController>.Instance);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user-1")], "Test"))
            }
        };
        return controller;
    }
}
