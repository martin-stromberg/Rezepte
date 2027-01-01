using Rezepte.Web.Entities;
using static Rezepte.Web.Services.RecipeService;

namespace Rezepte.Web.Services;

/// <summary>
/// Defines the irecipe service interface.
/// </summary>
public interface IRecipeService
{
    /// <summary>
    /// Maximum accepted page size for <see cref="SearchAsync"/>. The implementation clamps
    /// callers to this limit so UI and API consumers share the same bound.
    /// </summary>
    public const int MaxSearchPageSize = 100;

    /// <summary>
    /// Gets the by id async.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="id">The id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<Recipe?> GetByIdAsync(string userId, string id, CancellationToken ct);
    /// <summary>
    /// Gets the side dishes async.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<List<RecipeSideDishInfo>> GetSideDishesAsync(string userId, string recipeId, CancellationToken ct);
    /// <summary>
    /// Gets the by cookbook async.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<List<Recipe>> GetByCookbookAsync(string userId, string cookbookId, CancellationToken ct);
    /// <summary>
    /// Gets the available for cookbook async.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<List<Recipe>> GetAvailableForCookbookAsync(string userId, string cookbookId, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="title">The title parameter.</param>
    /// <param name="description">The description parameter.</param>
    /// <param name="uri">The uri parameter.</param>
    /// <param name="portions">The portions parameter.</param>
    /// <param name="steps">The steps parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. recipe: The recipe parameter. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error, Recipe? recipe)> CreateAsync(string userId, string? cookbookId, string title, string? description, string? uri, int? portions, IReadOnlyList<RecipeCreateStep> steps, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="title">The title parameter.</param>
    /// <param name="description">The description parameter.</param>
    /// <param name="uri">The uri parameter.</param>
    /// <param name="portions">The portions parameter.</param>
    /// <param name="steps">The steps parameter.</param>
    /// <param name="sideDishRecipeIds">The side dish recipe ids parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. recipe: The recipe parameter. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error, Recipe? recipe)> CreateAsync(string userId, string? cookbookId, string title, string? description, string? uri, int? portions, IReadOnlyList<RecipeCreateStep> steps, IReadOnlyCollection<string>? sideDishRecipeIds, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="id">The id parameter.</param>
    /// <param name="title">The title parameter.</param>
    /// <param name="description">The description parameter.</param>
    /// <param name="uri">The uri parameter.</param>
    /// <param name="portions">The portions parameter.</param>
    /// <param name="steps">The steps parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error)> UpdateAsync(string userId, string id, string title, string? description, string? uri, int? portions, IReadOnlyList<RecipeCreateStep> steps, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="id">The id parameter.</param>
    /// <param name="title">The title parameter.</param>
    /// <param name="description">The description parameter.</param>
    /// <param name="uri">The uri parameter.</param>
    /// <param name="portions">The portions parameter.</param>
    /// <param name="steps">The steps parameter.</param>
    /// <param name="sideDishRecipeIds">The side dish recipe ids parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error)> UpdateAsync(string userId, string id, string title, string? description, string? uri, int? portions, IReadOnlyList<RecipeCreateStep> steps, IReadOnlyCollection<string>? sideDishRecipeIds, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="id">The id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error)> DeleteAsync(string userId, string id, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    ///  created: The created parameter. error: The error parameter. ok: The ok parameter.</summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="recipeIds">The recipe ids parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    Task<(bool ok, string? error, List<Recipe> created)> AddExistingToCookbookAsync(string userId, string cookbookId, IEnumerable<string> recipeIds, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error)> RemoveFromCookbookAsync(string userId, string cookbookId, string recipeId, CancellationToken ct);

    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="imageStream">The image stream parameter.</param>
    /// <param name="fileName">The file name parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. imageId: The image id parameter. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error, string? imageId)> SetImageAsync(string userId, string recipeId, Stream imageStream, string fileName, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="imageStream">The image stream parameter.</param>
    /// <param name="fileName">The file name parameter.</param>
    /// <param name="contentType">The content type parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. image: The image parameter. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error, RecipeImage? image)> AddImageAsync(string userId, string recipeId, Stream imageStream, string fileName, string contentType, CancellationToken ct);
    /// <summary>
    /// Gets the image async.
    /// </summary>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="imageId">The image id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<RecipeImage?> GetImageAsync(string recipeId, string imageId, CancellationToken ct);
    /// <summary>
    /// Gets the images.
    /// </summary>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="offset">The offset parameter.</param>
    /// <param name="count">The count parameter.</param>
    /// <returns>The result.</returns>
    IQueryable<RecipeImage> GetImages(string recipeId, int offset, int count);
    /// <summary>
    /// Gets the image count async.
    /// </summary>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<int> GetImageCountAsync(string recipeId, CancellationToken ct);
    /// <summary>
    /// Initializes a new instance of the <see cref="Task"/> class.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="recipeId">The recipe id parameter.</param>
    /// <param name="imageId">The image id parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <param>...</param>
    /// <returns>The result. error: The error parameter. ok: The ok parameter.</returns>
    Task<(bool ok, string? error)> DeleteImageAsync(string userId, string recipeId, string imageId, CancellationToken ct);
    /// <summary>
    /// Gets the latest async.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="count">The count parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<List<Recipe>> GetLatestAsync(string userId, int count, CancellationToken ct);
    /// <summary>
    /// Finds the by uri.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="v">The v parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<Recipe?> FindByUri(string userId, string v, CancellationToken ct);
    /// <summary>
    /// searchs the async.
    /// </summary>
    /// <param name="userId">The user id parameter.</param>
    /// <param name="q">The q parameter.</param>
    /// <param name="tags">The tags parameter.</param>
    /// <param name="cookbookId">The cookbook id parameter.</param>
    /// <param name="page">The page parameter.</param>
    /// <param name="pageSize">The page size parameter.</param>
    /// <param name="sort">The sort parameter.</param>
    /// <param name="ct">The ct parameter.</param>
    /// <returns>The result.</returns>
    Task<SearchResult> SearchAsync(string userId, string? q, string? tags, string? cookbookId, int page, int pageSize, string sort, CancellationToken ct);
}
