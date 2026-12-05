using System.Text.Json;
using Microsoft.Playwright;

namespace Rezepte.Tests.Browser.Infrastructure;

/// <summary>
/// Seeds cookbooks for the currently logged-in browser test user through the real application
/// API, using a bearer session token fetched via the page's cookie session.
/// </summary>
public static class CookbookSeedHelper
{
    /// <summary>
    /// Creates a cookbook for the logged-in test user through the real application API and returns its id.
    /// </summary>
    /// <param name="page">The logged-in page; its browser context cookies authenticate the API calls.</param>
    /// <param name="baseAddress">The effective public base address of the application under test
    /// (including the path prefix for path-base deployments).</param>
    /// <param name="name">The cookbook name.</param>
    /// <returns>A task that resolves to the id of the created cookbook.</returns>
    public static async Task<string> CreateCookbookAsync(IPage page, string baseAddress, string name)
    {
        var token = await RecipeSeedHelper.GetSessionTokenAsync(page, baseAddress);
        var response = await page.Context.APIRequest.PostAsync(
            $"{baseAddress}/api/cookbooks",
            new APIRequestContextOptions
            {
                Headers = new Dictionary<string, string>
                {
                    ["Authorization"] = $"Bearer {token}"
                },
                DataObject = new { name, description = (string?)null }
            });

        if (!response.Ok)
        {
            throw new InvalidOperationException(
                $"Creating the cookbook '{name}' failed with status {response.Status}: {await response.TextAsync()}");
        }

        using var document = JsonDocument.Parse(await response.TextAsync());
        if (document.RootElement.TryGetProperty("id", out var idElement)
            || document.RootElement.TryGetProperty("Id", out idElement))
        {
            return idElement.GetString()
                ?? throw new InvalidOperationException($"The create response for cookbook '{name}' contained a null id.");
        }

        throw new InvalidOperationException($"The create response for cookbook '{name}' did not contain an id.");
    }
}
