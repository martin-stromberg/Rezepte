using FluentAssertions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Rezepte.Tests.TestSupport;
using Xunit;

namespace Rezepte.Tests.Security;

/// <summary>
/// Guards Security F-04: every state-changing API action is either bearer-only or antiforgery-protected.
/// An action is cookie-reachable when it allows anonymous access, uses the default (cookie) scheme or lists the
/// cookie scheme explicitly; such actions must validate an antiforgery token.
/// </summary>
public sealed class ApiMutationCsrfGuardTests
{
    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS", "TRACE" };

    // Actions that validate the antiforgery token in code instead of via [ValidateAntiForgeryToken].
    // Each entry must be covered by an integration test (see CookieApiCsrfProtectionTests).
    private static readonly HashSet<string> ManuallyValidatedActions = new(StringComparer.Ordinal)
    {
        "Auth.Register"
    };

    /// <summary>
    /// No cookie-reachable API mutation exists without antiforgery validation.
    /// </summary>
    [Fact]
    public async Task CookieReachableMutations_ShouldRequireAntiforgeryValidation()
    {
        await using var factory = new SqliteFileWebApplicationFactory(Path.Combine(Path.GetTempPath(), $"rezepte-csrf-guard-{Guid.NewGuid():N}.db"));
        var mutations = GetApiMutations(factory).ToList();
        mutations.Should().NotBeEmpty();

        var unprotected = mutations
            .Where(m => m.CookieReachable && !m.AntiforgeryValidated && !ManuallyValidatedActions.Contains(m.Name))
            .Select(m => $"{m.Name} ({m.Route})")
            .ToList();

        unprotected.Should().BeEmpty("cookie-reachable mutations must validate an antiforgery token or be bearer-only");
    }

    /// <summary>
    /// The manual-validation allow list only contains existing cookie-reachable mutations.
    /// </summary>
    [Fact]
    public async Task ManuallyValidatedActions_ShouldReferenceExistingCookieReachableMutations()
    {
        await using var factory = new SqliteFileWebApplicationFactory(Path.Combine(Path.GetTempPath(), $"rezepte-csrf-guard-{Guid.NewGuid():N}.db"));
        var cookieReachable = GetApiMutations(factory).Where(m => m.CookieReachable).Select(m => m.Name).ToHashSet();

        cookieReachable.Should().Contain(ManuallyValidatedActions);
    }

    private static IEnumerable<ApiMutation> GetApiMutations(SqliteFileWebApplicationFactory factory)
    {
        var dataSource = factory.Services.GetRequiredService<EndpointDataSource>();
        foreach (var endpoint in dataSource.Endpoints.OfType<RouteEndpoint>())
        {
            var action = endpoint.Metadata.GetMetadata<ControllerActionDescriptor>();
            if (action is null)
            {
                continue;
            }

            var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [];
            if (methods.Count > 0 && methods.All(SafeMethods.Contains))
            {
                continue;
            }

            yield return new ApiMutation(
                $"{action.ControllerName}.{action.ActionName}",
                $"{string.Join(",", methods)} {endpoint.RoutePattern.RawText}",
                IsCookieReachable(endpoint),
                endpoint.Metadata.GetMetadata<ValidateAntiForgeryTokenAttribute>() is not null);
        }
    }

    private static bool IsCookieReachable(Endpoint endpoint)
    {
        var authorizeData = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>();
        if (authorizeData.Count == 0 || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            return true;
        }

        var schemes = authorizeData
            .SelectMany(a => (a.AuthenticationSchemes ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToHashSet(StringComparer.Ordinal);

        // Without explicit schemes the default authentication scheme (cookie) applies.
        return schemes.Count == 0 || schemes.Contains(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private sealed record ApiMutation(string Name, string Route, bool CookieReachable, bool AntiforgeryValidated);
}
