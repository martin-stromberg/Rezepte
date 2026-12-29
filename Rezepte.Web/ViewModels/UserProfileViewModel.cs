using System.Net;
using System.Net.Http.Json;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Rezepte.Web.Dtos;
using Rezepte.Web.Resources;
using Rezepte.Web.Services;

namespace Rezepte.Web.ViewModels;

/// <summary>
/// Represents the user profile view model class.
/// </summary>
public class UserProfileViewModel
{
    private readonly HttpClient _http;
    private readonly ILogger<UserProfileViewModel> _logger;
    private readonly IStringLocalizer<UiStrings> _localizer;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public event Action? OnChange;

    /// <summary>
    /// Represents the public class.
    /// </summary>
    public bool IsLoading { get; private set; } = true;
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public bool IsBusy { get; private set; }
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public bool IsError { get; private set; }
    /// <summary>
    /// Represents the public class.
    /// </summary>
    public string? Message { get; private set; }
    /// <summary>
    /// The card on the profile page that <see cref="Message"/> belongs to, so the Razor component
    /// can render it next to the form that produced it instead of in a single page-wide banner.
    /// </summary>
    public MessageTarget ActiveMessageTarget { get; private set; } = MessageTarget.Profile;

    /// <summary>
    /// Represents the public class.
    /// </summary>
    /// <returns>The result.</returns>
    public ProfileModel Profile { get; private set; } = new();
    /// <summary>
    /// Represents the public class.
    /// </summary>
    /// <returns>The result.</returns>
    public PasswordModel Password { get; set; } = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="UserProfileViewModel"/> class.
    /// </summary>
    /// <param name="apiClient">The api client parameter.</param>
    /// <param name="logger">The logger parameter.</param>
    /// <param name="localizer">Localizer used for user-facing messages.</param>
    public UserProfileViewModel(ApiClient apiClient, ILogger<UserProfileViewModel> logger, IStringLocalizer<UiStrings> localizer)
    {
        _http = apiClient.Http;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>
    /// Loads the async.
    /// </summary>
    /// <param name="ct">The ct parameter.</param>
    public async Task LoadAsync(CancellationToken ct = default)
    {
        ResetMessage();
        IsLoading = true; Notify();
        try
        {
            var res = await _http.GetAsync("api/users/me", ct);
            if (res.StatusCode == HttpStatusCode.Unauthorized)
            {
                Fail(_localizer["NotSignedIn"], MessageTarget.Profile);
                return;
            }
            if (!res.IsSuccessStatusCode)
            {
                var msg = await ReadErrorAsync(res) ?? _localizer["ProfileLoadFailed"];
                Fail(msg, MessageTarget.Profile);
                return;
            }

            var me = await res.Content.ReadFromJsonAsync<UserProfileDto>(cancellationToken: ct);
            if (me is null)
            {
                Fail(_localizer["UserNotFound"], MessageTarget.Profile);
                return;
            }

            // Update the existing instance instead of replacing it so bindings remain intact.
            Profile.Id = me.Id;
            Profile.Username = me.Username;

            Ok(null, MessageTarget.Profile);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loading the user profile failed.");
            Fail(_localizer["ProfileLoadFailed"], MessageTarget.Profile);
        }
        finally
        {
            IsLoading = false; Notify();
        }
    }

    /// <summary>
    /// Saves the profile async.
    /// </summary>
    /// <param name="ct">The ct parameter.</param>
    public async Task SaveProfileAsync(CancellationToken ct = default)
    {
        ResetMessage();
        IsBusy = true; Notify();
        try
        {
            var username = (Profile.Username ?? string.Empty).Trim();
            var payload = new UpdateProfileRequest(username);
            var res = await _http.PutAsJsonAsync("api/users/me", payload, ct);
            if (res.StatusCode == HttpStatusCode.Unauthorized)
            {
                Fail(_localizer["NotSignedIn"], MessageTarget.Profile);
                return;
            }
            if (!res.IsSuccessStatusCode)
            {
                var msg = await ReadErrorAsync(res) ?? _localizer["ProfileSaveFailed"];
                Fail(msg, MessageTarget.Profile);
                return;
            }
            var updated = await res.Content.ReadFromJsonAsync<UserProfileDto>(cancellationToken: ct);
            if (updated is not null)
            {
                Profile.Username = updated.Username;
            }
            Ok(_localizer["ProfileSaved"], MessageTarget.Profile);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Saving the user profile failed.");
            Fail(_localizer["ProfileSaveFailed"], MessageTarget.Profile);
        }
        finally
        {
            IsBusy = false; Notify();
        }
    }

    /// <summary>
    /// changes the password async.
    /// </summary>
    /// <param name="ct">The ct parameter.</param>
    public async Task ChangePasswordAsync(CancellationToken ct = default)
    {
        ResetMessage();
        if (Password.NewPassword != Password.ConfirmPassword)
        {
            Fail(_localizer["PasswordsDoNotMatch"], MessageTarget.Password);
            return;
        }

        IsBusy = true; Notify();
        try
        {
            var payload = new ChangePasswordRequest(Password.CurrentPassword, Password.NewPassword);
            var res = await _http.PostAsJsonAsync("api/users/me/change-password", payload, ct);
            if (res.StatusCode == HttpStatusCode.Unauthorized)
            {
                Fail(_localizer["NotSignedIn"], MessageTarget.Password);
                return;
            }
            if (!res.IsSuccessStatusCode)
            {
                var msg = await ReadErrorAsync(res) ?? _localizer["PasswordChangeFailed"];
                Fail(msg, MessageTarget.Password);
                return;
            }
            // Clear fields while keeping the instance for binding.
            Password.CurrentPassword = string.Empty;
            Password.NewPassword = string.Empty;
            Password.ConfirmPassword = string.Empty;
            Ok(_localizer["PasswordChanged"], MessageTarget.Password);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Changing the password failed.");
            Fail(_localizer["PasswordChangeFailed"], MessageTarget.Password);
        }
        finally
        {
            IsBusy = false; Notify();
        }
    }

    private async Task<string?> ReadErrorAsync(HttpResponseMessage res)
    {
        try
        {
            var obj = await res.Content.ReadFromJsonAsync<Dictionary<string, JsonElement>>();
            if (obj is not null && obj.TryGetValue("message", out var v) && v.ValueKind == JsonValueKind.String)
                return UserErrorMessages.TryTranslate(v.GetString(), _localizer)?.Value;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or HttpRequestException)
        {
            _logger.LogDebug(ex, "Error response with status {StatusCode} did not contain a readable message.", (int)res.StatusCode);
        }
        return null;
    }

    /// <summary>
    /// Clears the current status message without changing other state. Used when a form is submitted
    /// with invalid input so a stale success or error message from a previous action is not left standing.
    /// </summary>
    public void ClearMessage() => ResetMessage();

    private void Ok(string? message, MessageTarget target) { IsError = false; Message = message; ActiveMessageTarget = target; Notify(); }
    private void Fail(string message, MessageTarget target) { IsError = true; Message = message; ActiveMessageTarget = target; Notify(); }
    private void ResetMessage() { IsError = false; Message = null; Notify(); }
    private void Notify() => OnChange?.Invoke();

    /// <summary>
    /// Identifies which card on the profile page a status message belongs to.
    /// </summary>
    public enum MessageTarget
    {
        /// <summary>The profile card (username).</summary>
        Profile,

        /// <summary>The change-password card.</summary>
        Password
    }

    /// <summary>
    /// Represents the profile model class.
    /// </summary>
    public class ProfileModel
    {
        /// <summary>
        /// Represents the public class.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Represents the public class.
        /// </summary>
        [Required(ErrorMessageResourceType = typeof(UiStrings), ErrorMessageResourceName = nameof(UiStrings.UsernameRequired))]
        public string? Username { get; set; }
    }

    /// <summary>
    /// Represents the password model class.
    /// </summary>
    public class PasswordModel
    {
        /// <summary>
        /// Represents the public class.
        /// </summary>
        [Required(ErrorMessageResourceType = typeof(UiStrings), ErrorMessageResourceName = nameof(UiStrings.CurrentPasswordRequired))]
        public string CurrentPassword { get; set; } = string.Empty;

        /// <summary>
        /// Represents the public class.
        /// </summary>
        [Required(ErrorMessageResourceType = typeof(UiStrings), ErrorMessageResourceName = nameof(UiStrings.NewPasswordRequired))]
        [MinLength(6, ErrorMessageResourceType = typeof(UiStrings), ErrorMessageResourceName = nameof(UiStrings.NewPasswordTooShort))]
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>
        /// Represents the public class.
        /// </summary>
        [Required(ErrorMessageResourceType = typeof(UiStrings), ErrorMessageResourceName = nameof(UiStrings.ConfirmPasswordRequired))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
