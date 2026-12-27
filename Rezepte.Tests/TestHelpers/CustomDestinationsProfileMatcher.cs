using System.Text;

namespace Rezepte.Tests.TestHelpers;

/// <summary>
/// Pure byte-level matching used to decide whether a Windows jumplist file (a shell-link-bearing
/// <c>CustomDestinations</c> file) references a given Chromium profile directory name. Kept
/// independent of file I/O so the offset-sensitive matching logic is testable without a real
/// Windows jumplist (issue #287).
/// </summary>
public static class CustomDestinationsProfileMatcher
{
    /// <summary>
    /// Whether <paramref name="fileBytes"/> contains <paramref name="profileName"/> encoded as
    /// either UTF-16LE or ASCII, starting at any byte offset. Jumplist shell links store paths as
    /// UTF-16LE text whose start offset depends on the lengths of preceding fields, so the
    /// profile name can begin at an even or an odd byte offset; decoding the whole file as UTF-16
    /// starting from offset 0 and then searching the decoded text can miss an odd-offset match.
    /// </summary>
    /// <param name="fileBytes">The raw file content to search.</param>
    /// <param name="profileName">The profile directory name to look for.</param>
    /// <returns>Whether the profile name's byte sequence occurs anywhere in the file.</returns>
    public static bool ContainsProfileReference(ReadOnlySpan<byte> fileBytes, string profileName)
    {
        var utf16LittleEndian = Encoding.Unicode.GetBytes(profileName);
        var ascii = Encoding.ASCII.GetBytes(profileName);
        return fileBytes.IndexOf(utf16LittleEndian) >= 0 || fileBytes.IndexOf(ascii) >= 0;
    }
}
