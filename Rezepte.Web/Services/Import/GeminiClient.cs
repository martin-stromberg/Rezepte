using Google.Api;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rezepte.Web.Configuration;
using Rezepte.Web.Security;
using Rezepte.Web.Services.Http;
using Rezepte.Web.Extensions;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Rezepte.Web.Services.Import;

/// <summary>
/// Represents the gemini client class.
/// </summary>
public class GeminiClient : IGeminiClient
{
    private readonly HttpClient _apiClient;
    private readonly IGoogleCredentialsProvider _provider;
    private readonly ILogger<GeminiClient> _logger;
    private readonly IRemoteContentFetcher _remoteContent;
    private readonly ImageOptions _imageOptions;
    private GoogleCredential? _credential;
    private readonly object _initLock = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="GeminiClient"/> class.
    /// </summary>
    /// <param name="apiClient">The api client parameter.</param>
    /// <param name="provider">The provider parameter.</param>
    /// <param name="logger">The logger parameter.</param>
    /// <param name="remoteContent">Downloads recipe images referenced by the extracted recipe.</param>
    /// <param name="imageOptions">Size and content type limits for downloaded recipe images.</param>
    public GeminiClient(
        System.Net.Http.IHttpClientFactory apiClient,
        IGoogleCredentialsProvider provider,
        ILogger<GeminiClient> logger,
        IRemoteContentFetcher remoteContent,
        IOptions<ImageOptions> imageOptions)
    {
        _apiClient = apiClient.CreateClient();
        _provider = provider;
        _logger = logger;
        _remoteContent = remoteContent;
        _imageOptions = imageOptions.Value;
    }

    private async Task InitHttpClientAsync()
    {
        // avoid reinitializing headers repeatedly
        if (_apiClient.DefaultRequestHeaders.Authorization != null || _apiClient.DefaultRequestHeaders.Contains("x-goog-api-key"))
            return;

        var apiKey = _provider.GetGeminiApiKey();
        var diagnostics = _provider.GetDiagnostics();
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogInformation(
                "Initializing Gemini client with API key from {Source}; API key configured: {Configured}",
                diagnostics.GeminiApiKeySource,
                diagnostics.GeminiApiKeyConfigured);
            _apiClient.DefaultRequestHeaders.Add("x-goog-api-key", apiKey);
            return;
        }

        _logger.LogInformation("Gemini API key is not configured.");

        var serviceAccountPath = diagnostics.ServiceAccountFilePath;
        if (string.IsNullOrWhiteSpace(serviceAccountPath))
        {
            _logger.LogWarning("Gemini service account path is not configured.");
            throw new InvalidOperationException("No Gemini API key configured and no service account path configured.");
        }

        if (!diagnostics.ServiceAccountFileExists)
        {
            _logger.LogWarning(
                "Gemini service account file was not found at {ServiceAccountFilePath}; source: {Source}",
                serviceAccountPath,
                diagnostics.ServiceAccountSource);
            throw new InvalidOperationException($"No Gemini API key configured and service account file was not found at '{serviceAccountPath}'.");
        }

        try
        {
            lock (_initLock)
            {
                if (_credential == null)
                {
                    // GoogleCredential.FromFile(string) is obsolete (potential security risk
                    // loading an unvalidated credential configuration); CredentialFactory.FromFile<T>
                    // loads a specifically-typed credential instead, converted back via
                    // ToGoogleCredential() for CreateScoped.
                    _credential = CredentialFactory.FromFile<ServiceAccountCredential>(serviceAccountPath)
                        .ToGoogleCredential()
                        .CreateScoped("https://www.googleapis.com/auth/generative-language");
                }
            }

            if (_credential is not null)
            {
                var accessToken = await _credential.UnderlyingCredential.GetAccessTokenForRequestAsync();
                _apiClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                return;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to load Gemini service account file at {ServiceAccountFilePath}; exception type: {ExceptionType}; message: {Message}",
                serviceAccountPath,
                ex.GetType().Name,
                ex.Message);
            throw new InvalidOperationException($"Failed to load Gemini service account file at '{serviceAccountPath}'.", ex);
        }

        throw new InvalidOperationException($"No Gemini API key configured and service account file at '{serviceAccountPath}' could not provide credentials.");
    }

    /// <summary>
    /// extracts the recipe async.
    /// </summary>
    /// <param name="ocrText">The ocr text parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    public async Task<AIRecipe[]> ExtractRecipeAsync(string ocrText, CancellationToken ct = default)
    {
        await InitHttpClientAsync();

        var prompt = $@"
Hier ist ein OCR-Text von einer Rezeptkarte. Bitte extrahiere:
- Titel des Rezepts
- Anzahl der Portionen (falls vorhanden)
- Zeiten (falls vorhanden)
- Zutatenliste (als Array)
- Zubereitungsschritte (als Fließtext)
- Ignoriere Logos, Kategorien, Kartennummern, Handschrift, Anmerkungen, Datum

Gib die Informationen wie folgt aus.
Gib das genauso an, mit ** bei den Überschriften und Doppelpunkten, wie im Beispiel. 
Gib das Ergebnis auch nicht als json oder anderes Format aus, sondern nur als reinen Text.
Ersetzte die Platzhalter {{...}} mit den entsprechenden Werten aus dem OCR-Text.
Die einzelnen Werte dürfen keine doppelten ** enthalten. Ersetzte sie durch einfach *.
Wenn du etwas nicht findest, lasse das Feld leer.
Wenn du Rechtschreibfehler im OCR-Text findest, korrigiere diese bitte.

Beispielausgabe:
**Titel des Rezepts:** {{Hier der Titel}}

**Portionen:** {{Anzahl Personen oder leer lassen}}
**Vorbereitungszeit:** {{Zeit oder leer lassen}}
**Kochzeit:** {{Zeit oder leer lassen}}

**Zutatenliste:** 
{{Zutat 1}}
{{Zutat 2}}
{{Zutat 3}}
{{...}}

**Zubereitungsschritte:**
{{Fließtext}}




OCR-Text:
""{ocrText}""
";

        var requestBody = new
        {
            contents = new[]
            {
                new { role = "user", parts = new[] { new { text = prompt } } }
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var model = "gemini-2.5-flash-lite";

        _logger.LogInformation("Sending request to Gemini model {Model}", model);
        _logger.LogDebug("Request Body length: {Len}", json.Length);

        using var resp = await _apiClient.PostAsync(
            $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent",
            content, ct);
        resp.EnsureSuccessStatusCode();

        var responseJson = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(responseJson);
        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<AIRecipe>();

        return new AIRecipe[] { await ParseRecipeAsync(text, ct) };
    }

    /// <summary>
    /// extracts the recipe from url async.
    /// </summary>
    /// <param name="responseContent">The response content parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    public async Task<AIRecipe[]> ExtractRecipeFromUrlAsync(string responseContent, CancellationToken ct = default)
    {
        await InitHttpClientAsync();

        var prompt = $@"
Hier ist Html-Code von einer Webseite, von der erwartet wir dass sie ein Kochrezept enthält. Bitte extrahiere:
- Titel des Rezepts
- Anzahl der Portionen (falls vorhanden)
- Zeiten (falls vorhanden)
- Zutatenliste
- Zubereitungsschritte 
- Rezeptbild (falls vorhanden)
- Ignoriere Navigation, Werbung, Kommentare, Bewertungen, Logos, Kategorien

Gib die Informationen wie folgt aus.
Gib das genauso an, mit ** bei den Überschriften und Doppelpunkten, wie im Beispiel. 
Gib das Ergebnis auch nicht als json oder anderes Format aus, sondern nur als reinen Text.
Ersetzte die Platzhalter {{...}} mit den entsprechenden Werten aus dem OCR-Text.
Die einzelnen Werte dürfen keine doppelten ** enthalten. Ersetzte sie durch einfach *.
Wenn du etwas nicht findest, lasse das Feld leer.
Wenn du Rechtschreibfehler im OCR-Text findest, korrigiere diese bitte.

Beispielausgabe:
**Titel des Rezepts:** {{Hier der Titel}}

**Portionen:** {{Anzahl Personen oder leer lassen}}
**Vorbereitungszeit:** {{Zeit in Minuten oder leer lassen}}
**Kochzeit:** {{Zeit in Minuten oder leer lassen}}

**Bild-URL:** {{Hier die Bild-URL oder leer lassen}}

**Zutatenliste:** 
{{Zutat 1}}
{{Zutat 2}}
{{Zutat 3}}
{{...}}

**Zubereitungsschritte:**
{{Fließtext}}

Html-Code:
""{responseContent}""
";

        var requestBody = new
        {
            contents = new[]
            {
                new { role = "user", parts = new[] { new { text = prompt } } }
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var model = "gemini-2.5-flash-lite";

        _logger.LogInformation("Sending request to Gemini model {Model}", model);
        _logger.LogDebug("Request Body length: {Len}", json.Length);

        using var resp = await _apiClient.PostAsync(
            $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent",
            content, ct);
        resp.EnsureSuccessStatusCode();

        var responseJson = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(responseJson);
        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<AIRecipe>();

        return new AIRecipe[] { await ParseRecipeAsync(text, ct) };
    }

    private async Task<AIRecipe> ParseRecipeAsync(string recipeContent, CancellationToken ct)
    {
        var informationSet = ExtractInformation(recipeContent);
        var expectedKeys = new[]
        {
            "Titel des Rezepts",
            "Portionen",
            "Vorbereitungszeit",
            "Kochzeit",
            "Bild-URL",
            "Zutatenliste",
            "Zubereitungsschritte"
        };

        AIRecipe extractedRecipe = new AIRecipe();
        extractedRecipe.Title = ParseInformation(recipeContent, "Titel des Rezepts");
        extractedRecipe.Ingredients = ParseInformation(recipeContent, "Zutatenliste").Split("\r\n").Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line.TrimStart(' ', '*')).ToList();
        extractedRecipe.Instructions = ParseInformation(recipeContent, "Zubereitungsschritte");
        extractedRecipe.Portions = ParsePortion(ParseInformation(recipeContent, "Portionen"));
        extractedRecipe.PreparationTimeInMinutes = ParseMinutes(ParseInformation(recipeContent, "Vorbereitungszeit"));
        extractedRecipe.CookingTimeInMinutes += ParseInformation(recipeContent, "Kochzeit").ToInt32(0);
        extractedRecipe.ImageUri = ParseInformation(recipeContent, "Bild-URL");
        if (string.IsNullOrWhiteSpace(extractedRecipe.Instructions))
            extractedRecipe.Instructions = string.Join("\r\n", informationSet.Where(i => !expectedKeys.Contains(i.Key)).SelectMany(i => new string[] { $"{i.Key}:", i.Value, "\r\n" })).Trim();
        if (!string.IsNullOrWhiteSpace(extractedRecipe.ImageUri))
        {
            extractedRecipe.ImageData = await TryDownloadImageAsync(extractedRecipe.ImageUri, ct);
        }
        return extractedRecipe;
    }

    // The image URL is produced by the model from untrusted page content, so it is validated like any
    // user supplied URL and downloaded with the image size and content type limits.
    private async Task<byte[]?> TryDownloadImageAsync(string imageUrl, CancellationToken ct)
    {
        var (allowed, error, uri) = await RemoteUrlGuard.TryValidateAsync(imageUrl.Trim(), ct);
        if (!allowed || uri is null)
        {
            _logger.LogWarning("Skipping recipe image download from {ImageUri}: {Reason}", imageUrl, error);
            return null;
        }

        try
        {
            var result = await _remoteContent.FetchAsync(uri, _imageOptions.MaxSizeBytes, ct);
            if (!result.Success || result.Content is null)
            {
                _logger.LogWarning("Could not download recipe image from {ImageUri}: {Failure} ({StatusCode})", uri, result.Failure, (int)result.StatusCode);
                return null;
            }

            await using var content = result.Content;
            if (result.ContentType is null
                || !_imageOptions.AllowedContentTypes.Contains(result.ContentType, StringComparer.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Skipping recipe image from {ImageUri}: content type {ContentType} is not allowed", uri, result.ContentType);
                return null;
            }

            return content.ToArray();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not download recipe image from {ImageUri}", uri);
            return null;
        }
    }

    private int ParseMinutes(string text)
    {
        var input = text.ToLower().Trim();

        // Sonderfall: "1 1/2 Std." → 90 Minuten
        var bruchRegex = new Regex(@"(\d+)\s+(\d+)/(\d+)\s*std");
        var bruchMatch = bruchRegex.Match(input);
        if (bruchMatch.Success)
        {
            int ganz = int.Parse(bruchMatch.Groups[1].Value);
            int zähler = int.Parse(bruchMatch.Groups[2].Value);
            int nenner = int.Parse(bruchMatch.Groups[3].Value);
            return (int)Math.Round((ganz + (double)zähler / nenner) * 60);
        }

        // Bereichsangaben: "6-8 Min." oder "30-35 Min."
        var bereichRegex = new Regex(@"(\d+)\s*-\s*(\d+)\s*(min|std)");
        var bereichMatch = bereichRegex.Match(input);
        if (bereichMatch.Success)
        {
            int max = int.Parse(bereichMatch.Groups[2].Value);
            string einheit = bereichMatch.Groups[3].Value;
            return einheit == "std" ? max * 60 : max;
        }

        // Einzelangaben: "ca. 25 Min.", "30 Min.", "1 Std."
        var einzelRegex = new Regex(@"(\d+)(?:\s*std|\s*min)");
        var einzelMatch = einzelRegex.Match(input);
        if (einzelMatch.Success)
        {
            int wert = int.Parse(einzelMatch.Groups[1].Value);
            if (input.Contains("std")) return wert * 60;
            return wert;
        }

        return 0;
    }

    private int ParsePortion(string text)
    {
        return (text.Split(' ').FirstOrDefault() ?? string.Empty).ToInt32(0);
    }

    private string ParseInformation(string recipeContent, string sectionName)
    {
        return string.Join("\r\n", recipeContent
            .Replace("\r\n", "\n")
            .Replace("\r", "\rn")
            .Split("\n")
            .Select(line => line)
            .SkipWhile(line => !line.StartsWith($"**{sectionName}:**"))
            .Select(line => line.Replace($"**{sectionName}:**", "").Trim())
            .TakeWhile(line => !line.StartsWith("**")
            )).Trim();
    }
    private KeyValuePair<string, string>[] ExtractInformation(string recipeContent)
    {
        var names = recipeContent.Replace("\r\n", "\n")
            .Replace("\r", "\rn")
            .Split("\n")
            .Where(line => line.StartsWith("**"))
            .Select(line => line.Trim('*').Trim(':'));
        return names.Select(name => new KeyValuePair<string, string>(name, ParseInformation(recipeContent, name))).ToArray();
    }

    /// <summary>
    /// Determines whether service account.
    /// </summary>
    /// <returns>The result.</returns>
    public bool HasServiceAccount()
    {
        return _provider.GetDiagnostics().ServiceAccountFileExists;
    }
    /// <summary>
    /// Determines whether api key.
    /// </summary>
    /// <returns>The result.</returns>
    public bool HasApiKey()
    {
        return _provider.GetDiagnostics().GeminiApiKeyConfigured;
    }
}
