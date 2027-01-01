using System.Text;
using FluentAssertions;
using Xunit;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// Tests for <see cref="CustomDestinationsProfileMatcher"/>, in particular that a match is found
/// regardless of whether the profile name's UTF-16 bytes start at an even or an odd offset
/// (issue #287, code review finding 4).
/// </summary>
public sealed class CustomDestinationsProfileMatcherTests
{
    /// <summary>
    /// Contains profile reference should find UTF16 encoded profile names at both even and odd
    /// byte offsets.
    /// </summary>
    /// <param name="profileName">The profile name to search for, of varying length so the UTF-16
    /// bytes land at different byte offsets once padding is added.</param>
    [Theory]
    [InlineData("a")]
    [InlineData("ab")]
    [InlineData("abc")]
    [InlineData("abcd")]
    public void ContainsProfileReference_Utf16AtEvenAndOddOffset_IsFound(string profileName)
    {
        var needle = Encoding.Unicode.GetBytes(profileName);

        foreach (var paddingLength in new[] { 0, 1 })
        {
            var haystack = new byte[paddingLength].Concat(needle).ToArray();

            CustomDestinationsProfileMatcher.ContainsProfileReference(haystack, profileName).Should().BeTrue(
                $"the UTF-16 bytes of '{profileName}' start at offset {paddingLength}");
        }
    }

    /// <summary>
    /// Contains profile reference should find ASCII encoded profile names too.
    /// </summary>
    [Fact]
    public void ContainsProfileReference_AsciiBytes_IsFound()
    {
        const string profileName = "rezepte-jumplist-test-abc123";
        var haystack = Encoding.ASCII.GetBytes($"prefix{profileName}suffix");

        CustomDestinationsProfileMatcher.ContainsProfileReference(haystack, profileName).Should().BeTrue();
    }

    /// <summary>
    /// Contains profile reference should return false when the profile name does not occur.
    /// </summary>
    [Fact]
    public void ContainsProfileReference_NoMatch_ReturnsFalse()
    {
        var haystack = Encoding.Unicode.GetBytes("completely unrelated content");

        CustomDestinationsProfileMatcher.ContainsProfileReference(haystack, "rezepte-jumplist-test-xyz").Should().BeFalse();
    }
}
