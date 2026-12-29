using System.Diagnostics;
using FluentAssertions;
using Rezepte.Tests.TestHelpers;
using Xunit;

namespace Rezepte.Tests.Scripts;

/// <summary>
/// Tests for .githooks/razor-l10n-check.py and .githooks/translation-check.py against a disposable
/// temporary git repository, so staged-vs-HEAD comparisons and renames can be exercised without
/// touching the real repository.
/// </summary>
[Trait(TestCategories.Category, TestCategories.OsInterface)]
public sealed class LocalizationHookScriptTests : IDisposable
{
    private readonly string _repoRoot = Path.Combine(Path.GetTempPath(), "rezepte-l10n-hook-tests", Guid.NewGuid().ToString("N"));

    private const string BaselineResx = """
        <?xml version="1.0" encoding="utf-8"?>
        <root>
          <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
          <resheader name="version"><value>2.0</value></resheader>
          <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
          <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
          <data name="Greeting" xml:space="preserve"><value>Hallo</value></data>
        </root>
        """;

    /// <summary>
    /// Initializes a fresh temporary git repository for each test.
    /// </summary>
    public LocalizationHookScriptTests()
    {
        Assert.SkipUnless(PythonIsAvailable, "Python is not installed on this machine.");

        Directory.CreateDirectory(_repoRoot);
        RunGit("init", "-q", "-b", "main");
        RunGit("config", "user.email", "test@example.invalid");
        RunGit("config", "user.name", "Test");
        RunGit("config", "commit.gpgsign", "false");
        RunGit("config", "core.autocrlf", "false");

        Write("Rezepte.Web/Resources/UiStrings.resx", BaselineResx);
        Write("Rezepte.Web/Resources/UiStrings.cs", "namespace Rezepte.Web.Resources;\n\npublic class UiStrings { }\n");
        RunGit("add", "-A");
        Commit("baseline");
    }

    /// <summary>
    /// Deletes the temporary repository.
    /// </summary>
    public void Dispose() => TempDirectoryCleanup.DeleteBestEffort(_repoRoot);

    // --- Test 12: new rules detect previously-unflagged shapes of new text ---

    /// <summary>
    /// A new single word in a text node is reported.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewSingleWordTextNode()
    {
        Write("Rezepte.Web/Components/Pages/Demo12a.razor", "<h3>Baseline</h3>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write("Rezepte.Web/Components/Pages/Demo12a.razor", "<h3>Baseline</h3>\n<p>Einzelwort</p>\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Demo12a.razor").And.Contain("Einzelwort");
    }

    /// <summary>
    /// A new multi-line text node is reported.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewMultiLineTextNode()
    {
        Write("Rezepte.Web/Components/Pages/Demo12b.razor", "<h3>Baseline</h3>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write("Rezepte.Web/Components/Pages/Demo12b.razor", "<h3>Baseline</h3>\n<p>Mehrzeiliger\n    Text</p>\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Demo12b.razor").And.Contain("Mehrzeiliger");
    }

    /// <summary>
    /// A new hardcoded message assigned to an error-suffixed variable inside an @code block is reported.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewCodeBlockMessage()
    {
        const string baseline = "<h3>Baseline</h3>\n@code {\n    private string? status;\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo12c.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<h3>Baseline</h3>\n@code {\n    private string? status;\n    private void Load()\n    {\n        var loadError = \"Konnte nicht geladen werden\";\n    }\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo12c.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Demo12c.razor").And.Contain("Konnte nicht geladen werden");
    }

    /// <summary>
    /// A new hardcoded message in a ViewModel, assigned to a message-suffixed variable, is reported.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewViewModelMessage()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo12dViewModel\n{\n}\n";
        Write("Rezepte.Web/ViewModels/Demo12dViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo12dViewModel\n{\n    private void Load()\n    {\n        var statusMessage = \"Etwas ist schiefgelaufen\";\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo12dViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Demo12dViewModel.cs").And.Contain("Etwas ist schiefgelaufen");
    }

    /// <summary>
    /// A new validation attribute without a resource reference in a ViewModel is reported.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewValidationAttributeWithoutResource()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo12eViewModel\n{\n    public class Model\n    {\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo12eViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo12eViewModel\n{\n    public class Model\n    {\n        [Required]\n        public string? Name { get; set; }\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo12eViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Demo12eViewModel.cs").And.Contain("[Required]");
    }

    // --- Test 13: renames ---

    /// <summary>
    /// Renaming a file without changing its content does not block the commit, and the file is
    /// still counted as checked.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldPass_WhenFileRenamedWithoutContentChange()
    {
        const string content = "<h3>Unverändert</h3>\n<p>Altbestand</p>\n";
        Write("Rezepte.Web/Components/Pages/Demo13aOld.razor", content);
        RunGit("add", "-A");
        Commit("baseline razor");

        File.Move(
            Path.Combine(_repoRoot, "Rezepte.Web", "Components", "Pages", "Demo13aOld.razor"),
            Path.Combine(_repoRoot, "Rezepte.Web", "Components", "Pages", "Demo13aNew.razor"));
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
        result.Output.Should().Contain("1 staged file(s) checked");
    }

    /// <summary>
    /// Renaming a file and adding new hardcoded text blocks the commit, reporting the new path and
    /// the new text, but not the retained backlog text.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportOnlyNewText_WhenFileRenamedAndTextAdded()
    {
        const string content = "<h3>Unverändert</h3>\n<p>Altbestand</p>\n";
        Write("Rezepte.Web/Components/Pages/Demo13bOld.razor", content);
        RunGit("add", "-A");
        Commit("baseline razor");

        File.Move(
            Path.Combine(_repoRoot, "Rezepte.Web", "Components", "Pages", "Demo13bOld.razor"),
            Path.Combine(_repoRoot, "Rezepte.Web", "Components", "Pages", "Demo13bNew.razor"));
        Write("Rezepte.Web/Components/Pages/Demo13bNew.razor", content + "<p>Neuer Text nach Umbenennung</p>\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Demo13bNew.razor").And.Contain("Neuer Text nach Umbenennung");
        result.Output.Should().NotContain("Altbestand");
    }

    // --- Test 13a: new rules must stay silent on backlog / moved / log / css / l10n-ignore / unstaged ---

    /// <summary>
    /// Backlog text already present at HEAD, retained unchanged in a file touched for another
    /// reason, is not reported by the new rules.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportExistingBacklogText_WhenFileChangedElsewhere()
    {
        Write("Rezepte.Web/Components/Pages/Demo13a1.razor", "<h3>Altbestand</h3>\n<p>Zweitbestand</p>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write("Rezepte.Web/Components/Pages/Demo13a1.razor", "<h3>Altbestand</h3>\n<p>Zweitbestand</p>\n<!-- unrelated comment -->\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// Moving an existing line within the file, or changing its indentation, does not trigger the
    /// new rules.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportMovedOrReindentedBacklogLine()
    {
        Write("Rezepte.Web/Components/Pages/Demo13a2.razor", "<div>\n<p>Verschobenertext</p>\n<span>Marker</span>\n</div>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write("Rezepte.Web/Components/Pages/Demo13a2.razor", "<div>\n    <span>Marker</span>\n    <p>Verschobenertext</p>\n</div>\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// A new message-like assignment on a line that genuinely also contains a real log call,
    /// throw expression, exception constructor call or nameof() call is never reported, even
    /// though the assignment shape alone would otherwise match. Each case is a real, syntactically
    /// valid C# construct (not a comment merely mentioning the trigger word), because only a
    /// genuine occurrence proves the hook's own pattern, not a trailing comment coincidence.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportLogOrExceptionOrNameofLines()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo13a3ViewModel\n{\n}\n";
        Write("Rezepte.Web/ViewModels/Demo13a3ViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo13a3ViewModel\n{\n    private void Load(bool ok)\n    {\n        var statusMessage = ok ? \"Fehlertext eins\" : LogFallback();\n        var titleMessage = ok ? \"Fehlertext zwei\" : throw new InvalidOperationException();\n        var labelMessage = ok ? \"Fehlertext drei\" : new FormatException().Message;\n        var hintMessage = ok ? \"Fehlertext vier\" : nameof(Demo13a3ViewModel);\n    }\n\n    private static string LogFallback() => string.Empty;\n}\n";
        Write("Rezepte.Web/ViewModels/Demo13a3ViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// Documents an accepted, line-based limitation (consistent with the original design, which
    /// formulates the never-report exception in terms of lines, not statements): a single line
    /// that combines a genuine never-reported call with a separate, unrelated hardcoded message
    /// assignment — such as a one-line catch block that both logs and sets a status message — is
    /// not reported either, because the exception is checked against the whole line's text.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportMessage_WhenSharingALineWithAnUnrelatedGenuineNeverReportedCall()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo13a3bViewModel\n{\n}\n";
        Write("Rezepte.Web/ViewModels/Demo13a3bViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo13a3bViewModel\n{\n    private string? statusMessage;\n\n    private void Load()\n    {\n        try { Do(); } catch (Exception ex) { _logger.LogError(ex, \"x\"); statusMessage = \"Konnte nicht laden\"; }\n    }\n\n    private static void Do() { }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo13a3bViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// A CSS class list in the class attribute is not reported, even when newly added.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportCssClassAttribute()
    {
        Write("Rezepte.Web/Components/Pages/Demo13a4.razor", "<div class=\"card\"></div>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write("Rezepte.Web/Components/Pages/Demo13a4.razor", "<div class=\"card shadow-sm mt-3\"></div>\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// A new hardcoded text with a reasoned l10n-ignore comment on the same line is not reported.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportLine_WithReasonedL10nIgnore()
    {
        Write("Rezepte.Web/Components/Pages/Demo13a5.razor", "<h3>Baseline</h3>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write("Rezepte.Web/Components/Pages/Demo13a5.razor", "<h3>Baseline</h3>\n<p>Neuer Text</p> <!-- l10n-ignore: nur ein Platzhalter im Test -->\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// A new hardcoded text in an unstaged working-copy change (not added to the index) does not
    /// block the commit.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportUnstagedChange()
    {
        Write("Rezepte.Web/Components/Pages/Demo13a6.razor", "<h3>Baseline</h3>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        // Modify the working copy without staging it.
        Write("Rezepte.Web/Components/Pages/Demo13a6.razor", "<h3>Baseline</h3>\n<p>Nicht gestagter neuer Text</p>\n");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    // --- Test 14: translation-check missing-key scenarios ---

    /// <summary>
    /// Deleting a key from the .resx while a source file under Rezepte.Web/ still uses it is
    /// reported, because a staged .resx change widens the scan to all source files.
    /// </summary>
    [Fact]
    public void TranslationHook_ShouldReportDeletedButStillUsedKey()
    {
        Write("Rezepte.Web/Components/Pages/Demo14a.razor", "<p>@Localizer[\"Greeting\"]</p>\n");
        RunGit("add", "-A");
        Commit("baseline");

        Write("Rezepte.Web/Resources/UiStrings.resx", BaselineResx.Replace(
            "<data name=\"Greeting\" xml:space=\"preserve\"><value>Hallo</value></data>",
            string.Empty));
        RunGit("add", "-A");

        var result = RunTranslationHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Greeting");
    }

    /// <summary>
    /// Deleting the whole .resx while a key is still used is reported.
    /// </summary>
    [Fact]
    public void TranslationHook_ShouldReportStillUsedKey_WhenResxDeleted()
    {
        Write("Rezepte.Web/Components/Pages/Demo14b.razor", "<p>@Localizer[\"Greeting\"]</p>\n");
        RunGit("add", "-A");
        Commit("baseline");

        File.Delete(Path.Combine(_repoRoot, "Rezepte.Web", "Resources", "UiStrings.resx"));
        RunGit("add", "-A");

        var result = RunTranslationHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Greeting");
    }

    /// <summary>
    /// A missing key referenced only through nameof(UiStrings.Key) is reported.
    /// </summary>
    [Fact]
    public void TranslationHook_ShouldReportMissingNameofKey()
    {
        Write(
            "Rezepte.Web/ViewModels/Demo14cViewModel.cs",
            "using System.ComponentModel.DataAnnotations;\nusing Rezepte.Web.Resources;\n\nnamespace Rezepte.Web.ViewModels;\n\npublic class Demo14cViewModel\n{\n    public class Model\n    {\n        [Required(ErrorMessageResourceType = typeof(UiStrings), ErrorMessageResourceName = nameof(UiStrings.MissingKey))]\n        public string? Name { get; set; }\n    }\n}\n");
        RunGit("add", "-A");

        var result = RunTranslationHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("MissingKey");
    }

    /// <summary>
    /// A missing key in a file that is renamed is still reported under the new path.
    /// </summary>
    [Fact]
    public void TranslationHook_ShouldReportMissingKey_WhenFileRenamed()
    {
        Write("Rezepte.Web/Components/Pages/Demo14dOld.razor", "<h3>Baseline</h3>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        File.Move(
            Path.Combine(_repoRoot, "Rezepte.Web", "Components", "Pages", "Demo14dOld.razor"),
            Path.Combine(_repoRoot, "Rezepte.Web", "Components", "Pages", "Demo14dNew.razor"));
        Write("Rezepte.Web/Components/Pages/Demo14dNew.razor", "<h3>Baseline</h3>\n<p>@Localizer[\"DoesNotExist\"]</p>\n");
        RunGit("add", "-A");

        var result = RunTranslationHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("DoesNotExist");
    }

    // --- Test 14a: translation-check must not block on its own test fixtures under Rezepte.Tests/ ---

    /// <summary>
    /// A missing key used only in a file under Rezepte.Tests/ does not block the commit, whether
    /// staged alone, alongside a staged .resx change, or with --all.
    ///
    /// The fixture must contain a literal, hook-matchable "Localizer[&quot;NotARealKey&quot;]"
    /// usage (not an escaped/backslashed lookalike that the hook's KEY_PATTERNS regexes never
    /// actually match, which would make this test pass for the wrong reason regardless of the
    /// Rezepte.Web/-only scope restriction it is meant to prove). Confirmed by direct inspection
    /// that the KEY_PATTERNS regex does match this exact fixture text when scanned (and that the
    /// previous, backslash-escaped fixture text did not); the assertions below rely entirely on
    /// CHECKED_SOURCE_PREFIX excluding Rezepte.Tests/ for all three scan modes.
    /// </summary>
    [Fact]
    public void TranslationHook_ShouldNotReportMissingKey_InRezepteTestsFile()
    {
        Write(
            "Rezepte.Tests/Fixtures/Demo14aFixture.cs",
            "namespace Rezepte.Tests.Fixtures;\n\npublic class Demo14aFixture\n{\n    public void Snippet()\n    {\n        var text = Localizer[\"NotARealKey\"];\n    }\n}\n");
        RunGit("add", "-A");

        var stagedOnly = RunTranslationHook();
        stagedOnly.ExitCode.Should().Be(0, stagedOnly.Output + stagedOnly.Error);

        Commit("baseline test fixture");
        Write("Rezepte.Web/Resources/UiStrings.resx", BaselineResx.Replace("Hallo", "Hallo!"));
        RunGit("add", "-A");

        var withResxStaged = RunTranslationHook();
        withResxStaged.ExitCode.Should().Be(0, withResxStaged.Output + withResxStaged.Error);

        var all = RunTranslationHook(all: true);
        all.ExitCode.Should().Be(0, all.Output + all.Error);
    }

    // --- Test 15: l10n-ignore without a reason does not suppress a finding ---

    /// <summary>
    /// An l10n-ignore comment without a reason, with or without a colon, does not suppress the
    /// finding.
    /// </summary>
    /// <param name="ignoreComment">The l10n-ignore comment variant to place on the new text's line.</param>
    [Theory]
    [InlineData("<!-- l10n-ignore -->")]
    [InlineData("<!-- l10n-ignore: -->")]
    public void RazorHook_ShouldStillReport_WhenL10nIgnoreHasNoReason(string ignoreComment)
    {
        Write("Rezepte.Web/Components/Pages/Demo15.razor", "<h3>Baseline</h3>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write("Rezepte.Web/Components/Pages/Demo15.razor", $"<h3>Baseline</h3>\n<p>Neuer Text</p> {ignoreComment}\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Demo15.razor").And.Contain("Neuer Text");
    }

    // --- Test 16: --all reports backlog but ignores reasoned l10n-ignore, exit 0 ---

    /// <summary>
    /// With --all, backlog text that only the new rules would catch is listed as a report, exit 0,
    /// and a reasoned l10n-ignore attribute is excluded from that report.
    /// </summary>
    [Fact]
    public void RazorHook_All_ShouldReportBacklogButExcludeReasonedL10nIgnore()
    {
        Write("Rezepte.Web/Components/Pages/Demo16.razor", "<h3>Altbestand</h3>\n<p>Einzelwort</p>\n");
        Write(
            "Rezepte.Web/ViewModels/Demo16ViewModel.cs",
            "namespace Rezepte.Web.ViewModels;\n\npublic class Demo16ViewModel\n{\n    public class Model\n    {\n        [Required] // l10n-ignore: never displayed\n        public string? Name { get; set; }\n    }\n}\n");
        RunGit("add", "-A");
        Commit("backlog baseline");

        var result = RunRazorHook(all: true);

        result.ExitCode.Should().Be(0, result.Output + result.Error);
        result.Output.Should().Contain("Demo16.razor").And.Contain("Einzelwort");
        result.Output.Should().NotContain("Demo16ViewModel.cs");
    }

    // --- Test 17: regression — original razor-l10n-check.py rules ---

    /// <summary>
    /// The original whole-file rules still flag a hardcoded localizable attribute (including
    /// placeholder and aria-label, not just title) and a multi-word, same-line text node,
    /// including unchanged text in a staged file and with --all; they are not diff-based, so an
    /// unrelated change elsewhere in the same file re-flags the untouched hardcoded text too. A
    /// Razor expression, a directive, a comment and a CSS-like value are not flagged.
    /// </summary>
    [Fact]
    public void RazorHook_Regression_ShouldStillEnforceOriginalRules()
    {
        const string content = """
            @page "/demo17"
            @inject IStringLocalizer<UiStrings> Localizer
            <!-- a comment with Mehrere Wörter -->
            <div title="Hartcodierter Titeltext" class="demo-card"></div>
            <input placeholder="Bitte Suchbegriff eingeben" aria-label="Suchfeld öffnen" />
            <p>@Localizer["Greeting"]</p>
            <p>Dies ist ein Text</p>
            """;
        Write("Rezepte.Web/Components/Pages/Demo17.razor", content);
        RunGit("add", "-A");

        var staged = RunRazorHook();
        staged.ExitCode.Should().Be(1, staged.Output + staged.Error);
        staged.Output.Should().Contain("title=\"Hartcodierter Titeltext\"").And.Contain("Dies ist ein Text");
        staged.Output.Should().Contain("placeholder=\"Bitte Suchbegriff eingeben\"").And.Contain("aria-label=\"Suchfeld öffnen\"");
        staged.Output.Should().NotContain("demo-card").And.NotContain("Greeting").And.NotContain("Mehrere Wörter");

        Commit("demo17 with hardcoded text");

        var all = RunRazorHook(all: true);
        all.ExitCode.Should().Be(1, all.Output + all.Error);
        all.Output.Should().Contain("Hartcodierter Titeltext");

        // Whole-file rules are not diff-based: staging an unrelated change elsewhere in the same
        // file still re-flags the untouched hardcoded text, in both normal and --all mode.
        Write("Rezepte.Web/Components/Pages/Demo17.razor", content + "<!-- unrelated trailing comment -->\n");
        RunGit("add", "-A");

        var unrelatedChange = RunRazorHook();
        unrelatedChange.ExitCode.Should().Be(1, unrelatedChange.Output + unrelatedChange.Error);
        unrelatedChange.Output.Should().Contain("Hartcodierter Titeltext");

        Commit("unrelated change");

        var allAfterUnrelatedChange = RunRazorHook(all: true);
        allAfterUnrelatedChange.ExitCode.Should().Be(1, allAfterUnrelatedChange.Output + allAfterUnrelatedChange.Error);
        allAfterUnrelatedChange.Output.Should().Contain("Hartcodierter Titeltext");
    }

    /// <summary>
    /// In isolation (no other hardcoded text present in the file), a Razor expression, a
    /// directive, a comment and a CSS-class attribute value do not trigger the original
    /// whole-file rules at all.
    /// </summary>
    [Fact]
    public void RazorHook_Regression_ShouldNotFlagRazorExpressionDirectiveCommentOrCssClassInIsolation()
    {
        const string content = """
            @page "/demo17b"
            @inject IStringLocalizer<UiStrings> Localizer
            <!-- a comment with Mehrere Wörter -->
            <div class="demo-card another-class"></div>
            <p>@Localizer["Greeting"]</p>
            """;
        Write("Rezepte.Web/Components/Pages/Demo17b.razor", content);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    // --- Test 18: regression — original translation-check.py rules ---

    /// <summary>
    /// The original rules still flag a missing Localizer key (staged and with --all), a key
    /// missing from a language variant, and an invalid resx header; a consistent state passes.
    /// </summary>
    [Fact]
    public void TranslationHook_Regression_ShouldStillEnforceOriginalRules()
    {
        Write("Rezepte.Web/Components/Pages/Demo18.razor", "<p>@Localizer[\"Greeting\"]</p>\n");
        RunGit("add", "-A");
        Commit("consistent baseline");

        var consistent = RunTranslationHook();
        consistent.ExitCode.Should().Be(0, consistent.Output + consistent.Error);

        Write("Rezepte.Web/Components/Pages/Demo18.razor", "<p>@Localizer[\"Greeting\"]</p>\n<p>@Localizer[\"MissingKey18\"]</p>\n");
        RunGit("add", "-A");

        var missingStaged = RunTranslationHook();
        missingStaged.ExitCode.Should().Be(1, missingStaged.Output + missingStaged.Error);
        missingStaged.Output.Should().Contain("MissingKey18");

        var missingAll = RunTranslationHook(all: true);
        missingAll.ExitCode.Should().Be(1, missingAll.Output + missingAll.Error);
        missingAll.Output.Should().Contain("MissingKey18");

        Commit("missing key committed");
        RunGit("rm", "--cached", "-q", "Rezepte.Web/Components/Pages/Demo18.razor");
        Write("Rezepte.Web/Components/Pages/Demo18.razor", "<p>@Localizer[\"Greeting\"]</p>\n");
        RunGit("add", "-A");
        Commit("remove missing key usage");

        Write("Rezepte.Web/Resources/UiStrings.de.resx", BaselineResx);
        RunGit("add", "-A");
        Commit("add language variant");

        Write("Rezepte.Web/Resources/UiStrings.resx", BaselineResx.Replace(
            "<data name=\"Greeting\" xml:space=\"preserve\"><value>Hallo</value></data>",
            "<data name=\"Greeting\" xml:space=\"preserve\"><value>Hallo</value></data>\n  <data name=\"OnlyInNeutral\" xml:space=\"preserve\"><value>Nur neutral</value></data>"));
        RunGit("add", "-A");

        var packageMismatch = RunTranslationHook();
        packageMismatch.ExitCode.Should().Be(1, packageMismatch.Output + packageMismatch.Error);
        packageMismatch.Output.Should().Contain("OnlyInNeutral");

        Commit("package mismatch");
        RunGit("rm", "-q", "Rezepte.Web/Resources/UiStrings.de.resx");
        Commit("remove language variant");

        Write("Rezepte.Web/Resources/UiStrings.resx", BaselineResx.Replace("text/microsoft-resx", "Text/microsoft-resx"));
        RunGit("add", "-A");

        var invalidHeader = RunTranslationHook();
        invalidHeader.ExitCode.Should().Be(1, invalidHeader.Output + invalidHeader.Error);
        invalidHeader.Output.Should().Contain("resmimetype");
    }

    // --- Test 19: regression — translation-check must handle non-ASCII staged paths (CR-3) ---

    /// <summary>
    /// A staged file whose path contains a non-ASCII character (e.g. an umlaut) and that uses a
    /// missing localization key is still correctly reported. Regression test for CR-3: on
    /// Windows, decoding git's UTF-8 "-z" output without an explicit encoding silently skipped
    /// such paths, or raised a UnicodeDecodeError/AttributeError that crashed the hook (exit 1
    /// with a traceback, blocking every commit) instead of reporting the missing key.
    /// </summary>
    [Fact]
    public void TranslationHook_ShouldReportMissingKey_WhenPathHasNonAsciiCharacter()
    {
        Write("Rezepte.Web/Components/Pages/Übersicht19.razor", "<p>@Localizer[\"MissingKey19\"]</p>\n");
        RunGit("add", "-A");

        var result = RunTranslationHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("MissingKey19");
        result.Output.Should().NotContain("Traceback").And.NotContain("AttributeError").And.NotContain("UnicodeDecodeError");
    }

    // --- Test 20: regression — CR-4 false positives on tricky Razor-expression/entity markup ---

    /// <summary>
    /// New markup containing a Razor expression a naive regex could mis-parse (a lambda with a
    /// "=&gt;" arrow, a null-forgiving member access, an "await" call, deeply nested calls) or
    /// an HTML entity with no real surrounding text must not be reported as hardcoded UI text,
    /// by either rule set.
    /// </summary>
    /// <param name="markup">The new markup line to stage, with no prior HEAD content.</param>
    /// <param name="caseName">A filename-safe label identifying the case, for a unique file per case.</param>
    [Theory]
    [InlineData("<td>@string.Join(\", \", items.Select(i => i.Name))</td>", "join-lambda")]
    [InlineData("<td>@user!.Name</td>", "null-forgiving")]
    [InlineData("<td>@await GetAsync()</td>", "await-call")]
    [InlineData("<td>@Format(Get(Convert(x)))</td>", "nested-calls")]
    [InlineData("<span>&nbsp;</span>", "nbsp-entity")]
    [InlineData("<button>&times;</button>", "times-entity")]
    public void RazorHook_ShouldNotReportFalsePositive_ForTrickyExpressionOrEntityMarkup(string markup, string caseName)
    {
        Write($"Rezepte.Web/Components/Pages/Demo20{caseName}.razor", markup + "\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// A new CSS-class-like string literal assigned to a status-suffixed variable in a
    /// ViewModel is not reported, even though the new broader message-assignment detection
    /// would otherwise match the assignment shape.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportFalsePositive_ForCssClassAssignedToStatusVariable()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo20gViewModel\n{\n}\n";
        Write("Rezepte.Web/ViewModels/Demo20gViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo20gViewModel\n{\n    private void Load()\n    {\n        var alertStatus = \"alert-danger\";\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo20gViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// A validation attribute that already has its own resource reference is not reported, even
    /// when one of its other arguments is a string containing a "]" character (a regex
    /// character class), which previously ended the attribute-bracket match early and made the
    /// resource reference appear absent.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportFalsePositive_ForValidationAttributeWithBracketInsideStringArgument()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo20hViewModel\n{\n    public class Model\n    {\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo20hViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo20hViewModel\n{\n    public class Model\n    {\n        [RegularExpression(\"^[a-z]+$\", ErrorMessageResourceType = typeof(UiStrings), ErrorMessageResourceName = \"Foo\")]\n        public string? Name { get; set; }\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo20hViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    // --- Test 21: regression — CR-5 previously-missed real violations ---

    /// <summary>
    /// A hardcoded message assigned to a variable literally named exactly "message" or "error"
    /// (not just a suffixed name like "statusMessage") is reported.
    /// </summary>
    /// <param name="variableName">The bare variable name to assign the hardcoded text to.</param>
    [Theory]
    [InlineData("message")]
    [InlineData("error")]
    public void RazorHook_ShouldReportNewMessage_WhenVariableNameIsExactlyTheSuffix(string variableName)
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo21aViewModel\n{\n}\n";
        Write("Rezepte.Web/ViewModels/Demo21aViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        var changed = $"namespace Rezepte.Web.ViewModels;\n\npublic class Demo21aViewModel\n{{\n    private void Load()\n    {{\n        var {variableName} = \"Fehler beim Laden\";\n    }}\n}}\n";
        Write("Rezepte.Web/ViewModels/Demo21aViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Fehler beim Laden");
    }

    /// <summary>
    /// A hardcoded fallback string after "await ... ?? " inside a Fail(...) call, and the
    /// second ("confirm") argument's text in a JS InvokeAsync("confirm", "...") call, are both
    /// reported, even though neither has the literal as the call's first, immediate argument.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewMessage_InFailAwaitCoalesceAndConfirmInvoke()
    {
        const string baseline = "<h3>Baseline</h3>\n@code {\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo21b.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<h3>Baseline</h3>\n@code {\n    private async Task DeleteAsync()\n    {\n        var ok = await JS.InvokeAsync<bool>(\"confirm\", \"Wirklich löschen?\");\n        if (!ok)\n        {\n            Fail(await ReadErrorAsync(res) ?? \"Allgemeiner Fehler\");\n        }\n    }\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo21b.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Wirklich löschen?");
        result.Output.Should().Contain("Allgemeiner Fehler");
    }

    /// <summary>
    /// An interpolated-string message, both assigned to a status-suffixed variable and passed
    /// directly to Fail(...), is reported.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewMessage_WhenInterpolated()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo21cViewModel\n{\n}\n";
        Write("Rezepte.Web/ViewModels/Demo21cViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo21cViewModel\n{\n    private void Load(string name)\n    {\n        var statusMessage = $\"Fehler beim Laden von {name}\";\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo21cViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Fehler beim Laden von");
    }

    /// <summary>
    /// Both branches of a ternary expression assigned to a message-suffixed variable are
    /// reported as separate candidates.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportBothBranches_OfTernaryAssignedToMessageVariable()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo21dViewModel\n{\n}\n";
        Write("Rezepte.Web/ViewModels/Demo21dViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo21dViewModel\n{\n    private void Load(bool ok)\n    {\n        var statusMessage = ok ? \"Gespeichert\" : \"Fehlgeschlagen\";\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo21dViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Gespeichert").And.Contain("Fehlgeschlagen");
    }

    /// <summary>
    /// Within one bracketed attribute list, each attribute is checked for its own resource
    /// reference independently: a validation attribute without one is reported even when a
    /// different attribute earlier or later in the same bracket has a reference (or is simply
    /// not a validation attribute at all).
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportValidationAttributeWithoutResource_WhenSharingABracketWithAnotherAttribute()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo21eViewModel\n{\n    public class Model\n    {\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo21eViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo21eViewModel\n{\n    public class Model\n    {\n        [DataType(DataType.Password), Required]\n        public string? Password { get; set; }\n\n        [Required(ErrorMessageResourceType = typeof(UiStrings), ErrorMessageResourceName = \"Foo\"), MinLength(6)]\n        public string? Name { get; set; }\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo21eViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("[Required]");
        result.Output.Should().Contain("[MinLength(6)]");
    }

    /// <summary>
    /// A "}" character inside a string literal within the @code block does not end the tracked
    /// block early: a new hardcoded message assigned after that string is still checked as code
    /// (and reported), not treated as markup.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewCodeBlockMessage_AfterStringContainingBrace()
    {
        const string baseline = "<h3>Baseline</h3>\n@code {\n    private string? x = \"Text with a } in it\";\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo21f.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<h3>Baseline</h3>\n@code {\n    private string? x = \"Text with a } in it\";\n    private string? statusMessage = \"Nicht lokalisiert\";\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo21f.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Nicht lokalisiert");
    }

    /// <summary>
    /// New text sitting between a closing '&gt;' and the start of the NEXT opening tag (not
    /// only before a closing tag) is reported. Regression test for CR-17: the new text itself
    /// ("Neu") sits directly before the opening "&lt;a&gt;" tag, so the old TEXT_NODE_RE pattern
    /// (which only matched text ending right before a CLOSING tag, "&gt;...&lt;/") would excise
    /// nothing here and miss it; only the new pattern (matching up to the next '&lt;' of any
    /// kind) catches it.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewText_WhenFollowedByAnOpeningTagInsteadOfAClosingTag()
    {
        Write("Rezepte.Web/Components/Pages/Demo21g.razor", "<div><a href=\"/x\">Link</a></div>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write("Rezepte.Web/Components/Pages/Demo21g.razor", "<div>Neu<a href=\"/x\">Link</a></div>\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Neu");
    }

    // --- Test 22: Rule 3 (validation attributes) now also scans @code blocks in .razor files ---

    /// <summary>
    /// A new validation attribute without a resource reference inside a .razor file's @code
    /// block is reported, the same way it already is in a ViewModel .cs file.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewValidationAttributeWithoutResource_InRazorCodeBlock()
    {
        const string baseline = "<h3>Baseline</h3>\n@code {\n    public class Model\n    {\n    }\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo22.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<h3>Baseline</h3>\n@code {\n    public class Model\n    {\n        [Required]\n        public string? Name { get; set; }\n    }\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo22.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Demo22.razor").And.Contain("[Required]");
    }

    // --- Test 23: regression — text sitting right behind a Razor expression is still checked (CR-16) ---

    /// <summary>
    /// New text that sits directly after a Razor expression in the same text node (not
    /// separated from it by markup) is still reported: only the expression itself is excised,
    /// not any plain-text word that happens to follow it. Regression test for the bug where a
    /// whitespace-separated identifier after ANY expression (not just "await ...") was wrongly
    /// treated as a continuation of that expression, swallowing genuine following text with it.
    /// </summary>
    /// <param name="markup">The new markup line to stage, with no prior HEAD content.</param>
    /// <param name="expectedText">The hardcoded text expected to be reported.</param>
    /// <param name="caseName">A filename-safe label identifying the case, for a unique file per case.</param>
    [Theory]
    [InlineData("<p>@count Rezepte gefunden</p>", "Rezepte gefunden", "field-then-text")]
    [InlineData("<p>@Localizer[\"Greeting\"] Anmelden</p>", "Anmelden", "indexer-then-text")]
    [InlineData("<p>@GetCount() Treffer in Kochbüchern</p>", "Treffer in Kochbüchern", "call-then-text")]
    public void RazorHook_ShouldReportTextNode_WhenItFollowsARazorExpressionDirectly(string markup, string expectedText, string caseName)
    {
        Write($"Rezepte.Web/Components/Pages/Demo23{caseName}.razor", markup + "\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain(expectedText);
    }

    // --- Test 24: regression — control-flow keywords with a comparison in their condition are not false positives (CR-15) ---

    /// <summary>
    /// A fully localized "@if"/"@for"/"@foreach" header whose condition contains a comparison
    /// operator, a "&lt;"/"&gt;" generic type argument or a LINQ-style cast must not be reported
    /// as hardcoded markup text. Regression test for the bug where the expression scanner
    /// stopped right after the keyword (e.g. "if") instead of including its "(...)" condition,
    /// leaving the condition to be mis-parsed as markup containing a bogus "tag".
    /// </summary>
    /// <param name="controlStatement">The new "@..." control-flow line to stage.</param>
    /// <param name="caseName">A filename-safe label identifying the case, for a unique file per case.</param>
    [Theory]
    [InlineData("@for (var i = 0; i < items.Count; i++)\n{\n    <span>@i</span>\n}", "for-comparison")]
    [InlineData("@if (count > 0 && count < 5)\n{\n    <span>@count</span>\n}", "if-comparison")]
    [InlineData("@foreach (var wd in Enum.GetValues(typeof(WeekDays)).Cast<WeekDays>())\n{\n    <span>@wd</span>\n}", "foreach-cast")]
    public void RazorHook_ShouldNotReportFalsePositive_ForControlKeywordWithComparisonInCondition(string controlStatement, string caseName)
    {
        Write($"Rezepte.Web/Components/Pages/Demo24{caseName}.razor", "<h3>Baseline</h3>\n");
        RunGit("add", "-A");
        Commit("baseline razor");

        Write($"Rezepte.Web/Components/Pages/Demo24{caseName}.razor", $"<h3>Baseline</h3>\n{controlStatement}\n");
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    // --- Test 25: regression — an interpolated string whose placeholders are already localized is not a false positive (CR-15) ---

    /// <summary>
    /// A new interpolated string ($"...") assigned to a message-like variable is not reported
    /// when all of its literal text (outside the "{...}" placeholders) is empty or whitespace,
    /// even when a placeholder itself contains a string literal (a Localizer indexer call).
    /// Regression test for the bug where the whole interpolated string, including the source of
    /// its placeholders, was treated as one literal value.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportFalsePositive_ForFullyInterpolatedMessage()
    {
        const string baseline = "<h3>Baseline</h3>\n@code {\n    private string? statusMessage;\n    private string body = \"\";\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo25.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<h3>Baseline</h3>\n@code {\n    private string? statusMessage;\n    private string body = \"\";\n    private void Load() { statusMessage = $\"{Localizer[\"SaveFailed\"]} {body}\"; }\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo25.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// An interpolated string's literal text outside its placeholders is still reported when it
    /// is new hardcoded natural-language text, not just when the whole string is new.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewCodeBlockMessage_ForInterpolatedStringWithHardcodedSuffix()
    {
        const string baseline = "<h3>Baseline</h3>\n@code {\n    private string? statusMessage;\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo25b.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<h3>Baseline</h3>\n@code {\n    private string? statusMessage;\n    private void Load() { statusMessage = $\"{Localizer[\"SaveFailed\"]} Nicht lokalisiert\"; }\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo25b.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Nicht lokalisiert");
    }

    // --- Test 26: regression — commented-out code is never reported (CR-15) ---

    /// <summary>
    /// A new line that only re-adds a commented-out hardcoded message (e.g. left behind while
    /// refactoring) is not reported, inside a .razor @code block or a ViewModel .cs file.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportFalsePositive_ForCommentedOutMessageAssignment()
    {
        const string baseline = "<h3>Baseline</h3>\n@code {\n    private string? statusMessage;\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo26.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<h3>Baseline</h3>\n@code {\n    private string? statusMessage;\n    // statusMessage = \"Alter Text\" was used before\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo26.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// A new XML-doc comment containing an apostrophe directly above a validation attribute
    /// does not throw off the attribute scan: the attribute is still correctly detected and
    /// reported. Regression test for CR-16: the apostrophe in "user's" was previously mistaken
    /// for the start of a char literal, which skipped past the "[Required]" line entirely.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewValidationAttribute_AfterCommentContainingApostrophe()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo26bViewModel\n{\n    public class Model\n    {\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo26bViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo26bViewModel\n{\n    public class Model\n    {\n        /// The user's name.\n        [Required]\n        public string? Name { get; set; }\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo26bViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("[Required]");
    }

    // --- Test 27: regression — the @code block end is found correctly past an apostrophe in a comment (CR-16) ---

    /// <summary>
    /// A new hardcoded message far past an apostrophe inside a "//" comment in the @code block
    /// is still detected. Regression test for CR-16: the apostrophe (e.g. in "doesn't") was
    /// previously mistaken for the start of a char literal, which threw off the brace count and
    /// made the detected @code block end far earlier than the real one, leaving everything after
    /// it unchecked.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewCodeBlockMessage_PastApostropheInComment()
    {
        const string baseline = "<h3>Baseline</h3>\n@code {\n    // this doesn't affect anything\n    private string? statusMessage;\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo27.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<h3>Baseline</h3>\n@code {\n    // this doesn't affect anything\n    private string? statusMessage;\n    private void Load() { statusMessage = \"Nicht lokalisiert\"; }\n}\n";
        Write("Rezepte.Web/Components/Pages/Demo27.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Nicht lokalisiert");
    }

    // --- Test 28: regression — an assignment ending on a sibling's comma/closing bracket no longer swallows it (CR-21) ---

    /// <summary>
    /// A hardcoded string in a sibling object-initializer property that follows a
    /// message-suffixed property on the previous line is not reported: the scan for the
    /// preceding "Title = …," assignment stops at the top-level comma that ends it, instead of
    /// reading past it into the next property. Regression test for CR-21.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportFalsePositive_ForSiblingPropertyAfterMessageSuffixedAssignment()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo28aViewModel\n{\n}\n";
        Write("Rezepte.Web/ViewModels/Demo28aViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo28aViewModel\n{\n    private object Build(string s) => new\n    {\n        Title = s,\n        CssClass = \"step-card mt-3\",\n    };\n}\n";
        Write("Rezepte.Web/ViewModels/Demo28aViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    /// <summary>
    /// A new method added after a method signature with a "message"-named default parameter
    /// (e.g. "Ok(string? message = null)") is not reported for a hardcoded string the new method
    /// assigns: the scan for the signature's "message = null" default stops at the signature's
    /// own closing ')' instead of reading past it into the new method's body. Regression test for
    /// CR-21.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportFalsePositive_ForNewMethodAfterMessageDefaultParameter()
    {
        const string baseline = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo28bViewModel\n{\n    private void Ok(string? message = null) { }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo28bViewModel.cs", baseline);
        RunGit("add", "-A");
        Commit("baseline viewmodel");

        const string changed = "namespace Rezepte.Web.ViewModels;\n\npublic class Demo28bViewModel\n{\n    private void Ok(string? message = null) { }\n\n    private void NewHelper()\n    {\n        var uri = \"api/admin/users/\";\n    }\n}\n";
        Write("Rezepte.Web/ViewModels/Demo28bViewModel.cs", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    // --- Test 29: regression — purely re-indenting an existing multi-line text node does not block the commit (CR-23) ---

    /// <summary>
    /// A multi-line text node that is only re-indented (its words are unchanged) is not reported
    /// as new text: the comparison between the staged and HEAD versions normalizes whitespace
    /// (line breaks and indentation) to a single space before comparing. Regression test for
    /// CR-23.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldNotReportFalsePositive_ForReindentedMultilineText()
    {
        const string baseline = "<div>\n    Alter Text\n    über zwei Zeilen\n</div>\n";
        Write("Rezepte.Web/Components/Pages/Demo29.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "<div>\n        Alter Text\n        über zwei Zeilen\n</div>\n";
        Write("Rezepte.Web/Components/Pages/Demo29.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(0, result.Output + result.Error);
    }

    // --- Test 30: regression — an apostrophe in a comment inside an "@{ … }" block no longer hides text after it (CR-24) ---

    /// <summary>
    /// A new word in markup after an "@{ … }" block is still reported even when the block
    /// contains a "//" comment with an apostrophe (e.g. "don't"): skip_balanced now skips "//"
    /// and "/* */" comments the same way find_code_block_range already does for the @code block,
    /// so the apostrophe is never mistaken for the start of a char literal that swallows the
    /// rest of the block (and the markup after it). Regression test for CR-24.
    /// </summary>
    [Fact]
    public void RazorHook_ShouldReportNewText_AfterAtBlockContainingApostropheInComment()
    {
        const string baseline = "@{\n    // this doesn't affect anything\n    var x = 1;\n}\n<p>Baseline</p>\n";
        Write("Rezepte.Web/Components/Pages/Demo30.razor", baseline);
        RunGit("add", "-A");
        Commit("baseline razor");

        const string changed = "@{\n    // this doesn't affect anything\n    var x = 1;\n}\n<p>Nicht lokalisiert</p>\n";
        Write("Rezepte.Web/Components/Pages/Demo30.razor", changed);
        RunGit("add", "-A");

        var result = RunRazorHook();

        result.ExitCode.Should().Be(1, result.Output + result.Error);
        result.Output.Should().Contain("Nicht lokalisiert");
    }

    private void Write(string relativePath, string content)
    {
        var fullPath = Path.Combine(_repoRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }

    private void Commit(string message)
    {
        var result = RunGit("commit", "-q", "-m", message, "--allow-empty");
        result.ExitCode.Should().Be(0, $"git commit failed: {result.Output}{result.Error}");
    }

    private ScriptResult RunGit(params string[] args)
    {
        var startInfo = new ProcessStartInfo("git")
        {
            WorkingDirectory = _repoRoot,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = Process.Start(startInfo)!;
        var errorTask = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return new ScriptResult(process.ExitCode, output, errorTask.Result);
    }

    private ScriptResult RunRazorHook(bool all = false) => RunPython(RazorHookPath, all);

    private ScriptResult RunTranslationHook(bool all = false) => RunPython(TranslationHookPath, all);

    private ScriptResult RunPython(string scriptPath, bool all)
    {
        var startInfo = new ProcessStartInfo(PythonPath)
        {
            WorkingDirectory = _repoRoot,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(scriptPath);
        if (all)
        {
            startInfo.ArgumentList.Add("--all");
        }

        using var process = Process.Start(startInfo)!;
        var errorTask = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return new ScriptResult(process.ExitCode, output, errorTask.Result);
    }

    private static string RepoRoot => RepositoryPaths.FindRepositoryRoot().FullName;

    private static string RazorHookPath => Path.Combine(RepoRoot, ".githooks", "razor-l10n-check.py");

    private static string TranslationHookPath => Path.Combine(RepoRoot, ".githooks", "translation-check.py");

    private static readonly string? ResolvedPythonPath =
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(directory => new[] { "python", "python.exe", "python3", "python3.exe" }.Select(name => Path.Combine(directory, name)))
            .FirstOrDefault(File.Exists);

    private static string PythonPath => ResolvedPythonPath ?? "python";

    private static bool PythonIsAvailable => ResolvedPythonPath is not null;

    private sealed record ScriptResult(int ExitCode, string Output, string Error);
}
