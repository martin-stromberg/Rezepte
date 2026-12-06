using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Rezepte.Tests.TestSupport;
using Rezepte.Web.Services;
using Xunit;

namespace Rezepte.Tests.Controllers;

/// <summary>
/// Base class for multipart upload integration tests against the
/// <c>import-session/start-file</c> endpoints. Derived classes run the same cases against
/// the application without a path base and with <c>PathBase=/rezepte</c>.
/// </summary>
public abstract class CookbooksImportSessionFileTestsBase
{
    /// <summary>
    /// Gets the request path prefix the application under test is configured with
    /// (<c>""</c> for a domain-root deployment, <c>/rezepte</c> for the path-base deployment).
    /// </summary>
    protected abstract string Prefix { get; }

    /// <summary>
    /// Creates the application factory for the test.
    /// </summary>
    /// <returns>The factory.</returns>
    protected abstract SqliteFileWebApplicationFactory CreateFactory();

    /// <summary>
    /// A valid multipart upload returns HTTP 200 with a session id.
    /// </summary>
    [Fact]
    public async Task StartFile_ShouldReturnSessionId_ForValidMultipartUpload()
    {
        await using var factory = CreateFactory();
        using var client = CreateAuthenticatedClient(factory, out _);

        using var content = CreateMultipartContent("photo.png", "image/png", CreatePayload(1024));
        using var response = await client.PostAsync($"{Prefix}/api/cookbooks/import-session/start-file", content);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("sessionId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// A valid multipart upload against the cookbook variant returns HTTP 200 with a session id.
    /// </summary>
    [Fact]
    public async Task StartFile_ShouldReturnSessionId_ForValidMultipartUpload_WithCookbook()
    {
        await using var factory = CreateFactory();
        using var client = CreateAuthenticatedClient(factory, out _);
        var cookbookId = await CreateCookbookAsync(client);

        using var content = CreateMultipartContent("photo.png", "image/png", CreatePayload(1024));
        using var response = await client.PostAsync($"{Prefix}/api/cookbooks/{cookbookId}/import-session/start-file", content);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("sessionId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// A POST without the file form field is rejected with HTTP 400 and an evaluable JSON body.
    /// </summary>
    [Fact]
    public async Task StartFile_ShouldReturn400WithBody_WhenFileMissing()
    {
        await using var factory = CreateFactory();
        using var client = CreateAuthenticatedClient(factory, out _);

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent("not-a-file"), "other");
        using var response = await client.PostAsync($"{Prefix}/api/cookbooks/import-session/start-file", content);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("No file uploaded.");
    }

    /// <summary>
    /// An empty (zero byte) file is rejected with HTTP 400 and an evaluable JSON body.
    /// </summary>
    [Fact]
    public async Task StartFile_ShouldReturn400WithBody_WhenFileEmpty()
    {
        await using var factory = CreateFactory();
        using var client = CreateAuthenticatedClient(factory, out _);

        using var content = CreateMultipartContent("empty.png", "image/png", []);
        using var response = await client.PostAsync($"{Prefix}/api/cookbooks/import-session/start-file", content);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("No file uploaded.");
    }

    /// <summary>
    /// The cookbook variant returns HTTP 404 for a cookbook that does not exist or is not owned.
    /// </summary>
    [Fact]
    public async Task StartFile_ShouldReturn404_WhenCookbookNotOwned()
    {
        await using var factory = CreateFactory();
        using var client = CreateAuthenticatedClient(factory, out _);

        using var content = CreateMultipartContent("photo.png", "image/png", CreatePayload(1024));
        using var response = await client.PostAsync($"{Prefix}/api/cookbooks/not-owned-cookbook/import-session/start-file", content);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        body.Should().Contain("Cookbook not found.");
    }

    /// <summary>
    /// A truncated multipart body is rejected with HTTP 400 and the standard
    /// ValidationProblemDetails body of the automatic model binding rejection — never a
    /// connection-level failure or an empty response. This proves the
    /// InvalidModelStateResponseFactory keeps the malformed-upload rejection evaluable for
    /// clients behind a reverse proxy.
    /// </summary>
    [Fact]
    public async Task StartFile_ShouldReturn400WithEvaluableBody_WhenMultipartBodyTruncated()
    {
        await using var factory = CreateFactory();
        using var client = CreateAuthenticatedClient(factory, out _);

        const string boundary = "truncated-boundary";
        // Declare a full multipart section but cut the body off before the final boundary,
        // so the form reader cannot complete the multipart parse.
        var truncated = $"--{boundary}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"photo.png\"\r\nContent-Type: image/png\r\n\r\n";
        using var content = new StringContent(truncated, Encoding.UTF8, "multipart/form-data");
        content.Headers.Remove("Content-Type");
        content.Headers.TryAddWithoutValidation("Content-Type", $"multipart/form-data; boundary={boundary}");
        using var response = await client.PostAsync($"{Prefix}/api/cookbooks/import-session/start-file", content);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json",
            "the standard validation rejection must use a problem details content type");
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        root.TryGetProperty("title", out var title).Should().BeTrue(
            "the rejection must be a ValidationProblemDetails body, but was: {0}", body);
        title.GetString().Should().Be("One or more validation errors occurred.");
        root.TryGetProperty("errors", out var errors).Should().BeTrue(
            "the ValidationProblemDetails body must carry the model state errors, but was: {0}", body);
        errors.ValueKind.Should().Be(JsonValueKind.Object);
        root.TryGetProperty("status", out var status).Should().BeTrue(
            "the standard problem details body must carry the status field, but was: {0}", body);
        status.GetInt32().Should().Be(400);
        root.TryGetProperty("traceId", out var traceId).Should().BeTrue(
            "the standard problem details body must carry a traceId, but was: {0}", body);
        traceId.GetString().Should().NotBeNullOrWhiteSpace(
            "the traceId must correlate the rejection, but was: {0}", body);
    }

    private static HttpClient CreateAuthenticatedClient(SqliteFileWebApplicationFactory factory, out string userId)
    {
        userId = $"user-{Guid.NewGuid():N}";
        var tokenService = factory.Services.GetRequiredService<ITokenService>();
        var token = tokenService.CreateToken(userId, "test-user", isAdmin: false);
        var client = factory.CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<string> CreateCookbookAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            $"{Prefix}/api/cookbooks",
            new { name = $"Upload test {Guid.NewGuid():N}"[..20], description = (string?)null });
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("The create response did not contain a cookbook id.");
    }

    private static MultipartFormDataContent CreateMultipartContent(string fileName, string contentType, byte[] payload)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "file", fileName);
        return content;
    }

    private static byte[] CreatePayload(int length)
    {
        var payload = new byte[length];
        new Random(42).NextBytes(payload);
        return payload;
    }
}

/// <summary>
/// Multipart upload integration tests against the application running at the domain root
/// (no <c>PathBase</c>).
/// </summary>
public sealed class CookbooksImportSessionFileTests : CookbooksImportSessionFileTestsBase
{
    /// <inheritdoc />
    protected override string Prefix => string.Empty;

    /// <inheritdoc />
    protected override SqliteFileWebApplicationFactory CreateFactory()
        => new(Path.Combine(Path.GetTempPath(), $"rezepte-import-file-{Guid.NewGuid():N}.db"));
}

/// <summary>
/// Multipart upload integration tests against the application running with
/// <c>PathBase=/rezepte</c>, proving that pipeline, UsePathBase, model binding and the
/// controller work under the documented reverse-proxy path prefix.
/// </summary>
public sealed class CookbooksImportSessionFilePathBaseTests : CookbooksImportSessionFileTestsBase
{
    /// <inheritdoc />
    protected override string Prefix => PathBaseSqliteFileWebApplicationFactory.PathBase;

    /// <inheritdoc />
    protected override SqliteFileWebApplicationFactory CreateFactory()
        => new PathBaseSqliteFileWebApplicationFactory(Path.Combine(Path.GetTempPath(), $"rezepte-import-file-pb-{Guid.NewGuid():N}.db"));
}
