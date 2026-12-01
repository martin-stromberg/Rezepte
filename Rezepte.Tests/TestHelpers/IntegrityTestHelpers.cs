using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Rezepte.Web.Configuration;
using Rezepte.Web.Services.Import.Plugins;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// Factory helpers for integrity-related test fixtures: a real <see cref="PluginIntegrityVerifier"/>
/// wired to a real <see cref="PluginDirectoryRegistry"/> rooted at a test content root.
/// </summary>
internal static class IntegrityTestHelpers
{
    /// <summary>
    /// Creates a real <see cref="PluginDirectoryRegistry"/> rooted at
    /// <c>{contentRoot}/plugins</c> for install-state access.
    /// </summary>
    /// <param name="contentRoot">The test content root directory.</param>
    /// <returns>The directory registry.</returns>
    public static PluginDirectoryRegistry CreateRegistry(string contentRoot)
        => new(new TestHostEnvironment(contentRoot), NullLogger<PluginDirectoryRegistry>.Instance);

    /// <summary>
    /// Creates a real <see cref="PluginIntegrityVerifier"/> with the given enforcement mode.
    /// Approvals are persisted to <c>{contentRoot}/plugins/.install-state.json</c>.
    /// </summary>
    /// <param name="contentRoot">The test content root directory.</param>
    /// <param name="mode">The <see cref="PluginIntegrityMode"/> value.</param>
    /// <param name="verifyPermissionsOnStartup">Whether the Unix permission check is enabled.</param>
    /// <param name="logger">An optional logger (e.g. a <see cref="RecordingLogger{T}"/>).</param>
    /// <returns>The integrity verifier.</returns>
    public static PluginIntegrityVerifier CreateVerifier(
        string contentRoot,
        string mode = PluginIntegrityMode.Enforce,
        bool verifyPermissionsOnStartup = false,
        ILogger<PluginIntegrityVerifier>? logger = null)
        => new(
            CreateRegistry(contentRoot),
            Options.Create(new PluginIntegrityOptions { Mode = mode, VerifyPermissionsOnStartup = verifyPermissionsOnStartup }),
            logger ?? NullLogger<PluginIntegrityVerifier>.Instance);

    /// <summary>
    /// Minimal <see cref="IHostEnvironment"/> implementation pointing at a test content root.
    /// </summary>
    /// <param name="contentRoot">The content root path.</param>
    /// <returns>The result.</returns>
    internal sealed class TestHostEnvironment(string contentRoot) : IHostEnvironment
    {
        /// <inheritdoc />
        public string EnvironmentName { get; set; } = Environments.Development;

        /// <inheritdoc />
        public string ApplicationName { get; set; } = "Rezepte.Tests";

        /// <inheritdoc />
        public string ContentRootPath { get; set; } = contentRoot;

        /// <inheritdoc />
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
