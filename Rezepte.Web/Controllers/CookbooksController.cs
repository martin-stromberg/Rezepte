using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rezepte.Web.Entities;
using Rezepte.Web.Extensions;
using Rezepte.Web.Security;
using Rezepte.Web.Services;
using Rezepte.Web.Services.Http;
using Rezepte.Web.Services.Import;
using static Rezepte.Web.Controllers.RecipesController;

namespace Rezepte.Web.Controllers;

/// <summary>
/// Represents the cookbooks controller.
/// </summary>
/// <param name="cookbooks">The cookbooks parameter.</param>
/// <param name="recipes">The recipes parameter.</param>
/// <param name="remoteContent">The remote content parameter.</param>
/// <param name="logger">The logger parameter.</param>
[ApiController]
[Route("api/[controller]")]
// Bearer-only: cookie authentication is not accepted so that cross-site requests cannot mutate data (CSRF).
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class CookbooksController(ICookbookService cookbooks, IRecipeService recipes, IRemoteContentFetcher remoteContent, ILogger<CookbooksController> logger) : ApiControllerBase
{
    private readonly ICookbookService _cookbooks = cookbooks;
    private readonly IRecipeService _recipes = recipes;
    private readonly IRemoteContentFetcher _remoteContent = remoteContent;
    private readonly ILogger<CookbooksController> _logger = logger;

    /// <summary>
    /// Gets the all.
    /// </summary>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var list = await _cookbooks.GetAllAsync(userId, ct);
        return Ok(list);
    }

    /// <summary>
    /// Creates the value.
    /// </summary>
    /// <param name="dto">The dto parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCookbookRequest dto, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length < 3)
            return BadRequest(new { message = "Der Name muss mindestens 3 Zeichen haben." });

        var (ok, error, entity) = await _cookbooks.CreateAsync(userId, dto.Name, dto.Description, ct);
        if (!ok || entity is null)
            return BadRequest(new { message = error ?? "Anlegen fehlgeschlagen." });
        return Ok(entity);
    }

    /// <summary>
    /// Adds the recipes to cookbook.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="recipeIds">The recipe ids parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("{cookbookId}/recipes")]
    public async Task<IActionResult> AddRecipesToCookbook(string cookbookId, [FromBody] List<string> recipeIds, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var (ok, error, created) = await _recipes.AddExistingToCookbookAsync(userId, cookbookId, recipeIds, ct);
        if (!ok) return BadRequest(new { message = error ?? "Hinzufügen fehlgeschlagen." });

        var dtos = created.Select(r => new RecipeListItemDto(r.Id, r.Title, null, r.Description)).ToList();
        return Ok(dtos);
    }

    /// <summary>
    /// Gets the by id.
    /// </summary>
    /// <param name="id">The id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var entity = await _cookbooks.GetByIdAsync(userId, id, ct);
        if (entity is null) return NotFound();
        return Ok(entity);
    }

    /// <summary>
    /// Updates the value.
    /// </summary>
    /// <param name="id">The id parameter.</param>
    /// <param name="dto">The dto parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateCookbookRequest dto, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Length < 3)
            return BadRequest(new { message = "Der Name muss mindestens 3 Zeichen haben." });

        var (ok, error) = await _cookbooks.UpdateAsync(userId, id, dto.Name, dto.Description, ct);
        if (!ok)
            return BadRequest(new { message = error ?? "Speichern fehlgeschlagen." });
        return NoContent();
    }

    /// <summary>
    /// Deletes the value.
    /// </summary>
    /// <param name="id">The id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var (ok, error) = await _cookbooks.DeleteAsync(userId, id, ct);
        if (!ok) return BadRequest(new { message = error ?? "Löschen fehlgeschlagen." });
        return NoContent();
    }

    /// <summary>
    /// Removes the recipe from cookbook.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpDelete("{cookbookId}/recipes/{recipeId}")]
    public async Task<IActionResult> RemoveRecipeFromCookbook(string cookbookId, string recipeId, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        // Verwende den Service statt direkten DbContext‑Zugriff
        var (ok, error) = await _recipes.RemoveFromCookbookAsync(userId, cookbookId, recipeId, ct);
        if (!ok) return BadRequest(new { message = error ?? "Entfernen fehlgeschlagen." });

        return NoContent();
    }

    /// <summary>
    /// imports the from file.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="file">The file parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("{cookbookId}/import")]
    public async Task<IActionResult> ImportFromFile(string cookbookId, IFormFile file, [FromServices] ImportOrchestrator orchestrator, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (file == null || file.Length == 0) return BadRequest(new { message = "No file uploaded." });

        // Prüfe Besitz / Existenz des Kochbuchs
        var cookbook = await _cookbooks.GetByIdAsync(userId, cookbookId, ct);
        if (cookbook is null) return NotFound(new { message = "Cookbook not found." });

        try
        {
            await using var ms = await file.ReadToMemoryStreamAsync(ct);

            var result = await orchestrator.ImportAndWaitAsync(ms, file.FileName, null, cookbookId, userId, ct).ConfigureAwait(false);
            if (!result.Success)
                return BadRequest(new { message = result.Error });

            return Ok(new { created = result.CreatedRecipeIds });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            // Import errors mapped to ProblemDetails by controller pipeline, but log something if desired
            return Problem(title: "Import failed", detail: ex.Message, statusCode: 500);
        }
    }

    /// <summary>
    /// imports the from url.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="request">The request parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("{cookbookId}/import-url")]
    public async Task<IActionResult> ImportFromUrl(string cookbookId, [FromBody] ImportUrlRequest request, [FromServices] ImportOrchestrator orchestrator, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (request == null || string.IsNullOrWhiteSpace(request.Url)) return BadRequest(new { message = "No URL provided." });

        // Prüfe Besitz / Existenz des Kochbuchs
        var cookbook = await _cookbooks.GetByIdAsync(userId, cookbookId, ct);
        if (cookbook is null) return NotFound(new { message = "Cookbook not found." });

        return await ImportFromUrlAsync(request.Url, cookbookId, orchestrator, userId, ct);
    }

    /// <summary>
    /// imports the from file.
    /// </summary>
    /// <param name="file">The file parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    /// <response code="500">The 500 response.</response>
    [HttpPost("import")]
    [RequestSizeLimit(524288000)] // 500 MB limit, anpassen nach Bedarf
    [RequestFormLimits(MultipartBodyLengthLimit = 524288000)]
    public async Task<IActionResult> ImportFromFile(IFormFile file, [FromServices] ImportOrchestrator orchestrator, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (file == null || file.Length == 0) return BadRequest(new { message = "No file uploaded." });

        try
        {
            await using var ms = await file.ReadToMemoryStreamAsync(ct);

            var result = await orchestrator.ImportAndWaitAsync(ms, file.FileName, null, null, userId, ct).ConfigureAwait(false);
            if (!result.Success)
                return BadRequest(new { message = result.Error });

            return Ok(new { created = result.CreatedRecipeIds });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            // Import errors mapped to ProblemDetails by controller pipeline, but log something if desired
            return Problem(title: "Import failed", detail: ex.Message, statusCode: 500);
        }
    }

    /// <summary>
    /// imports the from url.
    /// </summary>
    /// <param name="request">The request parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("import-url")]
    public async Task<IActionResult> ImportFromUrl([FromBody] ImportUrlRequest request, [FromServices] ImportOrchestrator orchestrator, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (request == null || string.IsNullOrWhiteSpace(request.Url)) return BadRequest(new { message = "No URL provided." });

        return await ImportFromUrlAsync(request.Url, null, orchestrator, userId, ct);
    }

    /// <summary>
    /// reorders the value.
    /// </summary>
    /// <param name="orderedIds">The ordered ids parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("reorder")]
    public async Task<IActionResult> Reorder([FromBody] List<string>? orderedIds, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (orderedIds == null || orderedIds.Count == 0)
            return BadRequest(new { message = "Keine Reihenfolge übergeben." });

        var (ok, error) = await _cookbooks.ReorderAsync(userId, orderedIds, ct);
        if (!ok) return BadRequest(new { message = error ?? "Reihenfolge konnte nicht gespeichert werden." });

        return Ok();
    }

    // --- Ergänzungen innerhalb existing controller (neue Endpoints) ---
    // POST api/cookbooks/{cookbookId}/import-session/start
    /// <summary>
    /// starts the import session.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="request">The request parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("{cookbookId}/import-session/start")]
    public async Task<IActionResult> StartImportSession(string cookbookId, [FromBody] ImportUrlRequest request, [FromServices] ImportOrchestrator orchestrator, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (request == null || string.IsNullOrWhiteSpace(request.Url)) return BadRequest(new { message = "No URL provided." });

        return await StartImportSessionFromUrlAsync(request.Url, cookbookId, orchestrator, userId, ct);
    }

    // GET api/cookbooks/{cookbookId}/import-session/{sessionId}/status
    /// <summary>
    /// Gets the import session status.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="sessionId">The session id parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <returns>The result.</returns>
    [HttpGet("{cookbookId}/import-session/{sessionId}/status")]
    public IActionResult GetImportSessionStatus(string cookbookId, string sessionId, [FromServices] ImportOrchestrator orchestrator)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var session = orchestrator.GetSessionForUser(sessionId, userId);
        if (session == null) return NotFound();
        return Ok(ToSessionStatus(session));
    }

    // POST api/cookbooks/{cookbookId}/import-session/{sessionId}/confirm
    /// <summary>
    /// confirms the import session.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="sessionId">The session id parameter.</param>
    /// <param name="req">The req parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("{cookbookId}/import-session/{sessionId}/confirm")]
    public IActionResult ConfirmImportSession(string cookbookId, string sessionId, [FromBody] ConfirmRequest req, [FromServices] ImportOrchestrator orchestrator)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var ok = orchestrator.Confirm(sessionId, userId, req.Accepted);
        if (!ok) return NotFound();
        return NoContent();
    }

    // POST api/cookbooks/{cookbookId}/import-session/{sessionId}/selection
    /// <summary>
    /// submits the import session selection.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="sessionId">The session id parameter.</param>
    /// <param name="req">The req parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("{cookbookId}/import-session/{sessionId}/selection")]
    public async Task<IActionResult> SubmitImportSessionSelection(string cookbookId, string sessionId, [FromBody] ImportCollectionSelectionRequest req, [FromServices] ImportOrchestrator orchestrator, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var validation = await ValidateSelectionCookbooksAsync(userId, req, ct);
        if (validation is not null) return validation;

        var result = orchestrator.SubmitSelection(sessionId, userId, ToSelection(req));
        if (result.IsNotFound) return NotFound();
        if (!result.Success) return BadRequest(new { message = result.Error });
        return NoContent();
    }

    // POST api/cookbooks/{cookbookId}/import-session/{sessionId}/selection/cancel
    /// <summary>
    /// cancels the import session selection.
    /// </summary>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="sessionId">The session id parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("{cookbookId}/import-session/{sessionId}/selection/cancel")]
    public IActionResult CancelImportSessionSelection(string cookbookId, string sessionId, [FromServices] ImportOrchestrator orchestrator)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var result = orchestrator.CancelSelection(sessionId, userId);
        if (result.IsNotFound) return NotFound();
        if (!result.Success) return BadRequest(new { message = result.Error });
        return NoContent();
    }

    // --- Neue Endpoints ohne cookbookId, damit der Blazor-Client die session-basierten Aufrufe auch ohne Cookbook nutzt ---
    // POST api/cookbooks/import-session/start
    /// <summary>
    /// starts the import session no cookbook.
    /// </summary>
    /// <param name="request">The request parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("import-session/start")]
    public async Task<IActionResult> StartImportSessionNoCookbook([FromBody] ImportUrlRequest request, [FromServices] ImportOrchestrator orchestrator, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (request == null || string.IsNullOrWhiteSpace(request.Url)) return BadRequest(new { message = "No URL provided." });

        return await StartImportSessionFromUrlAsync(request.Url, null, orchestrator, userId, ct);
    }

    // GET api/cookbooks/import-session/{sessionId}/status
    /// <summary>
    /// Gets the import session status no cookbook.
    /// </summary>
    /// <param name="sessionId">The session id parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <returns>The result.</returns>
    [HttpGet("import-session/{sessionId}/status")]
    public IActionResult GetImportSessionStatusNoCookbook(string sessionId, [FromServices] ImportOrchestrator orchestrator)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var session = orchestrator.GetSessionForUser(sessionId, userId);
        if (session == null) return NotFound();
        return Ok(ToSessionStatus(session));
    }

    // POST api/cookbooks/import-session/{sessionId}/confirm
    /// <summary>
    /// confirms the import session no cookbook.
    /// </summary>
    /// <param name="sessionId">The session id parameter.</param>
    /// <param name="req">The req parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("import-session/{sessionId}/confirm")]
    public IActionResult ConfirmImportSessionNoCookbook(string sessionId, [FromBody] ConfirmRequest req, [FromServices] ImportOrchestrator orchestrator)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var ok = orchestrator.Confirm(sessionId, userId, req.Accepted);
        if (!ok) return NotFound();
        return NoContent();
    }

    // POST api/cookbooks/import-session/{sessionId}/selection
    /// <summary>
    /// submits the import session selection no cookbook.
    /// </summary>
    /// <param name="sessionId">The session id parameter.</param>
    /// <param name="req">The req parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("import-session/{sessionId}/selection")]
    public async Task<IActionResult> SubmitImportSessionSelectionNoCookbook(string sessionId, [FromBody] ImportCollectionSelectionRequest req, [FromServices] ImportOrchestrator orchestrator, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var validation = await ValidateSelectionCookbooksAsync(userId, req, ct);
        if (validation is not null) return validation;

        var result = orchestrator.SubmitSelection(sessionId, userId, ToSelection(req));
        if (result.IsNotFound) return NotFound();
        if (!result.Success) return BadRequest(new { message = result.Error });
        return NoContent();
    }

    // POST api/cookbooks/import-session/{sessionId}/selection/cancel
    /// <summary>
    /// cancels the import session selection no cookbook.
    /// </summary>
    /// <param name="sessionId">The session id parameter.</param>
    /// <param name="orchestrator">The orchestrator parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("import-session/{sessionId}/selection/cancel")]
    public IActionResult CancelImportSessionSelectionNoCookbook(string sessionId, [FromServices] ImportOrchestrator orchestrator)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var result = orchestrator.CancelSelection(sessionId, userId);
        if (result.IsNotFound) return NotFound();
        if (!result.Success) return BadRequest(new { message = result.Error });
        return NoContent();
    }

    // --- Neue Endpoints: Starten einer Import-Session aus einer hochgeladenen Datei ---
    // POST api/cookbooks/{cookbookId}/import-session/start-file
    /// <summary>
    /// starts the import session from file.
    /// </summary>
    /// <param name="file">The file parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="importSessions">The import sessions parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    /// <response code="500">The 500 response.</response>
    [HttpPost("{cookbookId}/import-session/start-file")]
    [RequestSizeLimit(524288000)] // 500 MB
    [RequestFormLimits(MultipartBodyLengthLimit = 524288000)]
    public async Task<IActionResult> StartImportSessionFromFile(string cookbookId, [FromForm(Name = "file")] IFormFile? file, [FromServices] IImportSessionService importSessions, CancellationToken ct)
    {
        return await StartImportSessionFromFileCore(file, cookbookId, importSessions, ct);
    }

    // POST api/cookbooks/import-session/start-file
    /// <summary>
    /// starts the import session from file no cookbook.
    /// </summary>
    /// <param name="file">The file parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param name="importSessions">The import sessions parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    [HttpPost("import-session/start-file")]
    [RequestSizeLimit(524288000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 524288000)]
    public async Task<IActionResult> StartImportSessionFromFileNoCookbook([FromForm(Name = "file")] IFormFile? file, [FromServices] IImportSessionService importSessions, CancellationToken ct)
    {
        return await StartImportSessionFromFileCore(file, null, importSessions, ct);
    }

    // private helper that centralizes the start-file flow shared by the cookbook-scoped and
    // the cookbook-less route: entry logging, no-file rejection, stream opening, service
    // delegation and exception mapping. Only the optional cookbook id differs.
    private async Task<IActionResult> StartImportSessionFromFileCore(IFormFile? file, string? cookbookId, IImportSessionService importSessions, CancellationToken ct)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        _logger.LogInformation(
            "Import session file upload entered (cookbook: {CookbookId}): fileName: {FileName}, length: {Length}, contentType: {ContentType}",
            cookbookId ?? "(none)", file?.FileName, file?.Length, file?.ContentType);
        if (file == null || file.Length == 0)
        {
            _logger.LogWarning(
                "Import session file upload rejected: no file uploaded (fileNull: {FileNull}, length: {Length})",
                file == null, file?.Length);
            return BadRequest(new { message = "No file uploaded." });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await importSessions.StartFromStreamAsync(stream, file.FileName, cookbookId, userId, ct);
            return MapStartResult(result);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            return Problem(title: "Start import session failed", detail: ex.Message, statusCode: 500);
        }
    }

    private IActionResult MapStartResult(ImportSessionStartResult result)
    {
        if (result.Success)
        {
            return Ok(new { sessionId = result.SessionId });
        }

        return result.Error switch
        {
            ImportSessionStartError.NoFile => BadRequest(new { message = "No file uploaded." }),
            ImportSessionStartError.CookbookNotFound => NotFound(new { message = "Cookbook not found." }),
            _ => Problem(title: "Start import session failed", detail: result.ErrorMessage, statusCode: 500)
        };
    }

    // private helper that centralizes importing the content behind a remote URL
    private async Task<IActionResult> ImportFromUrlAsync(string url, string? cookbookId, ImportOrchestrator orchestrator, string userId, CancellationToken ct)
    {
        var (urlAllowed, urlError, uri) = await RemoteUrlGuard.TryValidateAsync(url, ct);
        if (!urlAllowed || uri is null)
            return BadRequest(new { message = urlError });

        try
        {
            var fetched = await _remoteContent.FetchAsync(uri, ct);
            if (!fetched.Success)
                return RemoteFetchFailed(fetched);

            await using var ms = fetched.Content!;
            var result = await orchestrator.ImportAndWaitAsync(ms, fetched.FileName, uri.ToString(), cookbookId, userId, ct).ConfigureAwait(false);
            if (!result.Success)
                return BadRequest(new { message = result.Error });

            return Ok(new { created = result.CreatedRecipeIds });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import from URL {Url} failed", uri);
            return Problem(title: "Import failed", detail: "The URL could not be imported.", statusCode: 500);
        }
    }

    // private helper that centralizes starting an import session from a remote URL
    private async Task<IActionResult> StartImportSessionFromUrlAsync(string url, string? cookbookId, ImportOrchestrator orchestrator, string userId, CancellationToken ct)
    {
        var (urlAllowed, urlError, uri) = await RemoteUrlGuard.TryValidateAsync(url, ct);
        if (!urlAllowed || uri is null)
            return BadRequest(new { message = urlError });

        RemoteContentResult fetched;
        try
        {
            fetched = await _remoteContent.FetchAsync(uri, ct);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Download of {Url} for an import session failed", uri);
            return Problem(title: "Start import session failed", detail: "The URL could not be downloaded.", statusCode: 500);
        }

        if (!fetched.Success)
            return RemoteFetchFailed(fetched);

        await using var ms = fetched.Content!;
        return await StartImportSessionFromStreamAsync(ms, fetched.FileName, uri.ToString(), cookbookId, orchestrator, userId, ct);
    }

    // Maps a failed download to a client response without exposing remote response bodies.
    private BadRequestObjectResult RemoteFetchFailed(RemoteContentResult fetched) => fetched.Failure switch
    {
        RemoteContentFailure.AddressNotAllowed => BadRequest(new { message = "URLs pointing to internal network addresses are not allowed." }),
        RemoteContentFailure.TooManyRedirects => BadRequest(new { message = "The remote server returned too many redirects." }),
        RemoteContentFailure.ResponseTooLarge => BadRequest(new { message = "The remote content exceeds the maximum allowed size." }),
        RemoteContentFailure.RequestFailed => BadRequest(new { message = "The remote server could not be reached." }),
        _ => BadRequest(new { message = $"Remote request failed: {fetched.StatusCode}" })
    };

    // private helper that centralizes starting an import session from an already-read stream
    private async Task<IActionResult> StartImportSessionFromStreamAsync(Stream ms, string fileName, string? uri, string? cookbookId, ImportOrchestrator orchestrator, string userId, CancellationToken ct)
    {
        if (ms == null) return BadRequest(new { message = "No stream provided." });
        if (string.IsNullOrWhiteSpace(fileName)) fileName = "import-from-stream";

        try
        {
            // Ensure stream position is at start for orchestrator
            if (ms.CanSeek) ms.Seek(0, SeekOrigin.Begin);

            var sessionId = await orchestrator.StartImportAsync(ms, fileName, uri, cookbookId, userId, ct).ConfigureAwait(false);
            return Ok(new { sessionId });
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Starting an import session for {FileName} failed", fileName);
            return Problem(title: "Start import session failed", detail: "The import session could not be started.", statusCode: 500);
        }
    }

    private object ToSessionStatus(ImportOrchestrator.ImportSession session)
    {
        return new
        {
            status = session.Status,
            waitingForConfirmation = session.WaitingForConfirmation,
            confirmationPrompt = session.ConfirmationPrompt,
            result = session.Result != null ? new { success = session.Result.Success, error = session.Result.Error, created = session.Result.CreatedRecipeIds } : null,
            state = session.State,
            readOnly = session.ReadOnly,
            collection = session.CollectionPreview is null
                ? null
                : new
                {
                    id = session.CollectionPreview.Id,
                    title = session.CollectionPreview.Title,
                    sourceUri = session.CollectionPreview.SourceUri,
                    items = session.CollectionPreview.Items.Select(i => new
                    {
                        id = i.Id,
                        title = i.Title,
                        url = i.Url,
                        thumbnailUrl = i.ThumbnailUrl,
                        description = i.Description
                    })
                },
            items = session.CollectionItems.Select(i => new
            {
                itemId = i.ItemId,
                title = i.Title,
                url = i.Url,
                targetCookbookId = i.TargetCookbookId,
                state = i.State.ToString(),
                error = i.Error,
                recipeId = i.RecipeId
            })
        };
    }

    private async Task<IActionResult?> ValidateSelectionCookbooksAsync(string userId, ImportCollectionSelectionRequest req, CancellationToken ct)
    {
        if (req.Items.Count == 0)
        {
            return BadRequest(new { message = "Es muss mindestens ein Rezept ausgewählt werden." });
        }

        foreach (var item in req.Items)
        {
            if (string.IsNullOrWhiteSpace(item.TargetCookbookId))
            {
                return BadRequest(new { message = "Für jedes ausgewählte Rezept muss ein Zielkochbuch gesetzt sein." });
            }

            if (await _cookbooks.GetByIdAsync(userId, item.TargetCookbookId, ct) is null)
            {
                return BadRequest(new { message = $"Kochbuch {item.TargetCookbookId} wurde nicht gefunden." });
            }
        }

        return null;
    }

    private static ImportCollectionSelection ToSelection(ImportCollectionSelectionRequest req)
    {
        return new ImportCollectionSelection(req.Items
            .Select(i => new ImportCollectionSelectionItem(i.ItemId, i.Url, i.TargetCookbookId))
            .ToList());
    }

    /// <summary>
    /// Creates the cookbook request.
    /// </summary>
    /// <param name="Name">The name parameter.</param>
    /// <param name="Description">The description parameter.</param>
    /// <returns>The result.</returns>
    public record CreateCookbookRequest(string Name, string? Description);
    /// <summary>
    /// Updates the cookbook request.
    /// </summary>
    /// <param name="Name">The name parameter.</param>
    /// <param name="Description">The description parameter.</param>
    /// <returns>The result.</returns>
    public record UpdateCookbookRequest(string Name, string? Description);
    /// <summary>
    /// imports the url request.
    /// </summary>
    /// <param name="Url">The url parameter.</param>
    /// <returns>The result.</returns>
    public record ImportUrlRequest(string Url);
    /// <summary>
    /// confirms the request.
    /// </summary>
    /// <param name="Accepted">The accepted parameter.</param>
    /// <returns>The result.</returns>
    public record ConfirmRequest(bool Accepted);
    /// <summary>
    /// imports the collection selection request.
    /// </summary>
    /// <param name="Items">The items parameter.</param>
    /// <returns>The result.</returns>
    public record ImportCollectionSelectionRequest(List<ImportCollectionSelectionItemRequest> Items);
    /// <summary>
    /// imports the collection selection item request.
    /// </summary>
    /// <param name="ItemId">The item id parameter.</param>
    /// <param name="Url">The url parameter.</param>
    /// <param name="TargetCookbookId">The target cookbook id parameter.</param>
    /// <returns>The result.</returns>
    public record ImportCollectionSelectionItemRequest(string ItemId, string Url, string TargetCookbookId);
}
