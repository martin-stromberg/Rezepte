namespace Rezepte.Web.Services.Import;

/// <summary>
/// Describes why starting an import session from a stream failed.
/// </summary>
public enum ImportSessionStartError
{
    /// <summary>The provided stream was null or empty.</summary>
    NoFile,

    /// <summary>The target cookbook does not exist or does not belong to the user.</summary>
    CookbookNotFound,

    /// <summary>The import session could not be started due to a technical failure.</summary>
    Failure,

    /// <summary>The interactive user has no stable user identifier.</summary>
    UserMissing
}
