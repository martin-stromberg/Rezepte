namespace Rezepte.Web.Components.Shared;

/// <summary>
/// Typed result of the <c>imageCropper.uploadCroppedBlob</c> JS interop call.
/// </summary>
internal sealed class ImageCropperUploadResult
{
    /// <summary>
    /// Gets a value indicating whether the upload succeeded.
    /// </summary>
    public bool Ok { get; set; }

    /// <summary>
    /// Gets the HTTP status code of the upload request, or 0 if no response was received.
    /// </summary>
    public int Status { get; set; }
}
