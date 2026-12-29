using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Rezepte.Web.Resources;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// Builds a real <see cref="IStringLocalizer{UiStrings}"/> backed by the actual <c>UiStrings.resx</c>
/// resource, for tests that need genuine localized text rather than a mock or fake. Shared so the
/// small DI bootstrap (<c>AddLogging</c> + <c>AddLocalization</c>) exists only once.
/// </summary>
public static class LocalizerTestFactory
{
    /// <summary>
    /// Creates a new localizer instance backed by the real <c>UiStrings.resx</c> resource.
    /// </summary>
    /// <returns>A usable <see cref="IStringLocalizer{UiStrings}"/>.</returns>
    public static IStringLocalizer<UiStrings> Create()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        return services.BuildServiceProvider().GetRequiredService<IStringLocalizer<UiStrings>>();
    }
}
